using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OrderManager : MonoBehaviour
{
    void Start()
    {
        foreach (Transform child in transform)
        {
            if (child.TryGetComponent<SpriteRenderer>(out var spriteRenderer))
            {
                spriteRenderer.sortingOrder = (int)child.transform.position.z * -100;
            }
        }
    }

}
