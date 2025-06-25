using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    // Start is called before the first frame update
    public float speed = 10f;
    private Vector2 direction;
    public void Init(Vector2 dir)
    {
        direction = dir.normalized;
    }

    // Update is called once per frame
    void Update()
    {
        transform.Translate(direction*speed*Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 后续可添加击中效果
        if (other.gameObject.tag.Equals("Player")) return;
        Destroy(gameObject);
    }
}
