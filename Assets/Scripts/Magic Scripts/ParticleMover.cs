using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ParticleMover : MonoBehaviour
{
    public GameObject target;
    public GameObject obj;
    public float speed = 5f;
    public float lifeTime = 1.5f;
    public bool enemySeeker = false;
    public bool nonMoving = false;
    public bool followPlayer = false;

    private GameObject playerObj;
    private GameObject targetSave;
    public float manaCost = 0.05f;
    public bool invisibility = false;

    private void Start()
    {
        targetSave = SaveScript.theTarget;
        playerObj = GameObject.FindGameObjectWithTag("Player");
        if (invisibility == true)
        {
            SaveScript.invisible = true;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (target != null)
        {
            transform.position = Vector3.LerpUnclamped(transform.position, target.transform.position, speed * Time.deltaTime);
        }

        if (enemySeeker == true)
        {
            if (targetSave != null)
            {
                transform.position = Vector3.LerpUnclamped(transform.position, targetSave.transform.position, speed * Time.deltaTime);
            }
            else
            {
                transform.Translate(Vector3.forward * speed * Time.deltaTime);
            }
        }

        if (nonMoving == true)
        {
            if (targetSave != null)
            {
                transform.position = targetSave.transform.position;
            }
            else if (obj != null)
            {
                Destroy(obj);
            }
        }

        if (followPlayer == true && playerObj != null)
        {
            transform.position = playerObj.transform.position;
            lifeTime = 100f;
            if (SaveScript.manaAmt <= 0.02f && obj != null)
            {
                Destroy(obj);
            }
        }

        SaveScript.manaAmt -= manaCost * Time.deltaTime;
        if (obj != null)
        {
            Destroy(obj, lifeTime);
        }
    }
}
