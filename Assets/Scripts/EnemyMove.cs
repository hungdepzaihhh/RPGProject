using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyMove : MonoBehaviour
{
    public GameObject thisEnemy;
    private bool outlineOn = false;
    private Outline outline;

    // Start is called before the first frame update
    void Start()
    {
        if (thisEnemy == null)
        {
            thisEnemy = gameObject;
        }
        outline = thisEnemy.GetComponent<Outline>();
        if (outline != null)
        {
            outline.enabled = false;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (outline == null) return;

        if (outlineOn == false)
        {
            if (SaveScript.theTarget == thisEnemy)
            {
                outline.enabled = true;
                outlineOn = true;
            }
        }
        else
        {
            if (SaveScript.theTarget != thisEnemy)
            {
                outline.enabled = false;
                outlineOn = false;
            }
        }
    }
}
