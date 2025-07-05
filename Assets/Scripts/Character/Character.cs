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

    public abstract void Move(Vector2 direction);
    public abstract void TakeDamage(float amount);
    public abstract void Attack();
    public abstract void UseSkill();

}
