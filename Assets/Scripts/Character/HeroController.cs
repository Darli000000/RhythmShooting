using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityServiceLocator;

/// <summary>
/// 3D 俯视/斜 45° 锁定 Y 轴的主角控制器
/// 移动被约束在 y = 0 平面，输入来自 Horizontal / Vertical 轴
/// </summary>
public class HeroController : Character
{
    [Header("References")]
    public MechaStats stats;
    public Weapon mainWeapon;
    public Weapon subWeapon;
    public Transform weaponSocket;

    [Header("3D Movement")]
    public float gravity = -9.81f;          // 防止浮空，保持贴地

    //[Header("Input")]
    //public string horizontalAxis = "Horizontal";
    //public string verticalAxis = "Vertical";
    //public string fireButton = "Fire1";
    //public string skillButton = "Fire2";
    //public string dodgeButton = "Dodge";
    //public string switchButton = "SwitchWeapon";

    [Header("Hit Effect")]
    public float invincibleDuration = 0.8f;   // 无敌总时长
    public Material hitMaterial;              // 拖进来的受击材质
    private Material originMat;               // 原始材质
    private Renderer heroRenderer;            // 自己的 Renderer
    private bool isInvincible = false;        // 无敌标记

    [Header("Dodge")]
    public float dodgeDistance = 7f;        // 冲刺距离（不变）
    public float dodgeDuration = 0.3f;      // 固定时间（原来当计时器用）
    private float dodgeSpeed;                  // 计算出来，代码里赋值
    private Vector3 dodgeDir;                 // 当前移动方向（不是 LookAt）
    private bool isDodging = false;

    [Header("Rhythm")]
    [SerializeField] private PlayerRhythmActionGate rhythmActionGate;

    // 行为锁，冲刺时不允许其他动作
    public bool CanAct => !isDodging;   // 对外只读


    // 内部状态
    protected Weapon currentWeapon;
    protected CharacterController cc;
    protected bool facingRight = true;      // 这里用“朝右”= 朝 +x
    protected float dodgeTimer = 0f;

    private Vector3 velocity;               // 用于重力累加
    public Vector3 AimPoint { get; private set; }   // 鼠标瞄准的准心位置
    public Vector3 AimDirection { get; private set; } // 水平朝向（y=0 已归一化）

    /*--- 音乐相关参数 ---*/
    // 距离上一拍的时间
    //float timeSinceLastBeat = 0;

    void Awake()
    {
        // 获取组件“CharacterController”
        cc = GetComponent<CharacterController>();
        if (cc == null) cc = gameObject.AddComponent<CharacterController>();

        // 获取renderer
        heroRenderer = GetComponent<Renderer>();
        originMat = heroRenderer.material;

        // 获取rhythmActionGate组件
        if (rhythmActionGate == null)
        {
            rhythmActionGate = GetComponent<PlayerRhythmActionGate>();
        }

        if (rhythmActionGate == null)
        {
            Debug.LogError("[HeroController] Missing PlayerRhythmActionGate.");
        }

        if (weaponSocket == null)
        {
            weaponSocket = transform;
        }

        // 注册主角到ServiceLocator[Local]
        ServiceLocator.ForSceneOf(this).Register(this);

        //LoadStats();
        Init();
        EquipWeapon(mainWeapon);
    }

    /*protected virtual void LoadStats()
    {
        if (stats == null) return;
        maxHealth = stats.maxHealth;
        attackPower = stats.attackPower;
        defense = stats.defense;
        moveSpeed = stats.moveSpeed;
    }*/

    void Update()
    {
        HandleMouseLook();
        HandleInput();
        ApplyGravity();
    }

    // 固定时间步移动
    void FixedUpdate()
    {
        if (!isDodging)
        {
            Vector2 moveInput = InputManager.Instance.GetMovementVector();
            Move(moveInput);
        }
    }

    //------------------------------------------------------
    // 实现 Character 抽象
    //------------------------------------------------------
    public override void Init() => currentHealth = maxHealth;

    public override void Move(Vector2 direction)
    {
        // 将输入映射到 XZ 平面
        Vector3 move = new Vector3(direction.x, 0, direction.y).normalized;
        cc.Move(move * moveSpeed * Time.deltaTime);

        // 翻转朝向（按 X 方向）
        if (move.x > 0.01f && !facingRight) Flip();
        else if (move.x < -0.01f && facingRight) Flip();
    }

    public override void TakeDamage(float amount)
    {
        if (isInvincible) return;            // 正在无敌，直接忽略

        float realDamage = Mathf.Max(1, amount - defense);
        currentHealth -= realDamage;
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            Die();
            return;
        }

