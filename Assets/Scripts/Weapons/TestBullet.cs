using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestBullet : MonoBehaviour
{
    public float damage = 1f;

    float duration = 10f;
    bool launched = false;
    Vector3 direction;
    float velocity = 10f;

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        duration -= Time.deltaTime;
        if(duration < 0)
        {
            Destroy(gameObject);
        }

        if(launched)
        {
            Move();
        }
    }

    public void Launch(Vector3 dir, float v, float range)
    {
        direction = dir;
        velocity = v;
        duration = range / v;
        launched = true;
    }

    private void Move()
    {
        transform.position += direction.normalized * velocity * Time.deltaTime;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Enemy")) return;   // 先快速过滤

        // 只打敌人层
        if (other.TryGetComponent(out Character target))
        {
            target.TakeDamage(damage); 

            Destroy(gameObject);
        }
    }
}
