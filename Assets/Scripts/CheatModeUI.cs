using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Self-initializing runtime Cheat Mode UI (Top-Left toggle button + F9 hotkey).
/// Works identically in both Unity Editor Play Mode and exported AetherBlade.exe builds.
/// </summary>
public class CheatModeUI : MonoBehaviour
{
    private static CheatModeUI instance;

    private Canvas rootCanvas;
    private GameObject toggleButtonObj;
    private GameObject panelObj;
    private Text godModeBtnText;
    private Image godModeBtnImg;
    private Text statusText;
    private float statusClearTime = 0f;
    private Font resolvedFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        GameObject go = new GameObject("CheatModeUI_Controller");
        instance = go.AddComponent<CheatModeUI>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void Start()
    {
        RefreshForScene(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshForScene(scene.name);
    }

    private void RefreshForScene(string sceneName)
    {
        bool isGameplayScene = string.Equals(sceneName, "Terrain1", StringComparison.OrdinalIgnoreCase);
        if (!isGameplayScene)
        {
            if (rootCanvas != null) rootCanvas.gameObject.SetActive(false);
            return;
        }

        if (rootCanvas == null)
        {
            resolvedFont = ResolveVietnameseFont();
            BuildCheatUI();
        }
        else
        {
            rootCanvas.gameObject.SetActive(true);
            if (resolvedFont == null)
            {
                resolvedFont = ResolveVietnameseFont();
                ApplyFontRecursively(rootCanvas.transform, resolvedFont);
            }
        }

        if (panelObj != null) panelObj.SetActive(false);
        RefreshGodModeVisual();
    }

    private void Update()
    {
        if (rootCanvas == null || !rootCanvas.gameObject.activeSelf) return;

        if (Input.GetKeyDown(KeyCode.F9))
        {
            TogglePanel();
        }

        if (statusText != null && statusClearTime > 0f && Time.unscaledTime >= statusClearTime)
        {
            statusText.text = "";
            statusClearTime = 0f;
        }
    }

    private Font ResolveVietnameseFont()
    {
        CombatJuiceManager juice = FindObjectOfType<CombatJuiceManager>(true);
        if (juice != null && juice.popupFont != null)
        {
            return juice.popupFont;
        }

        Text[] allTexts = FindObjectsOfType<Text>(true);
        for (int i = 0; i < allTexts.Length; i++)
        {
            if (allTexts[i] != null && allTexts[i].font != null)
            {
                string fn = allTexts[i].font.name.ToLowerInvariant();
                if (fn.Contains("philosopher"))
                {
                    return allTexts[i].font;
                }
            }
        }

        return Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    private void ApplyFontRecursively(Transform root, Font font)
    {
        if (root == null || font == null) return;
        Text[] texts = root.GetComponentsInChildren<Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null) texts[i].font = font;
        }
    }

