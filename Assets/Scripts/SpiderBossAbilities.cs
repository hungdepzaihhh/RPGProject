using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class PlayerStatusEffects : MonoBehaviour
{
    private NavMeshAgent agent;
    private float baseSpeed = -1f;
    private float slowEndTime = 0f;
    private float slowFactor = 1f;

    private float poisonEndTime = 0f;
    private float poisonDps = 0f;

    public static PlayerStatusEffects GetOrAttach(GameObject playerObj)
    {
        if (playerObj == null) return null;
        PlayerStatusEffects eff = playerObj.GetComponent<PlayerStatusEffects>();
        if (eff == null) eff = playerObj.AddComponent<PlayerStatusEffects>();
        return eff;
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent != null && agent.speed > 0.1f)
        {
            baseSpeed = agent.speed;
        }
    }

    public void ApplyPoison(float dps, float duration)
    {
        poisonDps = Mathf.Max(poisonDps, dps);
        poisonEndTime = Mathf.Max(poisonEndTime, Time.time + duration);
    }

    public void ApplyWebSlow(float speedMultiplier, float duration)
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (agent != null && baseSpeed <= 0.1f) baseSpeed = agent.speed;

        slowFactor = Mathf.Clamp(speedMultiplier, 0.4f, 1f);
        slowEndTime = Mathf.Max(slowEndTime, Time.time + duration);
        if (agent != null && baseSpeed > 0.1f)
        {
            agent.speed = baseSpeed * slowFactor;
        }
    }

    void Update()
    {
        // Mild venom DoT tick (respects invulnerability, Dodge Roll I-Frames, and armor)
        if (Time.time < poisonEndTime)
        {
            if (!SaveScript.IsPlayerInvulnerable() && SaveScript.playerHealth > 0.02f)
            {
                float tick = SaveScript.ApplyIncomingDamageReduction(poisonDps, 0.001f) * Time.deltaTime;
                SaveScript.playerHealth = Mathf.Max(0.01f, SaveScript.playerHealth - tick);
            }
        }
        else
        {
            poisonDps = 0f;
        }

        // Web Slow expiration cleanly restores player NavMeshAgent speed
        if (slowEndTime > 0f && Time.time >= slowEndTime)
        {
            slowEndTime = 0f;
            slowFactor = 1f;
            if (agent != null && baseSpeed > 0.1f)
            {
                agent.speed = baseSpeed;
            }
        }
    }

    void OnDisable()
    {
        if (agent != null && baseSpeed > 0.1f)
        {
            agent.speed = baseSpeed;
        }
        slowEndTime = 0f;
        poisonEndTime = 0f;
    }
}

public class SpiderBossAbilities : MonoBehaviour
{
    [Header("Venom Spit Volley")]
    public GameObject venomOrbPrefab;
    public float spitMinRange = 5.5f;
    public float spitMaxRange = 17.5f;
    public float spitCooldown = 5.0f;
    public float venomOrbSpeed = 14.5f;

    [Header("Predator Pounce Dash")]
    public float pounceMinRange = 5.5f;
    public float pounceMaxRange = 14.5f;
    public float pounceCooldown = 7.2f;
    public float pounceTelegraphDuration = 0.50f;
    public float pounceDashDuration = 0.42f;
    public float pounceImpactRadius = 3.4f;
    public float pounceDamage = 0.11f;
    public GameObject pounceTelegraphVfx;

    [Header("Phase 2 Toxic Web Nova")]
    public float novaCooldown = 10.5f;
    public float novaRadius = 6.0f;
    public float novaDamage = 0.11f;
    public float webSlowMultiplier = 0.65f;
    public float webSlowDuration = 2.5f;
    public GameObject shockwaveVfxPrefab;
    public GameObject burstVfxPrefab;
    public AudioClip specialSfx;

    private EnemyMove enemyMove;
    private NavMeshAgent nav;
    private Animator anim;
    private AudioSource audioPlayer;

    private bool hasAttackLeftParam = false;
    private bool hasAttackRightParam = false;
    private bool hasSpitParam = false;
    private bool hasNovaParam = false;

