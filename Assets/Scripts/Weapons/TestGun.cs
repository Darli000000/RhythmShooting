using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public class TestGun : Weapon
{
    public float bulletSpeed = 200f;
    public float shootingRange = 30f;

    public override void Fire(Vector3 pos, Vector3 dir)
    {
        if (bulletPrefab == null) return;

        // 记录发射点（基类字段，留给子类或特效用）
        launchPosition = pos;

        // 生成子弹
        // 生成子弹：让子弹的“头顶”（+Y）指向 dir
        Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up) *
                         Quaternion.Euler(90, 0, 0);   // 把 +Y 转成 +Z
        GameObject bullet = Instantiate(bulletPrefab, pos + dir.normalized*2.5f, rot);// 将生成位置稍微前移一段距离
        TestBullet tb = bullet.GetComponent<TestBullet>();
        tb.Launch(dir.normalized, bulletSpeed, shootingRange);


        // 朝向飞行方向
        //bullet.transform.forward = dir.normalized;

        // 给速度
        //if (bullet.TryGetComponent(out Rigidbody rb))
        //rb.velocity = bullet.transform.forward * bulletSpeed;
        /*else if (bullet.TryGetComponent(out Rigidbody2D rb2d)) // 兼容 2D 子弹
            rb2d.velocity = dir.normalized * bulletSpeed;*/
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
