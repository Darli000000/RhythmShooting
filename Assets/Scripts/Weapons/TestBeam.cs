using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestBeam : Bullet
{
    public float damage = 1f;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;   // 先快速过滤，只打主角层

        if (other.TryGetComponent(out Character target))
        {
            target.TakeDamage(damage);
        }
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
