using System.Collections.Generic;
using UnityEngine;

public class AetherSlashProjectile : MonoBehaviour
{
    public float speed = 24f;
    public float lifeTime = 0.7125f; // Reduced range by 25% (0.95s -> 0.7125s, ~17.1m travel)
    public int baseEnemyDamage = 125;
    public int baseSpiderDamage = 38;
    public int baseDragonDamage = 42;
    public float hitRadius = 1.65f;
    public float heightAboveTerrain = 1.15f;
    public GameObject impactEffectPrefab;

    private readonly HashSet<GameObject> hitTargets = new HashSet<GameObject>();
    private float age = 0f;

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        age += Time.deltaTime;

        Vector3 nextPos = transform.position + transform.forward * (speed * Time.deltaTime);
        if (Terrain.activeTerrain != null)
        {
            float groundY = Terrain.activeTerrain.SampleHeight(nextPos) + Terrain.activeTerrain.transform.position.y;
            float targetY = groundY + heightAboveTerrain;
            nextPos.y = Mathf.Lerp(nextPos.y, targetY, Time.deltaTime * 14f);
        }
        transform.position = nextPos;

        // Smooth scale expansion for dramatic crescent light wave feel
        float grow = 1f + Mathf.Min(0.45f, age * 0.85f);
        transform.localScale = new Vector3(grow, 1f, grow * 0.9f);

        ScanForHits();
    }

    private void ScanForHits()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, hitRadius, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null) continue;

            if (col.CompareTag("Crate"))
            {
                PlayerAttack.BreakCrate(col);
                SpawnImpact(col.transform.position);
                continue;
            }

            if (col.CompareTag("enemy"))
            {
                EnemyMove em = col.GetComponent<EnemyMove>() ?? col.GetComponentInParent<EnemyMove>();
                if (em != null && !hitTargets.Contains(em.gameObject))
                {
                    hitTargets.Add(em.gameObject);
                    int dmg = SaveScript.ScalePlayerDamage(baseEnemyDamage + SaveScript.weaponIncrease);
                    em.enemyHealth -= dmg;
                    CombatJuiceManager.SpawnDamagePopup(em.transform.position + Vector3.up * 1.7f, dmg, CombatJuiceManager.PopupKind.SpellOrAether);
                    SpawnImpact(em.transform.position + Vector3.up * 1.1f);
                }
            }
            else if (col.CompareTag("spider"))
            {
                EnemyMove em = col.GetComponent<EnemyMove>() ?? col.GetComponentInParent<EnemyMove>();
                if (em != null && !hitTargets.Contains(em.gameObject))
                {
                    hitTargets.Add(em.gameObject);
                    int dmg = SaveScript.ScalePlayerDamage(baseSpiderDamage + (SaveScript.weaponIncrease / 3));
                    em.enemyHealth -= dmg;
                    CombatJuiceManager.SpawnDamagePopup(em.transform.position + Vector3.up * 2.1f, dmg, CombatJuiceManager.PopupKind.SpellOrAether);
                    SpawnImpact(em.transform.position + Vector3.up * 1.3f);
                }
            }
            else if (col.CompareTag("dragon"))
            {
                DragonScript ds = col.GetComponent<DragonScript>() ?? col.GetComponentInParent<DragonScript>();
                if (ds != null && !hitTargets.Contains(ds.gameObject))
                {
                    hitTargets.Add(ds.gameObject);
                    int dmg = SaveScript.ScalePlayerDamage(baseDragonDamage + (SaveScript.weaponIncrease / 3));
                    ds.enemyHealth -= dmg;
                    CombatJuiceManager.SpawnDamagePopup(ds.transform.position + Vector3.up * 3.2f, dmg, CombatJuiceManager.PopupKind.SpellOrAether);
                    SpawnImpact(ds.transform.position + Vector3.up * 2.2f);
                }
            }
        }
    }

    private void SpawnImpact(Vector3 pos)
    {
        if (impactEffectPrefab == null) return;
        GameObject fx = Instantiate(impactEffectPrefab, pos, Quaternion.identity);
        Destroy(fx, 0.7f);
    }
}
