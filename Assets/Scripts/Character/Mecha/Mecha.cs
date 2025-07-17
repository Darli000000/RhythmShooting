using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Mecha : MechaBase
{
    //public GameObject mainWeaponObject;

    private Vector2 mechaDir = Vector2.right;


    public void SetDir(Vector2 value)
    {
        mechaDir = value;
    }
    public Vector2 GetDir()
    {
        return mechaDir;
    }


    public override void Attack()
    {
        if(currentWeapon!= null)
        {
            currentWeapon.Fire(Vector2.zero, Vector2.zero);
        }
        
    }

    // 这个是挂载在游戏玩家机甲上的脚本
    // Start is called before the first frame update
    void Start()
    {
        // 设置参数
        // maxHealth = 
        // Init();// 将目前血量设置为最大血量

        // 设置当前武器
        if(mainWeapon != null)
        {
            // 设置当前武器为主武器
            currentWeapon = mainWeapon;
        }
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
