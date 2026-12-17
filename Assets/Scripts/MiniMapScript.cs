using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MiniMapScript : MonoBehaviour
{
    private GameObject player;

    void Start()
    {
        StartCoroutine(FindPlayer());
    }

    void LateUpdate()
    {
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player");
        }
        if (player != null)
        {
            Vector3 pos = player.transform.position;
            pos.y = transform.position.y;
            transform.position = pos;
        }
    }

    IEnumerator FindPlayer()
    {
        yield return new WaitForSeconds(0.5f);
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player");
        }
    }
}
