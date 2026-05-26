using BlackboardSystem;
using Pathfinding.BehaviourTrees;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityServiceLocator;

[RequireComponent(typeof(NavMeshAgent))]
public class CloseRangeEnemy_TypeA : Character, IExpert
{
    // 巡逻速度
    [Tooltip("Patrol speed. For chasing speed, change 'moveSpeed'.")]
    public float patrolSpeed = 3f;
    /* 注意，另一个moveSpeed为追击的速度 */
    public float viewRange = 8f;    // 发现敌人的视野范围
    public float loseChaseDistance = 16f;  // 放弃追击阈值
    public float attackRange = 5f;    // 允许进行攻击的范围
    public float windUpTime = 0.5f;
    public float dashLength = 8f;
    float adjustedLength;  // 最终使用的冲刺长度
    public float dashDuration = 0.2f;
    public float recoveryTime = 0.15f;
    public float incincibilityTime = 0.15f;
    [Tooltip("SecurityParam can be null. If the enemy dosen't belong to any zone, set to null.")]
    public string zoneParam = null;

    // 巡逻途经点
    [SerializeField] List<Transform> waypoints = new();

    [HideInInspector]
    public NavMeshAgent agent;

    // 材质相关
    private Renderer rend;
    public Material hitMaterial;             // 受击时用的材质
    private Material originMat;              // 原始材质

    //AnimationController animations;
    BehaviourTree tree;
    Blackboard blackboard;
    HeroController hero;    // 主角控制器

    /* 局部Blackboard参数 */
    BlackboardKey securityParam;    // 区域警戒参数，用于敌人群体协作

    /* 个人参数 */
    bool isAttacking = false;    // 是否在攻击
    bool isDashing = false;

    // 是否遭受攻击，由外部物体控制
    bool isUnderAttack = false;

    bool enemyDetected = false;    // 是否发现主角
    // 注：以下字段为控制节拍动作的字段
    //bool permitWindup = false;    // 是否允许开始前摇准备攻击
    bool permitAttack = false;    // 是否锁定主角，即进入攻击范围


    /* --------------------------- RHYTHM FUNCTIONS --------------------------- */
    /* 节奏参数与函数 */
    bool OnBeatParam = false;
    int twoBeatsCountDown = 0;

    // 设置OnBeatParam，需要注册到AK Event
    public void SetOnBeatParam()
    {
        OnBeatParam = true;
    }
    /* --------------------------- RHYTHM FUNCTIONS --------------------------- */


    /*[HideInInspector]
    public bool dashReq = false;   // BT 请求冲刺
    [HideInInspector]
    public bool dashInterrupted = false;*/


    public int GetInsistence(Blackboard blackboard)
    {
        // 看见敌人，更改区域敌人警戒参数
        if(enemyDetected) 
            return 50;
        else
            return 0;
    }

    public void Execute(Blackboard blackboard)
    {
        /*// 更改所在区域的警戒状态
        if (zoneParam != null)
            blackboard.SetValue(securityParam, true);//true代表触发警报*/
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        //animations = GetComponent<AnimationController>();

        rend = GetComponent<Renderer>();
        originMat = rend.material;   // 记录原始材质

        currentHealth = maxHealth;
    }

