using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Movement : MonoBehaviour
{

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

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