        // 开始闪烁 + 无敌
        StartCoroutine(InvincibleFlicker());
    }

    public override void Attack()
    {
        if (rhythmActionGate == null)
            return;

        if (!rhythmActionGate.TryConsumeRhythmAction("Attack"))
            return;

        Debug.Log("Fire Permitted!!");

        if (currentWeapon != null)
        {
            currentWeapon.Fire(transform.position, AimDirection);
        }
    }

    public override void UseSkill()
    {
        if (rhythmActionGate == null)
            return;

        if (!rhythmActionGate.TryConsumeRhythmAction("Skill"))
            return;

        Debug.Log("Using Skill Permitted!!");

        // if (currentWeapon != null)
        // {
        //     currentWeapon.UseSkill(attackPower);
        // }
    }

    //------------------------------------------------------
    // 闪避 & 武器切换
    //------------------------------------------------------
    protected virtual void HandleInput()
    {
        if (!CanAct)
            return;

        var input = InputManager.Instance;

        if (input.IsAttackPressed()) Attack();
        if (input.IsSkillPressed()) UseSkill();
        if (input.IsDodgePressed()) TryDodge();
        if (input.IsSwitchWeaponPressed()) SwitchWeapon();

        if (input.IsHeavyAttackPressed())
        {
            // HeavyAttack();
        }
    }

    protected virtual void TryDodge()
    {
        if (isDodging)
            return;

        if (rhythmActionGate == null)
            return;

        if (!rhythmActionGate.TryConsumeRhythmAction("Dodge"))
            return;

        Vector2 moveInput = InputManager.Instance.GetMovementVector();
        dodgeDir = new Vector3(moveInput.x, 0, moveInput.y).normalized;

        if (dodgeDir == Vector3.zero)
            dodgeDir = transform.forward;

        dodgeSpeed = dodgeDistance / dodgeDuration;

        StartCoroutine(DodgeDash());
    }

    /*protected virtual void HandleDodge()
    {
        if (!isDodging) return;

        dodgeTimer -= Time.deltaTime;
        cc.Move(dodgeDir * (dodgeDistance / dodgeDuration * Time.deltaTime));

        if (dodgeTimer <= 0)
            isDodging = false;
    }*/

    protected virtual void ApplyGravity()
    {
        // 简单重力，保持贴地
        if (cc.isGrounded && velocity.y < 0)
            velocity.y = -0.5f;
        else
            velocity.y += gravity * Time.deltaTime;

        cc.Move(velocity * Time.deltaTime);
    }

    protected virtual void SwitchWeapon()
    {
        EquipWeapon(currentWeapon == mainWeapon ? subWeapon : mainWeapon);
    }

    protected virtual void EquipWeapon(Weapon wp)
    {
        currentWeapon = wp;
        if (weaponSocket != null && wp != null)
            wp.transform.SetParent(weaponSocket, false);
    }

    /// <summary>
    /// 让角色水平转向鼠标在地面的投影点
    /// </summary>
    private void HandleMouseLook()
    {
        // 1. 从主摄像机向鼠标位置发射一条射线
        Vector2 mouseScreenPos = InputManager.Instance.GetMouseScreenPosition();

        Ray ray = Camera.main.ScreenPointToRay(
            new Vector3(mouseScreenPos.x, mouseScreenPos.y, 0f)
        );

        // 2. 构造 y=0 平面（地面）
        Plane horizentalPlane = new Plane(Vector3.up, transform.position);   // 法线向上，过人物transform的中心点做平面
        // todo，后续可能需要根据需求调整视平面所过的点的位置

        // 3. 求交点
        if (horizentalPlane.Raycast(ray, out float enter))
        {
            Vector3 hitPoint = ray.GetPoint(enter);   // 视平面的点
            AimPoint = hitPoint;

            Vector3 dir = hitPoint - transform.position;
            dir.y = 0;                                // 只保留水平方向
            AimDirection = dir;

            if (dir.sqrMagnitude > 0.0001f)           // 避免零向量
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                // 直接赋值即可，也可以做插值：
                // transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
                transform.rotation = targetRot;
            }
        }
    }

    // 受击状态
    IEnumerator InvincibleFlicker()
    {
        isInvincible = true;
        float timer = 0f;
        bool useHit = false;

        while (timer < invincibleDuration)
        {
            useHit = !useHit;
            heroRenderer.material = useHit ? hitMaterial : originMat;
            yield return new WaitForSeconds(0.1f);
            timer += 0.1f;
        }

        heroRenderer.material = originMat; // 确保恢复
        isInvincible = false;
    }

    // 冲刺状态
    IEnumerator DodgeDash()
    {
        isDodging = true;
        float elapsed = 0;

        // 全程无敌
        isInvincible = true;

        while (elapsed < dodgeDuration)
        {
            float dt = Time.deltaTime;
            // 沿 dodgeDir 匀速移动
            cc.Move(dodgeDir * dodgeSpeed * dt);
            elapsed += dt;
            yield return null;
        }

        isDodging = false;
        isInvincible = false;   // 解除无敌
    }


    //------------------------------------------------------
    // 辅助
    //------------------------------------------------------
    protected virtual void Flip()
    {
        facingRight = !facingRight;
        transform.Rotate(0, 180, 0);
    }

    protected virtual void Die()
    {
        Debug.Log("Hero died!");
        Destroy(gameObject);
    }
}