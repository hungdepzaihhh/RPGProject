using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class DragonScript : MonoBehaviour
{
    public GameObject thisEnemy;
    public GameObject player;
    public float closeAttackRange = 6.8f;
    public float biteAttackRange = 8.0f;
    public float farAttackRange = 36f;
    public float arenaMoveRange = 7.4f;
    public float arenaRadiusLimit = 19.0f;
    public float runRange = 65f;
    public int enemyHealth = 560;
    public Image healthBar;
    public GameObject mainCam;
    public float rotateSpeed = 75f;
    public GameObject coins;
    public GameObject fireBall;
    public Transform fireSpawnPoint;
    public GameObject hitEffectPrefab;
    public float hitEffectHeight = 2.6f;

    [Header("Enhanced Dynamic Multi-Moveset Boss Settings")]
    public float walkSpeedPhase1 = 6.4f;
    public float walkSpeedPhase2 = 7.6f;
    public float fireCooldownPhase1 = 3.6f;
    public float fireCooldownPhase2 = 2.6f;
    public float meleeCooldown = 0.72f;
    public float roarCooldown = 8.4f;
    public float roarAoERadius = 9.0f;
    public float roarDamage = 0.12f;
    public float fireballSpeed = 15.0f;
    public float roarOrbSpeed = 9.6f;

    [Header("Draconic Swoop Charge (Gap-Closer)")]
    public float chargeMinRange = 9.2f;
    public float chargeMaxRange = 24.0f;
    public float chargeCooldown = 6.5f;
    public float chargeTelegraphDuration = 0.52f;
    public float chargeDashDuration = 0.48f;
    public float chargeImpactRadius = 4.6f;
    public float chargeDamage = 0.135f;

    public GameObject shockwaveVfxPrefab;
    public GameObject roarBurstVfxPrefab;
    public AudioClip roarSound;

    [HideInInspector]
    public SpawnScript mySpawner;
    [HideInInspector]
    public bool suppressNextHitStagger = false;

    private NavMeshAgent nav;
    private Animator anim;
    private AnimatorStateInfo enemyInfo;
    private Outline outline;
    private AudioSource audioPlayer;

    private bool outlineOn = false;
    private bool isAttacking = false;
    private bool isCharging = false;
    private bool isAlive = true;
    private bool isAggro = false;
    private bool enteredPhase2 = false;
    private bool useBiteNext = true;
    private bool hasWalkParam = false;
    private bool hasBiteParam = false;
    private bool hasRoarParam = false;

    private int currentHealth;
    private float maxHealth = 560f;
    private float distance;
    private float provokedUntilTime = 0f;
    private int fireShotsSinceCloseCombat = 0;
    private float nextAttackTime = 0f;
    private float nextFireTime = 0f;
    private float nextChargeTime = 0f;
    private float nextRoarTime = 0f;
    private Vector3 arenaHomePos;

    private CanvasGroup healthBarGroup;
    private Coroutine healthFadeCoroutine;

    void Start()
    {
        if (thisEnemy == null) thisEnemy = gameObject;
        arenaHomePos = transform.position;

        nav = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        outline = thisEnemy.GetComponent<Outline>();
        if (outline != null) outline.enabled = false;
        audioPlayer = GetComponent<AudioSource>();

        if (anim != null && anim.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter p in anim.parameters)
            {
                if (p.name == "walking" && p.type == AnimatorControllerParameterType.Bool) hasWalkParam = true;
                else if (p.name == "biteAttack" && p.type == AnimatorControllerParameterType.Trigger) hasBiteParam = true;
                else if (p.name == "roarAttack" && p.type == AnimatorControllerParameterType.Trigger) hasRoarParam = true;
            }
        }

        if (nav != null)
        {
            nav.avoidancePriority = 1;
            nav.speed = walkSpeedPhase1;
            nav.acceleration = 18f;
            if (!nav.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            {
                nav.Warp(hit.position);
                arenaHomePos = hit.position;
            }
        }

        currentHealth = enemyHealth;
        maxHealth = Mathf.Max(1f, (float)enemyHealth);
        nextFireTime = Time.time + 1.4f;
        nextChargeTime = Time.time + 2.6f;
        nextRoarTime = Time.time + 5.2f;

        if (healthBar != null)
        {
            healthBar.fillAmount = 1f;
            Transform barRoot = healthBar.transform.parent != null ? healthBar.transform.parent : healthBar.transform;
            // Hide legacy world-space floating Dragon HP bar in favor of the modern top-center Boss HUD
            barRoot.gameObject.SetActive(false);
        }
        SetDragonWeaponCollider(false);
    }

    void Update()
    {
        if (mainCam == null)
        {
            mainCam = GameObject.Find("Main Camera");
            if (mainCam == null && Camera.main != null) mainCam = Camera.main.gameObject;
        }

        if (isAlive)
        {
            if (player == null)
            {
                player = GameObject.FindGameObjectWithTag("Player");
            }

            if (outline != null)
            {
                if (!outlineOn && SaveScript.theTarget == thisEnemy)
                {
                    outline.enabled = true;
                    outlineOn = true;
                }
                else if (outlineOn && SaveScript.theTarget != thisEnemy)
                {
                    outline.enabled = false;
                    outlineOn = false;
                }
            }

            if (currentHealth > enemyHealth)
            {
                currentHealth = enemyHealth;
                if (!SaveScript.invisible)
                {
                    provokedUntilTime = Time.time + 15f;
                }
                if (audioPlayer != null) audioPlayer.Play();
                if (hitEffectPrefab != null)
                {
                    GameObject fx = Instantiate(hitEffectPrefab, transform.position + Vector3.up * hitEffectHeight, Quaternion.identity);
                    Destroy(fx, 0.7f);
                }
                if (healthBar != null)
                {
                    healthBar.fillAmount = Mathf.Clamp01((float)enemyHealth / maxHealth);
                }
                DragonBossHealthUI.UpdateBossHealth(enemyHealth, maxHealth, enteredPhase2);

                // Never flinch during Swoop Charge, active attacks, or non-staggering DoT (targeted Tornado)!
                if (!suppressNextHitStagger && !isCharging && enemyHealth > 0 && anim != null && anim.isInitialized && anim.runtimeAnimatorController != null)
                {
                    AnimatorStateInfo curState = anim.GetCurrentAnimatorStateInfo(0);
                    if (curState.IsTag("nonAttack") && !anim.IsInTransition(0))
                    {
                        SetDragonWeaponCollider(false);
                        anim.SetTrigger("hit");
                    }
                }
                suppressNextHitStagger = false;
            }

            if (enemyHealth > 0 && player != null && anim != null && anim.isInitialized && anim.runtimeAnimatorController != null)
            {
                enemyInfo = anim.GetCurrentAnimatorStateInfo(0);
                AnimatorStateInfo nextInfo = anim.GetNextAnimatorStateInfo(0);
                distance = Vector3.Distance(transform.position, player.transform.position);

                // Despawn cleanly if player retreats far away from the Arena, notifying spawner so Boss returns
                if (!isCharging && distance > runRange)
                {
                    SetAggroState(false);
                    isAlive = false;
                    if (mySpawner != null) mySpawner.NotifyOutrun();
                    SaveScript.enemiesOnScreen = Mathf.Max(0, SaveScript.enemiesOnScreen - 1);
                    if (SaveScript.theTarget == thisEnemy) SaveScript.theTarget = null;
                    Destroy(gameObject);
                    return;
                }

                bool shouldAggro = !SaveScript.invisible && (distance < farAttackRange || Time.time < provokedUntilTime);
                SetAggroState(shouldAggro);

                if (isCharging)
                {
                    return;
                }

                if (shouldAggro)
                {
                    if (nav != null)
                    {
                        nav.speed = enteredPhase2 ? walkSpeedPhase2 : walkSpeedPhase1;
                    }

                    bool isBusyAnim = enemyInfo.IsTag("attack") || enemyInfo.IsTag("hit") ||
                                      (anim.IsInTransition(0) && (nextInfo.IsTag("attack") || nextInfo.IsTag("hit")));
                    bool canChooseAction = !isBusyAnim && !anim.IsInTransition(0);
                    bool shouldTriggerPhase2 = !enteredPhase2 && enemyHealth <= maxHealth * 0.5f;

                    if (canChooseAction && !isAttacking && Time.time >= nextAttackTime)
                    {
                        // Priority 1: Phase 2 Enrage Transition or Periodic Draconic Shockwave Roar (anti-camping AoE + Flame Ring!)
                        if (hasRoarParam && (shouldTriggerPhase2 || (Time.time >= nextRoarTime && distance <= 14.5f)))
                        {
                            StopWalking();
                            FacePlayerSmooth(2.4f);
                            if (shouldTriggerPhase2)
                            {
                                enteredPhase2 = true;
                                fireShotsSinceCloseCombat = 0;
                                DragonBossHealthUI.UpdateBossHealth(enemyHealth, maxHealth, true);
                                AudioManager.SetBossMusicState(8);
                                BossAtmosphereController.SetDragonBattleState(true, true);
                                CombatJuiceManager.TriggerCameraShake(0.32f, 0.34f);
                                AetherQuestManager.ShowBanner(
                                    "RỒNG XANH CỔ ĐẠI NỔI GIẬN!",
                                    "Giai đoạn 2: Lao Xung Kích, 5 Hỏa Cầu Quạt và Tiếng Gầm Chấn Động!",
                                    3.6f,
                                    AetherQuestManager.BannerSoundType.Locked
                                );
                            }
                            isAttacking = true;
                            nextRoarTime = Time.time + (enteredPhase2 ? roarCooldown * 0.76f : roarCooldown);
                            nextAttackTime = Time.time + (enteredPhase2 ? 1.25f : 1.45f);
                            anim.SetTrigger("roarAttack");
                        }
                        // Priority 2: Draconic Swoop Charge (mid/long range gap-closer like Spider Pounce so Dragon never camps!)
                        else if (Time.time >= nextChargeTime && distance >= chargeMinRange && distance <= chargeMaxRange)
                        {
                            nextChargeTime = Time.time + (enteredPhase2 ? chargeCooldown * 0.76f : chargeCooldown);
                            nextAttackTime = Time.time + (enteredPhase2 ? 1.15f : 1.35f);
                            fireShotsSinceCloseCombat = 0;
                            StartCoroutine(ExecuteSwoopCharge());
                        }
                        // Priority 3: Close-Range Relentless Melee Combo (Alternating Bite Lunge & Tail Sweep)
                        else if (distance < biteAttackRange)
                        {
                            StopWalking();
                            FacePlayerSmooth(2.2f);
                            isAttacking = true;
                            fireShotsSinceCloseCombat = 0;
                            nextAttackTime = Time.time + (enteredPhase2 ? meleeCooldown * 0.78f : meleeCooldown);
                            if (hasBiteParam && useBiteNext)
                            {
                                anim.SetTrigger("biteAttack");
                            }
                            else
                            {
                                anim.SetTrigger("tailAttack");
                            }
                            useBiteNext = !useBiteNext;
                        }
                        // Priority 4: Flame Breath Volley (capped consecutive shots so Dragon ALWAYS rotates into chase/charge/melee!)
                        else if (Time.time >= nextFireTime && distance <= 26.0f && fireShotsSinceCloseCombat < (enteredPhase2 ? 2 : 1))
                        {
                            StopWalking();
                            FacePlayerSmooth(2.5f);
                            isAttacking = true;
                            fireShotsSinceCloseCombat++;
                            nextFireTime = Time.time + (enteredPhase2 ? fireCooldownPhase2 : fireCooldownPhase1);
                            nextAttackTime = Time.time + (enteredPhase2 ? 0.92f : 1.12f);
                            anim.SetTrigger("fireAttack");
                        }
                        // Priority 5: Active Arena Pursuit! Chase player aggressively across the Arena instead of standing still!
                        else
                        {
                            PursuePlayerInArena();
                        }
                    }
                    else if (!isBusyAnim)
                    {
                        // Between attack cooldowns: keep stalking toward player if out of melee reach, or track player if close!
                        if (distance > biteAttackRange - 0.6f)
                        {
                            PursuePlayerInArena();
                        }
                        else
                        {
                            StopWalking();
                            FacePlayerSmooth(1.8f);
                        }
                    }
                    else
                    {
                        StopWalking();
                        FacePlayerSmooth(1.2f);
                    }

                    if (enemyInfo.IsTag("attack") && isAttacking)
                    {
                        isAttacking = false;
                    }
                }
                else
                {
                    StopWalking();
                }
            }
        }

        if (enemyHealth <= 0 && isAlive)
        {
            DragonBossHealthUI.HideBossBar();
            SetAggroState(false);
            isAlive = false;
            isCharging = false;
            SaveScript.enemiesOnScreen = Mathf.Max(0, SaveScript.enemiesOnScreen - 1);
            if (nav != null)
            {
                if (nav.isOnNavMesh)
                {
                    nav.isStopped = true;
                    nav.ResetPath();
                }
                nav.avoidancePriority = 1;
                nav.enabled = false;
            }
            if (anim != null && anim.isInitialized && anim.runtimeAnimatorController != null)
            {
                SetWalkingAnim(false);
                anim.ResetTrigger("hit");
                anim.ResetTrigger("tailAttack");
                anim.ResetTrigger("fireAttack");
                if (hasBiteParam) anim.ResetTrigger("biteAttack");
                if (hasRoarParam) anim.ResetTrigger("roarAttack");
                anim.SetTrigger("death");
            }
            if (outline != null) outline.enabled = false;
            outlineOn = false;
            if (SaveScript.theTarget == thisEnemy) SaveScript.theTarget = null;
            if (healthBar != null)
            {
                healthBar.fillAmount = 0f;
                if (healthBar.transform.parent != null)
                {
                    healthBar.transform.parent.gameObject.SetActive(false);
                }
            }
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
            {
                c.enabled = false;
            }
            StartCoroutine(IsDead());
        }
    }

    private void PursuePlayerInArena()
    {
        if (player == null || nav == null || !nav.isOnNavMesh)
        {
            FacePlayerSmooth(1.5f);
            return;
        }

        Vector3 desired = player.transform.position;
        Vector3 offsetFromHome = desired - arenaHomePos;
        offsetFromHome.y = 0f;
        if (offsetFromHome.magnitude > arenaRadiusLimit)
        {
            desired = arenaHomePos + offsetFromHome.normalized * arenaRadiusLimit;
        }

        if (Vector3.Distance(transform.position, desired) > 1.6f)
        {
            nav.isStopped = false;
            nav.SetDestination(desired);
            SetWalkingAnim(true);
            if (nav.velocity.sqrMagnitude < 0.2f)
            {
                FacePlayerSmooth(1.6f);
            }
        }
        else
        {
            StopWalking();
            FacePlayerSmooth(1.8f);
        }
    }

    private IEnumerator ExecuteSwoopCharge()
    {
        isCharging = true;
        isAttacking = true;
        StopWalking();

        if (audioPlayer != null && roarSound != null)
        {
            audioPlayer.PlayOneShot(roarSound, OptionsScript.sfxVolumeMultiplier * 0.85f);
        }

        // Phase A: Readable ground shockwave telegraph so player can time Shift Dodge Roll!
        GameObject teleFx = null;
        if (shockwaveVfxPrefab != null)
        {
            teleFx = Instantiate(shockwaveVfxPrefab, transform.position + Vector3.up * 0.45f, Quaternion.identity);
            teleFx.transform.localScale = Vector3.one * 1.65f;
        }

        float t = 0f;
        while (t < chargeTelegraphDuration)
        {
            if (!isAlive || enemyHealth <= 0)
            {
                if (teleFx != null) Destroy(teleFx);
                isCharging = false;
                yield break;
            }
            FacePlayerSmooth(3.0f);
            t += Time.deltaTime;
            yield return null;
        }

        if (teleFx != null) Destroy(teleFx);

        // Lock charge destination safely inside Arena NavMesh
        Vector3 startPos = transform.position;
        Vector3 aimPos = player != null ? player.transform.position : (startPos + transform.forward * 10f);
        Vector3 delta = aimPos - startPos;
        delta.y = 0f;
        float dashDist = Mathf.Min(15.5f, Mathf.Max(4.5f, delta.magnitude - 1.6f));
        Vector3 dir = delta.sqrMagnitude > 0.01f ? delta.normalized : transform.forward;
        Vector3 desiredEnd = startPos + dir * dashDist;

        Vector3 offsetFromHome = desiredEnd - arenaHomePos;
        offsetFromHome.y = 0f;
        if (offsetFromHome.magnitude > arenaRadiusLimit)
        {
            desiredEnd = arenaHomePos + offsetFromHome.normalized * arenaRadiusLimit;
        }
        if (NavMesh.SamplePosition(desiredEnd, out NavMeshHit navHit, 6.0f, NavMesh.AllAreas))
        {
            desiredEnd = navHit.position;
        }

        transform.rotation = Quaternion.LookRotation(dir);
        SetWalkingAnim(true);

        // Phase B: Rapid sweeping dash across the Arena
        float elapsed = 0f;
        while (elapsed < chargeDashDuration)
        {
            if (!isAlive || enemyHealth <= 0)
            {
                isCharging = false;
                yield break;
            }
            elapsed += Time.deltaTime;
            float frac = Mathf.Clamp01(elapsed / chargeDashDuration);
            Vector3 pos = Vector3.Lerp(startPos, desiredEnd, frac);
            float groundY = Terrain.activeTerrain != null
                ? Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y
                : pos.y;
            pos.y = groundY + Mathf.Sin(frac * Mathf.PI) * 0.95f;
            transform.position = pos;
            yield return null;
        }

        // Land cleanly on NavMesh
        if (nav != null && nav.enabled)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit landHit, 6.0f, NavMesh.AllAreas))
            {
                nav.Warp(landHit.position);
            }
            nav.isStopped = true;
        }
        SetWalkingAnim(false);

        // Phase C: Crushing slam bite + shockwave AoE!
        CombatJuiceManager.TriggerCameraShake(0.26f, 0.24f);
        if (anim != null && anim.isInitialized)
        {
            if (hasBiteParam) anim.SetTrigger("biteAttack");
            else anim.SetTrigger("tailAttack");
        }

        if (shockwaveVfxPrefab != null)
        {
            GameObject impactSw = Instantiate(shockwaveVfxPrefab, transform.position + Vector3.up * 0.6f, Quaternion.identity);
            impactSw.transform.localScale = Vector3.one * 2.0f;
            Destroy(impactSw, 1.4f);
        }
        if (roarBurstVfxPrefab != null)
        {
            GameObject impactBurst = Instantiate(roarBurstVfxPrefab, transform.position + Vector3.up * 0.9f, Quaternion.identity);
            impactBurst.transform.localScale = Vector3.one * 1.25f;
            Destroy(impactBurst, 1.3f);
        }

        if (player != null && !SaveScript.invisible && !SaveScript.IsPlayerInvulnerable())
        {
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.magnitude <= chargeImpactRadius)
            {
                float finalDmg = SaveScript.ApplyIncomingDamageReduction(chargeDamage, 0.015f);
                SaveScript.playerHealth = Mathf.Max(0f, SaveScript.playerHealth - finalDmg);
            }
        }

        yield return new WaitForSeconds(0.28f);
        isAttacking = false;
        isCharging = false;
    }

    private void StopWalking()
    {
        if (nav != null && nav.isOnNavMesh)
        {
            nav.isStopped = true;
        }
        SetWalkingAnim(false);
    }

    private void SetWalkingAnim(bool walking)
    {
        if (hasWalkParam && anim != null && anim.isInitialized)
        {
            anim.SetBool("walking", walking);
        }
    }

    void LateUpdate()
    {
        if (healthBar != null && isAlive)
        {
            if (mainCam == null)
            {
                mainCam = GameObject.Find("Main Camera");
                if (mainCam == null && Camera.main != null) mainCam = Camera.main.gameObject;
            }
            if (mainCam != null)
            {
                Transform barRoot = healthBar.transform.parent != null ? healthBar.transform.parent : healthBar.transform;
                barRoot.rotation = mainCam.transform.rotation;
                if (barRoot != healthBar.transform)
                {
                    healthBar.transform.localRotation = Quaternion.identity;
                }
            }
        }
    }

    private void ShowHealthBarBriefly()
    {
        if (healthBarGroup == null) return;
        healthBarGroup.alpha = 1f;
        if (healthFadeCoroutine != null)
        {
            StopCoroutine(healthFadeCoroutine);
        }
        healthFadeCoroutine = StartCoroutine(FadeHealthBar());
    }

    private IEnumerator FadeHealthBar()
    {
        yield return new WaitForSeconds(2.5f);
        float duration = 0.4f;
        float t = 0f;
        while (t < duration && healthBarGroup != null)
        {
            t += Time.deltaTime;
            healthBarGroup.alpha = Mathf.Lerp(1f, 0f, t / duration);
            yield return null;
        }
        if (healthBarGroup != null) healthBarGroup.alpha = 0f;
        healthFadeCoroutine = null;
    }

    private void OnDestroy()
    {
        SetAggroState(false);
    }

    private void SetAggroState(bool aggro)
    {
        if (isAggro == aggro) return;
        isAggro = aggro;

        if (aggro)
        {
            DragonBossHealthUI.ShowBossBar(enemyHealth, maxHealth, enteredPhase2);
            SaveScript.aggroEnemies++;
            AudioManager.SetBossMusicState(enteredPhase2 ? 8 : 7);
            BossAtmosphereController.SetDragonBattleState(true, enteredPhase2);
        }
        else
        {
            DragonBossHealthUI.HideBossBar();
            SaveScript.aggroEnemies = Mathf.Max(0, SaveScript.aggroEnemies - 1);
            AudioManager.SetBossMusicState(0);
            BossAtmosphereController.SetDragonBattleState(false, false);
            if (SaveScript.aggroEnemies == 0 && mainCam != null)
            {
                AudioManager am = mainCam.GetComponent<AudioManager>();
                if (am != null && am.musicState == 3)
                {
                    am.musicState = 1;
                    am.canPlay = true;
                }
            }
        }
    }

    private void FacePlayerSmooth(float turnMult = 1.0f)
    {
        if (player == null) return;
        Vector3 dir = (player.transform.position - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotateSpeed * 0.14f * turnMult);
        }
    }

    // Called by Animation Event in BlueDragon_FireAttack.anim
    public void ShootFireBall()
    {
        if (!isAlive || fireBall == null || fireSpawnPoint == null || player == null) return;
        Vector3 aimTarget = player.transform.position + Vector3.up * 1.1f;
        fireSpawnPoint.LookAt(aimTarget);

        if (enteredPhase2)
        {
            // Phase 2 Enraged: 5-Orb Wide Dragonbreath Fan (-38, -19, 0, +19, +38 deg) with clean dodging lanes!
            float[] angles = new float[] { -38f, -19f, 0f, 19f, 38f };
            for (int i = 0; i < angles.Length; i++)
            {
                Quaternion rot = fireSpawnPoint.rotation * Quaternion.Euler(0f, angles[i], 0f);
                SpawnDragonProjectile(fireSpawnPoint.position, rot, fireballSpeed + 0.8f, 0.095f);
            }
        }
        else
        {
            // Phase 1: 3-Orb Flame Fan (-22, 0, +22 deg) wide enough for players to weave through gaps!
            float[] angles = new float[] { -22f, 0f, 22f };
            for (int i = 0; i < angles.Length; i++)
            {
                Quaternion rot = fireSpawnPoint.rotation * Quaternion.Euler(0f, angles[i], 0f);
                SpawnDragonProjectile(fireSpawnPoint.position, rot, fireballSpeed, 0.105f);
            }
        }
    }

    // Called by Animation Event in BlueDragon_RoarAttack.anim
    public void TriggerRoarShockwave()
    {
        if (!isAlive) return;

        if (audioPlayer != null && roarSound != null)
        {
            audioPlayer.PlayOneShot(roarSound, OptionsScript.sfxVolumeMultiplier);
        }
        else if (audioPlayer != null)
        {
            audioPlayer.Play();
        }

        Vector3 burstCenter = transform.position + Vector3.up * 1.0f;
        CombatJuiceManager.TriggerCameraShake(0.36f, 0.34f);
        if (shockwaveVfxPrefab != null)
        {
            GameObject sw = Instantiate(shockwaveVfxPrefab, burstCenter, Quaternion.identity);
            sw.transform.localScale = Vector3.one * 2.6f;
            Destroy(sw, 1.8f);
        }
        if (roarBurstVfxPrefab != null)
        {
            GameObject rb = Instantiate(roarBurstVfxPrefab, burstCenter, Quaternion.identity);
            rb.transform.localScale = Vector3.one * 1.7f;
            Destroy(rb, 1.8f);
        }

        // AoE shockwave damage if player stays close during the roar (respects Dodge Roll I-Frames!)
        if (player != null && !SaveScript.invisible && !SaveScript.IsPlayerInvulnerable())
        {
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.magnitude <= roarAoERadius)
            {
                float finalDmg = SaveScript.ApplyIncomingDamageReduction(roarDamage, 0.015f);
                SaveScript.playerHealth = Mathf.Max(0f, SaveScript.playerHealth - finalDmg);
            }
        }

        // Radial Flame Ring: 6 orbs in Phase 1, 8 orbs in Phase 2!
        if (fireBall != null)
        {
            Vector3 ringOrigin = transform.position + Vector3.up * 1.35f;
            int orbCount = enteredPhase2 ? 8 : 6;
            float baseYaw = transform.eulerAngles.y;
            for (int i = 0; i < orbCount; i++)
            {
                float yaw = baseYaw + (360f / orbCount) * i;
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                SpawnDragonProjectile(ringOrigin + rot * Vector3.forward * 2.2f, rot, roarOrbSpeed, 0.095f);
            }
        }
    }

    private void SpawnDragonProjectile(Vector3 pos, Quaternion rot, float projSpeed, float projDamage)
    {
        GameObject fb = Instantiate(fireBall, pos, rot);
        DragonParticle dp = fb.GetComponentInChildren<DragonParticle>(true);
        if (dp != null)
        {
            dp.speed = projSpeed;
            dp.damageAmt = projDamage;
        }
    }

    // Called by Animation Event in BlueDragon_TailAttack.anim & BlueDragon_BiteAttack.anim
    public void EnemyWeaponOn()
    {
        if (!isAlive) return;
        SetDragonWeaponCollider(true);

        if (player != null && !SaveScript.invisible)
        {
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.magnitude <= biteAttackRange + 0.75f)
            {
                EnemyAttack ea = GetComponentInChildren<EnemyAttack>(true);
                if (ea != null) ea.TryDamagePlayer();
            }
        }
    }

    public void EnemyWeaponOff()
    {
        SetDragonWeaponCollider(false);
    }

    private void SetDragonWeaponCollider(bool state)
    {
        foreach (EnemyAttack ea in GetComponentsInChildren<EnemyAttack>(true))
        {
            Collider col = ea.GetComponent<Collider>();
            if (col != null) col.enabled = state;
        }
    }

    IEnumerator IsDead()
    {
        SaveScript.killAmt++;
        BossAtmosphereController.OnDragonVictory();
        CombatJuiceManager.TriggerCameraShake(0.42f, 0.48f);
        AetherQuestManager.RegisterDragonBossDefeated();
        yield return new WaitForSeconds(1.8f);
        if (coins != null)
        {
            Vector3 dropPos = transform.position;
            if (Terrain.activeTerrain != null)
            {
                dropPos.y = Terrain.activeTerrain.SampleHeight(dropPos) + Terrain.activeTerrain.transform.position.y;
            }
            Instantiate(coins, dropPos, Quaternion.identity);
        }
        Destroy(gameObject, 0.2f);
    }
}