    private void BuildCheatUI()
    {
        GameObject canvasGo = new GameObject("CheatModeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);

        rootCanvas = canvasGo.GetComponent<Canvas>();
        rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        rootCanvas.sortingOrder = 150;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 1. Sleek Top-Left Toggle Button ("CHEAT (F9)") — hidden by default; use F9 hotkey to toggle panel.
        toggleButtonObj = CreateStyledButton(
            canvasGo.transform,
            "CheatToggleButton",
            "CHEAT (F9)",
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(88f, -30f),
            new Vector2(146f, 38f),
            new Color32(42, 30, 22, 220),
            new Color32(90, 62, 34, 245),
            new Color32(255, 224, 132, 255),
            19,
            TogglePanel);
        toggleButtonObj.SetActive(false);

        // 2. Floating Cheat Panel (Top-Left, toggled via F9)
        panelObj = new GameObject("CheatPanel", typeof(RectTransform), typeof(Image));
        panelObj.transform.SetParent(canvasGo.transform, false);

        RectTransform panelRt = panelObj.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 1f);
        panelRt.anchorMax = new Vector2(0f, 1f);
        panelRt.pivot = new Vector2(0f, 1f);
        panelRt.anchoredPosition = new Vector2(15f, -15f);
        panelRt.sizeDelta = new Vector2(410f, 595f);

        Image panelBg = panelObj.GetComponent<Image>();
        panelBg.color = new Color32(26, 20, 16, 238);

        UnityEngine.UI.Outline panelBorder = panelObj.AddComponent<UnityEngine.UI.Outline>();
        panelBorder.effectColor = new Color32(204, 162, 82, 230);
        panelBorder.effectDistance = new Vector2(2f, -2f);

        // Header Title
        CreateLabel(panelObj.transform, "HeaderLabel", "CHẾ ĐỘ CHEAT", 26,
            new Color32(255, 228, 138, 255), TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(175f, -30f), new Vector2(310f, 40f));

        // Close Button (X)
        CreateStyledButton(panelObj.transform, "CloseCheatBtn", "X",
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(36f, 36f),
            new Color32(125, 38, 30, 235), new Color32(168, 52, 42, 255), new Color32(255, 236, 214, 255), 18,
            TogglePanel);

        float y = -76f;
        float step = 50f;
        Vector2 btnSize = new Vector2(374f, 42f);

        CreatePanelActionButton(panelObj.transform, "BtnGold", "+5.000 Vàng", y, btnSize,
            new Color32(118, 84, 28, 240), new Color32(156, 114, 38, 255), CheatAddGold);
        y -= step;

        CreatePanelActionButton(panelObj.transform, "BtnAllItems", "+5 Tất Cả Nguyên Liệu & Chìa Khóa", y, btnSize,
            new Color32(58, 86, 52, 240), new Color32(78, 116, 70, 255), CheatAddAllItems);
        y -= step;

        CreatePanelActionButton(panelObj.transform, "BtnBooksSpells", "Mở Khóa 2 Sách Phép & Tất Cả Phép", y, btnSize,
            new Color32(52, 74, 128, 240), new Color32(70, 102, 168, 255), CheatUnlockBooksAndSpells);
        y -= step;

        CreatePanelActionButton(panelObj.transform, "BtnMagicPotions", "Chế Tạo Nhanh 6 Thuốc Phép", y, btnSize,
            new Color32(102, 52, 126, 240), new Color32(138, 72, 168, 255), CheatFillMagicPotions);
        y -= step;

        CreatePanelActionButton(panelObj.transform, "BtnAetherBlade", "Nhận Aether Blade & Giáp Cấp 2", y, btnSize,
            new Color32(34, 108, 124, 240), new Color32(48, 146, 166, 255), CheatGrantAetherBladeAndArmor);
        y -= step;

        CreatePanelActionButton(panelObj.transform, "BtnMaxLevel", "Lên Cấp Tối Đa (Cấp 10)", y, btnSize,
            new Color32(126, 70, 34, 240), new Color32(166, 94, 46, 255), CheatMaxLevel);
        y -= step;

        CreatePanelActionButton(panelObj.transform, "BtnFullRestore", "Hồi Đầy Máu / Mana / Thể Lực", y, btnSize,
            new Color32(42, 112, 72, 240), new Color32(58, 148, 96, 255), CheatFullRestore);
        y -= step;

        GameObject godBtn = CreatePanelActionButton(panelObj.transform, "BtnGodMode", "Bất Tử (God Mode): TẮT", y, btnSize,
            new Color32(95, 42, 42, 240), new Color32(132, 58, 58, 255), CheatToggleGodMode);
        godModeBtnImg = godBtn.GetComponent<Image>();
        godModeBtnText = godBtn.GetComponentInChildren<Text>(true);
        y -= step;

        CreatePanelActionButton(panelObj.transform, "BtnFullEndgame", "Mở Khóa Toàn Bộ (Full Endgame)", y, btnSize,
            new Color32(146, 98, 24, 250), new Color32(192, 132, 34, 255), CheatFullEndgame);

        // Live Feedback Status Bar at bottom
        statusText = CreateLabel(panelObj.transform, "StatusLabel", "", 19,
            new Color32(142, 255, 174, 255), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(380f, 38f));

        panelObj.SetActive(false);
    }

