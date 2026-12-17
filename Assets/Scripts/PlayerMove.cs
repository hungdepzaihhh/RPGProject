using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Cinemachine;

public class PlayerMove : MonoBehaviour
{
    private NavMeshAgent nav;
    private Animator anim;
    private Ray ray;
    private RaycastHit hit;

    private float x;
    private float z;
    private float velocitySpeed;

    CinemachineTransposer ct;
    CinemachineOrbitalTransposer cot;
    private Vector3 pos;
    private Vector3 currPos;
    private string axisNamed = "Mouse X";

    public static bool canMove = true;
    public static bool moving = false;
    public LayerMask moveLayer;

    public GameObject freeCam;
    public GameObject staticCam;
    public GameObject spawnPoint;

    private WaitForSeconds approach = new WaitForSeconds(0.3f);

    public GameObject[] playerObjs;
    public GameObject[] weapons;
    public string[] attacks;
    public float[] staminaCost;
    public AudioSource audioPlayer;
    public AudioClip[] weaponSounds;
    public GameObject[] armorTorso;
    public GameObject[] armorLegs;
    public GameObject hitEffect;
    public GameObject aetherSlashPrefab;
    public AudioClip aetherWaveSound;

    [Header("Dodge Roll (Shift)")]
    public float dodgeStaminaCost = 0.35f;
    public float dodgeDistance = 3.8f;
    public float dodgeDuration = 0.44f;
    public float dodgeIFrameDuration = 0.50f;
    public float dodgeCooldown = 1.5f;
    public GameObject dodgeDustPrefab;

    [Header("Camera Controls (Q/E, C Zoom Toggle, Scroll)")]
    public float keyCameraRotateSpeed = 225f;
    private bool wideBossCam = true;
    private float targetCamDistance = 14.5f;
    private float targetCamFov = 50f;
    private CinemachineVirtualCamera staticVcamRef;
    private static PlayerMove activeInstance;

    private AnimatorStateInfo playerInfo;
    private GameObject trailObj;
    private WaitForSeconds trailOffTime = new WaitForSeconds(0.1f);
    private WaitForSeconds hitEffectOffDelay = new WaitForSeconds(0.5f);
    private float currentHealth = 1.0f;
    private bool wasInvisible = false;
    private bool pendingAetherWave = false;
    private bool isRolling = false;
    private float nextDodgeTime = 0f;
    private float nextLeftHoldMoveTime = 0f;
    private GameObject autoAttackTarget = null;
    private bool hasDodgeRollParam = false;
    private bool hasCombo2Param = false;
    private bool hasCombo3Param = false;
    private string resolvedRollStateName = "";
    private static float activeWeaponHitboxEndTime = 0f;

    // 3-Hit Melee Combo state (Hit 1 -> Hit 2 -> Hit 3 Finisher +25% bonus dmg!)
    public static int currentComboStep = 0;
    private float comboResetTime = 0f;
    private const float ComboWindowDuration = 1.45f;
    private bool trailFiredThisSwing = false;
    private Coroutine comboFallbackCoroutine = null;

    public static bool IsWeaponHitboxActive()
    {
        return Time.time <= activeWeaponHitboxEndTime;
    }

    private const float AetherWaveMinStamina = 0.95f;
    private const float AetherWaveStaminaCost = 0.50f;
    private const float AetherMeleeStaminaCost = 0.18f;

    // Start is called before the first frame update
    void Start()
    {
        activeInstance = this;
        currentComboStep = 0;
        nav = GetComponent<NavMeshAgent>();
        if (nav != null)
        {
            // Instant League-of-Legends style snappy turning (eliminates wide turning arc!)
            nav.acceleration = 140f;
            nav.angularSpeed = 7200f;
            nav.autoBraking = true;
        }
        anim = GetComponent<Animator>();
        if (freeCam != null)
        {
            CinemachineVirtualCamera freeVcam = freeCam.GetComponent<CinemachineVirtualCamera>();
            if (freeVcam != null)
            {
                ct = freeVcam.GetCinemachineComponent<CinemachineTransposer>();
                if (ct != null)
                {
                    currPos = ct.m_FollowOffset;
                }
            }
            freeCam.SetActive(false);
        }
        if (staticCam != null)
        {
            staticVcamRef = staticCam.GetComponent<CinemachineVirtualCamera>();
            if (staticVcamRef != null)
            {
                cot = staticVcamRef.GetCinemachineComponent<CinemachineOrbitalTransposer>();
                wideBossCam = true;
                targetCamDistance = 14.5f;
                targetCamFov = 50f;
                if (cot != null)
                {
                    cot.m_FollowOffset = new Vector3(0f, targetCamDistance, -targetCamDistance);
                }
                staticVcamRef.m_Lens.FieldOfView = targetCamFov;
            }
            staticCam.SetActive(true);
        }
        SaveScript.spawnPoint = spawnPoint;
        SaveScript.theTarget = null;
        SaveScript.invisible = false;
        SaveScript.isDodgeRolling = false;

        if (anim != null && anim.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter p in anim.parameters)
            {
                if (p.name == "dodgeRoll" && p.type == AnimatorControllerParameterType.Trigger)
                {
                    hasDodgeRollParam = true;
                }
                else if (p.name == "combo2" && p.type == AnimatorControllerParameterType.Trigger)
                {
                    hasCombo2Param = true;
                }
                else if (p.name == "combo3" && p.type == AnimatorControllerParameterType.Trigger)
                {
                    hasCombo3Param = true;
                }
            }
            if (anim.HasState(0, Animator.StringToHash("Female Sword Roll")))
            {
                resolvedRollStateName = "Female Sword Roll";
            }
            else if (anim.HasState(0, Animator.StringToHash("Male Sword Roll")))
            {
                resolvedRollStateName = "Male Sword Roll";
            }
        }

