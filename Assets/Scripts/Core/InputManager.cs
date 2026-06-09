using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    private Keyboard Keyboard => Keyboard.current;
    private Mouse Mouse => Mouse.current;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    // 鼠标/按键动作
    public bool IsAttackPressed()
    {
        return Mouse != null && Mouse.leftButton.wasPressedThisFrame;
    }

    public bool IsHeavyAttackPressed()
    {
        return Mouse != null && Mouse.rightButton.wasPressedThisFrame;
    }

    public bool IsDodgePressed()
    {
        return Keyboard != null && Keyboard.spaceKey.wasPressedThisFrame;
    }

    public bool IsReloadPressed()
    {
        return Keyboard != null && Keyboard.rKey.wasPressedThisFrame;
    }

    public bool IsSwitchWeaponPressed()
    {
        return Keyboard != null && Keyboard.eKey.wasPressedThisFrame;
    }

    public bool IsSkillPressed()
    {
        return Keyboard != null && Keyboard.qKey.wasPressedThisFrame;
    }

    // 3D XZ 平面移动：WASD
    public Vector2 GetMovementVector()
    {
        if (Keyboard == null)
            return Vector2.zero;

        Vector2 move = Vector2.zero;

        if (Keyboard.wKey.isPressed) move.y += 1f;
        if (Keyboard.sKey.isPressed) move.y -= 1f;
        if (Keyboard.aKey.isPressed) move.x -= 1f;
        if (Keyboard.dKey.isPressed) move.x += 1f;

        return Vector2.ClampMagnitude(move, 1f);
    }

    // 你的旧版等距移动逻辑也可以保留
    public Vector2 GetIsoMovementDirection()
    {
        if (Keyboard == null)
            return Vector2.zero;

        bool w = Keyboard.wKey.isPressed;
        bool a = Keyboard.aKey.isPressed;
        bool s = Keyboard.sKey.isPressed;
        bool d = Keyboard.dKey.isPressed;

        Vector2 moveDir = Vector2.zero;

        Vector2 isoRight = new Vector2(2f, 1f);   // W + D
        Vector2 isoUp = new Vector2(-2f, 1f);     // W + A
        Vector2 isoLeft = new Vector2(-2f, -1f);  // S + A
        Vector2 isoDown = new Vector2(2f, -1f);   // S + D

        if (w && d && !a && !s) moveDir = isoRight;
        else if (w && a && !d && !s) moveDir = isoUp;
        else if (s && a && !w && !d) moveDir = isoLeft;
        else if (s && d && !w && !a) moveDir = isoDown;
        else
        {
            if (w) moveDir += Vector2.up;
            if (s) moveDir += Vector2.down;
            if (a) moveDir += Vector2.left;
            if (d) moveDir += Vector2.right;
        }

        return moveDir.normalized;
    }

    public Vector2 GetMouseScreenPosition()
    {
        if (Mouse == null)
            return Vector2.zero;

        return Mouse.position.ReadValue();
    }

    public Vector2 GetMouseWorldPosition()
    {
        if (Camera.main == null)
            return Vector2.zero;

        Vector2 mouseScreenPos = GetMouseScreenPosition();

        Vector3 screenPos = new Vector3(
            mouseScreenPos.x,
            mouseScreenPos.y,
            Mathf.Abs(Camera.main.transform.position.z)
        );

        Vector3 world = Camera.main.ScreenToWorldPoint(screenPos);
        return world;
    }

    public Vector2 GetLookDirection(Transform playerTransform)
    {
        Vector2 worldPos = GetMouseWorldPosition();
        Vector2 dir = worldPos - (Vector2)playerTransform.position;
        return dir.normalized;
    }
}