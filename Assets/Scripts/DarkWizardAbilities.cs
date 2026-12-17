using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Ranged Dark Wizard combat controller paired with EnemyMove.
/// Maintains 7.5m - 16.5m casting range, telegraphs cast for 0.45s with glowing orb at staff tip,
/// then fires a dodgeable DarkWizardProjectile so players learn to use Shift Dodge Roll!
/// </summary>
public class DarkWizardAbilities : MonoBehaviour
{
    [Header("Ranged Casting Settings")]
    public float castMinRange = 4.2f;
    public float castMaxRange = 16.5f;
    public float preferredDistance = 10.5f;
    public float castCooldown = 2.65f;
    public float telegraphDuration = 0.45f;
    public float projectileSpeed = 12.5f;
    public float projectileDamage = 0.085f;

    [Header("References")]
    public GameObject projectilePrefab;
    public GameObject castChargeVfxPrefab;
    public AudioClip castSound;

    public bool IsBusyCasting => isCasting;

    private EnemyMove enemyMove;
    private NavMeshAgent nav;
    private Animator anim;
    private AudioSource audioSource;
    private float nextCastTime = 0f;
    private bool isCasting = false;

    private void Awake()
    {
        enemyMove = GetComponent<EnemyMove>();
        nav = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
        nextCastTime = Time.time + Random.Range(0.4f, 1.1f);
    }

    /// <summary>
    /// Called by EnemyMove while aggroed. Returns true when DarkWizardAbilities takes control of movement/casting this frame.
    /// </summary>
    public bool TickRangedAI(float distance, GameObject player)
    {
        if (player == null || enemyMove == null || enemyMove.enemyHealth <= 0) return false;
        if (isCasting)
        {
            FacePlayerSmooth(player);
            if (nav != null && nav.isOnNavMesh) nav.isStopped = true;
            return true;
        }

        // Within casting distance -> fire projectile when cooldown ready
        if (distance <= castMaxRange && distance >= castMinRange)
        {
            FacePlayerSmooth(player);

            // Keep comfortable spacing: stop if within preferred distance, approach slightly if too far
            if (nav != null && nav.isOnNavMesh)
            {
                if (distance <= preferredDistance)
                {
                    nav.isStopped = true;
                    if (anim != null && anim.isInitialized) anim.SetBool("running", false);
                }
                else
                {
                    nav.isStopped = false;
                    nav.destination = player.transform.position;
                    if (anim != null && anim.isInitialized) anim.SetBool("running", true);
                }
            }

            if (Time.time >= nextCastTime)
            {
                StartCoroutine(CastDarkBoltRoutine(player));
            }
            return true;
        }

        // If player rushes right up into close melee (< 4.2m), still allow quick arcane cast on cooldown
        if (distance < castMinRange && Time.time >= nextCastTime)
        {
            StartCoroutine(CastDarkBoltRoutine(player));
            return true;
        }

        return false;
    }

    private void FacePlayerSmooth(GameObject player)
    {
        Vector3 dir = player.transform.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), 12f * Time.deltaTime);
        }
    }

    private IEnumerator CastDarkBoltRoutine(GameObject player)
    {
        isCasting = true;
        nextCastTime = Time.time + castCooldown + Random.Range(-0.2f, 0.35f);

        if (nav != null && nav.isOnNavMesh)
        {
            nav.isStopped = true;
        }
        if (anim != null && anim.isInitialized)
        {
            anim.SetBool("running", false);
            anim.SetTrigger("attack");
        }

        Vector3 staffPos = transform.position + transform.forward * 0.95f + Vector3.up * 1.45f;
        GameObject chargeFx = null;
        if (castChargeVfxPrefab != null)
        {
            chargeFx = Instantiate(castChargeVfxPrefab, staffPos, Quaternion.identity);
        }

        float elapsed = 0f;
        while (elapsed < telegraphDuration)
        {
            if (enemyMove == null || enemyMove.enemyHealth <= 0 || player == null)
            {
                if (chargeFx != null) Destroy(chargeFx);
                isCasting = false;
                yield break;
            }
            FacePlayerSmooth(player);
            if (chargeFx != null)
            {
                chargeFx.transform.position = transform.position + transform.forward * 0.95f + Vector3.up * 1.45f;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (chargeFx != null) Destroy(chargeFx);

        if (enemyMove != null && enemyMove.enemyHealth > 0 && player != null && projectilePrefab != null)
        {
            Vector3 spawnPos = transform.position + transform.forward * 1.05f + Vector3.up * 1.35f;
            Vector3 shootDir = (player.transform.position - spawnPos);
            shootDir.y = 0f;
            if (shootDir.sqrMagnitude < 0.01f) shootDir = transform.forward;

            GameObject projGo = Instantiate(projectilePrefab, spawnPos, Quaternion.LookRotation(shootDir.normalized));
            DarkWizardProjectile proj = projGo.GetComponent<DarkWizardProjectile>();
            if (proj == null) proj = projGo.AddComponent<DarkWizardProjectile>();
            proj.Launch(shootDir.normalized, projectileSpeed, projectileDamage);

            if (audioSource != null && castSound != null)
            {
                audioSource.PlayOneShot(castSound, Mathf.Clamp01(OptionsScript.sfxVolumeMultiplier) * 0.85f);
            }
        }

        yield return new WaitForSeconds(0.28f);
        isCasting = false;
    }
}