        if (weapons != null)
        {
            for (int i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] != null)
                {
                    SetWeaponColliderEnabled(weapons[i], false);
                    weapons[i].SetActive(false);
                }
            }
            if (SaveScript.carryingWeapon && weapons.Length > 0)
            {
                int wIdx = Mathf.Clamp(SaveScript.weaponChoice, 0, weapons.Length - 1);
                if (weapons[wIdx] != null)
                {
                    SetWeaponColliderEnabled(weapons[wIdx], false);
                    weapons[wIdx].SetActive(true);
                    SetWeaponRenderersVisible(weapons[wIdx], !SaveScript.invisible);
                    StartCoroutine(TurnOffTrail());
                }
            }
        }

        ApplyEquippedArmor();
        currentHealth = SaveScript.playerHealth;
        if (hitEffect != null)
        {
            hitEffect.SetActive(false);
        }
    }

    // Update is called once per frame
    void Update()
    {
        // Listen to Animator Base Layer (Layer 0)
        if (anim != null)
        {
            playerInfo = anim.GetCurrentAnimatorStateInfo(0);
        }

        // Strict weapon hitbox guard: NEVER allow Axe/Hammer/Sword colliders to linger after the active strike window!
        if (isRolling || !playerInfo.IsTag("attack") || Time.time > activeWeaponHitboxEndTime)
        {
            SetActiveWeaponColliderEnabled(false);
            if (!playerInfo.IsTag("attack") || isRolling)
            {
                activeWeaponHitboxEndTime = 0f;
                SetActiveWeaponTrailVisible(false);
            }
        }

        // Calculate velocity speed
        x = nav.velocity.x;
        z = nav.velocity.z;
        velocitySpeed = x + z;

        // Get mouse position
        pos = Input.mousePosition;
        if (ct != null)
        {
            ct.m_FollowOffset = currPos;
        }

        // Switch on chosen weapon (works cleanly even while invisible!)
        if (SaveScript.weaponChange == true)
        {
            SaveScript.weaponChange = false;
            if (weapons != null && weapons.Length > 0)
            {
                for (int i = 0; i < weapons.Length; i++)
                {
                    if (weapons[i] != null)
                    {
                        SetWeaponColliderEnabled(weapons[i], false);
                        weapons[i].SetActive(false);
                    }
                }
                int wIdx = Mathf.Clamp(SaveScript.weaponChoice, 0, weapons.Length - 1);
                if (weapons[wIdx] != null)
                {
                    SetWeaponColliderEnabled(weapons[wIdx], false);
                    weapons[wIdx].SetActive(true);
                    SetWeaponRenderersVisible(weapons[wIdx], !SaveScript.invisible);
                    StartCoroutine(TurnOffTrail());
                }
            }
        }

        // Dodge Roll (Left/Right Shift): costs 35% Stamina, 2s cooldown between rolls, silent, full I-Frames!
        if ((Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
            && canMove && !isRolling && Time.time >= nextDodgeTime
            && SaveScript.staminaAmt >= dodgeStaminaCost && SaveScript.playerHealth > 0f && Time.timeScale > 0f)
        {
            StartCoroutine(PerformDodgeRoll(ComputeCursorRollDirection()));
        }

        // Basic Attack / Aether Wave trigger (W key): immediately interrupts movement and attacks!
        bool canTriggerBasicAttack = !isRolling && canMove && SaveScript.carryingWeapon == true
            && !playerInfo.IsTag("attack") && Time.timeScale > 0f;
        if (canTriggerBasicAttack && Input.GetKeyDown(KeyCode.W))
        {
            autoAttackTarget = null;
            TryPerformBasicAttack(true);
        }

        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        // Left Click: Target Selection only! Click enemy/boss to lock target; click ground to clear current target!
        if (!isRolling && !pointerOverUI && Input.GetMouseButtonDown(0))
        {
            if (canMove == true && Camera.main != null)
            {
                ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                if (TryRaycastWorld(ray, out hit, out GameObject clickedEnemy))
                {
                    if (clickedEnemy != null)
                    {
                        SaveScript.theTarget = clickedEnemy;
                        Vector3 lookPos = clickedEnemy.transform.position;
                        lookPos.y = transform.position.y;
                        if (nav != null && nav.velocity.sqrMagnitude < 0.05f)
                        {
                            transform.LookAt(lookPos);
                        }
                    }
                    else
                    {
                        SaveScript.theTarget = null;
                        autoAttackTarget = null;
                    }
                }
                else
                {
                    SaveScript.theTarget = null;
                    autoAttackTarget = null;
                }
            }
        }

        // Right Click (tap or hold, LoL style): Move to clicked point; clicking an enemy auto-approaches into melee range & attacks!
        if (!isRolling && !pointerOverUI && canMove == true && playerInfo.IsTag("nonAttack") && !anim.IsInTransition(0))
        {
            bool rightTap = Input.GetMouseButtonDown(1);
            bool rightHold = Input.GetMouseButton(1) && Time.time >= nextLeftHoldMoveTime;
            if ((rightTap || rightHold) && Camera.main != null)
            {
                nextLeftHoldMoveTime = Time.time + 0.08f;
                ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                if (TryRaycastWorld(ray, out hit, out GameObject clickedEnemy))
                {
                    if (clickedEnemy != null)
                    {
                        if (rightTap)
                        {
                            autoAttackTarget = clickedEnemy;
                            SaveScript.theTarget = clickedEnemy;
                        }
                    }
                    else
                    {
                        autoAttackTarget = null;
                        if (nav != null && nav.isOnNavMesh)
                        {
                            StopCoroutine("MoveTo");
                            nav.isStopped = false;
                            Vector3 movePoint = hit.point;
                            if (NavMesh.SamplePosition(movePoint, out NavMeshHit navSample, 4.5f, NavMesh.AllAreas))
                            {
                                movePoint = navSample.position;
                            }
                            nav.destination = movePoint;
                        }
                    }
                }
            }
        }

        // Auto-approach & melee auto-attack when player Right-Clicked an enemy/boss!
        if (autoAttackTarget != null)
        {
            if (!IsTargetStillAlive(autoAttackTarget) || !canMove || isRolling || Time.timeScale <= 0f)
            {
                autoAttackTarget = null;
            }
            else
            {
                float distToEnemy = ComputeSurfaceDistanceToTarget(autoAttackTarget);
                float meleeReach = GetAutoAttackReach(autoAttackTarget);

                if (distToEnemy <= meleeReach)
                {
                    if (nav != null && nav.enabled && nav.isOnNavMesh)
                    {
                        nav.ResetPath();
                        nav.isStopped = true;
                    }
                    FaceObjectFlat(autoAttackTarget);

                    if (SaveScript.carryingWeapon && !playerInfo.IsTag("attack") && !anim.IsInTransition(0))
                    {
                        TryPerformBasicAttack(true);
                    }
                }
                else if (playerInfo.IsTag("nonAttack") && !anim.IsInTransition(0) && nav != null && nav.isOnNavMesh)
                {
                    nav.isStopped = false;
                    nav.destination = autoAttackTarget.transform.position;
                }
            }
        }

        // Snappy League-of-Legends turning: eliminate wide U-turn momentum arc when reversing direction!
        if (!isRolling && nav != null && nav.enabled && nav.isOnNavMesh && !nav.isStopped && nav.hasPath && nav.remainingDistance > nav.stoppingDistance + 0.05f)
        {
            Vector3 desiredDir = nav.steeringTarget - transform.position;
            desiredDir.y = 0f;
            if (desiredDir.sqrMagnitude > 0.002f)
            {
                desiredDir.Normalize();
                Quaternion targetRot = Quaternion.LookRotation(desiredDir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, 1800f * Time.deltaTime);

                Vector3 flatVel = nav.velocity;
                flatVel.y = 0f;
                if (flatVel.sqrMagnitude > 0.1f)
                {
                    float turnAngle = Vector3.Angle(flatVel, desiredDir);
                    if (turnAngle > 28f)
                    {
                        float keepSpeed = Mathf.Max(flatVel.magnitude, nav.speed * 0.88f);
                        nav.velocity = desiredDir * keepSpeed;
                    }
                }
            }
        }

        if (!isRolling)
        {
            if (velocitySpeed != 0)
            {
                anim.SetBool("sprinting", true);
                anim.SetBool("carryWeapon", SaveScript.carryingWeapon);
                moving = true;
            }
            if (velocitySpeed == 0)
            {
                anim.SetBool("sprinting", false);
                moving = false;
            }
        }

        // Camera Rotation: Middle Mouse Drag (Mouse2) OR Q / E keys (so Right-Click stays purely LoL movement!)
        if (Input.GetMouseButton(2))
        {
            if (cot != null)
            {
                cot.m_XAxis.m_InputAxisName = axisNamed;
            }
            if (pos.x != 0 || pos.y != 0)
            {
                currPos = pos / 200;
            }
        }

        if (Input.GetMouseButtonUp(2))
        {
            if (cot != null)
            {
                cot.m_XAxis.m_InputAxisName = null;
                cot.m_XAxis.m_InputAxisValue = 0f;
            }
        }

        if (cot != null && canMove)
        {
            float keyRot = 0f;
            if (Input.GetKey(KeyCode.Q)) keyRot -= 1f;
            if (Input.GetKey(KeyCode.E)) keyRot += 1f;
            if (keyRot != 0f)
            {
                cot.m_XAxis.Value += keyRot * keyCameraRotateSpeed * Time.deltaTime;
            }

            // Mouse Scroll Wheel smooth camera zoom (between Close 9.5m and Wide Boss 18.5m)
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f && !pointerOverUI)
            {
                targetCamDistance = Mathf.Clamp(targetCamDistance - scroll * 10f, 9.5f, 18.5f);
                targetCamFov = Mathf.Lerp(43f, 54f, Mathf.InverseLerp(9.5f, 18.5f, targetCamDistance));
            }
        }

        // C Key: Toggle Camera View Preset cleanly between Close Exploration View <-> Wide Boss Tactical View!
        if (Input.GetKeyDown(KeyCode.C) && canMove)
        {
            wideBossCam = !wideBossCam;
            if (wideBossCam)
            {
                targetCamDistance = 16.0f;
                targetCamFov = 53f;
            }
            else
            {
                targetCamDistance = 10.5f;
                targetCamFov = 44f;
            }
            if (freeCam != null) freeCam.SetActive(false);
            if (staticCam != null) staticCam.SetActive(true);
        }

        // Smoothly interpolate Orbital camera zoom & FOV toward active target
        if (cot != null && staticVcamRef != null)
        {
            Vector3 desiredOffset = new Vector3(0f, targetCamDistance, -targetCamDistance);
            cot.m_FollowOffset = Vector3.Lerp(cot.m_FollowOffset, desiredOffset, Time.deltaTime * 7f);
            staticVcamRef.m_Lens.FieldOfView = Mathf.Lerp(staticVcamRef.m_Lens.FieldOfView, targetCamFov, Time.deltaTime * 7f);
        }

        if (playerObjs != null && playerObjs.Length > 0)
        {
            if (SaveScript.invisible == true && !wasInvisible)
            {
                wasInvisible = true;
                for (int i = 0; i < playerObjs.Length; i++)
                {
                    if (playerObjs[i] != null)
                    {
                        playerObjs[i].SetActive(false);
                    }
                }
                // Keep active weapon GameObject enabled so melee attacks still hit while invisible; hide its renderers only
                if (weapons != null)
                {
                    for (int i = 0; i < weapons.Length; i++)
                    {
                        if (weapons[i] != null)
                        {
                            SetWeaponRenderersVisible(weapons[i], false);
                        }
                    }
                }
            }
            else if (SaveScript.invisible == false && wasInvisible)
            {
                wasInvisible = false;
                for (int i = 0; i < playerObjs.Length; i++)
                {
                    if (playerObjs[i] != null)
                    {
                        playerObjs[i].SetActive(true);
                    }
                }
                ApplyEquippedArmor();
                if (weapons != null)
                {
                    for (int i = 0; i < weapons.Length; i++)
                    {
                        if (weapons[i] != null)
                        {
                            SetWeaponRenderersVisible(weapons[i], true);
                        }
                    }
                }
                if (SaveScript.carryingWeapon)
                {
                    SaveScript.weaponChange = true;
                }
            }
        }

        if (SaveScript.changeArmor == true)
        {
            SaveScript.changeArmor = false;
            ApplyEquippedArmor();
        }

        // Player hit VFX reaction (Video 207)
        if (currentHealth > SaveScript.playerHealth)
        {
            currentHealth = SaveScript.playerHealth;
            if (hitEffect != null)
            {
                hitEffect.SetActive(false);
                hitEffect.SetActive(true);
                StopCoroutine("HitEffectOff");
                StartCoroutine("HitEffectOff");
            }
        }
        else if (SaveScript.playerHealth > currentHealth)
        {
            currentHealth = SaveScript.playerHealth;
        }

        // Player death is handled smoothly by DeathScreen fade-in (Video 237); keep fallback only if DeathScreen is absent
        if (SaveScript.playerHealth <= 0f)
        {
            if (FindObjectOfType<DeathScreen>() == null)
            {
                SaveScript.playerHealth = 1.0f;
                SceneManager.LoadScene(0);
            }
            else
            {
                canMove = false;
                if (nav != null && nav.isOnNavMesh) nav.isStopped = true;
            }
        }
    }

    public static void InterruptCurrentPlayerMovement(bool faceTargetOrCursor)
    {
        if (activeInstance == null)
        {
            activeInstance = FindObjectOfType<PlayerMove>();
        }
        if (activeInstance != null)
        {
            activeInstance.InterruptMovementForAction(faceTargetOrCursor);
        }
    }

    public void InterruptMovementForAction(bool faceTargetOrCursor)
    {
        autoAttackTarget = null;
        activeWeaponHitboxEndTime = 0f;
        SetActiveWeaponColliderEnabled(false);
        StopCoroutine("MoveTo");
        if (nav != null && nav.enabled && nav.isOnNavMesh)
        {
            nav.ResetPath();
            nav.velocity = Vector3.zero;
            nav.isStopped = true;
        }
        if (anim != null && anim.isInitialized)
        {
            anim.SetBool("sprinting", false);
        }
        moving = false;

        if (faceTargetOrCursor)
        {
            if (SaveScript.theTarget != null)
            {
                Vector3 toTarget = SaveScript.theTarget.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.05f && toTarget.magnitude <= 25f)
                {
                    transform.rotation = Quaternion.LookRotation(toTarget.normalized);
                    return;
                }
            }
            Vector3 cursorDir = ComputeCursorRollDirection();
            if (cursorDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(cursorDir);
            }
        }
    }

    private void OnDisable()
    {
        isRolling = false;
        autoAttackTarget = null;
        SaveScript.isDodgeRolling = false;
    }

    private bool IsEnemyTag(GameObject go)
    {
        if (go == null) return false;
        return go.CompareTag("enemy") || go.CompareTag("spider") || go.CompareTag("dragon");
    }

    private bool IsTargetStillAlive(GameObject targetGo)
    {
        if (targetGo == null || !targetGo.activeInHierarchy) return false;
        EnemyMove em = targetGo.GetComponent<EnemyMove>() ?? targetGo.GetComponentInParent<EnemyMove>();
        if (em != null) return em.enemyHealth > 0;
        DragonScript ds = targetGo.GetComponent<DragonScript>() ?? targetGo.GetComponentInParent<DragonScript>();
        if (ds != null) return ds.enemyHealth > 0;
        return false;
    }

    private float GetAutoAttackReach(GameObject targetGo)
    {
        if (targetGo != null && targetGo.CompareTag("dragon")) return 2.85f;
        if (targetGo != null && targetGo.CompareTag("spider")) return 2.45f;
        return 2.35f;
    }

    private float ComputeSurfaceDistanceToTarget(GameObject targetGo)
    {
        if (targetGo == null) return 999f;
        Collider col = targetGo.GetComponent<Collider>() ?? targetGo.GetComponentInChildren<Collider>();
        if (col != null && col.enabled)
        {
            Vector3 closest = col.ClosestPoint(transform.position);
            Vector3 flat = closest - transform.position;
            flat.y = 0f;
            return flat.magnitude;
        }
        Vector3 delta = targetGo.transform.position - transform.position;
        delta.y = 0f;
        return delta.magnitude;
    }

    private void FaceObjectFlat(GameObject targetGo)
    {
        if (targetGo == null) return;
        Vector3 dir = targetGo.transform.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(dir.normalized);
        }
    }

    private void TryPerformBasicAttack(bool allowAetherWave)
    {
        if (attacks == null || attacks.Length == 0) return;

        int wIdx = Mathf.Clamp(SaveScript.weaponChoice, 0, attacks.Length - 1);
        bool isAetherBlade = (wIdx == AetherQuestManager.AetherBladeWeaponIndex);
        float minStamina = isAetherBlade ? 0.16f : 0.2f;
        if (SaveScript.staminaAmt <= minStamina) return;

        // Preserve autoAttackTarget when called by auto-attack loop; only stop NavMesh movement & turn toward target
        GameObject savedAutoTarget = autoAttackTarget;
        InterruptMovementForAction(true);
        autoAttackTarget = savedAutoTarget;

        if (allowAetherWave && isAetherBlade && SaveScript.staminaAmt >= AetherWaveMinStamina)
        {
            pendingAetherWave = true;
            SaveScript.ConsumeStamina(AetherWaveStaminaCost, 0.70f);
        }
        else
        {
            pendingAetherWave = false;
            float cost = isAetherBlade
                ? AetherMeleeStaminaCost
                : ((staminaCost != null && wIdx < staminaCost.Length) ? staminaCost[wIdx] : 0.25f);
            SaveScript.ConsumeStamina(cost, 0.45f);
        }

        // Advance 3-Hit Melee Combo: Hit 1 -> Hit 2 -> Hit 3 (Finisher +25% bonus dmg!)
        if (Time.time <= comboResetTime && currentComboStep > 0)
        {
            currentComboStep = (currentComboStep % 3) + 1;
        }
        else
        {
            currentComboStep = 1;
        }
        comboResetTime = Time.time + ComboWindowDuration;
        trailFiredThisSwing = false;

        if (comboFallbackCoroutine != null)
        {
            StopCoroutine(comboFallbackCoroutine);
            comboFallbackCoroutine = null;
        }

        bool triggeredComboAnim = false;
        if (currentComboStep == 2 && hasCombo2Param)
        {
            anim.SetTrigger("combo2");
            triggeredComboAnim = true;
        }
        else if (currentComboStep == 3 && hasCombo3Param)
        {
            anim.SetTrigger("combo3");
            triggeredComboAnim = true;
        }

        if (!triggeredComboAnim && !string.IsNullOrEmpty(attacks[wIdx]))
        {
            anim.SetTrigger(attacks[wIdx]);
        }

        if (audioPlayer != null && weaponSounds != null && wIdx < weaponSounds.Length && weaponSounds[wIdx] != null)
        {
            audioPlayer.clip = pendingAetherWave && aetherWaveSound != null ? aetherWaveSound : weaponSounds[wIdx];
        }

        // Fallback strike/trail/audio trigger for ExplosiveLLC combo clips that have no embedded Animation Events
        if (triggeredComboAnim)
        {
            comboFallbackCoroutine = StartCoroutine(ComboStrikeFallbackRoutine(currentComboStep == 3 ? 0.18f : 0.14f, 0.44f));
        }
    }

    private IEnumerator ComboStrikeFallbackRoutine(float hitDelay, float offDelay)
    {
        yield return new WaitForSeconds(hitDelay);
        if (!trailFiredThisSwing && !isRolling)
        {
            PlayWeaponSound();
            TrailOn();
        }
        yield return new WaitForSeconds(Mathf.Max(0.12f, offDelay - hitDelay));
        TrailOff();
        comboFallbackCoroutine = null;
    }

    /// <summary>
    /// Smart click raycast that detects trigger-based enemies/bosses (BlueDragon, Spider, Skeleton)
    /// while completely ignoring all non-enemy trigger volumes (spawner zones, arena gates, save zones).
    /// </summary>
    private bool TryRaycastWorld(Ray worldRay, out RaycastHit bestHit, out GameObject enemyHit)
    {
        bestHit = default(RaycastHit);
        enemyHit = null;

        RaycastHit[] hits = Physics.RaycastAll(worldRay, 300f, moveLayer, QueryTriggerInteraction.Collide);
        if (hits == null || hits.Length == 0)
        {
            return false;
        }

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        bool foundGround = false;
        RaycastHit firstNonTrigger = default(RaycastHit);
        bool foundTerrain = false;
        RaycastHit terrainHit = default(RaycastHit);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null) continue;

            if (IsEnemyTag(c.gameObject))
            {
                bestHit = hits[i];
                enemyHit = c.gameObject;
                return true;
            }

            if (c.isTrigger) continue;

            if (!foundGround)
            {
                firstNonTrigger = hits[i];
                foundGround = true;
            }

            if (!foundTerrain && c is TerrainCollider)
            {
                terrainHit = hits[i];
                foundTerrain = true;
            }
        }

        if (foundTerrain)
        {
            bestHit = terrainHit;
            return true;
        }
        if (foundGround)
        {
            bestHit = firstNonTrigger;
            return true;
        }
        return false;
    }

    private Vector3 ComputeCursorRollDirection()
    {
        if (Camera.main != null)
        {
            Ray cursorRay = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(cursorRay, out RaycastHit cursorHit, 300f, moveLayer, QueryTriggerInteraction.Ignore))
            {
                Vector3 toCursor = cursorHit.point - transform.position;
                toCursor.y = 0f;
                if (toCursor.sqrMagnitude > 0.04f)
                {
                    return toCursor.normalized;
                }
            }
            Plane groundPlane = new Plane(Vector3.up, transform.position);
            if (groundPlane.Raycast(cursorRay, out float enterDist))
            {
                Vector3 planePt = cursorRay.GetPoint(enterDist);
                Vector3 toPlane = planePt - transform.position;
                toPlane.y = 0f;
                if (toPlane.sqrMagnitude > 0.04f)
                {
                    return toPlane.normalized;
                }
            }
        }

        Vector3 fallback = transform.forward;
        fallback.y = 0f;
        return fallback.sqrMagnitude > 0.001f ? fallback.normalized : Vector3.forward;
    }

    private IEnumerator PerformDodgeRoll(Vector3 rollDir)
    {
        isRolling = true;
        autoAttackTarget = null;
        pendingAetherWave = false;
        TrailOff();

        SaveScript.ConsumeStamina(dodgeStaminaCost, 0.55f);
        SaveScript.isDodgeRolling = true;

        if (rollDir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(rollDir.normalized);
        }

        if (nav != null && nav.isOnNavMesh)
        {
            nav.ResetPath();
            nav.velocity = Vector3.zero;
            nav.isStopped = true;
        }

        if (anim != null && anim.isInitialized)
        {
            anim.SetBool("sprinting", false);
            // CrossFade directly into the active dive-roll frame (0.14 normalized time) so there is ZERO wind-up delay!
            if (!string.IsNullOrEmpty(resolvedRollStateName))
            {
                anim.CrossFadeInFixedTime(resolvedRollStateName, 0.03f, 0, 0.14f);
            }
            else if (hasDodgeRollParam)
            {
                anim.SetTrigger("dodgeRoll");
            }
        }

        if (dodgeDustPrefab != null)
        {
            GameObject dust = Instantiate(dodgeDustPrefab, transform.position + Vector3.up * 0.15f, Quaternion.identity);
            dust.transform.localScale = Vector3.one * 0.65f;
            Destroy(dust, 1.0f);
        }
        else
        {
            CombatJuiceManager.SpawnRollDust(transform.position);
        }

        float elapsed = 0f;
        float baseSpeed = dodgeDistance / Mathf.Max(0.1f, dodgeDuration);
        Vector3 moveDir = rollDir.normalized;

        while (elapsed < dodgeDuration)
        {
            if (SaveScript.playerHealth <= 0f) break;

            float dt = Time.deltaTime;
            elapsed += dt;

            // Synchronize displacement with the roll tuck & recovery: crisp mid-roll burst, smooth landing stop
            float t = Mathf.Clamp01(elapsed / dodgeDuration);
            float speedScale = Mathf.Sin(t * Mathf.PI) * 1.45f + 0.18f;
            Vector3 curPos = transform.position;
            Vector3 desired = curPos + moveDir * (baseSpeed * speedScale * dt);

            // Prevent ever rolling through Arena walls, sealed gates, or off NavMesh!
            if (NavMesh.Raycast(curPos, desired, out NavMeshHit blockHit, NavMesh.AllAreas))
            {
                desired = Vector3.MoveTowards(curPos, blockHit.position, Vector3.Distance(curPos, blockHit.position) * 0.7f);
            }
            if (NavMesh.SamplePosition(desired, out NavMeshHit sampleHit, 1.5f, NavMesh.AllAreas))
            {
                if (nav != null && nav.enabled)
                {
                    nav.Move(sampleHit.position - curPos);
                }
                else
                {
                    transform.position = sampleHit.position;
                }
            }

            yield return null;
        }

        if (nav != null && nav.enabled && nav.isOnNavMesh)
        {
            nav.ResetPath();
            nav.velocity = Vector3.zero;
            nav.isStopped = true;
        }

        isRolling = false;

        // Keep brief recovery I-Frame tail until full roll animation finishes standing up
        float remainingIFrames = dodgeIFrameDuration - elapsed;
        if (remainingIFrames > 0.01f)
        {
            yield return new WaitForSeconds(remainingIFrames);
        }

        SaveScript.isDodgeRolling = false;
        nextDodgeTime = Time.time + dodgeCooldown;
    }

    IEnumerator HitEffectOff()
    {
        yield return hitEffectOffDelay;
        if (hitEffect != null)
        {
            hitEffect.SetActive(false);
        }
    }

    private void ApplyEquippedArmor()
    {
        if (armorTorso != null && armorTorso.Length > 0)
        {
            for (int i = 0; i < armorTorso.Length; i++)
            {
                if (armorTorso[i] != null) armorTorso[i].SetActive(false);
            }
            int tIdx = Mathf.Clamp(SaveScript.armor, 0, armorTorso.Length - 1);
            if (armorTorso[tIdx] != null && !SaveScript.invisible)
            {
                armorTorso[tIdx].SetActive(true);
            }
        }
        if (armorLegs != null && armorLegs.Length > 0)
        {
            for (int i = 0; i < armorLegs.Length; i++)
            {
                if (armorLegs[i] != null) armorLegs[i].SetActive(false);
            }
            int lIdx = Mathf.Clamp(SaveScript.armor, 0, armorLegs.Length - 1);
            if (armorLegs[lIdx] != null && !SaveScript.invisible)
            {
                armorLegs[lIdx].SetActive(true);
            }
        }
    }

    IEnumerator MoveTo()
    {
        yield return approach;
        nav.isStopped = true;
    }

    IEnumerator TurnOffTrail()
    {
        yield return trailOffTime;
        trailObj = GameObject.Find("Trail");
        if (trailObj != null)
        {
            Renderer r = trailObj.GetComponent<Renderer>();
            if (r != null) r.enabled = false;
        }
        SetActiveWeaponTrailVisible(false);
    }

    public void PlayWeaponSound()
    {
        if (audioPlayer != null && audioPlayer.clip != null)
        {
            audioPlayer.Play();
        }
    }

    // Animation Event receivers for ExplosiveLLC 2Hand-Sword combo clips (eliminates Console errors & syncs hit frame)
    public void Hit()
    {
        if (isRolling || SaveScript.playerHealth <= 0f) return;
        if (!trailFiredThisSwing)
        {
            PlayWeaponSound();
            TrailOn();
        }
    }

    public void FootL() { }
    public void FootR() { }
    public void Land() { }

    public void TrailOn()
    {
        trailFiredThisSwing = true;
        // Tight 0.26s active strike window prevents lingering hitbox damage during recovery frames!
        activeWeaponHitboxEndTime = Time.time + 0.26f;
        if (!SaveScript.invisible)
        {
            SetActiveWeaponTrailVisible(true);
        }
        SetActiveWeaponColliderEnabled(true);
        if (trailObj == null) trailObj = GameObject.Find("Trail");
        if (trailObj != null && !SaveScript.invisible)
        {
            Renderer r = trailObj.GetComponent<Renderer>();
            if (r != null) r.enabled = true;
        }

        if (pendingAetherWave)
        {
            pendingAetherWave = false;
            FireAetherSlashWave();
        }

        // Reliable forward melee arc for crates AND enemies/bosses (Spider/Dragon)
        // Strictly prioritizes the player's selected target (SaveScript.theTarget) before any nearby bystander mob!
        PlayerAttack activeAttack = GetActiveWeaponAttack();
        Vector3 strikeCenter = transform.position + transform.forward * 1.65f + Vector3.up * 1.0f;
        Collider[] hits = Physics.OverlapSphere(strikeCenter, 1.80f, ~0, QueryTriggerInteraction.Collide);

        // Pass 1: Always break crates in the swing arc
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] != null && hits[i].CompareTag("Crate"))
            {
                PlayerAttack.BreakCrate(hits[i]);
            }
        }

        if (activeAttack != null && activeAttack.CanDealDamageNow())
        {
            bool dealtHit = false;

            // Pass 2 (Highest Priority): If the player has an alive selected target within melee reach, hit it FIRST!
            if (SaveScript.theTarget != null && IsTargetStillAlive(SaveScript.theTarget))
            {
                float selDist = ComputeSurfaceDistanceToTarget(SaveScript.theTarget);
                float maxReach = GetAutoAttackReach(SaveScript.theTarget) + 1.05f;
                if (selDist <= maxReach)
                {
                    FaceObjectFlat(SaveScript.theTarget);

                    // First check if selected target's collider is already in hits[]
                    for (int i = 0; i < hits.Length; i++)
                    {
                        if (hits[i] == null) continue;
                        if ((hits[i].CompareTag("enemy") || hits[i].CompareTag("spider") || hits[i].CompareTag("dragon"))
                            && PlayerAttack.IsSameCombatUnit(hits[i].gameObject, SaveScript.theTarget))
                        {
                            dealtHit = activeAttack.TryDamageTarget(hits[i], true);
                            if (dealtHit) break;
                        }
                    }

                    // Fallback: directly resolve selected target's active collider if slightly inside melee reach
                    if (!dealtHit)
                    {
                        Collider selCol = SaveScript.theTarget.GetComponent<Collider>();
                        if (selCol == null) selCol = SaveScript.theTarget.GetComponentInChildren<Collider>();
                        if (selCol != null && selCol.enabled)
                        {
                            dealtHit = activeAttack.TryDamageTarget(selCol, true);
                        }
                    }
                }
            }

            // Pass 3 (Fallback when no target is selected or selected target is out of melee reach):
            // Pick the closest enemy/boss aligned in front of the player instead of arbitrary PhysX array order!
            if (!dealtHit)
            {
                Collider bestCol = null;
                float bestScore = float.MaxValue;
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider c = hits[i];
                    if (c == null) continue;
                    if (!c.CompareTag("enemy") && !c.CompareTag("spider") && !c.CompareTag("dragon")) continue;

                    Vector3 closest = c.ClosestPoint(transform.position);
                    Vector3 toC = closest - transform.position;
                    toC.y = 0f;
                    float dist = toC.magnitude;
                    float dot = dist > 0.05f ? Vector3.Dot(transform.forward, toC / dist) : 1f;
                    if (dot < 0.1f && dist >= 0.7f) continue;

                    float score = dist - dot * 0.75f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestCol = c;
                    }
                }

                if (bestCol != null)
                {
                    activeAttack.TryDamageTarget(bestCol, false);
                }
            }
        }
    }

    private void FaceTargetIfNear()
    {
        if (SaveScript.theTarget == null) return;
        Vector3 toTarget = SaveScript.theTarget.transform.position - transform.position;
        toTarget.y = 0f;
        if (toTarget.sqrMagnitude > 0.1f && toTarget.magnitude <= 24f)
        {
            transform.rotation = Quaternion.LookRotation(toTarget.normalized);
        }
    }

    private void FireAetherSlashWave()
    {
        if (aetherSlashPrefab == null) return;
        CombatJuiceManager.TriggerCameraShake(0.14f, 0.14f);

        Vector3 forwardDir = transform.forward;
        forwardDir.y = 0f;
        if (forwardDir.sqrMagnitude < 0.001f) forwardDir = Vector3.forward;
        forwardDir.Normalize();

        if (SaveScript.theTarget != null)
        {
            Vector3 toTarget = SaveScript.theTarget.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.25f && toTarget.magnitude <= 19f && Vector3.Dot(forwardDir, toTarget.normalized) > 0.35f)
            {
                forwardDir = toTarget.normalized;
            }
        }

        Vector3 spawnPos = transform.position + forwardDir * 1.35f + Vector3.up * 1.15f;
        Instantiate(aetherSlashPrefab, spawnPos, Quaternion.LookRotation(forwardDir));

        if (audioPlayer != null && aetherWaveSound != null)
        {
            audioPlayer.PlayOneShot(aetherWaveSound, OptionsScript.sfxVolumeMultiplier);
        }
    }

    private PlayerAttack GetActiveWeaponAttack()
    {
        if (weapons == null || weapons.Length == 0) return null;
        int wIdx = Mathf.Clamp(SaveScript.weaponChoice, 0, weapons.Length - 1);
        if (weapons[wIdx] == null) return null;
        return weapons[wIdx].GetComponentInChildren<PlayerAttack>(true);
    }

    public void TrailOff()
    {
        activeWeaponHitboxEndTime = 0f;
        pendingAetherWave = false;
        SetActiveWeaponTrailVisible(false);
        SetActiveWeaponColliderEnabled(false);
        if (trailObj == null) trailObj = GameObject.Find("Trail");
        if (trailObj != null)
        {
            Renderer r = trailObj.GetComponent<Renderer>();
            if (r != null) r.enabled = false;
        }
    }

    private void SetActiveWeaponColliderEnabled(bool enabledState)
    {
        if (weapons == null || weapons.Length == 0) return;
        int wIdx = Mathf.Clamp(SaveScript.weaponChoice, 0, weapons.Length - 1);
        if (weapons[wIdx] != null)
        {
            SetWeaponColliderEnabled(weapons[wIdx], enabledState);
        }
    }

    private void SetWeaponColliderEnabled(GameObject weapon, bool enabledState)
    {
        if (weapon == null) return;
        foreach (PlayerAttack pa in weapon.GetComponentsInChildren<PlayerAttack>(true))
        {
            BoxCollider col = pa.GetComponent<BoxCollider>();
            if (col != null) col.enabled = enabledState;
        }
    }

    private void SetWeaponRenderersVisible(GameObject weapon, bool visible)
    {
        if (weapon == null) return;
        foreach (Renderer r in weapon.GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = visible;
        }
        MeleeWeaponTrail mwt = weapon.GetComponent<MeleeWeaponTrail>();
        if (mwt != null && !visible)
        {
            mwt.SetTrailVisible(false);
        }
    }

    private void SetActiveWeaponTrailVisible(bool visible)
    {
        if (weapons == null || weapons.Length == 0) return;
        int wIdx = Mathf.Clamp(SaveScript.weaponChoice, 0, weapons.Length - 1);
        if (weapons[wIdx] != null)
        {
            MeleeWeaponTrail mwt = weapons[wIdx].GetComponent<MeleeWeaponTrail>();
            if (mwt != null)
            {
                mwt.SetTrailVisible(visible);
            }
        }
    }
}
