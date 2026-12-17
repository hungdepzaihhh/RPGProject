using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class EnemyMove : MonoBehaviour
{
    public GameObject thisEnemy;
    public GameObject player;
    public float attackRange = 2.6f;
    public float runRange = 15f;
    public float despawnRange = 36f;
    public int enemyHealth = 100;
    public int currentHealth;
    public Image healthBar;
    public GameObject mainCam;
    public float rotateSpeed = 50f;
    public GameObject coins;
    public GameObject hitEffectPrefab;
    public float hitEffectHeight = 1.2f;
    [HideInInspector]
    public SpawnScript mySpawner;
    [HideInInspector]
    public bool suppressNextHitStagger = false;

    private NavMeshAgent nav;
    private Animator anim;
    private AnimatorStateInfo enemyInfo;
    private Outline outline;
    private AudioSource audioPlayer;
    private SpiderBossAbilities spiderAbilities;
    private DarkWizardAbilities darkWizardAbilities;

    private bool outlineOn = false;
    private bool isAttacking = false;
    private bool isAlive = true;
    private bool isAggro = false;
    private float maxHealth = 100f;
    private float fillHealth = 1f;
    private float distance;
    private float provokedUntilTime = 0f;
    private CanvasGroup healthBarGroup;
    private Coroutine healthFadeCoroutine;

    void Start()
    {
        if (thisEnemy == null)
        {
            thisEnemy = gameObject;
        }
        nav = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        outline = thisEnemy.GetComponent<Outline>();
        if (outline != null)
        {
            outline.enabled = false;
        }
        audioPlayer = GetComponent<AudioSource>();
        spiderAbilities = GetComponent<SpiderBossAbilities>();
        darkWizardAbilities = GetComponent<DarkWizardAbilities>();
        if (mainCam == null)
        {
            mainCam = GameObject.Find("Main Camera");
            if (mainCam == null && Camera.main != null)
            {
                mainCam = Camera.main.gameObject;
            }
        }

        currentHealth = enemyHealth;
        maxHealth = Mathf.Max(1f, (float)enemyHealth);

        if (nav != null)
        {
            nav.avoidancePriority = Random.Range(5, 75);
            if (!nav.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 10f, NavMesh.AllAreas))
                {
                    nav.Warp(hit.position);
                }
            }
        }
        if (healthBar != null)
        {
            healthBar.fillAmount = 1f;
            Transform barRoot = healthBar.transform.parent != null ? healthBar.transform.parent : healthBar.transform;
            healthBarGroup = barRoot.GetComponent<CanvasGroup>();
            if (healthBarGroup == null) healthBarGroup = barRoot.gameObject.AddComponent<CanvasGroup>();
            healthBarGroup.alpha = 0f; // Hidden until hit or targeted (Video 244)
        }
        SetEnemyWeaponCollider(false);
    }

    void Update()
    {
        if (mainCam == null)
        {
            mainCam = GameObject.Find("Main Camera");
            if (mainCam == null && Camera.main != null)
            {
                mainCam = Camera.main.gameObject;
            }
        }

        if (isAlive)
        {
            if (player == null)
            {
                player = GameObject.FindGameObjectWithTag("Player");
            }

            // Target selection outline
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

            // Hit reaction + HitEffect spark + SFX + Health Bar update + Provoke aggro from ranged spells!
            if (currentHealth > enemyHealth)
            {
                currentHealth = enemyHealth;
                if (!SaveScript.invisible)
                {
                    provokedUntilTime = Time.time + 12f;
                }
                if (audioPlayer != null) audioPlayer.Play();
                if (hitEffectPrefab != null)
                {
                    GameObject fx = Instantiate(hitEffectPrefab, transform.position + Vector3.up * hitEffectHeight, Quaternion.identity);
                    Destroy(fx, 0.7f);
                }
                if (healthBar != null)
                {
                    fillHealth = Mathf.Clamp01((float)enemyHealth / maxHealth);
                    healthBar.fillAmount = fillHealth;
                    ShowHealthBarBriefly();
                }
                if (enemyHealth > 0 && anim != null && anim.isInitialized && anim.runtimeAnimatorController != null)
                {
                    bool skipFlinch = suppressNextHitStagger
                        || (spiderAbilities != null && (spiderAbilities.IsBusyWithSpecial || anim.GetCurrentAnimatorStateInfo(0).IsTag("attack")));
                    suppressNextHitStagger = false;
                    if (!skipFlinch)
                    {
                        SetEnemyWeaponCollider(false);
                        anim.SetTrigger("hit");
                    }
                }
                else
                {
                    suppressNextHitStagger = false;
                }
            }

            if (enemyHealth > 0 && nav != null && anim != null && anim.isInitialized && anim.runtimeAnimatorController != null && player != null)
            {
                if (!nav.isOnNavMesh)
                {
                    if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                    {
                        nav.Warp(hit.position);
                    }
                    else
                    {
                        anim.SetBool("running", false);
                        return;
                    }
                }

                enemyInfo = anim.GetCurrentAnimatorStateInfo(0);
                AnimatorStateInfo nextInfo = anim.GetNextAnimatorStateInfo(0);
                bool isBusyAttackOrHit = enemyInfo.IsTag("attack") || enemyInfo.IsTag("hit") ||
                                         (anim.IsInTransition(0) && (nextInfo.IsTag("attack") || nextInfo.IsTag("hit")));
                distance = Vector3.Distance(transform.position, player.transform.position);

                // Outrunning enemies beyond despawnRange despawns them cleanly so boss spawners restore (Video 209)
                if (distance > despawnRange)
                {
                    SetAggroState(false);
                    isAlive = false;
                    if (mySpawner != null) mySpawner.NotifyOutrun();
                    SaveScript.enemiesOnScreen = Mathf.Max(0, SaveScript.enemiesOnScreen - 1);
                    if (SaveScript.theTarget == thisEnemy) SaveScript.theTarget = null;
                    Destroy(gameObject);
                    return;
                }

                // Trigger Battle Music & Chase whenever in aggro range OR provoked by ranged spell/projectile damage!
                bool isProvoked = Time.time < provokedUntilTime;
                bool shouldAggro = !SaveScript.invisible && (distance <= runRange || isProvoked);
                SetAggroState(shouldAggro);

                // Allow Spider Boss special abilities (Venom Volley, Pounce Dash, Phase 2 Web Nova) to execute cleanly
                if (spiderAbilities != null)
                {
                    if (spiderAbilities.IsBusyWithSpecial)
                    {
                        return;
                    }
                    if (shouldAggro && spiderAbilities.TryExecuteSpecialSkill(distance, player, isBusyAttackOrHit))
                    {
                        return;
                    }
                }

                // Allow Dark Wizard ranged AI (keeps 7.5m-16.5m distance & fires dodgeable arcane bolts!)
                if (darkWizardAbilities != null)
                {
                    if (darkWizardAbilities.IsBusyCasting)
                    {
                        return;
                    }
                    if (shouldAggro && darkWizardAbilities.TickRangedAI(distance, player))
                    {
                        return;
                    }
                }

                if (SaveScript.invisible || distance < attackRange || !shouldAggro)
                {
                    nav.isStopped = true;
                    anim.SetBool("running", false);

                    if (!SaveScript.invisible && distance < attackRange)
                    {
                        FacePlayerSmooth();

                        if (!isBusyAttackOrHit && !isAttacking)
                        {
                            isAttacking = true;
                            if (spiderAbilities != null)
                            {
                                spiderAbilities.TriggerNextMeleeCombo();
                            }
                            else
                            {
                                anim.SetTrigger("attack");
                            }
                        }
                    }

                    if (enemyInfo.IsTag("attack") && isAttacking)
                    {
                        isAttacking = false;
                    }
                }
                else if (!isBusyAttackOrHit)
                {
                    nav.isStopped = false;
                    nav.SetDestination(player.transform.position);
                    isAttacking = false;

                    // Play Run animation whenever chasing (don't deadlock on Idle->Run transition!)
                    bool movingOrStarting = nav.velocity.sqrMagnitude > 0.04f || nav.pathPending || nav.remainingDistance > attackRange * 0.8f;
                    anim.SetBool("running", movingOrStarting);
                    if (nav.velocity.sqrMagnitude <= 0.04f)
                    {
                        FacePlayerSmooth();
                    }
                }
                else
                {
                    // Finish attack/hit animation in place before chasing again (Video 200 - no sliding!)
                    nav.isStopped = true;
                    anim.SetBool("running", false);
                }
            }
        }

        // Death handling (Video 183 & 187 & 188 & 204)
        if (enemyHealth <= 0 && isAlive)
        {
            SetAggroState(false);
            isAlive = false;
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
            if (anim != null && anim.isInitialized)
            {
                anim.ResetTrigger("hit");
                anim.ResetTrigger("attack");
                anim.SetBool("running", false);
                anim.SetTrigger("death");
            }
            if (outline != null) outline.enabled = false;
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

    void LateUpdate()
    {
        if (healthBar != null && isAlive)
        {
            if (mainCam == null)
            {
                mainCam = GameObject.Find("Main Camera");
                if (mainCam == null && Camera.main != null)
                {
                    mainCam = Camera.main.gameObject;
                }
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
            SaveScript.aggroEnemies++;
            if (CompareTag("spider"))
            {
                AudioManager.SetBossMusicState(6);
            }
            else if (mainCam != null)
            {
                AudioManager am = mainCam.GetComponent<AudioManager>();
                if (am != null && am.musicState != 3)
                {
                    am.musicState = 3;
                    am.canPlay = true;
                }
            }
        }
        else
        {
            SaveScript.aggroEnemies = Mathf.Max(0, SaveScript.aggroEnemies - 1);
            if (CompareTag("spider"))
            {
                AudioManager.SetBossMusicState(0);
            }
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

    private void FacePlayerSmooth()
    {
        if (player == null) return;
        Vector3 pos = (player.transform.position - transform.position).normalized;
        Vector3 flatDir = new Vector3(pos.x, 0f, pos.z);
        if (flatDir.sqrMagnitude > 0.001f)
        {
            Quaternion posRotation = Quaternion.LookRotation(flatDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, posRotation, Time.deltaTime * rotateSpeed);
        }
    }

    public void EnemyWeaponOn()
    {
        if (!isAlive) return;
        SetEnemyWeaponCollider(true);

        // Reliable forward melee arc check at exact swing impact frame (shares EnemyAttack cooldown so never double-hits!)
        if (player != null && !SaveScript.invisible)
        {
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (dist <= attackRange + 0.35f)
            {
                bool inFront = dist < 0.8f || Vector3.Dot(transform.forward, toPlayer.normalized) > 0.25f;
                if (inFront)
                {
                    EnemyAttack ea = GetComponentInChildren<EnemyAttack>(true);
                    if (ea != null)
                    {
                        ea.TryDamagePlayer();
                    }
                }
            }
        }
    }

    public void EnemyWeaponOff()
    {
        SetEnemyWeaponCollider(false);
    }

    private void SetEnemyWeaponCollider(bool state)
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
        ReportDeedCompletion();
        yield return new WaitForSeconds(1.2f);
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

    private void ReportDeedCompletion()
    {
        if (CompareTag("spider"))
        {
            AetherQuestManager.RegisterSpiderBossDefeated();
            return;
        }

        string lowerName = gameObject.name.ToLowerInvariant();
        if (lowerName.Contains("orcpig") || lowerName.Contains("orc_pig") || lowerName.Contains("orc pig"))
        {
            BookCollect.RegisterOrcPigKill();
            InventoryItems.CompleteDeedGlobal("i accidentally merged an orc and a pig");
            InventoryItems.CompleteDeedGlobal("ta lỡ dung hợp orc và lợn tạo thành quái lợn orc!");
            InventoryItems.CompleteDeedGlobal("there are orcs about this place");
        }
        else if (lowerName.Contains("wolf") || lowerName.Contains("rider"))
        {
            InventoryItems.CompleteDeedGlobal("orcs on wolfback are terrorizing the eastern road");
            InventoryItems.CompleteDeedGlobal("lũ orc cưỡi sói đang quấy phá con đường phía đông!");
            InventoryItems.CompleteDeedGlobal("there are orcs about this place");
        }
        else if (lowerName.Contains("skeleton"))
        {
            BookCollect.RegisterSkeletonKill();
            InventoryItems.CompleteDeedGlobal("skeletons are attacking the townsfolk");
            InventoryItems.CompleteDeedGlobal("bọn bộ xương đang tấn công dân làng!");
        }
        else if (lowerName.Contains("orc"))
        {
            InventoryItems.CompleteDeedGlobal("there are orcs about this place");
        }
    }
}
