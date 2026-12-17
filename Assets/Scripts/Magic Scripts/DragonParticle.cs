using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DragonParticle : MonoBehaviour
{
    public float speed = 13.0f;
    public float damageAmt = 0.11f;
    public float lifeTime = 3.6f;
    public GameObject parentObj;

    private static float nextDragonFireHitTime = 0f;
    private bool hitPlayer = false;

    void Start()
    {
        Invoke("DestroyParticle", lifeTime);
    }

    void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hitPlayer) return;
        if (other.CompareTag("Player"))
        {
            // Pass harmlessly right through the player during Dodge Roll I-Frames or Invulnerability!
            if (SaveScript.IsPlayerInvulnerable())
            {
                return;
            }
            hitPlayer = true;
            if (Time.time >= nextDragonFireHitTime)
            {
                nextDragonFireHitTime = Time.time + 0.35f;
                float finalDamage = SaveScript.ApplyIncomingDamageReduction(damageAmt, 0.008f);
                SaveScript.playerHealth = Mathf.Max(0f, SaveScript.playerHealth - finalDamage);
            }
            DestroyParticle();
        }
    }

    void DestroyParticle()
    {
        if (parentObj != null)
        {
            Destroy(parentObj);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
