using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LaserGun : Weapon
{
    public GameObject laserRayObject;
    public LineRenderer lineRenderer;
    public float maxDistance = 40f;
    public LayerMask hitLayers;
    public GameObject hitEffectPrefab;

    private ShootingController shootingController = null;

    // 父机甲的渲染器，用于获取渲染顺序
    public Renderer parentMechRenderer;

    private void Start()
    {
        // 默认使用子物体中的激光射线物体
        if (laserRayObject == null)
        {
            Transform firstChild = transform.GetChild(0);
            laserRayObject = firstChild.gameObject;
            //laserRayObject.active = false;

            if (lineRenderer == null)
            {
                lineRenderer = laserRayObject.GetComponent<LineRenderer>();
            }

        }

        parentMechRenderer = GetComponentInParent<SpriteRenderer>();
        
    }

    public override void Fire(Vector3 pos, Vector3 dir)
    {

    }


    /*public override void Fire(Vector2 pos, Vector2 dir)
    {
        *//*GameObject bulletObj = Instantiate(bulletPrefab, pos, Quaternion.identity);
        Bullet bullet = bulletObj.GetComponent<Bullet>();
        if (bullet != null)
        {
            bullet.Init(dir);
        }*//*

        Vector2 fireDir = (Camera.main.ScreenToWorldPoint(Input.mousePosition) - launchPosition).normalized;
        RaycastHit2D hit = Physics2D.Raycast(launchPosition, fireDir, maxDistance, hitLayers);

        // 默认使用游戏物体的位置
        launchPosition = gameObject.transform.position;

        Vector3 endPos = launchPosition + (Vector3)(fireDir * maxDistance);
        if (hit.collider != null)
        {
            endPos = hit.point;

            // 击中特效
            //Instantiate(hitEffectPrefab, hit.point, Quaternion.identity);
        }

        // 启动 LineRenderer
        // 先设置renderer的层次顺序
        lineRenderer.sortingOrder = parentMechRenderer.sortingOrder;

        lineRenderer.enabled = true;
        lineRenderer.SetPosition(0, launchPosition);
        lineRenderer.SetPosition(1, endPos);

        // 短时间后隐藏激光
        Invoke(nameof(HideLaser), 0.1f);
    }

    void HideLaser()
    {
        lineRenderer.enabled = false;
    }
*/
    /*void ShowLaser()
    {
        lineRenderer.enabled = true;
    }*/
}
