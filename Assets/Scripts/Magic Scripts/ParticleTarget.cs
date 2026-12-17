using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ParticleTarget : MonoBehaviour
{
    public float speed = 1.0f;
    public bool rotator = false;
    public bool particleTarget = true;
    public int damageAmt = 30;
    public GameObject lastObj;

    private HashSet<GameObject> hitEnemies = new HashSet<GameObject>();

    // Update is called once per frame
    void Update()
    {
        if (rotator == true)
        {
            transform.Rotate(0, speed * Time.deltaTime, 0);
        }
        if (particleTarget == true)
        {
            transform.Translate(Vector3.forward * speed * Time.deltaTime);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("enemy") || other.CompareTag("spider"))
        {
            GameObject enemyObj = other.transform.gameObject;
            if (enemyObj != lastObj && !hitEnemies.Contains(enemyObj))
            {
                EnemyMove em = enemyObj.GetComponent<EnemyMove>() ?? other.GetComponentInParent<EnemyMove>();
                if (em != null)
                {
                    int dmg = other.CompareTag("spider") ? Mathf.Max(10, damageAmt / 2) : damageAmt;
                    em.enemyHealth -= dmg;
                    lastObj = enemyObj;
                    hitEnemies.Add(enemyObj);
                }
            }
        }
        else if (other.CompareTag("dragon"))
        {
            GameObject dragonObj = other.transform.gameObject;
            if (dragonObj != lastObj && !hitEnemies.Contains(dragonObj))
            {
                DragonScript ds = dragonObj.GetComponent<DragonScript>() ?? other.GetComponentInParent<DragonScript>();
                if (ds != null)
                {
                    ds.enemyHealth -= Mathf.Max(10, damageAmt / 2);
                    lastObj = dragonObj;
                    hitEnemies.Add(dragonObj);
                }
            }
        }
    }
}
