using BlackboardSystem;
using Pathfinding.BehaviourTrees;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityServiceLocator;


public class LongRangeEnemy_TypeA : Character, IExpert
{

    // 巡逻速度
    [Tooltip("Patrol speed. For chasing speed, change 'moveSpeed'.")]
    public float patrolSpeed = 8f;
    /* 注意，另一个moveSpeed为追击的速度 */
    public float viewRange = 25f;    // 发现敌人的视野范围
    public float loseChaseDistance = 30f;  // 放弃追击阈值
    public float attackRange = 20f;    // 允许进行攻击的范围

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


    [Header("光束设置")]
    public GameObject beamPrefab;   // 预制体：本地 Y 轴正向，长度1
    public float maxLength;         // 最大长度，区别于AttackRange
    public float turnSpeed = 3f;    // 滞后系数
    //public float duration = 2f;
    public LayerMask layerMask;    // 只扫主角层与Obstacle层
    Transform beam;                 // 光束实例
    Vector3 currentDir;             // 水平方向（y=0）
    Renderer beamRend;
    Material beamMat;
    CapsuleCollider beamCollider;
    public float flashDuration = 0.15f;  // 瞄准线闪烁时长
    // 是否瞄准失败
    bool isAimingFailed = false;
    // 提前获取obstacle层的引用，用于比较
    int obstacleLayer;

    //AnimationController animations;
    BehaviourTree tree;
    Blackboard blackboard;
    HeroController hero;    // 主角控制器

    /* 局部Blackboard参数 */
    BlackboardKey securityParam;    // 区域警戒参数，用于敌人群体协作

    /* 个人参数 */
    bool isAttacking = false;    // 是否在攻击

    // 是否遭受攻击，由外部物体控制
    bool isUnderAttack = false;

    bool enemyDetected = false;    // 是否发现主角

    // 注：以下字段为控制节拍动作的字段
    bool permitAttack = false;    // 是否锁定主角，即进入攻击范围


    /* --------------------------- RHYTHM FUNCTIONS --------------------------- */

    [Header("Rhythm")]
    [SerializeField] private int beatBufferFrames = 1;
    [SerializeField] private bool logBeatSubscription = false;
    [SerializeField] private bool logBeatReceived = false;

    private MusicController subscribedMusicController;
    private bool isSubscribedToBeat = false;
    private bool hasStarted = false;
    private Coroutine subscribeRetryCoroutine;

    private int latestBeatIndex = -1;
    private double latestBeatSongTime = -1.0;
    private int latestBeatValidUntilFrame = -1;
    private int lastConsumedBeatIndex = -1;

    private void HandleBeat(int beatIndex, double beatSongTime)
    {
        latestBeatIndex = beatIndex;
        latestBeatSongTime = beatSongTime;

        // 允许当前帧和后续 beatBufferFrames 帧内被行为树/协程消费。
        latestBeatValidUntilFrame = Time.frameCount + beatBufferFrames;

        if (logBeatReceived)
        {
            Debug.Log(
                $"[LongRangeEnemy_TypeA] Beat received. " +
                $"enemy={gameObject.name}, beat={beatIndex}, songTime={beatSongTime:F6}, frame={Time.frameCount}"
            );
        }
    }

    private bool TryConsumeBeatPulse()
    {
        if (latestBeatIndex < 0)
            return false;

        if (latestBeatIndex == lastConsumedBeatIndex)
            return false;

        if (Time.frameCount > latestBeatValidUntilFrame)
            return false;

        lastConsumedBeatIndex = latestBeatIndex;
        return true;
    }

    /* --------------------------- RHYTHM FUNCTIONS --------------------------- */



    public int GetInsistence(Blackboard blackboard)
    {
        // 看见敌人，更改区域敌人警戒参数
        if (enemyDetected)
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
        //maxLength = attackRange;//还是分开设置吧

        obstacleLayer = LayerMask.NameToLayer("Obstacle");

    }

    /* ------------------ Beat CallBack 注册逻辑 ------------------ */
    private void OnEnable()
    {
        TrySubscribeToMusicController();

        if (hasStarted && !isSubscribedToBeat)
        {
            StartSubscribeRetry();
        }
    }

