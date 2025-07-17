using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Movement : MonoBehaviour
{
    // 脚步节拍校准倒计时
    private int calibrationCountDown = 0;

    private Animator animator = null;


    // Start is called before the first frame update
    void Start()
    {
        // 注册FootstepCalibration函数
        // todo：后续可以等状态变为move 状态时再注册这个函数
        //GameManager.OnMusicAction += FootstepCalibration;

        animator = gameObject.GetComponent<Animator>();
    }


    // 负责真正执行移动逻辑
    public void Move(Vector2 moveDirection, float speed)
    {
        if (moveDirection.sqrMagnitude > 1f)
            moveDirection.Normalize();

        transform.position += (Vector3)(moveDirection * speed * Time.deltaTime);
    }

    internal void Dodge(Vector2 dodgeDir, float dodgeDistance)
    {
        // throw new NotImplementedException();
        
    }


    // 回调函数，在wwise触发节拍上的回调事件时调用
    // 脚步校准
    public void FootstepCalibration()
    {
        // 获取动画状态机状态
        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

        // 行走状态下矫正脚步
        if (stateInfo.IsName("TMechWalk") && calibrationCountDown <= 0)
        {
            calibrationCountDown = 2;

            float _2ndPosition = 7 / 60 * 2.5f;

            animator.Play("TMechWalk", 0, _2ndPosition); // 从 walk 的第二关键帧处开始播放

        }
        calibrationCountDown--;
    }



    // Update is called once per frame
    void Update()
    {
        
    }
}
