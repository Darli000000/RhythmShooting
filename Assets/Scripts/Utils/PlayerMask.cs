using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMask : MonoBehaviour
{
    /* 注意：改脚本更改透明度的对象是脚本挂接object的parent */
    public float TransparentAlpha = 0.3f;    // 透明度
    public float OpaqueAlpha = 1f;       // 不透明度

    private bool isMasked = false;
    private SpriteRenderer targetRenderer = null;

    private void ChangeItemTransparency(float alpha)
    {
        // 所以修改目标物体透明度
        var sr = targetRenderer;
        if (sr != null)
        {
            Color c = sr.color;  // 先读取当前颜色（包含 RGB & Alpha）
            c.a = alpha;         // 只修改 alpha
            sr.color = c;        // 重新赋值回去
        }
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        // 碰撞检测
        // 因为用于检测的mask框设为sprite物体的子物体，所以要修改父物体透明度
        if (collision.CompareTag("BuildingMask"))
        {
            SpriteRenderer sr = collision.GetComponentInParent<SpriteRenderer>();
            if(sr != null && sr.sortingOrder>gameObject.GetComponentInParent<SpriteRenderer>().sortingOrder)
            {
                // 定义target renderer
                targetRenderer = sr;
                // 改变透明度
                ChangeItemTransparency(TransparentAlpha);
                isMasked = true;
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {        
        // 碰撞检测
        if (collision.CompareTag("BuildingMask") && isMasked)
        {
            ChangeItemTransparency(OpaqueAlpha);
            targetRenderer = null;
            isMasked = false;
        }
    }
}
