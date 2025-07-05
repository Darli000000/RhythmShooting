using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MovementController
{
   

    

    // 等轴测方向向量（按键组合方向）
    private readonly Vector2 isoRight = new Vector2(2f, 1f);  // 对应 W+D
    private readonly Vector2 isoUp = new Vector2(-2f, 1f);     // 对应 W+A
    private readonly Vector2 isoLeft = new Vector2(-2f, -1f);   // 对应 S+A
    private readonly Vector2 isoDown = new Vector2(2f, -1f);   // 对应 S+D




    public void Move(Transform transform,float moveSpeed)
    {
        Vector2 moveDir = Vector2.zero;

        bool w = Input.GetKey(KeyCode.W);
        bool a = Input.GetKey(KeyCode.A);
        bool s = Input.GetKey(KeyCode.S);
        bool d = Input.GetKey(KeyCode.D);

        // 组合优先：判断是否进入轴向模式
        if (w && d && !a && !s)
        {
            moveDir = isoRight;
        }
        else if (w && a && !d && !s)
        {
            moveDir = isoUp;
        }
        else if(s && a && !w && !d)
        {
            moveDir = isoLeft;
        }
        else if (s && d && !w && !a)
        {
            moveDir = isoDown;
            
        }
        else
        {
            // 单键输入，按照屏幕方向
            if (w) moveDir += Vector2.up;
            if (s) moveDir += Vector2.down;
            if (a) moveDir += Vector2.left;
            if (d) moveDir += Vector2.right;
        }

        // 归一化移动方向（防止组合加速）
        if (moveDir.sqrMagnitude > 1f)
            moveDir.Normalize();

        transform.position += (Vector3)(moveDir * moveSpeed * Time.deltaTime);
    }

    // Update is called once per frame

}