    private void OnDisable()
    {
        StopSubscribeRetry();
        UnsubscribeFromMusicController();
    }

    private void OnDestroy()
    {
        StopSubscribeRetry();
        UnsubscribeFromMusicController();
    }

    private bool TrySubscribeToMusicController()
    {
        if (!isActiveAndEnabled)
            return false;

        MusicController controller = MusicController.Instance;

        if (controller == null)
            return false;

        if (isSubscribedToBeat && subscribedMusicController == controller)
            return true;

        if (isSubscribedToBeat && subscribedMusicController != controller)
        {
            UnsubscribeFromMusicController();
        }

        subscribedMusicController = controller;

        // 防止重复订阅
        subscribedMusicController.OnBeat -= HandleBeat;
        subscribedMusicController.OnBeat += HandleBeat;

        isSubscribedToBeat = true;

        if (logBeatSubscription)
        {
            Debug.Log($"[LongRangeEnemy_TypeA] Subscribed to MusicController.OnBeat. enemy={gameObject.name}");
        }

        return true;
    }

    private void UnsubscribeFromMusicController()
    {
        if (!isSubscribedToBeat)
        {
            subscribedMusicController = null;
            return;
        }

        if (subscribedMusicController != null)
        {
            subscribedMusicController.OnBeat -= HandleBeat;
        }

        if (logBeatSubscription)
        {
            Debug.Log($"[LongRangeEnemy_TypeA] Unsubscribed from MusicController.OnBeat. enemy={gameObject.name}");
        }

        subscribedMusicController = null;
        isSubscribedToBeat = false;
    }

    private void StartSubscribeRetry()
    {
        if (subscribeRetryCoroutine != null)
            return;

        if (!isActiveAndEnabled)
            return;

        subscribeRetryCoroutine = StartCoroutine(SubscribeWhenMusicControllerAvailable());
    }

    private void StopSubscribeRetry()
    {
        if (subscribeRetryCoroutine == null)
            return;

        StopCoroutine(subscribeRetryCoroutine);
        subscribeRetryCoroutine = null;
    }

    private IEnumerator SubscribeWhenMusicControllerAvailable()
    {
        while (isActiveAndEnabled && !isSubscribedToBeat)
        {
            if (TrySubscribeToMusicController())
                break;

            yield return null;
        }

        subscribeRetryCoroutine = null;
    }
    /* ------------------ Beat CallBack 注册逻辑 ------------------ */