    // Start is called before the first frame update
    void Start()
    {
        // 获取Blackboard并注册专家
        blackboard = ServiceLocator.For(this).Get<BlackboardController>().GetBlackboard();
        ServiceLocator.For(this).Get<BlackboardController>().RegisterExpert(this);

        // 获取hero
        hero = ServiceLocator.For(this).Get<HeroController>();

        // 赋值adjustedLength
        adjustedLength = dashLength;

        //获取所在区域的警戒情况SecurityParam
        if (zoneParam != null)
        {
            securityParam = blackboard.GetOrRegisterKey(zoneParam);
            blackboard.SetValue(securityParam, false);//false代表没有警报，反之
        }
        

        // 注册Rhythm Functions
        GameManager.OnMusicAction += SetOnBeatParam;
        //RhythmController.Instance.AddCallback(gameObject, "SetOnBeatParam", AkCallbackType.AK_MusicSyncBeat);

        /* ------ 构建行为树 ------ */
        tree = new BehaviourTree("CloseRangeEnemy_TypeA");

        // 最上级结点，包含三个主要行动结点：Attack、PursueEnemy、Patrol，还有一个最上层的负责受击打断逻辑的结点
        PrioritySelector actions = new PrioritySelector("Agent Logic");

        // todo 还需要实现一个打断“PursueEnemy、Patrol”状态的打断逻辑“Interrupt”，需要注意注意Attack不可以打断
        Pathfinding.BehaviourTrees.Sequence underAttack = new Pathfinding.BehaviourTrees.Sequence("UnderAttack", 100);
        bool UnderAttackCheck()
        {
            // 当且仅当外部遭受攻击且本身没有处于攻击状态时，才允许进入受击状态
            if (isUnderAttack && !isAttacking)
            {
                // 禁用agent
                DisableAgent();
                return true;
            }
                
            return false;
        }
        underAttack.AddChild(new Leaf("UnderAttack?", new Condition(UnderAttackCheck)));
        // 受击动作
        underAttack.AddChild(new Leaf("HavingAnAttack", new TimedActionStrategy(this, HavingAnAttack)));
        // 结束受击，重置状态
        underAttack.AddChild(new Leaf("EndHavingAnAttack", new ActionStrategy(() => { isUnderAttack = false; EnableAgent(); CheckIfAlreadyDead(); })));
        actions.AddChild(underAttack);


        // 构建attack结点包含两个子节点/过程，前摇+冲刺（这两个动作都是节拍动作，需要先创建节拍指示的逻辑）
        // todo：基本实现，需要完善与测试（最难，最后再实现、测试）
        Pathfinding.BehaviourTrees.Sequence attack = new Pathfinding.BehaviourTrees.Sequence("Attack", 80);
        bool PermitAttack()
        {
            // OnBeatParam: 需要在节拍上面才可以允许攻击
            // todo 需要判断与目标之间是否隔着障碍物，若有障碍物则不可以冲刺（相应的后面也要根据障碍物调整冲刺距离）
            if (permitAttack && OnBeatParam)
            {
                // 修改isAttacking字段为true，让人物防止受击硬直，防止攻击被打断
                isAttacking = true;

                permitAttack = false;

                // 将节拍参数复原，一拍只有一个动作
                OnBeatParam = false;

                // 禁用agent
                DisableAgent();

                return true;
            }
            return false;
        }
        attack.AddChild(new Leaf("PermitAttack?", new Condition(PermitAttack)));
        attack.AddChild(new Leaf("WindingUp", new TimedActionStrategy(this, LeanBackOverTime)));

        // condition的节点，用于保持前摇状态，等下一拍
        // 注意：这个东西任然有bug，只有windupTime小于1拍的时间约0.57s时才用数两拍
        // ？？？新需求？？？：是否有必要加一个可以同步执行的决策树节点类型
        bool CountTillSecondBeat()
        {
            if (OnBeatParam)
            {
                twoBeatsCountDown++;
                Debug.Log("Dash Count Down:"+twoBeatsCountDown);
            }
            
            if(twoBeatsCountDown >= 2)
            {
                Debug.Log("Dash!");
                twoBeatsCountDown = 0;
                return true;
            }
            return false;
        }
        attack.AddChild(new Leaf("PermitDash?", new HoldingCondition(CountTillSecondBeat)));
        attack.AddChild(new Leaf("Dash", new TimedActionStrategy(this, DashForwardOverTime)));
        attack.AddChild(new Leaf("Recovery", new TimedActionStrategy(this, StandStraight)));
        attack.AddChild(new Leaf("EndAttack", new ActionStrategy(() => { isAttacking = false; adjustedLength = dashLength; EnableAgent(); })));
        actions.AddChild(attack);

        //Sequence persueThenAttack = new Sequence

        // 构建追逐敌人逻辑
        Pathfinding.BehaviourTrees.Sequence pursueEnemy = new Pathfinding.BehaviourTrees.Sequence("PursueEnemy", 50);
        bool ShouldPersue()
        {
            // 更新与目标距离
            float distToTarget = Vector3.Distance(transform.position, hero.transform.position);

            bool securityInZone = false;
            if (zoneParam != null)
                blackboard.TryGetValue(securityParam, out securityInZone);

            // 只追逐视野范围内的敌人
            if (securityInZone || distToTarget <= viewRange)
            {
                pursueEnemy.Reset();
                enemyDetected = true;
                return true;
            }

            enemyDetected = false;
            return false;
        }
        pursueEnemy.AddChild(new Leaf("ShouldPursue?", new Condition(ShouldPersue)));
        pursueEnemy.AddChild(new Leaf("Chasing", new ChaseStrategy01(transform,agent,hero.transform, attackRange, moveSpeed,loseChaseDistance, 1 << LayerMask.NameToLayer("Obstacle"))));
        // 追击成功后将permitAttack字段设置为true，允许攻击
        pursueEnemy.AddChild(new Leaf("PermitAttack", new ActionStrategy(() => permitAttack=true)));
        actions.AddChild(pursueEnemy);

        // 构建巡逻逻辑
        Leaf patrol = new Leaf("Patrol", new PatrolStrategy(transform, agent, waypoints, patrolSpeed), 0);
        actions.AddChild(patrol);


        tree.AddChild(actions);
    }

