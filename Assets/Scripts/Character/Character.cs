using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Character : MonoBehaviour
{
    public float currentHealth;
    public float attackPower;
    public float defense;
    public float moveSpeed;
    public float maxHealth;

    public virtual void Init() // 感觉也用不到
    {
        currentHealth = maxHealth;
    }

    public virtual void Move(Vector2 direction)
    {

    }
    public virtual void TakeDamage(float amount)
    {

    }
    public virtual void Attack()
    {

    }
    public virtual void UseSkill()
    {

    }

}
