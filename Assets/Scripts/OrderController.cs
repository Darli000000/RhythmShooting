using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OrderController : MonoBehaviour
{

    private List<SpriteRenderer> SpriteDynamic;
    private List<SpriteRenderer> SpriteStatic;//让树、箱子等类型为static

    private void Awake()
    {
        SpriteRenderer[] spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        SpriteDynamic = new List<SpriteRenderer>();
        SpriteStatic = new List<SpriteRenderer>();
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i].gameObject.isStatic)
            {
                //sorting order=y*-100
                spriteRenderers[i].sortingOrder = Mathf.RoundToInt(spriteRenderers[i].transform.position.y * -100);
                SpriteStatic.Add(spriteRenderers[i]);
            }
            else //isDynamic
            {
                SpriteDynamic.Add(spriteRenderers[i]);
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        //动态的需要一直更新，因为玩家是在移动的
        for (int i = 0; i < SpriteDynamic.Count; i++)
        {
            SpriteDynamic[i].sortingOrder = Mathf.RoundToInt(SpriteDynamic[i].transform.position.y * -100);
        }
    }
}