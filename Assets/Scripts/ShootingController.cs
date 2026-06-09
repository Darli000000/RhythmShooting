using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShootingController
{

    public void TryShoot(Vector2 direction, Transform firePoint, Weapon weapon)
    {
        double currentTime = AudioSettings.dspTime;

        //if (RhythmConductor.Instance.IsInBeatWindow(currentTime))
        //{
        //    weapon.Fire(firePoint.position, direction);
        //    Debug.Log("节拍射击成功！");
        //}
        //else
        //{
        //    Debug.Log("不在节拍窗口，禁止射击");
        //}
        if (true)
        {
            weapon.Fire(firePoint.position, direction);
        }
    }
}
