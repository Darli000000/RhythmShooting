using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InputManager : MonoBehaviour
{

    //提供统一接口	其他模块调用 InputManager.IsAttackPressed() 即可
    public static InputManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    // 行为按键状态
    public bool IsAttackPressed() => Input.GetMouseButtonDown(0);   // 鼠标左键
    public bool IsHeavyAttackPressed() => Input.GetMouseButtonDown(1); // 鼠标右键
    public bool IsDodgePressed() => Input.GetKeyDown(KeyCode.Space); // 空格 用来闪避？
    public bool IsReloadPressed() => Input.GetKeyDown(KeyCode.R); // R键 换弹
    public bool IsSwitchWeaponPressed() => Input.GetKeyDown(KeyCode.E); // E键 切换武器
    public bool IsSkillPressed() => Input.GetKeyDown(KeyCode.Q);// Q键 释放技能

    public Vector2 GetIsoMovementDirection() // wasd 控制移动方向
    {
        bool w = Input.GetKey(KeyCode.W);
        bool a = Input.GetKey(KeyCode.A);
        bool s = Input.GetKey(KeyCode.S);
        bool d = Input.GetKey(KeyCode.D);

        Vector2 moveDir = Vector2.zero;

        Vector2 isoRight = new Vector2(2f, 1f);  // W+D
        Vector2 isoUp = new Vector2(-2f, 1f);    // W+A
        Vector2 isoLeft = new Vector2(-2f, -1f); // S+A
        Vector2 isoDown = new Vector2(2f, -1f);  // S+D

        if (w && d && !a && !s) moveDir = isoRight;
        else if (w && a && !d && !s) moveDir = isoUp;
        else if (s && a && !w && !d) moveDir = isoLeft;
        else if (s && d && !w && !a) moveDir = isoDown;
        else if (!w && !a && !d && !s) moveDir = Vector2.zero;
        else
        {
            if (w) moveDir += Vector2.up;
            if (s) moveDir += Vector2.down;
            if (a) moveDir += Vector2.left;
            if (d) moveDir += Vector2.right;
        }

        return moveDir.normalized;
    }

    /// <summary>
    /// 获取鼠标在世界坐标系中的位置（z=0平面，如2D游戏）
    /// </summary>
    public Vector2 GetMouseWorldPosition()
    {
        Vector3 screenPos = Input.mousePosition;
        // 注意，屏幕坐标的 z 通常设为 Camera 到角色所在平面的距离
        screenPos.z = Mathf.Abs(Camera.main.transform.position.z);
        Vector3 world = Camera.main.ScreenToWorldPoint(screenPos);
        return world;
    }


    public Vector2 GetLookDirection(Transform playerTransform)
    {
        Vector3 screenPos = Input.mousePosition;
        screenPos.z = Camera.main.nearClipPlane;
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(screenPos);

        Vector2 dir = (worldPos - playerTransform.position);
        return dir.normalized;
    }



    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
