using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{

    // private Movement movement;
    private Mecha mecha; // 存有移动速度等属性
    private Animator animator;  // 存储动画播放器

    // 移动相关
    private Vector2 moveDir;
    private bool isMoving = false;

    // 视角相关
    private Vector2 lookDir = new Vector2(1,0);

    void Start()
    {
        mecha = GetComponent<Mecha>(); // 获取机甲组件
        animator = GetComponent<Animator>();  // 获取动画播放器

        lookDir = mecha.GetDir();
        moveDir = lookDir;
    }

    void Update()
    {
        // 获取移动方向
        moveDir = InputManager.Instance.GetIsoMovementDirection();
        

        // 准心的方向
        // todo


        if (!Mathf.Approximately(moveDir.x, 0.0f) || !Mathf.Approximately(moveDir.y, 0.0f))
        {
            // 设置移动状态并移动
            isMoving = true;
            mecha.Move(moveDir);

            // 设置人物朝向，控制动画
            lookDir.Set(moveDir.x, moveDir.y);
            mecha.SetDir(moveDir);

            //Debug.Log("look direction move:" + lookDirection.ToString());

            // 设置移动动画
            animator.SetFloat("MoveX", moveDir.x);
            animator.SetFloat("MoveY", moveDir.y);
            animator.SetFloat("Speed", moveDir.magnitude);
        }
        else
        {
            animator.SetFloat("Speed", moveDir.magnitude);
        }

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
