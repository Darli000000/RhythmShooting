using BlackboardSystem;
using System;
using System.Collections;
using System.Collections.Generic;
//using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.AI;
using UnityServiceLocator;
using System.Linq;

namespace Pathfinding.BehaviourTrees {
    public interface IStrategy {
        Node.Status Process();

        void Reset() {
            // Noop
        }
    }

    // 一般的Action策略，主要用于更改宿主用户的成员变量状态
    public class ActionStrategy : IStrategy {
        readonly Action doSomething;
        
        public ActionStrategy(Action doSomething) {
            this.doSomething = doSomething;
        }
        
        public Node.Status Process() {
            doSomething();
            return Node.Status.Success;
        }
    }

    // ActionStrategy的进阶版，可以处理有时长的Action，使用协程来完成
    public class TimedActionStrategy : IStrategy
    {
        readonly MonoBehaviour host;   // 提供 StartCoroutine 的宿主
        readonly Func<IEnumerator> coroutineFactory;   // 代替 Action，存储耗时函数
        IEnumerator coroutine;            // 把 Action 包装成协程
        bool isFinished;

        public TimedActionStrategy(MonoBehaviour host, Func<IEnumerator> coroutineFactory)
        {
            this.host = host;
            this.coroutineFactory = coroutineFactory;
        }

        public Node.Status Process()
        {
            // 第一次调用：把 Action 包成协程并启动
            if (coroutine == null)
            {
                /* 关键：用户写的 Action 内部必须返回 IEnumerator ！*/
                coroutine = coroutineFactory();   // 直接拿到 IEnumerator
                host.StartCoroutine(WrapCoroutine());
            }

            return isFinished ? Node.Status.Success : Node.Status.Running;
        }

        // 外壳协程：只要用户协程还在跑，就把 isFinished 置 false
        IEnumerator WrapCoroutine()
        {
            yield return coroutine;   // 等待用户协程完成
            isFinished = true;
        }

        public void Reset()
        {
            if (coroutine != null && !isFinished)
                host.StopCoroutine(coroutine);
            coroutine = null;
            isFinished = false;
        }
    }

    public class Condition : IStrategy {
        readonly Func<bool> predicate;
        
        public Condition(Func<bool> predicate) {
            this.predicate = predicate;
        }
        
        public Node.Status Process() => predicate() ? Node.Status.Success : Node.Status.Failure;
    }
    
    // 改版Condition策略，判断失败只返回Running状态直到判断成功
    public class HoldingCondition : IStrategy
    {
        readonly Func<bool> predicate;

        public HoldingCondition(Func<bool> predicate)
        {
            this.predicate = predicate;
        }

        public Node.Status Process() => predicate() ? Node.Status.Success : Node.Status.Running;
    }

    // 巡逻策略
    public class PatrolStrategy : IStrategy {
        readonly Transform entity;
        readonly NavMeshAgent agent;
        readonly List<Transform> patrolPoints;
        readonly float patrolSpeed;
        int currentIndex = 0;
        //bool isPathCalculated;

        public PatrolStrategy(Transform entity, NavMeshAgent agent, List<Transform> patrolPoints, float patrolSpeed = 2f) {
            this.entity = entity;
            this.agent = agent;
            this.patrolPoints = patrolPoints;
            this.patrolSpeed = patrolSpeed;
        }

        // 控制物体在几个点之间巡逻
        public Node.Status Process() {
            if (currentIndex >= patrolPoints.Count) return Node.Status.Success;
            
            var target = patrolPoints[currentIndex];
            agent.SetDestination(target.position);
            entity.LookAt(target.position.With(y:entity.position.y));

            // 1. 保证 agent 能动
            agent.speed = patrolSpeed;      // 每次进来都刷新，防止外部改掉
            agent.isStopped = false;        // 如果被其他地方停过，重新开启

            // 2. 路径还没算完就等下一帧
            if (agent.pathPending)
            {
                //isPathCalculated = true;
                return Node.Status.Running;
            }

            // 3. 即将到达目标点，以便后续激活agent继续重新计算路径。agent移动中不会触发
            if (agent.remainingDistance < 0.1f) {
                currentIndex++;
                // 循环巡逻(暂不使用，因为行为树本来就会循环)
                /*if (currentIndex >= patrolPoints.Count)
                    currentIndex = 0;*/
                //isPathCalculated = false;
            }
            
            return Node.Status.Running;
        }
        
