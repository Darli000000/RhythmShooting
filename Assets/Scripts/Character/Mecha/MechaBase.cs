using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MechaBase : Character
{
    public MechaStats stats;
    public Weapon mainWeapon;
    public Weapon subWeapon;
    public float dodgeDistance;  // 射程
    public float shootingRange;  // 允许射击的扇形区域范围
    protected Weapon currentWeapon;
    private Movement movement;
    // Start is called before the first frame update

    void Awake()
    {
        movement = GetComponent<Movement>();
    }
    void Start()
    {
        base.Init();
        currentWeapon = mainWeapon;
    }
    // Update is called once per frame
    void Update()
    {
        
    }

    public override void Move(Vector2 dir)
    {
        movement.Move(dir, moveSpeed);
        
    }
    public void Dodge(Vector2 dodgeDir)
    {
        movement.Dodge(dodgeDir,dodgeDistance);
    }

    public override void Attack()
    {
        // currentWeapon.LightAttack();
    }

    public void HeavyAttack()
    {
        // currentWeapon.HeavyAttack();
    }

    public void SwitchWeapon()
    {
        currentWeapon = (currentWeapon == mainWeapon) ? subWeapon : mainWeapon;
    }

    public virtual void Reload()
    {
        // currentWeapon.Reload();
    }

    public override void UseSkill()
    {
        // stats.skill?.Activate(this);
    }
    public override void TakeDamage(float amount)
    {
        // throw new System.NotImplementedException();
    }


}
