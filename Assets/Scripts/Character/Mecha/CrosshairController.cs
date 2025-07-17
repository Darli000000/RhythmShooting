using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CrosshairController : MonoBehaviour
{
    [SerializeField] 
    private RectTransform crosshair;
    [SerializeField]
    private RectTransform invalidCrosshair;
    [SerializeField] 
    private Canvas parentCanvas;

    private Mecha mecha;
    private float mechaShootingRange = 45f;
    private float halfRange;

    void Start()
    {
        Cursor.visible = false; // 隐藏系统光标

        // 获取目标机甲
        mecha = GetComponent<Mecha>();
        mechaShootingRange = mecha.shootingRange;
        halfRange = mechaShootingRange * 0.5f;
    }

    void Update()
    {
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.transform as RectTransform,
            Input.mousePosition,
            parentCanvas.worldCamera,
            out localPoint
        );

        // 把局部位置转换成 Canvas 世界坐标
        crosshair.position = parentCanvas.transform.TransformPoint(localPoint);
        invalidCrosshair.position = parentCanvas.transform.TransformPoint(localPoint);

        // 获取方向向量
        Vector2 lookDir = InputManager.Instance.GetLookDirection(transform);
        Vector2 baseDir = mecha.GetDir(); // 机甲当前朝向

        // 判断角度
        float angle = Vector2.Angle(baseDir, lookDir);

        // 显示逻辑：在范围内高亮准心，否则灰色准心
        bool isValid = angle <= halfRange;
        crosshair.gameObject.SetActive(isValid);
        invalidCrosshair.gameObject.SetActive(!isValid);

    }
}