        // reset逻辑：将目标点的索引重置
        public void Reset() => currentIndex = 0;
    }

    /// <summary>
    /// 追击策略01
    /// 追踪敌人本身
    /// </summary>
    public class ChaseStrategy01 : IStrategy
    {
        readonly Transform self;
        readonly NavMeshAgent agent;
        readonly Transform target;
        //readonly float maxChaseDistance;   // 开始追击阈值，需要通过行为树的结点来控制
        readonly float loseChaseDistance;  // 放弃追击阈值
        //readonly float predictionWeight;   // 0=直追 1=纯预测
        readonly float attackRange;    // 攻击范围，进入该范围可衔接攻击
        readonly float moveSpeed;

        // 调用Blackboard
        readonly Blackboard blackboard;
        readonly BlackboardKey securityParam;    // 所在区域的警戒状态
        readonly int layerMask;


        public ChaseStrategy01(Transform self, NavMeshAgent agent, Transform target, float attackRange, float moveSpeed, float loseChaseDistance, int layerMask = ~0)
        {
            this.self = self;
            this.agent = agent;
            this.target = target;
            this.attackRange = attackRange;
            this.moveSpeed = moveSpeed;
            this.loseChaseDistance = loseChaseDistance;
            this.layerMask = layerMask;

            // 获取Blackboard
            blackboard = ServiceLocator.Global.Get<BlackboardController>().GetBlackboard();
            securityParam = blackboard.GetOrRegisterKey("securityParamInZone01");

        }

        public Node.Status Process()
        {
            // 更新与目标距离
            float distToTarget = Vector3.Distance(self.position, target.position);

            // 超出最大丢失距离 → 失败，上层树会切回巡逻
            // todo：要加上处理是否还在警戒状态的逻辑，或者全部移到外面处理
            /*if (distToTarget > loseChaseDistance)
                return Node.Status.Failure;*/

            // 设置路径
            agent.SetDestination(target.position);

            // 朝向
            self.LookAt(new Vector3(target.position.x, self.position.y, target.position.z));

            // 设置移动参数，防止agent不移动
            agent.speed = moveSpeed;
            agent.isStopped = false;

            // 追击失败判定（追击目标逃出一定距离，且没有警戒状态）
            if (blackboard.TryGetValue(securityParam, out bool securityInZone))
            {
                if (distToTarget > loseChaseDistance && securityInZone == false)
                    return Node.Status.Failure;
            }

            // 追击成功判定（可调整，一般情况下agent.stoppingDistance为0）; HasLOS判断敌人与主角之间有无障碍物
            if (distToTarget <= agent.stoppingDistance + attackRange && HasLOS(self.position, target.position))
            {
                // 还要判断agent计算出来的剩余路程，避免隔着障碍物
                /*弃用：直接用射线检测替换*/
                /*if (agent.isActiveAndEnabled &&
                    !agent.pathPending &&
                    agent.hasPath &&
                    agent.remainingDistance <= agent.stoppingDistance + attackRange)
                {}*/
                // 停止追踪agent
                agent.isStopped = true;
                return Node.Status.Success;   // 追到脸上了，上层可接攻击
            }

            return Node.Status.Running;
        }

        bool HasLOS(Vector3 from, Vector3 to)
        {
            // 忽略自己/代理层，可额外传 mask 排除目标本身
            if (Physics.Linecast(from, to, out RaycastHit hit, layerMask))
                return hit.transform == target; // 挡路的正好是目标也算通过
            return true;
        }

        public void Reset()
        {
            
        }
    }


    /// <summary>
    /// 追击策略02
    /// 尽量追击到看得到敌人的位置（适用于需要远程射击的敌人）
    /// </summary>
    public class ChaseStrategy02 : IStrategy
    {
        readonly Transform self;
        readonly NavMeshAgent agent;
        readonly Transform target;
        readonly float loseChaseDistance;
        readonly float attackRange;
        readonly float moveSpeed;
        readonly Blackboard blackboard;
        readonly BlackboardKey securityParam;