    private int meleeComboIndex = 0;
    private bool enteredPhase2 = false;
    private bool isPouncing = false;
    private float nextGlobalSkillTime = 0f;
    private float nextSpitTime = 0f;
    private float nextPounceTime = 0f;
    private float nextNovaTime = 0f;
    private float maxHealth = 280f;

    public bool IsBusyWithSpecial { get { return isPouncing; } }

    void Start()
    {
        enemyMove = GetComponent<EnemyMove>();
        nav = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        audioPlayer = GetComponent<AudioSource>();

        if (enemyMove != null)
        {
            maxHealth = Mathf.Max(1f, (float)enemyMove.enemyHealth);
        }

        if (anim != null && anim.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter p in anim.parameters)
            {
                if (p.name == "attackLeft" && p.type == AnimatorControllerParameterType.Trigger) hasAttackLeftParam = true;
                else if (p.name == "attackRight" && p.type == AnimatorControllerParameterType.Trigger) hasAttackRightParam = true;
                else if (p.name == "spitAttack" && p.type == AnimatorControllerParameterType.Trigger) hasSpitParam = true;
                else if (p.name == "novaAttack" && p.type == AnimatorControllerParameterType.Trigger) hasNovaParam = true;
            }
        }

        nextSpitTime = Time.time + 2.2f;
        nextPounceTime = Time.time + 3.8f;
        nextNovaTime = Time.time + 6.5f;
    }

    public void TriggerNextMeleeCombo()
    {
        if (anim == null || !anim.isInitialized) return;
        int step = meleeComboIndex % 3;
        meleeComboIndex++;

        if (step == 1 && hasAttackLeftParam)
        {
            anim.SetTrigger("attackLeft");
        }
        else if (step == 2 && hasAttackRightParam)
        {
            anim.SetTrigger("attackRight");
        }
        else
        {
            anim.SetTrigger("attack");
        }
    }

    public bool TryExecuteSpecialSkill(float distance, GameObject playerObj, bool isBusyAnim)
    {
        if (isPouncing) return true;
        if (enemyMove == null || enemyMove.enemyHealth <= 0 || playerObj == null || SaveScript.invisible) return false;
        if (isBusyAnim || Time.time < nextGlobalSkillTime) return false;

        bool triggerPhase2Nova = !enteredPhase2 && enemyMove.enemyHealth <= maxHealth * 0.5f;

        // Skill 4: Phase 2 Enrage or Periodic Toxic Web Nova (AoE Slow + 4 Radial Orbs)
        if (hasNovaParam && (triggerPhase2Nova || (Time.time >= nextNovaTime && distance <= 10.5f)))
        {
            if (triggerPhase2Nova)
            {
                enteredPhase2 = true;
            }
            StopNavAndFace(playerObj);
            nextNovaTime = Time.time + (enteredPhase2 ? novaCooldown * 0.82f : novaCooldown);
            nextGlobalSkillTime = Time.time + 1.65f;
            anim.SetTrigger("novaAttack");
            return true;
        }

        // Skill 3: Predator Pounce Dash (mid-range telegraphed lunge!)
        if (Time.time >= nextPounceTime && distance >= pounceMinRange && distance <= pounceMaxRange)
        {
            nextPounceTime = Time.time + (enteredPhase2 ? pounceCooldown * 0.85f : pounceCooldown);
            nextGlobalSkillTime = Time.time + 1.76f;
            StartCoroutine(ExecutePounceDash(playerObj));
            return true;
        }

        // Skill 2: 3-Orb Venom Spit Volley (mid/far range)
        if (hasSpitParam && venomOrbPrefab != null && Time.time >= nextSpitTime && distance >= spitMinRange && distance <= spitMaxRange)
        {
            StopNavAndFace(playerObj);
            nextSpitTime = Time.time + (enteredPhase2 ? spitCooldown * 0.82f : spitCooldown);
            nextGlobalSkillTime = Time.time + 1.38f;
            anim.SetTrigger("spitAttack");
            return true;
        }

        return false;
    }

    private void StopNavAndFace(GameObject playerObj)
    {
        if (nav != null && nav.isOnNavMesh)
        {
            nav.isStopped = true;
        }
        if (anim != null && anim.isInitialized)
        {
            anim.SetBool("running", false);
        }
        if (playerObj != null)
        {
            Vector3 toP = playerObj.transform.position - transform.position;
            toP.y = 0f;
            if (toP.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(toP.normalized);
            }
        }
    }

    // Animation Event called from Spider_SpitAttack.anim
    public void ShootVenomVolley()
    {
        if (enemyMove == null || enemyMove.enemyHealth <= 0 || venomOrbPrefab == null) return;
        GameObject playerObj = enemyMove.player != null ? enemyMove.player : GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null) return;

        PlaySpecialSound();

        Vector3 dir = playerObj.transform.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
        dir.Normalize();

        Vector3 origin = transform.position + dir * 1.65f + Vector3.up * 1.1f;
        // Wide 3-orb fan (-23, 0, +23 deg) so skilled players can cleanly weave through the gaps!
        float[] fanAngles = new float[] { -23f, 0f, 23f };
        for (int i = 0; i < fanAngles.Length; i++)
        {
            Quaternion rot = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, fanAngles[i], 0f);
            SpawnVenomOrb(origin, rot, venomOrbSpeed, 0.08f);
        }
    }

    // Animation Event called from Spider_NovaAttack.anim
    public void TriggerVenomNova()
    {
        if (enemyMove == null || enemyMove.enemyHealth <= 0) return;

        PlaySpecialSound();
        CombatJuiceManager.TriggerCameraShake(0.22f, 0.24f);
        Vector3 center = transform.position + Vector3.up * 0.8f;

        if (shockwaveVfxPrefab != null)
        {
            GameObject sw = Instantiate(shockwaveVfxPrefab, center, Quaternion.identity);
            sw.transform.localScale = Vector3.one * 1.75f;
            Destroy(sw, 1.6f);
        }
        if (burstVfxPrefab != null)
        {
            GameObject bf = Instantiate(burstVfxPrefab, center, Quaternion.identity);
            bf.transform.localScale = Vector3.one * 1.3f;
            Destroy(bf, 1.6f);
        }

        GameObject playerObj = enemyMove.player != null ? enemyMove.player : GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null && !SaveScript.invisible && !SaveScript.IsPlayerInvulnerable())
        {
            Vector3 toP = playerObj.transform.position - transform.position;
            toP.y = 0f;
            if (toP.magnitude <= novaRadius)
            {
                float finalDmg = SaveScript.ApplyIncomingDamageReduction(novaDamage, 0.01f);
                SaveScript.playerHealth = Mathf.Max(0f, SaveScript.playerHealth - finalDmg);

                PlayerStatusEffects status = PlayerStatusEffects.GetOrAttach(playerObj);
                if (status != null)
                {
                    status.ApplyWebSlow(webSlowMultiplier, webSlowDuration);
                    status.ApplyPoison(0.015f, 2.5f);
                }
            }
        }

        // Spray 4 radial venom orbs around the Spider
        if (venomOrbPrefab != null)
        {
            float baseYaw = transform.eulerAngles.y + 45f;
            Vector3 orbOrigin = transform.position + Vector3.up * 1.05f;
            for (int i = 0; i < 4; i++)
            {
                Quaternion rot = Quaternion.Euler(0f, baseYaw + i * 90f, 0f);
                SpawnVenomOrb(orbOrigin + rot * Vector3.forward * 1.6f, rot, venomOrbSpeed * 0.72f, 0.07f);
            }
        }
    }

    private IEnumerator ExecutePounceDash(GameObject playerObj)
    {
        isPouncing = true;
        StopNavAndFace(playerObj);
        PlaySpecialSound();

        // Phase A: Visual ground telegraph so player can read and sidestep!
        GameObject teleFx = null;
        if (pounceTelegraphVfx != null)
        {
            teleFx = Instantiate(pounceTelegraphVfx, transform.position + Vector3.up * 0.25f, Quaternion.identity);
            teleFx.transform.localScale = Vector3.one * 1.35f;
        }

        float t = 0f;
        while (t < pounceTelegraphDuration)
        {
            if (enemyMove == null || enemyMove.enemyHealth <= 0)
            {
                if (teleFx != null) Destroy(teleFx);
                isPouncing = false;
                yield break;
            }
            if (playerObj != null)
            {
                Vector3 face = playerObj.transform.position - transform.position;
                face.y = 0f;
                if (face.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face.normalized), Time.deltaTime * 12f);
                }
            }
            t += Time.deltaTime;
            yield return null;
        }

        if (teleFx != null) Destroy(teleFx);

        // Lock lunge target on NavMesh so Spider stays cleanly inside the wide field
        Vector3 startPos = transform.position;
        Vector3 aimPos = playerObj != null ? playerObj.transform.position : (startPos + transform.forward * 7f);
        Vector3 lungeDelta = aimPos - startPos;
        lungeDelta.y = 0f;
        float dist = Mathf.Min(11.5f, Mathf.Max(3.5f, lungeDelta.magnitude - 0.8f));
        Vector3 desiredEnd = startPos + (lungeDelta.sqrMagnitude > 0.01f ? lungeDelta.normalized : transform.forward) * dist;

        if (NavMesh.SamplePosition(desiredEnd, out NavMeshHit navHit, 5.0f, NavMesh.AllAreas))
        {
            desiredEnd = navHit.position;
        }

        if (anim != null && anim.isInitialized)
        {
            anim.SetBool("running", true);
        }

        // Phase B: Rapid dash lunge with a slight arc hop
        float elapsed = 0f;
        while (elapsed < pounceDashDuration)
        {
            if (enemyMove == null || enemyMove.enemyHealth <= 0)
            {
                isPouncing = false;
                yield break;
            }
            elapsed += Time.deltaTime;
            float frac = Mathf.Clamp01(elapsed / pounceDashDuration);
            Vector3 pos = Vector3.Lerp(startPos, desiredEnd, frac);
            float groundY = Terrain.activeTerrain != null
                ? Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y
                : pos.y;
            float hop = Mathf.Sin(frac * Mathf.PI) * 1.15f;
            pos.y = groundY + hop;
            transform.position = pos;
            yield return null;
        }

        // Land cleanly on NavMesh
        if (nav != null && nav.enabled)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit landHit, 5.0f, NavMesh.AllAreas))
            {
                nav.Warp(landHit.position);
            }
            nav.isStopped = true;
        }

        if (anim != null && anim.isInitialized)
        {
            anim.SetBool("running", false);
            anim.SetTrigger("attack");
        }

        // Phase C: Impact shockwave & AoE bite check
        if (shockwaveVfxPrefab != null)
        {
            GameObject sw = Instantiate(shockwaveVfxPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);
            sw.transform.localScale = Vector3.one * 1.15f;
            Destroy(sw, 1.2f);
        }

        if (playerObj != null && !SaveScript.invisible && !SaveScript.IsPlayerInvulnerable())
        {
            Vector3 toP = playerObj.transform.position - transform.position;
            toP.y = 0f;
            if (toP.magnitude <= pounceImpactRadius)
            {
                float finalDmg = SaveScript.ApplyIncomingDamageReduction(pounceDamage, 0.01f);
                SaveScript.playerHealth = Mathf.Max(0f, SaveScript.playerHealth - finalDmg);

                PlayerStatusEffects status = PlayerStatusEffects.GetOrAttach(playerObj);
                if (status != null)
                {
                    status.ApplyPoison(0.014f, 2.0f);
                }
            }
        }

        yield return new WaitForSeconds(0.28f);
        isPouncing = false;
    }

    private void SpawnVenomOrb(Vector3 pos, Quaternion rot, float projSpeed, float projDmg)
    {
        GameObject orb = Instantiate(venomOrbPrefab, pos, rot);
        SpiderVenomProjectile svp = orb.GetComponent<SpiderVenomProjectile>();
        if (svp != null)
        {
            svp.speed = projSpeed;
            svp.damageAmt = projDmg;
        }
    }

    private void PlaySpecialSound()
    {
        if (audioPlayer != null && specialSfx != null)
        {
            audioPlayer.PlayOneShot(specialSfx, OptionsScript.sfxVolumeMultiplier);
        }
        else if (audioPlayer != null && audioPlayer.clip != null)
        {
            audioPlayer.Play();
        }
    }
}
