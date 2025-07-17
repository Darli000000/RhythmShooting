using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Weapon : MonoBehaviour
{
    public GameObject bulletPrefab;

    protected Vector3 launchPosition;
    public abstract void Fire(Vector2 pos, Vector2 dir);
}