    // Update is called once per frame
    void Update()
    {

        tree.Process();

    }

    void LateUpdate()
    {
        // 每一帧结束要将节拍参数复位，只有一帧作为节拍帧
        OnBeatParam = false;
    }

    // 受击
    public override void TakeDamage(float amount)
    {
        // 若角色正在攻击，无敌状态直接退出
        if (isAttacking)
        {
            return;
        }

        currentHealth-=amount;
        isUnderAttack = true;
    }

    void CheckIfAlreadyDead()
    {
        if (currentHealth<=0f)
        {
            Debug.Log($"Enemy Down: {gameObject}");
            Destroy(gameObject); 
            return;
        }
    }

    /* ------耗时动作------ */
    // 定义“耗时”工作：必须是返回 IEnumerator 的方法

    // 受击动作，进入无敌状态
    IEnumerator HavingAnAttack()
    {
        float timer = 0f;
        bool useHit = false;         // 当前是否在用 hitMaterial

        while (timer < incincibilityTime)
        {
            // 切换材质
            useHit = !useHit;
            rend.material = useHit ? hitMaterial : originMat;

            // 闪烁频率可调
            yield return new WaitForSeconds(0.05f);
            timer += 0.05f;
        }

        // 确保恢复原始材质
        rend.material = originMat;
    }
    // 前摇后仰动作
    IEnumerator LeanBackOverTime()
    {
        Quaternion from = transform.rotation;
        Quaternion to = from * Quaternion.AngleAxis(-30, Vector3.right);
        float elapsed = 0;
        while (elapsed < windUpTime)
        {
            elapsed += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(from, to, elapsed / windUpTime);
            yield return null;          // 下一帧继续
        }
        transform.rotation = to;        // 确保落点精确
    }

    // 向前冲刺：沿自身 forward 方向移动，指定时长 & 距离
    IEnumerator DashForwardOverTime()
    {
        // todo 加一个检测障碍物调整冲刺长度adjustedLength的逻辑（注意：若先检测到主人公的话，要穿过主人公继续监测他后面的障碍物）

        isDashing = true;

        Vector3 fromPos = transform.position;
        // 把 forward 投影到水平面（去掉后仰带来的“上天”分量）
        Vector3 horizontalForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 toPos = fromPos + horizontalForward * adjustedLength;

        Quaternion fromRot = transform.rotation;
        Quaternion toRot = fromRot * Quaternion.AngleAxis(45, Vector3.right);

        float elapsed = 0f;
        while (elapsed < dashDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / dashDuration;

            transform.position = Vector3.Lerp(fromPos, toPos, t);
            transform.rotation = Quaternion.Slerp(fromRot, toRot, t);
            yield return null;
        }

        transform.position = toPos;
        transform.rotation = toRot;
        isDashing = false;
    }

    // 后摇，回正身体姿态
    IEnumerator StandStraight()
    {
        Quaternion fromRot = transform.rotation;
        Quaternion toRot = Quaternion.Euler(0, transform.eulerAngles.y, 0); // 只保留 y 轴朝向

        float elapsed = 0f;
        while (elapsed < recoveryTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0, 1, elapsed / recoveryTime);
            transform.rotation = Quaternion.Slerp(fromRot, toRot, t);
            yield return null;
        }

        transform.rotation = toRot;
    }

    void DisableAgent()
    {
        // 1. 先停路径，防止残留速度
        agent.isStopped = true;
        agent.velocity = Vector3.zero;   // 清空惯性

        // 2. 再禁用组件，让它彻底不抢 transform
        agent.enabled = false;

        // 3. 可选：把角色“钉”在当前高度，防止斜坡滑落
        //transform.position = new Vector3(transform.position.x, transform.position.y, transform.position.z);
    }

    void EnableAgent()
    {
        // 1. 重新启用组件
        agent.enabled = true;

        // 2. 把 agent 位置拉回实体（防止坐标错位）
        agent.Warp(transform.position);

        // 3. 恢复旋转控制权
        agent.updateRotation = true;   // 如果你之前关过

        // 4. 重新设目标并启动
        //agent.SetDestination(hero.transform.position); // 或任意目标
        agent.isStopped = false;
    }

    // 处理攻击敌人的逻辑
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || !isDashing) return;   // 先快速过滤，只攻击Hero; 只有Dash的时候攻击有效

        // 只攻击Hero
        if (other.TryGetComponent(out Character target))
        {
            target.TakeDamage(attackPower);
        }
    }

}
