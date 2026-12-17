using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BookCollect : MonoBehaviour
{
    public GameObject spellsUI;
    public GameObject magicUI;
    public GameObject spellsMessage;
    public GameObject magicMessage;
    public GameObject inventoryObj;
    public AudioClip openBook;

    public static bool magicCollected = false;
    public static bool spellsCollected = false;

    // Wizard Quest State: books stay hidden until player accepts each Wizard's quest and completes it
    public static bool spellsQuestAccepted = false;
    public static int spellsQuestKills = 0;
    public const int SpellsQuestTarget = 3;
    public static bool spellsBookUnlocked = false;

    public static bool magicQuestAccepted = false;
    public static int magicQuestKills = 0;
    public const int MagicQuestTarget = 3;
    public static bool magicBookUnlocked = false;

    private const string SpellsKillPrefix = "Hạ 3 Bộ Xương cho Pháp Sư Phép Thuật";
    private const string MagicKillPrefix = "Hạ 3 Quái Lợn Orc cho Pháp Sư Độc Dược";
    private const string SpellsClaimDeed = "Nhận Sách Phép Thuật tại nhà Pháp Sư phía Tây";
    private const string MagicClaimDeed = "Nhận Sách Độc Dược tại nhà Pháp Sư phía Đông";

    private static readonly List<BookCollect> activeBooks = new List<BookCollect>();

    public bool magicBook = false;
    public bool spellsBook = false;

    private bool currentlyVisible = true;

    public static void ResetQuests()
    {
        magicCollected = false;
        spellsCollected = false;
        spellsQuestAccepted = false;
        spellsQuestKills = 0;
        spellsBookUnlocked = false;
        magicQuestAccepted = false;
        magicQuestKills = 0;
        magicBookUnlocked = false;
        RefreshAllBooks();
    }

    public static string HandleWizardDialogue(TalkScript.WizardQuestType questType)
    {
        if (questType == TalkScript.WizardQuestType.SpellsWizard)
        {
            if (spellsCollected)
            {
                return "Hãy sử dụng quyển Sách Phép Thuật của ta thật khôn ngoan, lữ khách!";
            }
            if (spellsBookUnlocked)
            {
                return "Xuất sắc! Quyển Sách Phép Thuật đã hiện ra trên bệ sách phía sau ta.";
            }
            if (!spellsQuestAccepted)
            {
                spellsQuestAccepted = true;
                spellsQuestKills = 0;
                InventoryItems.ReplaceOrAddDeedGlobal(SpellsKillPrefix, SpellsKillPrefix + " (0/" + SpellsQuestTarget + ")");
                return "Lũ Bộ Xương đang quấy nhiễu dân làng! Hãy tiêu diệt 3 Bộ Xương, ta sẽ mở phong ấn Sách Phép Thuật cho ngươi.";
            }
            int remaining = Mathf.Max(1, SpellsQuestTarget - spellsQuestKills);
            return "Hãy tiêu diệt thêm " + remaining + " Bộ Xương nữa, Sách Phép Thuật sẽ hiện ra trên bệ sách!";
        }

        if (questType == TalkScript.WizardQuestType.MagicWizard)
        {
            if (magicCollected)
            {
                return "Mong những bình thuốc phép thuật sẽ giúp ngươi vượt qua hiểm nguy!";
            }
            if (magicBookUnlocked)
            {
                return "Tuyệt vời! Quyển Sách Độc Dược của ta đã hiện ra trên bệ sách phía sau.";
            }
            if (!magicQuestAccepted)
            {
                magicQuestAccepted = true;
                magicQuestKills = 0;
                InventoryItems.ReplaceOrAddDeedGlobal(MagicKillPrefix, MagicKillPrefix + " (0/" + MagicQuestTarget + ")");
                return "Ta lỡ thí nghiệm hợp nhất Orc với lợn rừng! Hãy hạ 3 Quái Lợn Orc, ta sẽ trao Sách Độc Dược cho ngươi.";
            }
            int remaining = Mathf.Max(1, MagicQuestTarget - magicQuestKills);
            return "Hãy hạ thêm " + remaining + " Quái Lợn Orc nữa, Sách Độc Dược sẽ hiện ra!";
        }

        return "Hiện quanh đây chưa có tin tức gì mới.";
    }

    public static void RegisterSkeletonKill()
    {
        if (!spellsQuestAccepted || spellsBookUnlocked || spellsCollected) return;

        spellsQuestKills++;
        if (spellsQuestKills >= SpellsQuestTarget)
        {
            spellsBookUnlocked = true;
            InventoryItems.RemoveDeedByPrefixGlobal(SpellsKillPrefix);
            InventoryItems.ReplaceOrAddDeedGlobal(SpellsClaimDeed, SpellsClaimDeed);
            RefreshAllBooks();
        }
        else
        {
            InventoryItems.ReplaceOrAddDeedGlobal(SpellsKillPrefix, SpellsKillPrefix + " (" + spellsQuestKills + "/" + SpellsQuestTarget + ")");
        }
    }

    public static void RegisterOrcPigKill()
    {
        if (!magicQuestAccepted || magicBookUnlocked || magicCollected) return;

        magicQuestKills++;
        if (magicQuestKills >= MagicQuestTarget)
        {
            magicBookUnlocked = true;
            InventoryItems.RemoveDeedByPrefixGlobal(MagicKillPrefix);
            InventoryItems.ReplaceOrAddDeedGlobal(MagicClaimDeed, MagicClaimDeed);
            RefreshAllBooks();
        }
        else
        {
            InventoryItems.ReplaceOrAddDeedGlobal(MagicKillPrefix, MagicKillPrefix + " (" + magicQuestKills + "/" + MagicQuestTarget + ")");
        }
    }

    public static void SyncBookUIsAfterLoad(InventoryItems inv = null)
    {
        // Include INACTIVE Wizard House interiors so collected books stay hidden when player enters later!
        BookCollect[] allBooks = FindObjectsOfType<BookCollect>(true);
        for (int i = 0; i < allBooks.Length; i++)
        {
            BookCollect bc = allBooks[i];
            if (bc == null) continue;
            if (bc.magicBook && bc.magicUI != null)
            {
                bc.magicUI.SetActive(magicCollected);
            }
            if (bc.spellsBook && bc.spellsUI != null)
            {
                bc.spellsUI.SetActive(spellsCollected);
            }
            bc.ApplyBookVisibility();
        }

        // Also directly sync InventorySection/MagicIcons and SpellIcons in case a BookCollect was already destroyed
        if (inv == null)
        {
            inv = FindObjectOfType<InventoryItems>(true);
        }
        if (inv != null && inv.inventoryScreen != null)
        {
            Transform magicIcons = inv.inventoryScreen.transform.Find("MagicIcons");
            if (magicIcons != null) magicIcons.gameObject.SetActive(magicCollected);

            Transform spellIcons = inv.inventoryScreen.transform.Find("SpellIcons");
            if (spellIcons != null) spellIcons.gameObject.SetActive(spellsCollected);
        }
    }

    public static void RefreshAllBooks()
    {
        BookCollect[] allBooks = FindObjectsOfType<BookCollect>(true);
        for (int i = 0; i < allBooks.Length; i++)
        {
            if (allBooks[i] != null)
            {
                allBooks[i].ApplyBookVisibility();
            }
        }
    }

    void OnEnable()
    {
        if (!activeBooks.Contains(this))
        {
            activeBooks.Add(this);
        }
        // Immediately sync visibility on re-entering Wizard House so collected books NEVER reappear!
        ApplyBookVisibility();
    }

    void OnDisable()
    {
        activeBooks.Remove(this);
    }

    void Start()
    {
        if (magicBook == true && magicUI != null)
        {
            magicUI.SetActive(magicCollected);
        }
        if (spellsBook == true && spellsUI != null)
        {
            spellsUI.SetActive(spellsCollected);
        }
        if (magicMessage != null) magicMessage.SetActive(false);
        if (spellsMessage != null) spellsMessage.SetActive(false);
        if (inventoryObj == null) inventoryObj = GameObject.Find("InventoryCanvas");
        currentlyVisible = true;
        ApplyBookVisibility();
    }

    void Update()
    {
        bool shouldShow = IsBookAvailableToCollect();
        if (shouldShow != currentlyVisible)
        {
            ApplyBookVisibility();
        }
    }

    private bool IsBookAvailableToCollect()
    {
        if (spellsBook) return spellsBookUnlocked && !spellsCollected;
        if (magicBook) return magicBookUnlocked && !magicCollected;
        return true;
    }

    public void ApplyBookVisibility()
    {
        bool show = IsBookAvailableToCollect();
        currentlyVisible = show;

        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            r.enabled = show;
        }
        foreach (Light l in GetComponentsInChildren<Light>(true))
        {
            l.enabled = show;
        }
        foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>(true))
        {
            if (show)
            {
                if (!ps.isPlaying) ps.Play();
            }
            else
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
        foreach (Collider c in GetComponentsInChildren<Collider>(true))
        {
            c.enabled = show;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (!IsBookAvailableToCollect()) return;

        if (magicBook == true && !magicCollected)
        {
            if (magicUI != null)
            {
                magicUI.SetActive(true);
            }
            magicCollected = true;
            InventoryItems.CompleteDeedGlobal(MagicClaimDeed);
            if (magicCollected && spellsCollected)
            {
                InventoryItems.CompleteDeedGlobal("find a wizards book");
                AetherQuestManager.NotifyWizardBooksUpdated();
            }
            ApplyBookVisibility();
            StartCoroutine(DisplayMessageUI(true));
        }
        else if (spellsBook == true && !spellsCollected)
        {
            if (spellsUI != null)
            {
                spellsUI.SetActive(true);
            }
            spellsCollected = true;
            InventoryItems.CompleteDeedGlobal(SpellsClaimDeed);
            if (magicCollected && spellsCollected)
            {
                InventoryItems.CompleteDeedGlobal("find a wizards book");
                AetherQuestManager.NotifyWizardBooksUpdated();
            }
            ApplyBookVisibility();
            StartCoroutine(DisplayMessageUI(false));
        }
    }

    IEnumerator DisplayMessageUI(bool isMagic)
    {
        if (inventoryObj == null) inventoryObj = GameObject.Find("InventoryCanvas");
        if (inventoryObj != null && openBook != null)
        {
            AudioSource src = inventoryObj.GetComponent<AudioSource>();
            if (src != null)
            {
                src.PlayOneShot(openBook, OptionsScript.sfxVolumeMultiplier);
            }
        }

        GameObject popup = isMagic ? magicMessage : spellsMessage;
        if (popup != null)
        {
            popup.SetActive(true);
        }

        yield return new WaitForSecondsRealtime(3.5f);

        if (popup != null)
        {
            popup.SetActive(false);
        }
        Destroy(gameObject);
    }
}