        /* ---- 新增：可见性采样参数 ---- */
        readonly float sampleRadius;        // 在目标周围多大范围找点
        readonly int maxSamples;          // 一圈采多少点
        readonly int layerMask;           // 遮挡层掩码

        public ChaseStrategy02(Transform self,
                              NavMeshAgent agent,
                              Transform target,
                              float attackRange,
                              float moveSpeed,
                              float loseChaseDistance,
                              float sampleRadius = 10f,
                              int maxSamples = 12,
                              int layerMask = ~0) // 默认所有层
        {
            this.self = self;
            this.agent = agent;
            this.target = target;
            this.attackRange = attackRange;
            this.moveSpeed = moveSpeed;
            this.loseChaseDistance = loseChaseDistance;
            this.sampleRadius = sampleRadius;
            this.maxSamples = maxSamples;
            this.layerMask = layerMask;

            blackboard = ServiceLocator.Global.Get<BlackboardController>().GetBlackboard();
            securityParam = blackboard.GetOrRegisterKey("securityParamInZone01");
        }

        public Node.Status Process()
        {
            float distToTarget = Vector3.Distance(self.position, target.position);

            /* 追击失败判定 */
            if (blackboard.TryGetValue(securityParam, out bool securityInZone))
            {
                if (distToTarget > loseChaseDistance && !securityInZone)
                    return Node.Status.Failure;
            }

            /* 1. 如果能直接看到目标 → 直冲 */
            if (HasLOS(self.position, target.position))
            {
                agent.SetDestination(target.position);
            }
            else
            {
                /* 2. 被遮挡 → 找可见的临时点 */
                Vector3? visiblePt = FindVisiblePointAroundTarget();
                if (visiblePt.HasValue)
                    agent.SetDestination(visiblePt.Value);
                // 找不到就保持上一帧路径，继续靠近再说
            }

            /* 3. 常规面向 & 移动参数 */
            self.LookAt(new Vector3(target.position.x, self.position.y, target.position.z));
            agent.speed = moveSpeed;
            agent.isStopped = false;

            /* 4. 攻击范围判定 */
            // todo 想一想是否需要将HasLOS改成看得到Hero旁边的一定范围
            if (distToTarget <= agent.stoppingDistance + attackRange && HasLOS(self.position, target.position))
            {                
                agent.isStopped = true;
                return Node.Status.Success;                
            }

            return Node.Status.Running;
        }

        /* 判断两点之间是否 LOS 干净 */
        bool HasLOS(Vector3 from, Vector3 to)
        {
            // 忽略自己/代理层，可额外传 mask 排除目标本身
            if (Physics.Linecast(from, to, out RaycastHit hit, layerMask))
                return hit.transform == target; // 挡路的正好是目标也算通过
            return true;
        }

        /* 在目标周围采一圈 NavMesh 点，返回第一个可见的 */
        Vector3? FindVisiblePointAroundTarget()
        {
            for (int i = 0; i < maxSamples; ++i)
            {
                Vector3 randomDir = UnityEngine.Random.insideUnitSphere;
                randomDir.y = 0;
                randomDir = randomDir.normalized * UnityEngine.Random.Range(2f, sampleRadius);
                Vector3 candidate = target.position + randomDir;

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                {
                    if (HasLOS(self.position, hit.position))
                        return hit.position;
                }
            }
            return null;
        }

        public void Reset() { }
    }

    public class MoveToTarget : IStrategy {
        readonly Transform entity;
        readonly NavMeshAgent agent;
        readonly Transform target;
        bool isPathCalculated;

        public MoveToTarget(Transform entity, NavMeshAgent agent, Transform target) {
            this.entity = entity;
            this.agent = agent;
            this.target = target;
        }

        public Node.Status Process() {
            if (Vector3.Distance(entity.position, target.position) < 1f) {
                return Node.Status.Success;
            }
            
            agent.SetDestination(target.position);
            entity.LookAt(target.position.With(y:entity.position.y));

            if (agent.pathPending) {
                isPathCalculated = true;
            }
            return Node.Status.Running;
        }

        public void Reset() => isPathCalculated = false;
    }

}
