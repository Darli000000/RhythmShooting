using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{

    // private Movement movement;
    private Mecha mecha; // 存有移动速度等属性
    private Animator animator;  // 存储动画播放器

    void Start()
    {
        mecha = GetComponent<Mecha>(); // 获取机甲组件
        animator = GetComponent<Animator>();  // 获取动画播放器
    }

    void Update()
    {
        Vector2 moveDir = InputManager.Instance.GetIsoMovementDirection();
        mecha.Move(moveDir);

        Vector2 lookDir = InputManager.Instance.GetLookDirection(transform);

        // todo:后面需要根据状态来判断是否使用移动动画
        animator.SetFloat("MoveX", lookDir.x);
        animator.SetFloat("MoveY", lookDir.y);
        // todo：设置朝向与移动方向的正负值
        animator.SetFloat("LookDir", Vector2.Dot(moveDir, lookDir));

        // 控制闪避
        if (InputManager.Instance.IsDodgePressed())
        {
            mecha.Dodge(moveDir); // 可以直接用移动方向
        }

        // 普通攻击
        if (InputManager.Instance.IsAttackPressed())
        {
            mecha.Attack();
        }

        // 重击
        if (InputManager.Instance.IsHeavyAttackPressed())
        {
            mecha.HeavyAttack();
        }

        // 技能
        if (InputManager.Instance.IsSkillPressed())
        {
            mecha.UseSkill();
        }

        // 切换武器
        if (InputManager.Instance.IsSwitchWeaponPressed())
        {
            mecha.SwitchWeapon();
        }

        // 换弹
        if (InputManager.Instance.IsReloadPressed())
        {
            mecha.Reload();
        }

    }
    //private MovementController movementController;
    //private ShootingController shootingController;
    //private Vector2 lookDirection = Vector2.right;

    //public float moveSpeed = 5f;
    //public Transform firePoint;
    //public Weapon weapon;
    //// private Animator animator;
    //private Camera mainCamera;

    //// Start is called before the first frame update
    //void Start()
    //{
    //    movementController = new MovementController();
    //    shootingController = new ShootingController();
    //    // animator = GetComponent<Animator>();
    //    mainCamera = Camera.main;// 使用主摄像机

    //}

    //// Update is called once per frame
    //void Update()
    //{
    //    if (!GameManager.instance.IsGameRunning())
    //        return;
    //    // 获取玩家输入
    //    HandleInput();
    //    UpdateLookDirection();
    //}
    //private void HandleInput() 
    //{
    //    // 移动输入
    //    movementController.Move(this.transform,moveSpeed);

    //    // TODO：移动动画

    //    // 射击输入
    //    if (Input.GetMouseButtonDown(0))
    //    {
    //        shootingController.TryShoot(lookDirection,firePoint,weapon);
    //        // TODO: 射击动画
    //    }
    //}

    //private void UpdateLookDirection()
    //{
    //    if (mainCamera == null) return;

    //    Vector3 mousePos = Input.mousePosition;
    //    Vector3 worldPos = mainCamera.ScreenToWorldPoint(mousePos);
    //    Vector2 dir = worldPos - transform.position;

    //    if (dir.sqrMagnitude > 0.001f)
    //    {
    //        lookDirection = dir.normalized;

    //        // animator.SetFloat("Look X", lookDirection.x);
    //        // animator.SetFloat("Look Y", lookDirection.y);
    //    }
    //}
}
