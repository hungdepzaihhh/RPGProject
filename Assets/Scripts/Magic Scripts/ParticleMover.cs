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
    public float manaCost = 0.15f;
    public bool drainOverTime = false;
    public bool invisibility = false;
    public bool invulnerability = false;
    public bool healing = false;
    public bool strength = false;

    public int damageAmt = 30;
    public GameObject lastObj;
    private HashSet<GameObject> hitEnemies = new HashSet<GameObject>();
    private Dictionary<GameObject, float> nextDotDamageTime = new Dictionary<GameObject, float>();

    private bool isTornado = false;
    private bool isFireball = false;
    private bool fireballBlocked = false;

    private const float TornadoUntargetedDotDamage = 3.0f;
    private const float TornadoTargetedDotDamage = 3.75f; // +25% damage when locked onto a target (no stagger!)
    private const float TornadoDotInterval = 1.0f;
    private const float TornadoUntargetedRangeScale = 0.65f; // -35% travel range when cast without a locked target!
    private const float TornadoTargetedDuration = 5.0f;

    private static int activeInvisCount = 0;
    private static int activeInvulnCount = 0;
    private static int activeStrengthCount = 0;
    private bool registeredInvis = false;
    private bool registeredInvuln = false;
    private bool registeredStrength = false;

    public static void ResetBuffCounters()
    {
        activeInvisCount = 0;
        activeInvulnCount = 0;
        activeStrengthCount = 0;
        SaveScript.invisible = false;
        SaveScript.invulnerable = false;
        SaveScript.strengthBuffActive = false;
        SaveScript.strengthIncrease = 0;
    }

    private void Start()
    {
        targetSave = SaveScript.theTarget;
        playerObj = GameObject.FindGameObjectWithTag("Player");

        GameObject destroyTarget = obj != null ? obj : gameObject;
        string lowerName = (destroyTarget != null ? destroyTarget.name : gameObject.name).ToLowerInvariant();
        isTornado = lowerName.Contains("tornado");
        isFireball = lowerName.Contains("fireball");

        if (invisibility == true)
        {
            activeInvisCount++;
            registeredInvis = true;
            SaveScript.invisible = true;
        }
        if (invulnerability == true)
        {
            // Now provides 40% incoming damage reduction (Giáp Phép)
            activeInvulnCount++;
            registeredInvuln = true;
            SaveScript.invulnerable = true;
        }
        if (healing == true)
        {
            SaveScript.playerHealth = 1.0f;
        }
        if (strength == true)
        {
            // Now provides +30% damage multiplier from ALL sources (no flat +100!)
            activeStrengthCount++;
            registeredStrength = true;
            SaveScript.strengthBuffActive = true;
            SaveScript.strengthIncrease = 0;
        }

        if (!drainOverTime && manaCost > 0f)
        {
            SaveScript.manaAmt = Mathf.Max(0f, SaveScript.manaAmt - manaCost);
        }

        // Compute effective lifetime:
        // - Untargeted Tornado: -35% travel range
        // - Targeted Tornado: tracks enemy for 5s dealing 3 dmg/sec continuously
        float effectiveLife = Mathf.Max(0.1f, lifeTime);
        if (isTornado)
        {
            effectiveLife = (targetSave != null) ? TornadoTargetedDuration : Mathf.Max(0.5f, lifeTime * TornadoUntargetedRangeScale);
        }

        if (!drainOverTime || !followPlayer)
        {
            Destroy(destroyTarget, effectiveLife);
        }

        // Remove visual build-up on Tornado so the full vortex appears immediately on frame 0 right in front of the player!
        if (isTornado)
        {
            ParticleSystem[] systems = destroyTarget.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null) continue;
                var main = ps.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                if (main.loop)
                {
                    main.prewarm = true;
                }
                ps.Clear(true);
                ps.Simulate(1.6f, true, true);
                ps.Play(true);
            }
        }
    }

    private void OnDestroy()
    {
        if (registeredInvis)
        {
            activeInvisCount = Mathf.Max(0, activeInvisCount - 1);
            if (activeInvisCount == 0)
            {
                SaveScript.invisible = false;
            }
        }
        if (registeredInvuln)
        {
            activeInvulnCount = Mathf.Max(0, activeInvulnCount - 1);
            if (activeInvulnCount == 0)
            {
                SaveScript.invulnerable = false;
            }
        }
        if (registeredStrength)
        {
            activeStrengthCount = Mathf.Max(0, activeStrengthCount - 1);
            if (activeStrengthCount == 0)
            {
                SaveScript.strengthBuffActive = false;
                SaveScript.strengthIncrease = 0;
            }
        }
    }

    void Update()
    {
        if (fireballBlocked) return;

        if (target != null)
        {
            transform.position = Vector3.LerpUnclamped(transform.position, target.transform.position, speed * Time.deltaTime);
        }

        if (enemySeeker == true)
        {
            float moveSpeed = isFireball
                ? Mathf.Clamp(speed * 1.85f, 14.5f, 18.5f)
                : Mathf.Clamp(speed * 2.15f, 10.5f, 16.0f);

            if (targetSave != null)
            {
                // If locked target is already dead, stop sticking and destroy targeted Tornado cleanly
                if (isTornado && !IsTargetAlive(targetSave))
                {
                    DestroySpellRoot();
                    return;
                }

                Vector3 goalPos = targetSave.transform.position + Vector3.up * 0.9f;
                Vector3 toGoal = goalPos - transform.position;
                if (toGoal.sqrMagnitude > 0.01f)
                {
                    transform.position = Vector3.MoveTowards(transform.position, goalPos, moveSpeed * Time.deltaTime);
                    Vector3 flatDir = new Vector3(toGoal.x, 0f, toGoal.z);
                    if (flatDir.sqrMagnitude > 0.01f)
                    {
                        transform.rotation = Quaternion.LookRotation(flatDir.normalized);
                    }
                }
            }
            else
            {
                transform.Translate(Vector3.forward * moveSpeed * Time.deltaTime);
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
            if (drainOverTime && SaveScript.manaAmt <= 0.02f && obj != null)
            {
                Destroy(obj);
            }
        }

        if (drainOverTime && manaCost > 0f)
        {
            SaveScript.manaAmt = Mathf.Max(0f, SaveScript.manaAmt - manaCost * Time.deltaTime);
        }

        // Tornado continuous DoT tick (3 damage per second while overlapping or tracking target!)
        if (isTornado)
        {
            ApplyTornadoContinuousDamage();
        }

        // Fireball intercept/block check along its flight path (first enemy in path blocks & absorbs Fireball!)
        if (isFireball && !fireballBlocked)
        {
            CheckFireballBlockingHit();
        }
    }

    private void ApplyTornadoContinuousDamage()
    {
        float radius = 1.85f;
        Collider[] hits = Physics.OverlapSphere(transform.position, radius, ~0, QueryTriggerInteraction.Collide);

        bool isTrackingTarget = (targetSave != null);
        float baseTick = isTrackingTarget ? TornadoTargetedDotDamage : TornadoUntargetedDotDamage;
        int tickDmg = Mathf.Max(1, Mathf.RoundToInt(baseTick * SaveScript.GetDamageMultiplier()));

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null) continue;
            if (!col.CompareTag("enemy") && !col.CompareTag("spider") && !col.CompareTag("dragon")) continue;

            GameObject rootTarget = ResolveDamageTargetRoot(col);
            if (rootTarget == null || !IsTargetAlive(rootTarget)) continue;

            if (nextDotDamageTime.TryGetValue(rootTarget, out float readyAt) && Time.time < readyAt)
            {
                continue;
            }

            nextDotDamageTime[rootTarget] = Time.time + TornadoDotInterval;
            // Untargeted pass-through Tornado staggers enemies normally; locked-on tracking Tornado does NOT stagger!
            ApplyDirectDamageToRoot(rootTarget, tickDmg, isTrackingTarget);
        }
    }

    private void CheckFireballBlockingHit()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, 0.72f, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null) continue;
            if (!col.CompareTag("enemy") && !col.CompareTag("spider") && !col.CompareTag("dragon")) continue;

            GameObject rootTarget = ResolveDamageTargetRoot(col);
            if (rootTarget == null || !IsTargetAlive(rootTarget)) continue;

            // First alive enemy in path intercepts & blocks Fireball!
            fireballBlocked = true;
            int rawDmg = (col.CompareTag("spider") || col.CompareTag("dragon"))
                ? Mathf.Max(10, damageAmt / 2)
                : damageAmt;
            ApplyDirectDamageToRoot(rootTarget, SaveScript.ScalePlayerDamage(rawDmg));
            DestroySpellRoot();
            return;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        if (!other.CompareTag("enemy") && !other.CompareTag("spider") && !other.CompareTag("dragon")) return;

        // Tornado uses continuous 3 dmg/sec DoT loop in Update (no initial 50-damage burst!)
        if (isTornado)
        {
            return;
        }

        GameObject rootTarget = ResolveDamageTargetRoot(other);
        if (rootTarget == null || !IsTargetAlive(rootTarget)) return;

        // Fireball stops and explodes on the VERY FIRST enemy that blocks its path!
        if (isFireball)
        {
            if (fireballBlocked) return;
            fireballBlocked = true;
            int rawFb = (other.CompareTag("spider") || other.CompareTag("dragon"))
                ? Mathf.Max(10, damageAmt / 2)
                : damageAmt;
            ApplyDirectDamageToRoot(rootTarget, SaveScript.ScalePlayerDamage(rawFb));
            DestroySpellRoot();
            return;
        }

        // Standard spells & potions (FireTwist, UltranovaBlast, FireStar, HurricaneSwirl): scaled by +30% Strength potion!
        if (rootTarget != lastObj && !hitEnemies.Contains(rootTarget))
        {
            int rawDmg = (other.CompareTag("spider") || other.CompareTag("dragon"))
                ? Mathf.Max(10, damageAmt / 2)
                : damageAmt;
            ApplyDirectDamageToRoot(rootTarget, SaveScript.ScalePlayerDamage(rawDmg));
            lastObj = rootTarget;
            hitEnemies.Add(rootTarget);
        }
    }

    private GameObject ResolveDamageTargetRoot(Collider col)
    {
        if (col == null) return null;
        EnemyMove em = col.GetComponent<EnemyMove>() ?? col.GetComponentInParent<EnemyMove>();
        if (em != null) return em.gameObject;
        DragonScript ds = col.GetComponent<DragonScript>() ?? col.GetComponentInParent<DragonScript>();
        if (ds != null) return ds.gameObject;
        return null;
    }

    private bool IsTargetAlive(GameObject rootTarget)
    {
        if (rootTarget == null) return false;
        EnemyMove em = rootTarget.GetComponent<EnemyMove>() ?? rootTarget.GetComponentInParent<EnemyMove>();
        if (em != null) return em.enemyHealth > 0;
        DragonScript ds = rootTarget.GetComponent<DragonScript>() ?? rootTarget.GetComponentInParent<DragonScript>();
        if (ds != null) return ds.enemyHealth > 0;
        return false;
    }

    private void ApplyDirectDamageToRoot(GameObject rootTarget, int finalDmg, bool suppressStagger = false)
    {
        if (rootTarget == null || finalDmg <= 0) return;
        EnemyMove em = rootTarget.GetComponent<EnemyMove>() ?? rootTarget.GetComponentInParent<EnemyMove>();
        if (em != null && em.enemyHealth > 0)
        {
            if (suppressStagger) em.suppressNextHitStagger = true;
            em.enemyHealth -= finalDmg;
            CombatJuiceManager.SpawnDamagePopup(em.transform.position + Vector3.up * 1.8f, finalDmg, CombatJuiceManager.PopupKind.SpellOrAether);
            return;
        }
        DragonScript ds = rootTarget.GetComponent<DragonScript>() ?? rootTarget.GetComponentInParent<DragonScript>();
        if (ds != null && ds.enemyHealth > 0)
        {
            if (suppressStagger) ds.suppressNextHitStagger = true;
            ds.enemyHealth -= finalDmg;
            CombatJuiceManager.SpawnDamagePopup(ds.transform.position + Vector3.up * 3.1f, finalDmg, CombatJuiceManager.PopupKind.SpellOrAether);
        }
    }

    private void DestroySpellRoot()
    {
        GameObject destroyTarget = obj != null ? obj : gameObject;
        Destroy(destroyTarget);
    }
}
