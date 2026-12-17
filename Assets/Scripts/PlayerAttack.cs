using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    public int damageAmt = 30;
    public bool isAetherBlade = false;
    private bool canDamage = true;
    private WaitForSeconds damagePause = new WaitForSeconds(0.28f);
    private Transform playerTransform;

    private void Awake()
    {
        ResolvePlayerTransform();
    }

    private void OnEnable()
    {
        canDamage = true;
        ResolvePlayerTransform();
    }

    private void OnDisable()
    {
        canDamage = true;
    }

    private void ResolvePlayerTransform()
    {
        if (playerTransform == null)
        {
            PlayerMove pm = GetComponentInParent<PlayerMove>();
            playerTransform = pm != null ? pm.transform : transform.root;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!PlayerMove.IsWeaponHitboxActive()) return;
        TryDamageTarget(other, false);
    }

    public bool CanDealDamageNow()
    {
        return canDamage;
    }

    public static bool IsSameCombatUnit(GameObject a, GameObject b)
    {
        if (a == null || b == null) return false;
        if (a == b) return true;
        if (a.transform.root == b.transform.root && a.transform.root != null) return true;

        EnemyMove ema = a.GetComponentInParent<EnemyMove>();
        EnemyMove emb = b.GetComponentInParent<EnemyMove>();
        if (ema != null && emb != null) return ema == emb;

        DragonScript dsa = a.GetComponentInParent<DragonScript>();
        DragonScript dsb = b.GetComponentInParent<DragonScript>();
        if (dsa != null && dsb != null) return dsa == dsb;

        return false;
    }

    private bool ShouldDeferToSelectedTarget(Collider candidate)
    {
        GameObject selected = SaveScript.theTarget;
        if (selected == null || candidate == null) return false;
        if (IsSameCombatUnit(candidate.gameObject, selected)) return false;

        // Verify selected target is still alive
        EnemyMove selEm = selected.GetComponent<EnemyMove>();
        if (selEm == null) selEm = selected.GetComponentInParent<EnemyMove>();
        DragonScript selDs = selected.GetComponent<DragonScript>();
        if (selDs == null) selDs = selected.GetComponentInParent<DragonScript>();
        bool selectedAlive = (selEm != null && selEm.enemyHealth > 0) || (selDs != null && selDs.enemyHealth > 0);
        if (!selectedAlive) return false;

        // Only lock melee priority to selected target when it is within melee strike reach
        ResolvePlayerTransform();
        if (playerTransform == null) return false;

        Collider selCol = selected.GetComponent<Collider>();
        if (selCol == null) selCol = selected.GetComponentInChildren<Collider>();
        Vector3 closestPt = (selCol != null && selCol.enabled)
            ? selCol.ClosestPoint(playerTransform.position)
            : selected.transform.position;
        Vector3 delta = closestPt - playerTransform.position;
        delta.y = 0f;
        float priorityReach = (selDs != null || selected.CompareTag("spider")) ? 4.4f : 3.6f;
        return delta.magnitude <= priorityReach;
    }

    public bool TryDamageTarget(Collider other, bool bypassSelectedTargetGuard = false)
    {
        if (other == null) return false;

        if (other.CompareTag("Crate"))
        {
            BreakCrate(other);
            return false;
        }

        if (!canDamage) return false;

        // Prevent a random nearby mob from stealing the melee swing when the player has a selected target in reach!
        if (!bypassSelectedTargetGuard && ShouldDeferToSelectedTarget(other))
        {
            return false;
        }

        if (other.CompareTag("enemy") && IsInFrontOfPlayer(other))
        {
            canDamage = false;
            EnemyMove em = other.GetComponent<EnemyMove>() ?? other.GetComponentInParent<EnemyMove>();
            if (em != null)
            {
                bool isFinisher = (PlayerMove.currentComboStep == 3);
                int rawDmg = damageAmt + SaveScript.weaponIncrease;
                if (isFinisher) rawDmg = Mathf.RoundToInt(rawDmg * 1.25f);
                int finalDmg = SaveScript.ScalePlayerDamage(rawDmg);
                em.enemyHealth -= finalDmg;
                CombatJuiceManager.SpawnDamagePopup(
                    em.transform.position + Vector3.up * 1.7f,
                    finalDmg,
                    isFinisher ? CombatJuiceManager.PopupKind.ComboFinisher : CombatJuiceManager.PopupKind.MeleeNormal
                );
                if (isFinisher) CombatJuiceManager.SpawnFinisherVfx(em.transform.position);
            }
            StartCoroutine(ResetDamage());
            return true;
        }
        else if (other.CompareTag("spider") && IsInFrontOfPlayer(other))
        {
            canDamage = false;
            EnemyMove em = other.GetComponent<EnemyMove>() ?? other.GetComponentInParent<EnemyMove>();
            if (em != null)
            {
                bool isFinisher = (PlayerMove.currentComboStep == 3);
                int divisor = isAetherBlade ? 4 : 5;
                int minDmg = isAetherBlade ? 16 : 8;
                int bossDmg = Mathf.Max(minDmg, (damageAmt + SaveScript.weaponIncrease) / divisor);
                if (isFinisher) bossDmg = Mathf.RoundToInt(bossDmg * 1.25f);
                int finalDmg = SaveScript.ScalePlayerDamage(bossDmg);
                em.enemyHealth -= finalDmg;
                CombatJuiceManager.SpawnDamagePopup(
                    em.transform.position + Vector3.up * 2.1f,
                    finalDmg,
                    isFinisher ? CombatJuiceManager.PopupKind.ComboFinisher : CombatJuiceManager.PopupKind.MeleeNormal
                );
                if (isFinisher) CombatJuiceManager.SpawnFinisherVfx(em.transform.position);
            }
            StartCoroutine(ResetDamage());
            return true;
        }
        else if (other.CompareTag("dragon") && IsInFrontOfPlayer(other))
        {
            canDamage = false;
            DragonScript ds = other.GetComponent<DragonScript>() ?? other.GetComponentInParent<DragonScript>();
            if (ds != null)
            {
                bool isFinisher = (PlayerMove.currentComboStep == 3);
                int divisor = isAetherBlade ? 4 : 6;
                int minDmg = isAetherBlade ? 18 : 8;
                int bossDmg = Mathf.Max(minDmg, (damageAmt + SaveScript.weaponIncrease) / divisor);
                if (isFinisher) bossDmg = Mathf.RoundToInt(bossDmg * 1.25f);
                int finalDmg = SaveScript.ScalePlayerDamage(bossDmg);
                ds.enemyHealth -= finalDmg;
                CombatJuiceManager.SpawnDamagePopup(
                    ds.transform.position + Vector3.up * 3.2f,
                    finalDmg,
                    isFinisher ? CombatJuiceManager.PopupKind.ComboFinisher : CombatJuiceManager.PopupKind.MeleeNormal
                );
                if (isFinisher) CombatJuiceManager.SpawnFinisherVfx(ds.transform.position + Vector3.up * 0.8f);
            }
            StartCoroutine(ResetDamage());
            return true;
        }

        return false;
    }

    private bool IsInFrontOfPlayer(Collider targetCol)
    {
        ResolvePlayerTransform();
        if (playerTransform == null || targetCol == null) return true;

        // Check closest point on large boss colliders (Spider/Dragon) as well as center
        Vector3 closest = targetCol.ClosestPoint(playerTransform.position);
        Vector3 toClosest = closest - playerTransform.position;
        toClosest.y = 0f;
        if (toClosest.sqrMagnitude < 0.49f) return true;
        if (Vector3.Dot(playerTransform.forward, toClosest.normalized) > 0.1f) return true;

        Vector3 toCenter = targetCol.transform.position - playerTransform.position;
        toCenter.y = 0f;
        if (toCenter.sqrMagnitude < 0.49f) return true;
        return Vector3.Dot(playerTransform.forward, toCenter.normalized) > 0.1f;
    }

    public static void BreakCrate(Collider crateCol)
    {
        if (crateCol == null || !crateCol.CompareTag("Crate")) return;

        ChestScript cs = crateCol.GetComponentInParent<ChestScript>();
        if (cs != null)
        {
            cs.Particles();
        }

        GameObject parentCrate = crateCol.transform.parent != null ? crateCol.transform.parent.gameObject : null;
        crateCol.enabled = false;
        Destroy(crateCol.gameObject);

        if (parentCrate != null)
        {
            UnityEngine.AI.NavMeshObstacle obs = parentCrate.GetComponent<UnityEngine.AI.NavMeshObstacle>();
            if (obs != null) obs.enabled = false;
            Destroy(parentCrate, 3f);
        }
    }

    IEnumerator ResetDamage()
    {
        yield return damagePause;
        canDamage = true;
    }
}
