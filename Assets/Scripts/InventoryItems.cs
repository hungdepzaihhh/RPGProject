using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventoryItems : MonoBehaviour
{
    public GameObject inventoryMenu;
    public GameObject inventoryScreen;
    public GameObject statsScreen;
    public GameObject deedsScreen;
    public GameObject mapScreen;
    public GameObject mapCam;
    public GameObject miniMapView;
    public GameObject miniMapCompass;
    public GameObject optionsScreen;
    public GameObject characterDisplay;
    private bool optionsOpen = false;
    public GameObject openBook;
    public GameObject closedBook;
    public GameObject potionBook;
    public GameObject messageBox;

    public Text[] messages;

    private static InventoryItems instance;
    private static HashSet<string> completedDeeds = new HashSet<string>();

    private static readonly string[] StarterDeeds = new string[]
    {
        AetherQuestManager.DeedCollectBooks,
        AetherQuestManager.DeedSpeakBlacksmith
    };

    public Image[] emptySlots;
    public Sprite[] icons;
    public Sprite emptyIcon;

    public static int redMushrooms = 0;
    public static int purpleMushrooms = 0;
    public static int brownMushrooms = 0;
    public static int blueFlowers = 0;
    public static int redFlowers = 0;
    public static int roots = 0;
    public static int leafDew = 0;
    public static int dragonEgg = 0;
    public static int redPotion = 0;
    public static int bluePotion = 0;
    public static int greenPotion = 0;
    public static int purplePotion = 0;
    public static int bread = 0;
    public static int cheese = 0;
    public static int meat = 0;
    public static int aetherCore = 0;
    public static bool key = false;
    public static int keyCount = 0;

    public static int newIcon = 0;
    public static int gold = 200;
    public int goldAmount = 200;
    private int lastGoldSynced = 200;
    public static bool iconUpdate = false;
    private int max;

    public GameObject theCanvas;
    [HideInInspector]
    public string entry;
    public string[] items;
    [HideInInspector]
    public int currentID = 0;
    [HideInInspector]
    public int checkAmt = 0;
    private int maxTwo;
    private int maxThree;

    public Image[] UISlots;
    public Sprite[] magicIcons;
    public Sprite[] spellIcons;
    public KeyCode[] keys;
    public bool set = false;
    public bool setTwo = false;
    [HideInInspector]
    public int selected = 0;
    public int[] magicAttack;

    private AudioSource audioPlayer;
    public AudioClip bookOpenSound;
    public AudioClip selectSound;
    public AudioClip buySound;
    public AudioClip createPotionSound;
    public AudioClip pickupSound;

    private GameObject playerObj;
    private Animator playerAnim;
    private float weightAmt = 1.0f;
    private bool changeWeight = false;
    private AnimatorStateInfo playerInfo;

    public GameObject[] magicParticles;
    public AudioClip[] magicSounds;
    public Image manaBar;
    public Image staminaBar;
    public Image healthImage;
    public bool[] weapons = new bool[6];

    // Per-skill cooldowns (indices 0..5 = Potions, 6 = Tornado 10s, 7 = FireTwist 5s, 8 = Fireball 4s, 9 = RedBlast 10s, 10 = Ultranova 16s, 11 = Shockwave 12s)
    private static readonly float[] SpellCooldownDurations = new float[]
    {
        0.8f, 0.8f, 0.8f, 0.8f, 0.8f, 0.8f,
        10.0f, 5.0f, 4.0f, 10.0f, 16.0f, 12.0f
    };
    private float[] spellCooldownEnd = new float[12];
    private float[] spellCooldownDuration = new float[12];
    private Image[] slotCooldownMasks;
    private Text[] slotCooldownLabels;
    private static Sprite whiteOverlaySprite;

    // Start is called before the first frame update
    void Start()
    {
        instance = this;
        completedDeeds.Clear();
        audioPlayer = GetComponent<AudioSource>();
        playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerAnim = playerObj.GetComponent<Animator>();
        }
        EnsureHotbarCooldownOverlays();
        NormalizeEmptyHotbarSlots();
        inventoryMenu.SetActive(false);
        openBook.SetActive(false);
        closedBook.SetActive(true);
        if (potionBook != null)
        {
            potionBook.SetActive(false);
        }
        if (inventoryScreen != null)
        {
            inventoryScreen.SetActive(true);
        }
        if (statsScreen != null)
        {
            statsScreen.SetActive(false);
        }
        if (deedsScreen != null)
        {
            deedsScreen.SetActive(false);
        }
        if (mapScreen != null)
        {
            mapScreen.SetActive(false);
        }
        if (mapCam != null)
        {
            mapCam.SetActive(false);
        }
        if (optionsScreen != null)
        {
            optionsScreen.SetActive(false);
        }
        optionsOpen = false;
        if (miniMapView == null)
        {
            miniMapView = GameObject.FindGameObjectWithTag("MiniMapItem");
        }
        if (miniMapCompass == null)
        {
            miniMapCompass = GameObject.FindGameObjectWithTag("Compass");
        }
        if (characterDisplay != null)
        {
            characterDisplay.SetActive(false);
        }
        ResetDeedsMessages();
        EnsureHotbarCooldownOverlays();
        max = emptySlots.Length;
        maxTwo = items != null ? items.Length : 0;
        maxThree = emptySlots.Length;

        // Reset for New Game only; when Continuing from a Save File, restore saved data instead!
        if (SaveScript.isContinuing)
        {
            SaveScript.ApplyLoadedDataToScene(this);
            goldAmount = gold;
            lastGoldSynced = gold;
        }
        else
        {
            redMushrooms = 0;
            purpleMushrooms = 0;
            brownMushrooms = 0;
            blueFlowers = 0;
            redFlowers = 0;
            roots = 0;
            leafDew = 0;
            dragonEgg = 0;
            bluePotion = 0;
            greenPotion = 0;
            purplePotion = 0;
            redPotion = 0;
            bread = 0;
            cheese = 0;
            meat = 0;
            aetherCore = 0;
            key = false;
            keyCount = 0;
            gold = goldAmount;
            lastGoldSynced = gold;
            newIcon = 0;
            iconUpdate = false;
            BookCollect.magicCollected = false;
            BookCollect.spellsCollected = false;
            BookCollect.ResetQuests();
            AetherQuestManager.ResetProgress();
            SaveScript.ResetProgressionForNewPlay();
            SaveScript.newGame = false;
            if (weapons == null || weapons.Length < 6)
            {
                weapons = new bool[6];
            }
            for (int i = 0; i < weapons.Length; i++)
            {
                weapons[i] = (i == 0); // Start with weakest weapon (ShortSword) so player can fight immediately
            }
            if (statsScreen != null)
            {
                StatsUpdate su = statsScreen.GetComponent<StatsUpdate>();
                if (su != null) su.SyncBlacksmithGenderItems();
            }
        }
    }

    // Update is called once per frame
    void Update()
    {
        // Escape key toggles Options Screen cleanly (unless Death Screen is active)
        if (Input.GetKeyDown(KeyCode.Escape) && SaveScript.playerHealth > 0f && optionsScreen != null)
        {
            if (inventoryMenu != null && inventoryMenu.activeSelf)
            {
                CloseMenu();
            }
            else
            {
                OpenOptions();
            }
        }

        // Two-way live sync between Inspector goldAmount and static gold (edit directly in Hierarchy -> InventoryCanvas!)
        if (goldAmount != lastGoldSynced)
        {
            gold = Mathf.Max(0, goldAmount);
            goldAmount = gold;
            lastGoldSynced = gold;
        }
        else if (gold != lastGoldSynced)
        {
            goldAmount = gold;
            lastGoldSynced = gold;
        }

        if (healthImage != null)
        {
            healthImage.fillAmount = SaveScript.playerHealth;
        }
        if (playerAnim == null)
        {
            playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerAnim = playerObj.GetComponent<Animator>();
            }
        }
        if (playerAnim != null && playerAnim.layerCount > 1)
        {
            playerInfo = playerAnim.GetCurrentAnimatorStateInfo(1);
        }

        if (iconUpdate == true)
        {
            AddItemIcon(newIcon);
            iconUpdate = false;
        }

        if (set == true)
        {
            for (int i = 0; i < UISlots.Length; i++)
            {
                if (Input.GetKeyDown(keys[i]))
                {
                    set = false;
                    int prevAttack = (UISlots[i] != null && UISlots[i].sprite != emptyIcon && magicAttack != null && i < magicAttack.Length)
                        ? magicAttack[i]
                        : -1;
                    bool prevWasPotion = (prevAttack >= 0 && prevAttack < 6);

                    // If target slot already holds the exact same potion, keep the duplicate safely in Magic slots!
                    if (prevWasPotion && prevAttack == selected)
                    {
                        break;
                    }

                    CreatePotion cp = theCanvas != null ? theCanvas.GetComponent<CreatePotion>() : FindObjectOfType<CreatePotion>(true);
                    if (cp != null)
                    {
                        // Remove newly selected potion FIRST (guarantees a free Magic slot for swapping!)
                        cp.Removed(selected);
                        // Return the overwritten potion safely back into the Magic slots so it is NEVER lost!
                        if (prevWasPotion)
                        {
                            cp.TryReturnPotion(prevAttack);
                        }
                    }

                    AssignHotbarSlot(i, magicIcons[selected], selected);
                    break;
                }
            }
        }

        if (setTwo == true)
        {
            for (int i = 0; i < UISlots.Length; i++)
            {
                if (Input.GetKeyDown(keys[i]))
                {
                    setTwo = false;
                    int spellAttackIdx = selected + 6;
                    int prevAttack = (UISlots[i] != null && UISlots[i].sprite != emptyIcon && magicAttack != null && i < magicAttack.Length)
                        ? magicAttack[i]
                        : -1;
                    bool prevWasPotion = (prevAttack >= 0 && prevAttack < 6);

                    // If overwriting a Potion slot with a Spell, safely return the Potion to Magic slots first!
                    if (prevWasPotion)
                    {
                        CreatePotion cp = theCanvas != null ? theCanvas.GetComponent<CreatePotion>() : FindObjectOfType<CreatePotion>(true);
                        if (cp == null || !cp.TryReturnPotion(prevAttack))
                        {
                            // All 6 Magic slots are full -> do not destroy the potion!
                            break;
                        }
                    }

                    // Ensure each spell only occupies ONE hotbar slot at a time (move it if already assigned elsewhere)
                    for (int j = 0; j < UISlots.Length; j++)
                    {
                        if (j != i && UISlots[j] != null && UISlots[j].sprite != emptyIcon && j < magicAttack.Length && magicAttack[j] == spellAttackIdx)
                        {
                            ClearHotbarSlot(j);
                        }
                    }

                    AssignHotbarSlot(i, spellIcons[selected], spellAttackIdx);
                    break;
                }
            }
        }

        if (Input.anyKey && Time.timeScale == 1)
        {
            for (int i = 0; i < UISlots.Length; i++)
            {
                if (Input.GetKeyDown(keys[i]))
                {
                    if (UISlots[i].sprite != emptyIcon)
                    {
                        int attackIndex = magicAttack[i];
                        bool isPotion = (attackIndex >= 0 && attackIndex < 6);

                        // Respect spell cooldowns (all spells now have tactical cooldowns!)
                        if (attackIndex >= 0 && attackIndex < spellCooldownEnd.Length && Time.time < spellCooldownEnd[attackIndex])
                        {
                            continue;
                        }

                        // Check required mana for Spells (6..11)
                        float requiredMana = isPotion ? 0f : 0.08f;
                        if (!isPotion && magicParticles != null && attackIndex >= 0 && attackIndex < magicParticles.Length && magicParticles[attackIndex] != null)
                        {
                            ParticleMover pmCheck = magicParticles[attackIndex].GetComponentInChildren<ParticleMover>(true);
                            if (pmCheck != null && pmCheck.manaCost > 0f)
                            {
                                requiredMana = pmCheck.manaCost;
                            }
                        }

                        if (isPotion || SaveScript.manaAmt >= requiredMana)
                        {
                            // Immediately interrupt current movement and turn toward target/cursor before casting!
                            PlayerMove.InterruptCurrentPlayerMovement(!isPotion);

                            if (magicParticles != null && attackIndex >= 0 && attackIndex < magicParticles.Length && magicParticles[attackIndex] != null && SaveScript.spawnPoint != null)
                            {
                                Vector3 spawnPos = SaveScript.spawnPoint.transform.position;
                                Quaternion spawnRot = SaveScript.spawnPoint.transform.rotation;
                                // Tornado (attackIndex == 6): erupt directly in front of player cleanly aligned to ground!
                                if (attackIndex == 6 && playerObj != null)
                                {
                                    spawnPos = playerObj.transform.position + playerObj.transform.forward * 0.95f + Vector3.up * 1.0f;
                                    spawnRot = playerObj.transform.rotation;
                                }
                                Instantiate(magicParticles[attackIndex], spawnPos, spawnRot);
                            }

                            // Trigger spell cooldown timer
                            if (attackIndex >= 0 && attackIndex < spellCooldownEnd.Length)
                            {
                                float cd = attackIndex < SpellCooldownDurations.Length ? SpellCooldownDurations[attackIndex] : 3.0f;
                                spellCooldownDuration[attackIndex] = cd;
                                spellCooldownEnd[attackIndex] = Time.time + cd;
                            }

                            if (audioPlayer != null && magicSounds != null && attackIndex >= 0 && attackIndex < magicSounds.Length && magicSounds[attackIndex] != null)
                            {
                                audioPlayer.clip = magicSounds[attackIndex];
                                audioPlayer.Play();
                            }
                            if (playerAnim != null)
                            {
                                playerAnim.SetTrigger("magicAttack");
                                if (playerAnim.layerCount > 1)
                                {
                                    playerAnim.SetLayerWeight(1, 1f);
                                }
                                weightAmt = 1f;
                            }
                            if (attackIndex == 10)
                            {
                                // Siêu Tân Tinh ultimate camera shake!
                                CombatJuiceManager.TriggerCameraShake(0.28f, 0.28f);
                            }
                            else if (attackIndex == 1 && playerObj != null)
                            {
                                CombatJuiceManager.SpawnDamagePopup(playerObj.transform.position + Vector3.up * 2.2f, 100, CombatJuiceManager.PopupKind.Heal);
                            }

                            if (isPotion)
                            {
                                ClearHotbarSlot(i);
                            }
                        }
                    }
                }
            }
        }

        UpdateHotbarCooldownOverlays();

        if (manaBar != null)
        {
            manaBar.fillAmount = SaveScript.manaAmt;
        }

        if (staminaBar != null)
        {
            if (SaveScript.staminaAmt != staminaBar.fillAmount)
            {
                // Snap rapidly downward when spending stamina (so 50% Aether Slash / 35% Roll drop is immediately visible!)
                float lerpRate = SaveScript.staminaAmt < staminaBar.fillAmount ? 18f : 7f;
                staminaBar.fillAmount = Mathf.Lerp(staminaBar.fillAmount, SaveScript.staminaAmt, lerpRate * Time.deltaTime);
            }
            bool aetherWaveReady = SaveScript.carryingWeapon
                && SaveScript.weaponChoice == AetherQuestManager.AetherBladeWeaponIndex
                && SaveScript.staminaAmt >= 0.95f;
            if (aetherWaveReady)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.5f);
                staminaBar.color = Color.Lerp(new Color(0.55f, 0.95f, 1f, 1f), new Color(1f, 0.95f, 0.55f, 1f), pulse);
            }
            else if (staminaBar.color != Color.white)
            {
                staminaBar.color = Color.white;
            }
        }

        if (playerAnim != null && playerAnim.layerCount > 1)
        {
            if (playerInfo.IsTag("magic"))
            {
                changeWeight = true;
            }

            if (changeWeight == true)
            {
                weightAmt -= 0.4f * Time.deltaTime;
                playerAnim.SetLayerWeight(1, Mathf.Max(0f, weightAmt));
                if (weightAmt <= 0f)
                {
                    changeWeight = false;
                }
            }
        }
    }

    public bool HasItem(int iconIndex)
    {
        if (iconIndex == AetherQuestManager.AetherCoreIconIndex)
        {
            return aetherCore > 0;
        }
        if (items == null || iconIndex <= 0 || iconIndex >= items.Length) return false;
        string fieldName = items[iconIndex];
        if (string.IsNullOrEmpty(fieldName)) return false;

        var field = typeof(InventoryItems).GetField(fieldName);
        if (field == null) return false;
        if (field.FieldType == typeof(int))
        {
            return System.Convert.ToInt32(field.GetValue(null)) > 0;
        }
        if (field.FieldType == typeof(bool))
        {
            return System.Convert.ToBoolean(field.GetValue(null));
        }
        return false;
    }

    public void AddItemIcon(int iconIndex)
    {
        if (emptySlots == null || icons == null || iconIndex <= 0 || iconIndex >= icons.Length)
        {
            return;
        }

        // Skip if this item icon is already present in an inventory slot
        for (int i = 0; i < emptySlots.Length; i++)
        {
            if (emptySlots[i] == null) continue;
            HintMessage hm = emptySlots[i].GetComponent<HintMessage>();
            if ((hm != null && hm.objectType == iconIndex) || emptySlots[i].sprite == icons[iconIndex])
            {
                emptySlots[i].sprite = icons[iconIndex];
                if (hm != null) hm.objectType = iconIndex;
                return;
            }
        }

        // Place into the first empty slot immediately (no coroutine race condition)
        for (int i = 0; i < emptySlots.Length; i++)
        {
            if (emptySlots[i] == null) continue;
            HintMessage hm = emptySlots[i].GetComponent<HintMessage>();
            bool isEmpty = (emptySlots[i].sprite == emptyIcon) || (hm != null && hm.objectType == 0);
            if (isEmpty)
            {
                emptySlots[i].sprite = icons[iconIndex];
                if (hm != null)
                {
                    hm.objectType = iconIndex;
                }
                return;
            }
        }
    }

    public void RefundItem(int iconIndex)
    {
        if (items == null || iconIndex <= 0 || iconIndex >= items.Length) return;
        string fieldName = items[iconIndex];
        if (string.IsNullOrEmpty(fieldName)) return;

        var field = typeof(InventoryItems).GetField(fieldName);
        if (field != null && field.FieldType == typeof(int))
        {
            int count = System.Convert.ToInt32(field.GetValue(null));
            count++;
            field.SetValue(null, count);
            AddItemIcon(iconIndex);
        }
    }

    public void SyncInventoryIcons()
    {
        if (items == null || emptySlots == null) return;
        for (int i = 1; i < items.Length; i++)
        {
            if (HasItem(i))
            {
                AddItemIcon(i);
            }
            else
            {
                RemoveIcon(i);
            }
        }
        if (aetherCore > 0)
        {
            AddItemIcon(AetherQuestManager.AetherCoreIconIndex);
        }
        else
        {
            RemoveIcon(AetherQuestManager.AetherCoreIconIndex);
        }
    }

    public void CheckStatics()
    {
        if (items == null) return;
        maxTwo = items.Length;
        for (int i = 0; i < maxTwo; i++)
        {
            if (i == currentID)
            {
                maxTwo = i;
                entry = items[i];
                if (!string.IsNullOrEmpty(entry))
                {
                    var field = typeof(InventoryItems).GetField(entry);
                    if (field != null && field.FieldType == typeof(int))
                    {
                        checkAmt = System.Convert.ToInt32(field.GetValue(null));
                        if (checkAmt > 0)
                        {
                            checkAmt--;
                            field.SetValue(null, checkAmt);
                        }
                        if (checkAmt <= 0)
                        {
                            RemoveIcon(i);
                        }
                    }
                }
            }
        }
        maxTwo = items.Length;
    }

    public void RemoveIcon(int iconType)
    {
        if (emptySlots == null || icons == null || iconType < 0 || iconType >= icons.Length) return;
        maxThree = emptySlots.Length;
        for (int i = 0; i < maxThree; i++)
        {
            if (emptySlots[i] == null) continue;
            HintMessage hm = emptySlots[i].GetComponent<HintMessage>();
            if (emptySlots[i].sprite == icons[iconType] || (hm != null && hm.objectType == iconType))
            {
                maxThree = i;
                emptySlots[i].sprite = icons[0];
                if (hm != null) hm.objectType = 0;
            }
        }
        maxThree = emptySlots.Length;
    }

    public void OpenOptions()
    {
        if (optionsScreen == null) return;

        if (!optionsOpen)
        {
            if (inventoryMenu != null && inventoryMenu.activeSelf)
            {
                CloseMenu();
            }
            optionsScreen.SetActive(true);
            optionsOpen = true;
            SetMiniMapVisible(false);
            PlayerMove.canMove = false;
            Time.timeScale = 0f;
        }
        else
        {
            optionsScreen.SetActive(false);
            optionsOpen = false;
            if (!TalkScript.inShopTalk)
            {
                SetMiniMapVisible(true);
            }
            PlayerMove.canMove = true;
            Time.timeScale = 1f;
        }
    }

    public void OpenMenu()
    {
        if (optionsOpen && optionsScreen != null)
        {
            optionsScreen.SetActive(false);
            optionsOpen = false;
        }
        SyncInventoryIcons();
        if (messageBox != null)
        {
            messageBox.SetActive(false);
        }
        inventoryMenu.SetActive(true);
        openBook.SetActive(true);
        closedBook.SetActive(false);
        if (audioPlayer != null && bookOpenSound != null)
        {
            audioPlayer.clip = bookOpenSound;
            audioPlayer.Play();
        }
        SaveScript.theTarget = null;
        SetMiniMapVisible(false);
        if (inventoryScreen != null)
        {
            Transform magicIcons = inventoryScreen.transform.Find("MagicIcons");
            if (magicIcons != null) magicIcons.gameObject.SetActive(BookCollect.magicCollected);
            Transform spellIcons = inventoryScreen.transform.Find("SpellIcons");
            if (spellIcons != null) spellIcons.gameObject.SetActive(BookCollect.spellsCollected);
        }
        OpenInventoryScreen();
        Time.timeScale = 0;
    }

    public void ResetAllSkillCooldowns()
    {
        if (spellCooldownEnd != null)
        {
            for (int i = 0; i < spellCooldownEnd.Length; i++)
            {
                spellCooldownEnd[i] = 0f;
            }
        }
        if (slotCooldownMasks != null)
        {
            for (int i = 0; i < slotCooldownMasks.Length; i++)
            {
                if (slotCooldownMasks[i] != null) slotCooldownMasks[i].fillAmount = 0f;
            }
        }
        if (slotCooldownLabels != null)
        {
            for (int i = 0; i < slotCooldownLabels.Length; i++)
            {
                if (slotCooldownLabels[i] != null) slotCooldownLabels[i].text = "";
            }
        }
    }

    public void AssignCheatDefaultSpells()
    {
        if (UISlots == null || spellIcons == null) return;
        EnsureHotbarCooldownOverlays();
        // Assign ONLY the 4 active spells: Lốc Xoáy (6), Xoáy Lửa (7), Cầu Lửa (8), Siêu Tân Tinh (10) into slots 1-4!
        // Retired spells 9 (Nổ Lửa) and 11 (Sóng Xung Kích) are excluded.
        int[] cheatSpells = new int[] { 6, 7, 8, 10 };
        for (int s = 0; s < cheatSpells.Length && s < UISlots.Length; s++)
        {
            int atk = cheatSpells[s];
            int spellIconIdx = atk - 6;
            if (spellIconIdx < 0 || spellIconIdx >= spellIcons.Length || spellIcons[spellIconIdx] == null) continue;

            // Skip if this spell is already placed on any hotbar slot
            bool alreadyPlaced = false;
            if (magicAttack != null)
            {
                for (int j = 0; j < magicAttack.Length && j < UISlots.Length; j++)
                {
                    if (UISlots[j] != null && UISlots[j].sprite != emptyIcon && magicAttack[j] == atk)
                    {
                        alreadyPlaced = true;
                        break;
                    }
                }
            }
            if (alreadyPlaced) continue;

            // Place in first empty slot 0..3 (leaving slots 5-8 clean for Magic Potions)
            for (int slot = 0; slot < 4 && slot < UISlots.Length; slot++)
            {
                if (UISlots[slot] != null && (UISlots[slot].sprite == null || UISlots[slot].sprite == emptyIcon))
                {
                    AssignHotbarSlot(slot, spellIcons[spellIconIdx], atk);
                    break;
                }
            }
        }
    }

    public int[] ExportHotbarSlots()
    {
        int count = UISlots != null ? UISlots.Length : 8;
        int[] result = new int[count];
        for (int i = 0; i < count; i++)
        {
            result[i] = -1;
            if (UISlots != null && i < UISlots.Length && UISlots[i] != null
                && UISlots[i].sprite != null && UISlots[i].sprite != emptyIcon
                && magicAttack != null && i < magicAttack.Length && magicAttack[i] >= 0)
            {
                result[i] = magicAttack[i];
            }
        }
        return result;
    }

    public void RestoreHotbarSlots(int[] savedAttacks)
    {
        if (UISlots == null) return;
        EnsureHotbarCooldownOverlays();
        for (int i = 0; i < UISlots.Length; i++)
        {
            int atk = (savedAttacks != null && i < savedAttacks.Length) ? savedAttacks[i] : -1;
            if (atk >= 0 && atk < 6 && magicIcons != null && atk < magicIcons.Length && magicIcons[atk] != null)
            {
                AssignHotbarSlot(i, magicIcons[atk], atk);
            }
            else if (atk >= 6 && atk < 12 && spellIcons != null && (atk - 6) < spellIcons.Length && spellIcons[atk - 6] != null)
            {
                AssignHotbarSlot(i, spellIcons[atk - 6], atk);
            }
            else
            {
                ClearHotbarSlot(i);
            }
        }
    }

    private void NormalizeEmptyHotbarSlots()
    {
        if (UISlots == null) return;
        for (int i = 0; i < UISlots.Length; i++)
        {
            if (UISlots[i] == null) continue;
            UISlots[i].preserveAspect = false;
            UISlots[i].rectTransform.localScale = Vector3.one;
            if (UISlots[i].sprite == null || UISlots[i].sprite == emptyIcon)
            {
                ClearHotbarSlot(i);
            }
            else
            {
                UISlots[i].color = Color.white;
            }
        }
    }

    private void AssignHotbarSlot(int index, Sprite iconSprite, int attackIdx)
    {
        if (UISlots == null || index < 0 || index >= UISlots.Length || UISlots[index] == null) return;
        UISlots[index].sprite = iconSprite;
        UISlots[index].color = Color.white;
        UISlots[index].preserveAspect = false;
        UISlots[index].rectTransform.localScale = Vector3.one;
        if (magicAttack != null && index < magicAttack.Length)
        {
            magicAttack[index] = attackIdx;
        }
    }

    private void ClearHotbarSlot(int index)
    {
        if (UISlots == null || index < 0 || index >= UISlots.Length || UISlots[index] == null) return;
        UISlots[index].sprite = emptyIcon;
        // Restore transparent alpha (0) so BGUI.png's native slot frame shows cleanly without double-border overlap!
        UISlots[index].color = new Color(1f, 1f, 1f, 0f);
        UISlots[index].preserveAspect = false;
        UISlots[index].rectTransform.localScale = Vector3.one;
        if (magicAttack != null && index < magicAttack.Length)
        {
            magicAttack[index] = -1;
        }
        if (slotCooldownMasks != null && index < slotCooldownMasks.Length && slotCooldownMasks[index] != null)
        {
            slotCooldownMasks[index].fillAmount = 0f;
        }
        if (slotCooldownLabels != null && index < slotCooldownLabels.Length && slotCooldownLabels[index] != null)
        {
            slotCooldownLabels[index].text = "";
        }
    }

    private void EnsureHotbarCooldownOverlays()
    {
        if (UISlots == null || UISlots.Length == 0) return;
        if (slotCooldownMasks != null && slotCooldownMasks.Length == UISlots.Length) return;

        if (whiteOverlaySprite == null)
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            whiteOverlaySprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }

        Font uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        slotCooldownMasks = new Image[UISlots.Length];
        slotCooldownLabels = new Text[UISlots.Length];

        for (int i = 0; i < UISlots.Length; i++)
        {
            if (UISlots[i] == null) continue;
            Transform slotTr = UISlots[i].transform;

            GameObject maskGo = new GameObject("CooldownMask", typeof(RectTransform), typeof(Image));
            maskGo.transform.SetParent(slotTr, false);
            RectTransform mrt = maskGo.GetComponent<RectTransform>();
            mrt.anchorMin = Vector2.zero;
            mrt.anchorMax = Vector2.one;
            mrt.offsetMin = Vector2.zero;
            mrt.offsetMax = Vector2.zero;

            Image maskImg = maskGo.GetComponent<Image>();
            maskImg.sprite = whiteOverlaySprite;
            maskImg.color = new Color(0.05f, 0.08f, 0.14f, 0.72f);
            maskImg.type = Image.Type.Filled;
            maskImg.fillMethod = Image.FillMethod.Vertical;
            maskImg.fillOrigin = (int)Image.OriginVertical.Bottom;
            maskImg.fillAmount = 0f;
            maskImg.raycastTarget = false;
            slotCooldownMasks[i] = maskImg;

            GameObject txtGo = new GameObject("CooldownText", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(slotTr, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            Text cdTxt = txtGo.GetComponent<Text>();
            cdTxt.font = uiFont;
            cdTxt.fontSize = 20;
            cdTxt.fontStyle = FontStyle.Bold;
            cdTxt.alignment = TextAnchor.MiddleCenter;
            cdTxt.color = new Color32(255, 240, 180, 255);
            cdTxt.raycastTarget = false;
            cdTxt.text = "";
            UnityEngine.UI.Outline cdOut = txtGo.AddComponent<UnityEngine.UI.Outline>();
            cdOut.effectColor = new Color32(0, 0, 0, 240);
            cdOut.effectDistance = new Vector2(1.4f, -1.4f);
            slotCooldownLabels[i] = cdTxt;
        }
    }

    private void UpdateHotbarCooldownOverlays()
    {
        if (UISlots == null || slotCooldownMasks == null) return;
        for (int i = 0; i < UISlots.Length && i < slotCooldownMasks.Length; i++)
        {
            Image mask = slotCooldownMasks[i];
            Text lbl = slotCooldownLabels[i];
            if (mask == null || lbl == null) continue;

            int attackIdx = (magicAttack != null && i < magicAttack.Length) ? magicAttack[i] : -1;
            bool hasSkill = UISlots[i] != null && UISlots[i].sprite != emptyIcon && attackIdx >= 0 && attackIdx < spellCooldownEnd.Length;
            float remaining = hasSkill ? (spellCooldownEnd[attackIdx] - Time.time) : 0f;

            if (remaining > 0.02f)
            {
                float maxCd = Mathf.Max(0.1f, spellCooldownDuration[attackIdx]);
                mask.fillAmount = Mathf.Clamp01(remaining / maxCd);
                lbl.text = remaining >= 1.0f ? Mathf.CeilToInt(remaining).ToString() : remaining.ToString("0.0");
            }
            else
            {
                if (mask.fillAmount > 0f) mask.fillAmount = 0f;
                if (lbl.text.Length > 0) lbl.text = "";
            }
        }
    }

    public void CloseMenu()
    {
        if (potionBook != null && potionBook.activeSelf)
        {
            ClosePotionBook();
        }
        EnsureHotbarCooldownOverlays();
        NormalizeEmptyHotbarSlots();
        inventoryMenu.SetActive(false);
        openBook.SetActive(false);
        closedBook.SetActive(true);
        if (characterDisplay != null)
        {
            characterDisplay.SetActive(false);
        }
        if (deedsScreen != null)
        {
            deedsScreen.SetActive(false);
        }
        if (mapScreen != null)
        {
            mapScreen.SetActive(false);
        }
        if (mapCam != null)
        {
            mapCam.SetActive(false);
        }
        if (optionsScreen != null)
        {
            optionsScreen.SetActive(false);
        }
        optionsOpen = false;
        if (!TalkScript.inShopTalk)
        {
            SetMiniMapVisible(true);
        }
        if (audioPlayer != null && bookOpenSound != null)
        {
            audioPlayer.clip = bookOpenSound;
            audioPlayer.Play();
        }
        Time.timeScale = 1;
    }

    public void SetMiniMapVisible(bool visible)
    {
        if (miniMapView != null) miniMapView.SetActive(visible);
        if (miniMapCompass != null) miniMapCompass.SetActive(visible);
    }

    public string[] ExportActiveDeeds()
    {
        EnsureAllDeedSlots();
        List<string> list = new List<string>();
        if (messages != null)
        {
            for (int i = 0; i < messages.Length; i++)
            {
                if (messages[i] == null) continue;
                string t = messages[i].text != null ? messages[i].text.Trim() : "";
                if (t.Length > 0 && t != "blank") list.Add(t);
            }
        }
        return list.ToArray();
    }

    public string[] ExportCompletedDeeds()
    {
        List<string> list = new List<string>(completedDeeds);
        return list.ToArray();
    }

    public void ImportDeeds(string[] activeDeeds, string[] savedCompleted)
    {
        EnsureAllDeedSlots();
        completedDeeds.Clear();
        if (savedCompleted != null)
        {
            for (int i = 0; i < savedCompleted.Length; i++)
            {
                if (!string.IsNullOrEmpty(savedCompleted[i]))
                {
                    completedDeeds.Add(savedCompleted[i].Trim().ToLowerInvariant());
                }
            }
        }

        if (messages == null) return;
        if (activeDeeds == null)
        {
            ResetDeedsMessages();
            return;
        }
        for (int i = 0; i < messages.Length; i++)
        {
            if (messages[i] == null) continue;
            if (i < activeDeeds.Length && !string.IsNullOrEmpty(activeDeeds[i]) && activeDeeds[i] != "blank")
            {
                messages[i].text = activeDeeds[i];
                messages[i].color = new Color32(255, 255, 255, 255);
            }
            else
            {
                messages[i].text = "blank";
                messages[i].color = new Color32(255, 255, 255, 0);
            }
        }
        RefreshDeedsIfOpen();
    }

    public static bool ConsumeKey()
    {
        if (!key && keyCount <= 0) return false;
        keyCount = Mathf.Max(0, keyCount - 1);
        key = (keyCount > 0);
        if (!key)
        {
            if (instance == null)
            {
                instance = FindObjectOfType<InventoryItems>(true);
            }
            if (instance != null)
            {
                instance.RemoveIcon(8);
            }
        }
        return true;
    }

    public static void ReplaceOrAddDeedGlobal(string prefixToReplace, string newText)
    {
        if (instance == null)
        {
            instance = FindObjectOfType<InventoryItems>(true);
        }
        if (instance != null)
        {
            instance.ReplaceOrAddDeed(prefixToReplace, newText);
        }
    }

    public static void RemoveDeedByPrefixGlobal(string prefixToRemove)
    {
        if (instance == null)
        {
            instance = FindObjectOfType<InventoryItems>(true);
        }
        if (instance != null)
        {
            instance.RemoveDeedByPrefix(prefixToRemove);
        }
    }

    public void ReplaceOrAddDeed(string prefixToReplace, string newText)
    {
        EnsureAllDeedSlots();
        if (messages == null || string.IsNullOrEmpty(newText)) return;
        string trimmed = newText.Trim();
        string lowerPrefix = string.IsNullOrEmpty(prefixToReplace) ? "" : prefixToReplace.Trim().ToLowerInvariant();

        if (lowerPrefix.Length > 0)
        {
            for (int i = 0; i < messages.Length; i++)
            {
                if (messages[i] == null || string.IsNullOrEmpty(messages[i].text)) continue;
                if (messages[i].text.Trim().ToLowerInvariant().StartsWith(lowerPrefix))
                {
                    messages[i].text = trimmed;
                    messages[i].color = new Color32(255, 255, 255, 255);
                    RefreshDeedsIfOpen();
                    return;
                }
            }
        }

        // Not found yet: add into first blank slot
        UpdateMessages(trimmed);
        RefreshDeedsIfOpen();
    }

    public void RemoveDeedByPrefix(string prefixToRemove)
    {
        EnsureAllDeedSlots();
        if (messages == null || string.IsNullOrEmpty(prefixToRemove)) return;
        string lowerPrefix = prefixToRemove.Trim().ToLowerInvariant();

        List<string> remaining = new List<string>();
        for (int i = 0; i < messages.Length; i++)
        {
            if (messages[i] == null) continue;
            string current = messages[i].text != null ? messages[i].text.Trim() : "";
            if (current.Length == 0 || current == "blank") continue;
            if (current.ToLowerInvariant().StartsWith(lowerPrefix)) continue;
            remaining.Add(current);
        }

        for (int i = 0; i < messages.Length; i++)
        {
            if (messages[i] == null) continue;
            if (i < remaining.Count)
            {
                messages[i].text = remaining[i];
                messages[i].color = new Color32(255, 255, 255, 255);
            }
            else
            {
                messages[i].text = "blank";
                messages[i].color = new Color32(255, 255, 255, 0);
            }
        }
        RefreshDeedsIfOpen();
    }

    private void RefreshDeedsIfOpen()
    {
        if (deedsScreen != null && deedsScreen.activeSelf)
        {
            DeedsScript ds = deedsScreen.GetComponent<DeedsScript>();
            if (ds != null) ds.RefreshDeeds();
        }
    }

    public static bool IsDeedCompleted(string deedText)
    {
        if (string.IsNullOrEmpty(deedText)) return false;
        return completedDeeds.Contains(deedText.Trim().ToLowerInvariant());
    }

    public static void CompleteDeedGlobal(string deedText)
    {
        if (string.IsNullOrEmpty(deedText)) return;
        string key = deedText.Trim().ToLowerInvariant();
        if (key.Length == 0) return;

        completedDeeds.Add(key);
        if (instance == null)
        {
            instance = FindObjectOfType<InventoryItems>(true);
        }
        if (instance != null)
        {
            instance.CompleteDeed(deedText);
        }
    }

    private void EnsureAllDeedSlots()
    {
        if (deedsScreen == null) return;
        if (messages != null && messages.Length >= 9) return;

        List<Text> found = new List<Text>();
        for (int i = 1; i <= 9; i++)
        {
            Transform t = deedsScreen.transform.Find("Deed" + i);
            if (t != null)
            {
                Text txt = t.GetComponent<Text>();
                if (txt != null) found.Add(txt);
            }
        }
        if (found.Count > 0)
        {
            messages = found.ToArray();
            DeedsScript ds = deedsScreen.GetComponent<DeedsScript>();
            if (ds != null)
            {
                ds.deeds = messages;
            }
        }
    }

    public void ResetDeedsMessages()
    {
        EnsureAllDeedSlots();
        if (messages == null) return;
        bool includesStarters = messages.Length >= 9;
        for (int i = 0; i < messages.Length; i++)
        {
            if (messages[i] == null) continue;
            if (includesStarters && i < StarterDeeds.Length)
            {
                messages[i].text = StarterDeeds[i];
                messages[i].color = new Color32(255, 255, 255, 255);
            }
            else
            {
                messages[i].text = "blank";
                messages[i].color = new Color32(255, 255, 255, 0);
            }
        }
    }

    public void CompleteDeed(string deedText)
    {
        EnsureAllDeedSlots();
        if (string.IsNullOrEmpty(deedText)) return;
        string key = deedText.Trim().ToLowerInvariant();
        if (key.Length == 0) return;
        completedDeeds.Add(key);

        if (messages == null || messages.Length == 0) return;

        // Collect all remaining non-blank, non-completed deeds and compact them upward cleanly
        List<string> remaining = new List<string>();
        for (int i = 0; i < messages.Length; i++)
        {
            if (messages[i] == null) continue;
            string current = messages[i].text != null ? messages[i].text.Trim() : "";
            if (current.Length == 0 || current == "blank") continue;
            if (current.ToLowerInvariant() == key || completedDeeds.Contains(current.ToLowerInvariant())) continue;
            remaining.Add(current);
        }

        for (int i = 0; i < messages.Length; i++)
        {
            if (messages[i] == null) continue;
            if (i < remaining.Count)
            {
                messages[i].text = remaining[i];
                messages[i].color = new Color32(255, 255, 255, 255);
            }
            else
            {
                messages[i].text = "blank";
                messages[i].color = new Color32(255, 255, 255, 0);
            }
        }

        if (deedsScreen != null && deedsScreen.activeSelf)
        {
            DeedsScript ds = deedsScreen.GetComponent<DeedsScript>();
            if (ds != null) ds.RefreshDeeds();
        }
    }

    public void UpdateMessages(string message)
    {
        EnsureAllDeedSlots();
        if (messages == null || string.IsNullOrEmpty(message)) return;
        string trimmed = message.Trim();
        string key = trimmed.ToLowerInvariant();
        if (trimmed.Length == 0 || key == "blank" || key == "not much going on around here" || key == "hiện quanh đây chưa có tin tức gì mới.")
        {
            return;
        }

        // Skip if already completed before talking to the NPC
        if (completedDeeds.Contains(key))
        {
            return;
        }

        // Duplicate guard: skip if this deed is already recorded
        for (int i = 0; i < messages.Length; i++)
        {
            if (messages[i] != null && messages[i].text != null && messages[i].text.Trim().ToLowerInvariant() == key)
            {
                return;
            }
        }

        // Write into the first blank slot
        for (int i = 0; i < messages.Length; i++)
        {
            if (messages[i] != null && (string.IsNullOrEmpty(messages[i].text) || messages[i].text == "blank"))
            {
                messages[i].text = trimmed;
                messages[i].color = new Color32(255, 255, 255, 255);
                return;
            }
        }
    }

    public void OpenInventoryScreen()
    {
        if (statsScreen != null) statsScreen.SetActive(false);
        if (deedsScreen != null) deedsScreen.SetActive(false);
        if (mapScreen != null) mapScreen.SetActive(false);
        if (mapCam != null) mapCam.SetActive(false);
        if (characterDisplay != null) characterDisplay.SetActive(false);
        if (inventoryScreen != null) inventoryScreen.SetActive(true);
    }

    public void OpenDeedsScreen()
    {
        if (potionBook != null && potionBook.activeSelf)
        {
            ClosePotionBook();
        }
        if (inventoryScreen != null) inventoryScreen.SetActive(false);
        if (statsScreen != null) statsScreen.SetActive(false);
        if (mapScreen != null) mapScreen.SetActive(false);
        if (mapCam != null) mapCam.SetActive(false);
        if (characterDisplay != null) characterDisplay.SetActive(false);
        if (deedsScreen != null)
        {
            deedsScreen.SetActive(true);
            DeedsScript ds = deedsScreen.GetComponent<DeedsScript>();
            if (ds != null)
            {
                ds.canUpdate = true;
                ds.RefreshDeeds();
            }
        }
    }

    public void OpenMapScreen()
    {
        if (potionBook != null && potionBook.activeSelf)
        {
            ClosePotionBook();
        }
        if (inventoryScreen != null) inventoryScreen.SetActive(false);
        if (statsScreen != null) statsScreen.SetActive(false);
        if (deedsScreen != null) deedsScreen.SetActive(false);
        if (characterDisplay != null) characterDisplay.SetActive(false);
        if (mapScreen != null) mapScreen.SetActive(true);
        if (mapCam != null) mapCam.SetActive(true);
    }

    public void OpenStatsScreen()
    {
        if (potionBook != null && potionBook.activeSelf)
        {
            ClosePotionBook();
        }
        if (inventoryScreen != null) inventoryScreen.SetActive(false);
        if (deedsScreen != null) deedsScreen.SetActive(false);
        if (mapScreen != null) mapScreen.SetActive(false);
        if (mapCam != null) mapCam.SetActive(false);
        if (statsScreen != null)
        {
            statsScreen.SetActive(true);
            StatsUpdate su = statsScreen.GetComponent<StatsUpdate>();
            if (su != null)
            {
                su.updateWeapons = true;
                su.UpdateWeaponButtons();
            }
        }
        if (characterDisplay != null)
        {
            characterDisplay.SetActive(true);
            PlayerDisplay pd = characterDisplay.GetComponent<PlayerDisplay>();
            if (pd != null)
            {
                pd.ChangeDisplay();
            }
        }
    }

    public void OpenPotionBook()
    {
        if (potionBook != null)
        {
            potionBook.SetActive(true);
        }
    }

    public void ClosePotionBook()
    {
        if (theCanvas != null)
        {
            CreatePotion cp = theCanvas.GetComponent<CreatePotion>();
            if (cp != null)
            {
                cp.ResetRecipeSelection(true);
            }
        }
        if (potionBook != null)
        {
            potionBook.SetActive(false);
        }
        if (inventoryScreen != null)
        {
            inventoryScreen.SetActive(true);
        }
        if (statsScreen != null)
        {
            statsScreen.SetActive(false);
        }
        if (deedsScreen != null)
        {
            deedsScreen.SetActive(false);
        }
        if (mapScreen != null)
        {
            mapScreen.SetActive(false);
        }
        if (mapCam != null)
        {
            mapCam.SetActive(false);
        }
        if (optionsScreen != null)
        {
            optionsScreen.SetActive(false);
        }
        optionsOpen = false;
        if (characterDisplay != null)
        {
            characterDisplay.SetActive(false);
        }
    }

    IEnumerator Reset()
    {
        yield return new WaitForSecondsRealtime(0.1f);
        iconUpdate = false;
        max = emptySlots.Length;
    }
}