    private void TogglePanel()
    {
        if (panelObj == null) return;
        bool nextState = !panelObj.activeSelf;
        panelObj.SetActive(nextState);
        if (nextState)
        {
            RefreshGodModeVisual();
        }
    }

    private void ShowStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusClearTime = Time.unscaledTime + 3.2f;
        }
    }

    private InventoryItems FindInventory()
    {
        return FindObjectOfType<InventoryItems>(true);
    }

    // -------------------------------------------------------------------------
    // Cheat Actions
    // -------------------------------------------------------------------------
    private void CheatAddGold()
    {
        InventoryItems.gold += 5000;
        InventoryItems inv = FindInventory();
        if (inv != null)
        {
            inv.goldAmount = InventoryItems.gold;
        }
        RefreshShopAndStats(inv);
        ShowStatus("Đã cộng +5.000 Vàng! (Tổng: " + InventoryItems.gold + "G)");
    }

    private void CheatAddAllItems()
    {
        InventoryItems.redMushrooms += 5;
        InventoryItems.purpleMushrooms += 5;
        InventoryItems.brownMushrooms += 5;
        InventoryItems.blueFlowers += 5;
        InventoryItems.redFlowers += 5;
        InventoryItems.roots += 5;
        InventoryItems.leafDew += 5;
        InventoryItems.dragonEgg += 5;
        InventoryItems.redPotion += 5;
        InventoryItems.bluePotion += 5;
        InventoryItems.greenPotion += 5;
        InventoryItems.purplePotion += 5;
        InventoryItems.bread += 5;
        InventoryItems.cheese += 5;
        InventoryItems.meat += 5;
        InventoryItems.aetherCore += 1;
        InventoryItems.key = true;
        InventoryItems.keyCount += 5;
        AetherQuestManager.spiderCoreCollected = true;

        InventoryItems inv = FindInventory();
        if (inv != null)
        {
            inv.SyncInventoryIcons();
        }
        RefreshShopAndStats(inv);
        ShowStatus("Đã thêm +5 tất cả nguyên liệu, thức ăn, chìa khóa & Lõi Nhện!");
    }

    private void CheatUnlockBooksAndSpells()
    {
        BookCollect.magicQuestAccepted = true;
        BookCollect.magicBookUnlocked = true;
        BookCollect.magicCollected = true;

        BookCollect.spellsQuestAccepted = true;
        BookCollect.spellsBookUnlocked = true;
        BookCollect.spellsCollected = true;

        InventoryItems inv = FindInventory();
        BookCollect.SyncBookUIsAfterLoad(inv);
        if (inv != null)
        {
            inv.AssignCheatDefaultSpells();
        }
        RefreshShopAndStats(inv);
        ShowStatus("Đã mở khóa 2 Sách Phép & gán phép vào phím tắt!");
    }

    private void CheatFillMagicPotions()
    {
        BookCollect.magicQuestAccepted = true;
        BookCollect.magicBookUnlocked = true;
        BookCollect.magicCollected = true;

        InventoryItems inv = FindInventory();
        BookCollect.SyncBookUIsAfterLoad(inv);

        CreatePotion cp = (inv != null && inv.theCanvas != null) ? inv.theCanvas.GetComponent<CreatePotion>() : null;
        if (cp == null) cp = FindObjectOfType<CreatePotion>(true);
        if (cp != null && cp.emptySlots != null && cp.icons != null)
        {
            for (int i = 0; i < cp.emptySlots.Length && i < cp.icons.Length; i++)
            {
                if (cp.emptySlots[i] == null || cp.icons[i] == null) continue;
                cp.emptySlots[i].sprite = cp.icons[i];
                cp.emptySlots[i].color = Color.white;
                HintMessage hm = cp.emptySlots[i].GetComponent<HintMessage>();
                if (hm != null)
                {
                    hm.objectType = i + 20;
                    hm.RefreshSkillLabel(true);
                }
            }
        }

        ShowStatus("Đã thêm đủ 6 lọ thuốc phép vào ô Magic!");
    }

    private void CheatGrantAetherBladeAndArmor()
    {
        InventoryItems inv = FindInventory();
        if (inv != null)
        {
            if (inv.weapons == null || inv.weapons.Length < 6) inv.weapons = new bool[6];
            for (int i = 0; i < inv.weapons.Length; i++)
            {
                inv.weapons[i] = true;
            }
        }

        SaveScript.hasAetherBlade = true;
        SaveScript.carryingWeapon = true;
        SaveScript.weaponChoice = AetherQuestManager.AetherBladeWeaponIndex;
        SaveScript.weaponChange = true;

        SaveScript.armor = 2;
        SaveScript.armorValue = 0.45f;
        SaveScript.changeArmor = true;

        InventoryItems.aetherCore = Mathf.Max(1, InventoryItems.aetherCore);
        AetherQuestManager.aetherQuestAccepted = true;
        AetherQuestManager.spiderCoreCollected = true;
        AetherQuestManager.aetherBladeForged = true;
        AetherQuestManager.arenaSealBroken = true;
        ArenaGateController.RefreshAllGates();

        if (inv != null)
        {
            inv.SyncInventoryIcons();
        }
        RefreshShopAndStats(inv);
        ShowStatus("Đã trang bị Aether Blade, Giáp Cấp 2 & mở phong ấn Đấu Trường!");
    }

    private void CheatMaxLevel()
    {
        SaveScript.killAmt = Mathf.Max(SaveScript.killAmt, 85);
        SaveScript.playerLevel = 1.0f;
        SaveScript.strengthAmt = 1.0f;
        SaveScript.manaPowerAmt = 1.0f;
        SaveScript.staminaPowerAmt = 1.0f;
        SaveScript.weaponIncrease = 90;
        CombatJuiceManager.TriggerLevelUpEffect();

        RefreshShopAndStats(FindInventory());
        ShowStatus("Đã đạt Cấp 10 tối đa (+90 sát thương & hồi nhanh)!");
    }

    private void CheatFullRestore()
    {
        SaveScript.playerHealth = 1.0f;
        SaveScript.manaAmt = 1.0f;
        SaveScript.staminaAmt = 1.0f;

        InventoryItems inv = FindInventory();
        if (inv != null)
        {
            inv.ResetAllSkillCooldowns();
        }
        ShowStatus("Đã hồi đầy 100% Máu, Mana, Thể Lực & xóa hồi chiêu!");
    }

    private void CheatToggleGodMode()
    {
        SaveScript.godMode = !SaveScript.godMode;
        if (SaveScript.godMode)
        {
            SaveScript.playerHealth = 1.0f;
        }
        RefreshGodModeVisual();
        ShowStatus(SaveScript.godMode ? "Bất Tử (God Mode): ĐÃ BẬT!" : "Bất Tử (God Mode): ĐÃ TẮT.");
    }

    private void CheatFullEndgame()
    {
        InventoryItems.gold += 10000;
        InventoryItems inv = FindInventory();
        if (inv != null) inv.goldAmount = InventoryItems.gold;

        CheatAddAllItems();
        CheatUnlockBooksAndSpells();
        CheatFillMagicPotions();
        CheatGrantAetherBladeAndArmor();
        CheatMaxLevel();
        CheatFullRestore();

        ShowStatus("Đã mở khóa toàn bộ trang bị, Aether Blade, phép & +10.000 Vàng!");
    }

    private void RefreshGodModeVisual()
    {
        if (godModeBtnText != null)
        {
            godModeBtnText.text = SaveScript.godMode ? "Bất Tử (God Mode): BẬT" : "Bất Tử (God Mode): TẮT";
        }
        if (godModeBtnImg != null)
        {
            Button b = godModeBtnImg.GetComponent<Button>();
            if (b != null)
            {
                ColorBlock cb = b.colors;
                if (SaveScript.godMode)
                {
                    cb.normalColor = new Color32(42, 132, 68, 245);
                    cb.highlightedColor = new Color32(58, 168, 88, 255);
                    cb.selectedColor = cb.highlightedColor;
                }
                else
                {
                    cb.normalColor = new Color32(95, 42, 42, 240);
                    cb.highlightedColor = new Color32(132, 58, 58, 255);
                    cb.selectedColor = cb.highlightedColor;
                }
                b.colors = cb;
            }
        }
    }

    private void RefreshShopAndStats(InventoryItems inv)
    {
        if (inv != null && inv.statsScreen != null)
        {
            StatsUpdate su = inv.statsScreen.GetComponent<StatsUpdate>();
            if (su != null)
            {
                su.UpdateWeaponButtons();
                su.RefreshStats();
            }
        }
        BuyWeapons.RefreshAllShopButtonVisuals();
        BuyWeapons[] shops = FindObjectsOfType<BuyWeapons>(true);
        for (int i = 0; i < shops.Length; i++)
        {
            if (shops[i] != null && shops[i].currencyText != null)
            {
                shops[i].currencyText.text = InventoryItems.gold.ToString();
            }
        }
    }

    // -------------------------------------------------------------------------
    // UI Builder Helpers
    // -------------------------------------------------------------------------
    private GameObject CreatePanelActionButton(
        Transform parent,
        string name,
        string label,
        float posY,
        Vector2 size,
        Color32 normalCol,
        Color32 hoverCol,
        UnityEngine.Events.UnityAction onClick)
    {
        return CreateStyledButton(
            parent,
            name,
            label,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, posY),
            size,
            normalCol,
            hoverCol,
            new Color32(255, 248, 232, 255),
            20,
            onClick);
    }

    private GameObject CreateStyledButton(
        Transform parent,
        string name,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color32 normalCol,
        Color32 hoverCol,
        Color32 textCol,
        int fontSize,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image img = go.GetComponent<Image>();
        img.color = Color.white;

        Button btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.ColorTint;
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor = normalCol;
        cb.highlightedColor = hoverCol;
        cb.selectedColor = hoverCol;
        cb.pressedColor = new Color32(
            (byte)Mathf.Max(0, normalCol.r - 24),
            (byte)Mathf.Max(0, normalCol.g - 24),
            (byte)Mathf.Max(0, normalCol.b - 24),
            255);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        btn.colors = cb;
        if (onClick != null) btn.onClick.AddListener(onClick);

        UnityEngine.UI.Outline border = go.AddComponent<UnityEngine.UI.Outline>();
        border.effectColor = new Color32(204, 162, 82, 200);
        border.effectDistance = new Vector2(1.4f, -1.4f);

        GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        lblGo.transform.SetParent(go.transform, false);
        RectTransform lrt = lblGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(8f, 2f);
        lrt.offsetMax = new Vector2(-8f, -2f);

        Text txt = lblGo.GetComponent<Text>();
        if (resolvedFont != null) txt.font = resolvedFont;
        txt.text = label;
        txt.fontSize = fontSize;
        txt.color = textCol;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = 13;
        txt.resizeTextMaxSize = fontSize;
        txt.raycastTarget = false;

        UnityEngine.UI.Outline ol = lblGo.AddComponent<UnityEngine.UI.Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.9f);
        ol.effectDistance = new Vector2(1.2f, -1.2f);

        return go;
    }

    private Text CreateLabel(
        Transform parent,
        string name,
        string text,
        int fontSize,
        Color32 color,
        TextAnchor alignment,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Text txt = go.GetComponent<Text>();
        if (resolvedFont != null) txt.font = resolvedFont;
        txt.text = text;
        txt.fontSize = fontSize;
        txt.color = color;
        txt.alignment = alignment;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = 13;
        txt.resizeTextMaxSize = fontSize;
        txt.raycastTarget = false;

        UnityEngine.UI.Outline ol = go.AddComponent<UnityEngine.UI.Outline>();
        ol.effectColor = new Color(0f, 0f, 0f, 0.9f);
        ol.effectDistance = new Vector2(1.2f, -1.2f);

        return txt;
    }
}
