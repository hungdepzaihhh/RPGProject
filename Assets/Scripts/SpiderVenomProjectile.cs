using UnityEngine;

public class SpiderVenomProjectile : MonoBehaviour
{
    public float speed = 14.5f;
    public float damageAmt = 0.08f;
    public float lifeTime = 2.2f;
    public float hitRadius = 0.32f;
    public float poisonDps = 0.015f;
    public float poisonDuration = 2.5f;
    public float heightAboveTerrain = 1.05f;
    public GameObject impactVfxPrefab;

    private static float nextVenomHitTime = 0f;
    private bool hitPlayer = false;

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        Vector3 nextPos = transform.position + transform.forward * (speed * Time.deltaTime);
        if (Terrain.activeTerrain != null)
        {
            float groundY = Terrain.activeTerrain.SampleHeight(nextPos) + Terrain.activeTerrain.transform.position.y;
            nextPos.y = Mathf.Lerp(nextPos.y, groundY + heightAboveTerrain, Time.deltaTime * 12f);
        }
        transform.position = nextPos;

        if (!hitPlayer)
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, hitRadius, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].CompareTag("Player"))
                {
                    ApplyHit(hits[i].gameObject);
                    return;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hitPlayer || other == null) return;
        if (other.CompareTag("Player"))
        {
            ApplyHit(other.gameObject);
        }
    }

    private void ApplyHit(GameObject playerObj)
    {
        // Pass harmlessly right through the player during Dodge Roll I-Frames or Invulnerability!
        if (SaveScript.IsPlayerInvulnerable())
        {
            return;
        }

        hitPlayer = true;

        if (impactVfxPrefab != null)
        {
            GameObject fx = Instantiate(impactVfxPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 0.9f);
        }

        if (Time.time >= nextVenomHitTime)
        {
            nextVenomHitTime = Time.time + 0.30f;
            float finalDamage = SaveScript.ApplyIncomingDamageReduction(damageAmt, 0.008f);
            SaveScript.playerHealth = Mathf.Max(0f, SaveScript.playerHealth - finalDamage);

            PlayerStatusEffects status = PlayerStatusEffects.GetOrAttach(playerObj);
            if (status != null)
            {
                status.ApplyPoison(poisonDps, poisonDuration);
            }
        }

        Destroy(gameObject);
    }
}