    // Start is called before the first frame update
    void Start()
    {
        // 获取Blackboard并注册专家
        blackboard = ServiceLocator.For(this).Get<BlackboardController>().GetBlackboard();
        ServiceLocator.For(this).Get<BlackboardController>().RegisterExpert(this);

        // 获取hero
        hero = ServiceLocator.For(this).Get<HeroController>();

        //获取所在区域的警戒情况SecurityParam
        if (zoneParam != null)
        {
            securityParam = blackboard.GetOrRegisterKey(zoneParam);
            blackboard.SetValue(securityParam, false);//false代表没有警报，反之
        }

        // 注册 Rhythm Functions
        hasStarted = true;
        if (!TrySubscribeToMusicController())
        {
            StartSubscribeRetry();
        }


        /* ------ 构建行为树 ------ */
        tree = new BehaviourTree("LongRangeEnemy_TypeA");

        // 最上级结点，包含三个主要行动结点：AimAndAttack、PursueEnemy、Patrol，还有一个最上层的负责受击打断逻辑的结点
        PrioritySelector actions = new PrioritySelector("Agent Logic");

        // todo 需不需要将这个敌人设计为攻击可以被打断？？
        Pathfinding.BehaviourTrees.Sequence underAttack = new Pathfinding.BehaviourTrees.Sequence("UnderAttack", 100);
        bool UnderAttackCheck()
        {
            // 当且仅当外部遭受攻击且本身没有处于攻击状态时，才允许进入受击状态
            if (isUnderAttack && !isAttacking)
            {
                // 清除敌人发出的射线
                if(beam!=null) { Destroy(beam.gameObject); }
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


        // 构建aim and attack结点, 包含三次瞄准，以及最后一拍的射击，均为节拍动作
        PrioritySelector attackLogic = new PrioritySelector("AttackLogic", 80);
        bool AimingCheck()
        {
            if (isAimingFailed)
            {
                // 瞄准失败直接return success状态
                isAimingFailed = false;
                if(beam != null) { Destroy(beam.gameObject);}
                isAttacking = false; 
                EnableAgent();

                return true;
            }
            return false;
        }
        attackLogic.AddChild(new Leaf("AimingCheck", new Condition(AimingCheck),100));
        Pathfinding.BehaviourTrees.Sequence aimAndAttack = new Pathfinding.BehaviourTrees.Sequence("AimAndAttack", 50);
        bool PermitAttack()
        {
            // OnBeatParam: 需要在节拍上面才可以允许攻击
            // todo 需要判断与目标之间是否隔着障碍物，若有障碍物则不可以冲刺（相应的后面也要根据障碍物调整冲刺距离）
            if (permitAttack && TryConsumeBeatPulse())
            {
                // 修改isAttacking字段为true，让人物防止受击硬直，防止攻击被打断
                // 注意：这里是否设置 isAttacking = true 取决于你的设计。
                // 如果远程敌人在瞄准阶段也不允许被打断，就在这里设 true。
                // 如果只有真正发射阶段才不允许被打断，就保持现在的逻辑，在 AimAndShoot() 的 counter == 4 时再设 true。
                //isAttacking = true;

                permitAttack = false;

                // 禁用agent
                DisableAgent();

                return true;
            }
            return false;
        }
        aimAndAttack.AddChild(new Leaf("PermitAttack?", new Condition(PermitAttack)));
        // 打到墙就停止瞄准
        aimAndAttack.AddChild(new Leaf("AimAndShoot", new TimedActionStrategy(this, AimAndShoot)));
        aimAndAttack.AddChild(new Leaf("EndAttack", new ActionStrategy(() => { isAttacking = false; EnableAgent(); })));
        attackLogic.AddChild(aimAndAttack);

        actions.AddChild(attackLogic);


        // 构建追逐敌人逻辑
        // todo: 增添逻辑，确保追击至敌人处于视线范围内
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
        pursueEnemy.AddChild(new Leaf("Chasing", new ChaseStrategy02(transform, agent, hero.transform, attackRange, moveSpeed, loseChaseDistance, 10, 8, layerMask: 1 << LayerMask.NameToLayer("Obstacle"))));
        // 追击成功后将permitAttack字段设置为true，允许攻击
        pursueEnemy.AddChild(new Leaf("PermitAttack", new ActionStrategy(() => permitAttack = true)));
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

    // 受击
    public override void TakeDamage(float amount)
    {
        // 若角色正在攻击，无敌状态直接退出
        if (isAttacking)
        {
            return;
        }

        currentHealth -= amount;
        isUnderAttack = true;
    }

    void CheckIfAlreadyDead()
    {
        if (currentHealth <= 0f)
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

    // todo 写的太屎了，有时候会有不知原因的bug。一逼包糟呢，需要重构一下
    // todo 若瞄准截断被遮挡物遮挡的话，需要返回一个状态，然后直接跳出瞄准攻击结点
    IEnumerator AimAndShoot()
    {
        // 1. 生成圆柱（Y轴向上）
        beam = Instantiate(beamPrefab).transform;
        beam.position = transform.position;         // 世界坐标下手动对齐
        beam.localScale = new Vector3(beam.localScale.x, maxLength, beam.localScale.z); // Y=长度

        // 2. 初始方向（水平）
        Vector3 toTarget = hero.transform.position - transform.position;
        toTarget.y = 0;
        currentDir = toTarget.normalized;

        // 提前获取beam的相关属性
        beamRend = beam.GetComponentInChildren<Renderer>();
        beamMat = beamRend.material;
        beamCollider = beam.GetComponentInChildren<CapsuleCollider>();

        // 设置beam相关组件属性
        beamCollider.isTrigger = true;
        beamCollider.enabled = false;

        // 获取材质的Emission颜色
        Color original = beamMat.GetColor("_EmissionColor");
        // 控制闪烁
        bool flashing = false; 
        float t = 0;

        //先调用一次Flash
        //StartCoroutine(FlashEmission());

        int counter = 0;
        while (counter<=5)    // 只进行6拍的时值：1、2拍瞄准，3、4拍闪烁，5、6拍攻击
        {
            // 特殊情况判断
            if (beam == null)
                break;

            // 3. 每帧缓慢跟上主角（仅Y轴旋转）
            Vector3 aim = hero.transform.position - transform.position;
            aim.y = 0;
            currentDir = Vector3.Slerp(currentDir, aim.normalized, turnSpeed * Time.deltaTime);

            // 4. 射线检测（水平）
            Vector3 origin = transform.position;
            origin.y = transform.position.y; // 确保同一高度
            if (Physics.Raycast(origin, currentDir, out RaycastHit hit, maxLength, layerMask))
            {
                // 截断长度
                beam.localScale = new Vector3(beam.localScale.x, hit.distance, beam.localScale.z);

                // 判断瞄准被障碍物打断逻辑
                if (hit.collider.gameObject.layer == obstacleLayer && !HasLOS(transform.position , hero.transform.position) && !isAttacking)
                {
                    // 瞄准时击中了 Obstacle 层且丢失主角视线，返回瞄准失败，重新返回寻路
                    isAimingFailed = true;
                }
            }
            else
            {
                beam.localScale = new Vector3(beam.localScale.x, maxLength, beam.localScale.z);
            }

            // 5. 让圆柱绕 Y 轴指向 currentDir
            beam.rotation = Quaternion.LookRotation(currentDir, Vector3.up) *
                            Quaternion.Euler(90, 0, 0); // 把本地 +Y 转成世界 +Y

            // 处理闪烁逻辑
            if (flashing)
            {
                if(t >= flashDuration)
                {
                    // 重置状态
                    beamMat.SetColor("_EmissionColor", original);   // 确保恢复
                    flashing = false;
                    t = 0;
                }
                else
                {
                    // PingPong：t / flashDuration * 2f把周期0-1-0控制在flashDuration内
                    // 当 t 从 0 → flashDuration/2 时，pulse 从 0 → 1；当 t 从 flashDuration/2 → flashDuration 时，pulse 从 1 → 0。
                    float pulse = Mathf.PingPong(t / flashDuration * 2f, 2f);
                    beamMat.SetColor("_EmissionColor", original * pulse);
                }
                t += Time.deltaTime;
            }

            // 节奏相关设置
            if (TryConsumeBeatPulse())
            {
                counter++;
                // 此时无论如何flashing都得停止
                flashing = false;
                if (counter == 4)
                {
                    // 第5拍直接进行攻击
                    // 第 4 次消费到 beat 时进入真正攻击阶段
                    beamMat.SetColor("_EmissionColor", original * 3f);

                    // 修改isAttacking字段为true，让人物防止受击硬直，防止攻击被打断
                    isAttacking = true;

                    // 开启碰撞检测检测敌人
                    beamCollider.enabled = true;
                }
                else if (counter <= 1||counter>=5)
                {
                    // 前两拍、后两拍不闪
                    ;
                }
                else
                {
                    // 每次节拍上闪一次
                    //StartCoroutine(FlashEmission());
                    flashing = true;
                }
                
            }

            yield return null;
        }

        if (beam != null)
            Destroy(beam.gameObject);

    }


    /* 判断与主角两点之间是否 LOS 干净 */
    bool HasLOS(Vector3 from, Vector3 to)
    {
        // 忽略自己/代理层，可额外传 mask 排除目标本身
        if (Physics.Linecast(from, to, out RaycastHit hit, layerMask))
            return hit.transform == hero.transform; // 挡路的正好是目标也算通过
        return true;
    }

    void DisableAgent()
    {
        // 1. 先停路径，防止残留速度
        if(agent.enabled == true)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;   // 清空惯性
        }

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

}
