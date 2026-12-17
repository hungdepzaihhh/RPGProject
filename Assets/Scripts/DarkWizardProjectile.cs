using UnityEngine;

/// <summary>
/// Dodgeable arcane dark-fire projectile cast by Dark Wizard ranged enemies.
/// Respects player Dodge Roll I-Frames (Shift) and Armor / Giáp Phép damage reduction.
/// </summary>
public class DarkWizardProjectile : MonoBehaviour
{
    public float speed = 12.5f;
    public float damage = 0.085f;
    public float lifeTime = 2.8f;
    public GameObject impactVfxPrefab;

    private Vector3 direction = Vector3.forward;
    private bool hitDone = false;

    public void Launch(Vector3 dir, float customSpeed, float customDamage)
    {
        dir.y = 0f;
        direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
        if (customSpeed > 0f) speed = customSpeed;
        if (customDamage > 0f) damage = customDamage;
        transform.rotation = Quaternion.LookRotation(direction);
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        if (hitDone) return;
        transform.position += direction * speed * Time.deltaTime;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hitDone || other == null) return;

        // Ignore own enemy group and non-player trigger zones
        if (other.CompareTag("enemy") || other.CompareTag("spider") || other.CompareTag("dragon")) return;
        if (other.isTrigger && !other.CompareTag("Player")) return;

        if (other.CompareTag("Player"))
        {
            // Dodge Roll Shift I-Frames cleanly avoid projectile!
            if (SaveScript.IsPlayerInvulnerable())
            {
                return;
            }

            hitDone = true;
            float reduced = SaveScript.ApplyIncomingDamageReduction(damage, 0.015f);
            SaveScript.playerHealth = Mathf.Max(0f, SaveScript.playerHealth - reduced);
            CombatJuiceManager.SpawnDamagePopup(other.transform.position + Vector3.up * 2.0f, Mathf.RoundToInt(reduced * 100f), CombatJuiceManager.PopupKind.PlayerDamaged);

            Animator pAnim = other.GetComponent<Animator>();
            if (pAnim == null) pAnim = other.GetComponentInParent<Animator>();
            if (pAnim != null && pAnim.isInitialized && SaveScript.playerHealth > 0f)
            {
                TryTriggerIfExists(pAnim, "react");
                TryTriggerIfExists(pAnim, "hit");
            }

            SpawnImpactAndDestroy();
            return;
        }

        // Stop on solid walls / pillars / rocks
        if (!other.isTrigger)
        {
            hitDone = true;
            SpawnImpactAndDestroy();
        }
    }

    private void SpawnImpactAndDestroy()
    {
        if (impactVfxPrefab != null)
        {
            GameObject fx = Instantiate(impactVfxPrefab, transform.position, Quaternion.identity);
            fx.transform.localScale = Vector3.one * 0.55f;
            Destroy(fx, 0.9f);
        }
        Destroy(gameObject);
    }

    private static void TryTriggerIfExists(Animator anim, string paramName)
    {
        if (anim == null || string.IsNullOrEmpty(paramName)) return;
        AnimatorControllerParameter[] ps = anim.parameters;
        for (int i = 0; i < ps.Length; i++)
        {
            if (ps[i].name == paramName && ps[i].type == AnimatorControllerParameterType.Trigger)
            {
                anim.SetTrigger(paramName);
                return;
            }
        }
    }
}
