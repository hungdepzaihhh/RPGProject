using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveScript : MonoBehaviour
{
    public static int pchar = 0;
    public static string pname = "player";
    public static GameObject spawnPoint;
    public static GameObject theTarget;
    public static float manaAmt = 1.0f;
    public static float staminaAmt = 1.0f;
    private static float staminaRegenResumeTime = 0f;

    public static void ConsumeStamina(float amount, float regenDelay = 0.60f)
    {
        staminaAmt = Mathf.Max(0f, staminaAmt - Mathf.Max(0f, amount));
        staminaRegenResumeTime = Mathf.Max(staminaRegenResumeTime, Time.time + regenDelay);
    }
    public static bool invisible = false;
    public static bool invulnerable = false; // Now grants 40% damage reduction (Giáp Phép)
    public static bool strengthBuffActive = false; // Grants +30% damage from ALL sources
    public static bool isDodgeRolling = false;
    public static bool godMode = false; // Cheat Mode toggle: 100% immune to all enemy/boss damage

    public static bool IsPlayerInvulnerable()
    {
        // Dodge Roll I-Frames or Cheat God Mode grant 100% immunity; Invulnerability Potion reduces damage by 40%
        return isDodgeRolling || godMode;
    }

    public static float ApplyIncomingDamageReduction(float rawDamage, float minFloor = 0.005f)
    {
        float armorRed = armor >= 2 ? 0.45f : (armor == 1 ? 0.25f : 0f);
        float shieldRed = invulnerable ? 0.40f : 0f;
        float finalMult = (1f - armorRed) * (1f - shieldRed);
        return Mathf.Max(minFloor, rawDamage * finalMult);
    }

    public static float GetDamageMultiplier()
    {
        return strengthBuffActive ? 1.30f : 1.0f;
    }

    public static int ScalePlayerDamage(int rawDamage)
    {
        return Mathf.Max(1, Mathf.RoundToInt(rawDamage * GetDamageMultiplier()));
    }
    public static float strengthAmt = 0.1f;
    public static float manaPowerAmt = 0.1f;
    public static float staminaPowerAmt = 0.1f;
    public static int killAmt = 0;
    public static int enemiesOnScreen = 0;
    public static int aggroEnemies = 0;
    public static float playerLevel = 0.1f;
    public static int weaponIncrease = 0;
    public static int strengthIncrease = 0;
    public static float playerHealth = 1.0f;
    public static int weaponChoice = 0;
    public static bool weaponChange = true;
    public static bool carryingWeapon = true;
    public static bool hasAetherBlade = false;
    public static int armor = 0;
    public static float armorValue = 0f;
    public static bool changeArmor = false;

    public static bool saving = false;
    public static bool continueData = false;
    public static bool newGame = false;
    public static bool showPrologueOnStart = false;
    public static bool isContinuing = false;
    public static bool hasSavedPosition = false;
    public static Vector3 savedPlayerPos = Vector3.zero;

    // Serializable JSON save data fields (Videos 229, 233, 238, 239)
    public int pcharS;
    public string pnameS;
    public float strengthAmtS;
    public float manaPowerAmtS;
    public float staminaPowerAmtS;
    public int killAmtS;
    public int weaponChoiceS;
    public bool carryingWeaponS;
    public int armorS;
    public float playerLevelS;
    public int weaponIncreaseS;
    public float playerHealthS;
    public int strengthIncreaseS;
    public float armorValueS;
    public int goldS;
    public bool keyS;
    public int keyCountS;
    public int redMushroomsS;
    public int purpleMushroomsS;
    public int brownMushroomsS;
    public int blueFlowersS;
    public int redFlowersS;
    public int rootsS;
    public int leafDewS;
    public int dragonEggS;
    public int redPotionS;
    public int bluePotionS;
    public int greenPotionS;
    public int purplePotionS;
    public int breadS;
    public int cheeseS;
    public int meatS;
    public int aetherCoreS;
    public bool aetherQuestAcceptedS;
    public bool spiderCoreCollectedS;
    public bool aetherBladeForgedS;
    public bool arenaSealBrokenS;
    public bool dragonDefeatedS;
    public bool magicCollectedS;
    public bool spellsCollectedS;
    public bool spellsQuestAcceptedS;
    public int spellsQuestKillsS;
    public bool spellsBookUnlockedS;
    public bool magicQuestAcceptedS;
    public int magicQuestKillsS;
    public bool magicBookUnlockedS;
    public bool[] weaponS = new bool[6];
    public int[] objectTypeS = new int[16];
    public int[] magicSlotTypesS = new int[6];
    public int[] hotbarAttackS = new int[8];
    public bool hasHotbarDataS = false;
    public bool hasSavedPositionS;
    public float playerPosX;
    public float playerPosY;
    public float playerPosZ;
    public string[] activeDeedsS;
    public string[] completedDeedsS;

    private int checkAmt = 5;
    private bool checkForLoad = false;
    private GameObject inventoryObj;
    private static SaveScript instance;

    public static string GetSaveFilePath()
    {
        return Path.Combine(Application.persistentDataPath, "save.dat");
    }

    public static bool HasSaveFile()
    {
        return File.Exists(GetSaveFilePath());
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (continueData)
        {
            LoadFromFileInternal();
        }
        else if (newGame)
        {
            ResetProgressionForNewPlay();
        }
    }

    public static void StartNewGameReset()
    {
        isContinuing = false;
        continueData = false;
        newGame = true;
        showPrologueOnStart = true;
        StoryPrologueUI.ResetForNewGame();
        hasSavedPosition = false;
        savedPlayerPos = Vector3.zero;
        if (instance != null)
        {
            instance.checkForLoad = false;
        }
        ResetProgressionForNewPlay();
    }

    public static void ResetProgressionForNewPlay()
    {
        pname = string.IsNullOrWhiteSpace(pname) ? "player" : pname;
        playerHealth = 1.0f;
        manaAmt = 1.0f;
        staminaAmt = 1.0f;
        invisible = false;
        invulnerable = false;
        strengthBuffActive = false;
        isDodgeRolling = false;
        godMode = false;
        strengthIncrease = 0;
        killAmt = 0;
        enemiesOnScreen = 0;
        aggroEnemies = 0;
        playerLevel = 0.1f;
        strengthAmt = 0.1f;
        manaPowerAmt = 0.1f;
        staminaPowerAmt = 0.1f;
        weaponIncrease = 0;
        armor = 0;
        armorValue = 0f;
        changeArmor = false;
        weaponChoice = 0;
        weaponChange = true;
        carryingWeapon = true;
        hasAetherBlade = false;
        ParticleMover.ResetBuffCounters();
        if (instance != null)
        {
            instance.checkAmt = 5;
        }
    }

    public static void SaveNow()
    {
        if (instance == null)
        {
            instance = FindObjectOfType<SaveScript>(true);
        }
        if (instance != null)
        {
            instance.SaveToFileInternal();
        }
        else
        {
            saving = true;
        }
    }

    public static bool LoadFromFileEarly()
    {
        if (!HasSaveFile()) return false;
        if (instance == null)
        {
            instance = FindObjectOfType<SaveScript>(true);
        }
        if (instance == null)
        {
            GameObject go = new GameObject("SaveObject");
            instance = go.AddComponent<SaveScript>();
        }
        return instance.LoadFromFileInternal();
    }

    public static void ApplyLoadedDataToScene(InventoryItems inv)
    {
        if (instance == null)
        {
            instance = FindObjectOfType<SaveScript>(true);
        }
        if (instance != null && inv != null)
        {
            instance.ApplyLoadedDataInternal(inv);
        }
    }

    private void SaveToFileInternal()
    {
        saving = false;
        if (inventoryObj == null)
        {
            inventoryObj = GameObject.Find("InventoryCanvas");
        }

        pcharS = pchar;
        pnameS = pname;
        strengthAmtS = strengthAmt;
        manaPowerAmtS = manaPowerAmt;
        staminaPowerAmtS = staminaPowerAmt;
        killAmtS = killAmt;
        weaponChoiceS = weaponChoice;
        carryingWeaponS = carryingWeapon;
        armorS = armor;
        playerLevelS = playerLevel;
        weaponIncreaseS = weaponIncrease;
        playerHealthS = Mathf.Max(0.1f, playerHealth);
        strengthIncreaseS = 0; // Do not permanently bake temporary strength potion buff into save
        armorValueS = armorValue;
        goldS = InventoryItems.gold;
        keyS = InventoryItems.key;
        keyCountS = InventoryItems.keyCount;
        redMushroomsS = InventoryItems.redMushrooms;
        purpleMushroomsS = InventoryItems.purpleMushrooms;
        brownMushroomsS = InventoryItems.brownMushrooms;
        blueFlowersS = InventoryItems.blueFlowers;
        redFlowersS = InventoryItems.redFlowers;
        rootsS = InventoryItems.roots;
        leafDewS = InventoryItems.leafDew;
        dragonEggS = InventoryItems.dragonEgg;
        redPotionS = InventoryItems.redPotion;
        bluePotionS = InventoryItems.bluePotion;
        greenPotionS = InventoryItems.greenPotion;
        purplePotionS = InventoryItems.purplePotion;
        breadS = InventoryItems.bread;
        cheeseS = InventoryItems.cheese;
        meatS = InventoryItems.meat;
        aetherCoreS = InventoryItems.aetherCore;
        aetherQuestAcceptedS = AetherQuestManager.aetherQuestAccepted;
        spiderCoreCollectedS = AetherQuestManager.spiderCoreCollected;
        aetherBladeForgedS = AetherQuestManager.aetherBladeForged;
        arenaSealBrokenS = AetherQuestManager.arenaSealBroken;
        dragonDefeatedS = AetherQuestManager.dragonDefeated;
        magicCollectedS = BookCollect.magicCollected;
        spellsCollectedS = BookCollect.spellsCollected;
        spellsQuestAcceptedS = BookCollect.spellsQuestAccepted;
        spellsQuestKillsS = BookCollect.spellsQuestKills;
        spellsBookUnlockedS = BookCollect.spellsBookUnlocked;
        magicQuestAcceptedS = BookCollect.magicQuestAccepted;
        magicQuestKillsS = BookCollect.magicQuestKills;
        magicBookUnlockedS = BookCollect.magicBookUnlocked;

        if (weaponS == null || weaponS.Length != 6) weaponS = new bool[6];
        if (objectTypeS == null || objectTypeS.Length != 16) objectTypeS = new int[16];
        if (magicSlotTypesS == null || magicSlotTypesS.Length != 6) magicSlotTypesS = new int[6];
        if (hotbarAttackS == null || hotbarAttackS.Length != 8) hotbarAttackS = new int[8];
        for (int i = 0; i < 6; i++) magicSlotTypesS[i] = 0;
        for (int i = 0; i < 8; i++) hotbarAttackS[i] = -1;
        hasHotbarDataS = true;

        if (inventoryObj != null)
        {
            InventoryItems inv = inventoryObj.GetComponent<InventoryItems>();
            if (inv != null)
            {
                if (inv.weapons != null)
                {
                    for (int i = 0; i < 6 && i < inv.weapons.Length; i++)
                    {
                        weaponS[i] = inv.weapons[i];
                    }
                }
                if (inv.emptySlots != null)
                {
                    for (int i = 0; i < 16 && i < inv.emptySlots.Length; i++)
                    {
                        HintMessage hm = inv.emptySlots[i] != null ? inv.emptySlots[i].GetComponent<HintMessage>() : null;
                        objectTypeS[i] = hm != null ? hm.objectType : 0;
                    }
                }

                // Save all 6 crafted Magic Potion slots (CreatePotion.emptySlots)
                CreatePotion cp = inv.theCanvas != null ? inv.theCanvas.GetComponent<CreatePotion>() : null;
                if (cp == null) cp = FindObjectOfType<CreatePotion>(true);
                if (cp != null && cp.emptySlots != null)
                {
                    for (int i = 0; i < 6 && i < cp.emptySlots.Length; i++)
                    {
                        if (cp.emptySlots[i] == null) continue;
                        HintMessage hm = cp.emptySlots[i].GetComponent<HintMessage>();
                        int mType = (hm != null && hm.objectType >= 20) ? hm.objectType : 0;
                        // Fallback: resolve by sprite match if HintMessage wasn't set
                        if (mType == 0 && cp.icons != null && cp.emptySlots[i].sprite != null && cp.emptySlots[i].sprite != cp.emptyIcon)
                        {
                            for (int k = 0; k < cp.icons.Length; k++)
                            {
                                if (cp.emptySlots[i].sprite == cp.icons[k])
                                {
                                    mType = k + 20;
                                    break;
                                }
                            }
                        }
                        magicSlotTypesS[i] = mType;
                    }
                }

                // Save all 8 Hotbar slots (UISlots 1-8: Spells + Crafted Potions)
                int[] exportedHotbar = inv.ExportHotbarSlots();
                for (int i = 0; i < 8 && i < exportedHotbar.Length; i++)
                {
                    hotbarAttackS[i] = exportedHotbar[i];
                }

                activeDeedsS = inv.ExportActiveDeeds();
                completedDeedsS = inv.ExportCompletedDeeds();
            }
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            hasSavedPositionS = true;
            playerPosX = playerObj.transform.position.x;
            playerPosY = playerObj.transform.position.y;
            playerPosZ = playerObj.transform.position.z;
            hasSavedPosition = true;
            savedPlayerPos = playerObj.transform.position;
        }

        string saveData = JsonUtility.ToJson(this, true);
        string fileLocation = GetSaveFilePath();
        using (StreamWriter writer = new StreamWriter(fileLocation, false))
        {
            writer.Write(saveData);
        }
        Debug.Log("[SaveScript] Saved game data to: " + fileLocation);
    }

    private bool LoadFromFileInternal()
    {
        string fileLocation = GetSaveFilePath();
        if (!File.Exists(fileLocation))
        {
            Debug.LogWarning("[SaveScript] No save file found at: " + fileLocation);
            return false;
        }

        string saveData;
        using (StreamReader reader = new StreamReader(fileLocation))
        {
            saveData = reader.ReadToEnd();
        }

        JsonUtility.FromJsonOverwrite(saveData, this);

        pchar = Mathf.Clamp(pcharS, 0, 5);
        pname = string.IsNullOrEmpty(pnameS) ? "player" : pnameS;
        playerHealth = Mathf.Clamp(playerHealthS > 0.01f ? playerHealthS : 1.0f, 0.05f, 1.0f);
        manaAmt = 1.0f;
        staminaAmt = 1.0f;
        invisible = false;
        invulnerable = false;
        strengthBuffActive = false;
        isDodgeRolling = false;
        godMode = false;
        strengthAmt = Mathf.Max(0.1f, strengthAmtS);
        manaPowerAmt = Mathf.Max(0.1f, manaPowerAmtS);
        staminaPowerAmt = Mathf.Max(0.1f, staminaPowerAmtS);
        killAmt = Mathf.Max(0, killAmtS);
        checkAmt = ((killAmt / 10) + 1) * 10;
        if (killAmt < 5) checkAmt = 5;
        weaponChoice = Mathf.Clamp(weaponChoiceS, 0, 5);
        carryingWeapon = carryingWeaponS;
        armor = Mathf.Clamp(armorS, 0, 2);
        playerLevel = Mathf.Max(0.1f, playerLevelS);
        weaponIncrease = Mathf.Max(0, weaponIncreaseS);
        strengthIncrease = 0;
        armorValue = armor >= 2 ? 0.45f : (armor == 1 ? 0.25f : 0f);
        enemiesOnScreen = 0;
        aggroEnemies = 0;
        ParticleMover.ResetBuffCounters();

        hasSavedPosition = hasSavedPositionS;
        savedPlayerPos = new Vector3(playerPosX, playerPosY, playerPosZ);

        continueData = false;
        newGame = false;
        showPrologueOnStart = false;
        isContinuing = true;
        checkForLoad = true;
        return true;
    }

    private void ApplyLoadedDataInternal(InventoryItems inv)
    {
        InventoryItems.gold = goldS;
        InventoryItems.key = keyS;
        InventoryItems.keyCount = keyCountS > 0 ? keyCountS : (keyS ? 1 : 0);
        InventoryItems.redMushrooms = redMushroomsS;
        InventoryItems.purpleMushrooms = purpleMushroomsS;
        InventoryItems.brownMushrooms = brownMushroomsS;
        InventoryItems.blueFlowers = blueFlowersS;
        InventoryItems.redFlowers = redFlowersS;
        InventoryItems.roots = rootsS;
        InventoryItems.leafDew = leafDewS;
        InventoryItems.dragonEgg = dragonEggS;
        InventoryItems.redPotion = redPotionS;
        InventoryItems.bluePotion = bluePotionS;
        InventoryItems.greenPotion = greenPotionS;
        InventoryItems.purplePotion = purplePotionS;
        InventoryItems.bread = breadS;
        InventoryItems.cheese = cheeseS;
        InventoryItems.meat = meatS;
        InventoryItems.aetherCore = aetherCoreS;

        AetherQuestManager.aetherQuestAccepted = aetherQuestAcceptedS;
        AetherQuestManager.spiderCoreCollected = spiderCoreCollectedS;
        AetherQuestManager.aetherBladeForged = aetherBladeForgedS;
        AetherQuestManager.arenaSealBroken = arenaSealBrokenS;
        AetherQuestManager.dragonDefeated = dragonDefeatedS;

        BookCollect.magicCollected = magicCollectedS;
        BookCollect.spellsCollected = spellsCollectedS;
        BookCollect.spellsQuestAccepted = spellsQuestAcceptedS;
        BookCollect.spellsQuestKills = spellsQuestKillsS;
        BookCollect.spellsBookUnlocked = spellsBookUnlockedS;
        BookCollect.magicQuestAccepted = magicQuestAcceptedS;
        BookCollect.magicQuestKills = magicQuestKillsS;
        BookCollect.magicBookUnlocked = magicBookUnlockedS;
        BookCollect.SyncBookUIsAfterLoad(inv);

        if (inv.weapons == null || inv.weapons.Length < 6) inv.weapons = new bool[6];
        for (int i = 0; i < 6; i++)
        {
            inv.weapons[i] = (weaponS != null && i < weaponS.Length) ? weaponS[i] : (i == 0);
        }
        // Always ensure starter weapon 0 is owned; sync Aether Blade ownership flag
        inv.weapons[0] = true;
        hasAetherBlade = aetherBladeForgedS || inv.weapons[AetherQuestManager.AetherBladeWeaponIndex];
        AetherQuestManager.aetherBladeForged = hasAetherBlade;
        inv.weapons[AetherQuestManager.AetherBladeWeaponIndex] = hasAetherBlade;
        ArenaGateController.RefreshAllGates();

        if (inv.emptySlots != null && inv.icons != null)
        {
            for (int i = 0; i < inv.emptySlots.Length; i++)
            {
                if (inv.emptySlots[i] == null) continue;
                int objType = (objectTypeS != null && i < objectTypeS.Length) ? objectTypeS[i] : 0;
                if (objType < 0 || objType >= inv.icons.Length) objType = 0;

                inv.emptySlots[i].sprite = (objType == 0 && inv.emptyIcon != null) ? inv.emptyIcon : inv.icons[objType];
                HintMessage hm = inv.emptySlots[i].GetComponent<HintMessage>();
                if (hm != null) hm.objectType = objType;
            }
        }
        inv.SyncInventoryIcons();

        // Restore all 6 crafted Magic Potion slots (CreatePotion.emptySlots)
        CreatePotion cpLoad = inv.theCanvas != null ? inv.theCanvas.GetComponent<CreatePotion>() : null;
        if (cpLoad == null) cpLoad = FindObjectOfType<CreatePotion>(true);
        if (cpLoad != null && cpLoad.emptySlots != null && cpLoad.icons != null)
        {
            for (int i = 0; i < cpLoad.emptySlots.Length; i++)
            {
                if (cpLoad.emptySlots[i] == null) continue;
                int mType = (magicSlotTypesS != null && i < magicSlotTypesS.Length) ? magicSlotTypesS[i] : 0;
                int potionIdx = mType - 20;
                HintMessage hm = cpLoad.emptySlots[i].GetComponent<HintMessage>();
                if (mType >= 20 && potionIdx >= 0 && potionIdx < cpLoad.icons.Length && cpLoad.icons[potionIdx] != null)
                {
                    cpLoad.emptySlots[i].sprite = cpLoad.icons[potionIdx];
                    cpLoad.emptySlots[i].color = Color.white;
                    if (hm != null)
                    {
                        hm.objectType = mType;
                        hm.RefreshSkillLabel(true);
                    }
                }
                else
                {
                    cpLoad.emptySlots[i].sprite = cpLoad.emptyIcon;
                    if (hm != null)
                    {
                        hm.objectType = 0;
                        hm.RefreshSkillLabel(true);
                    }
                }
            }
        }

        // Restore all 8 Hotbar skill/potion slots (UISlots 1-8)
        if (hasHotbarDataS && hotbarAttackS != null)
        {
            inv.RestoreHotbarSlots(hotbarAttackS);
        }

        inv.ImportDeeds(activeDeedsS, completedDeedsS);

        if (inv.statsScreen != null)
        {
            StatsUpdate su = inv.statsScreen.GetComponent<StatsUpdate>();
            if (su != null)
            {
                su.SyncBlacksmithGenderItems();
                su.UpdateWeaponButtons();
                su.RefreshStats();
            }
        }

        if (carryingWeapon)
        {
            weaponChange = true;
        }
        changeArmor = true;

        checkForLoad = false;
        isContinuing = false;
        Debug.Log("[SaveScript] Applied loaded save data to Terrain1 (Player='" + pname + "', Gold=" + InventoryItems.gold + ", Kills=" + killAmt + ").");
    }

    // Update is called once per frame
    void Update()
    {
        // Slow tactical Mana regeneration (~2%/s) so Mana management & Mana Cheese matter!
        if (manaAmt < 1.0f)
        {
            manaAmt += (0.018f + manaPowerAmt * 0.004f) * Time.deltaTime;
            if (manaAmt > 1.0f) manaAmt = 1.0f;
        }
        if (manaAmt <= 0f) manaAmt = 0f;

        // Dynamic Stamina regeneration with brief post-spend delay so 50% Aether Slash & Roll costs are cleanly felt!
        if (staminaAmt < 1.0f && Time.time >= staminaRegenResumeTime)
        {
            staminaAmt += (staminaPowerAmt * 0.2125f + 0.187f) * Time.deltaTime;
            if (staminaAmt > 1.0f) staminaAmt = 1.0f;
        }
        if (staminaAmt <= 0f) staminaAmt = 0f;

        // Player Level & Weapon Power scaling by Kill threshold (Videos 188-189, 206)
        if (killAmt >= checkAmt)
        {
            bool leveledUp = playerLevel < 0.999f;
            playerLevel = Mathf.Min(1.0f, playerLevel + 0.1f);
            checkAmt = killAmt + 10;
            strengthAmt = playerLevel;
            manaPowerAmt = playerLevel;
            staminaPowerAmt = playerLevel;
            weaponIncrease = Convert.ToInt32(strengthAmt * 90f);
            if (leveledUp)
            {
                CombatJuiceManager.TriggerLevelUpEffect();
            }
        }

        // Armor damage reduction tiers: 0% (none), 25% (Light Armor), 45% (Heavy Armor)
        if (armor == 0) armorValue = 0f;
        else if (armor == 1) armorValue = 0.25f;
        else if (armor >= 2) armorValue = 0.45f;

        if (saving)
        {
            SaveToFileInternal();
        }

        // Fallback load application if Terrain1 loaded via continueData
        if (checkForLoad && SceneManager.GetActiveScene().name == "Terrain1")
        {
            if (inventoryObj == null) inventoryObj = GameObject.Find("InventoryCanvas");
            if (inventoryObj != null)
            {
                InventoryItems inv = inventoryObj.GetComponent<InventoryItems>();
                if (inv != null) ApplyLoadedDataInternal(inv);
            }
        }
    }
}
