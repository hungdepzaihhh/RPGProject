using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AetherQuestManager : MonoBehaviour
{
    public const int AetherBladeWeaponIndex = 5;
    public const int AetherBladeGoldCost = 1500;
    public const int AetherCoreIconIndex = 17;

    public const string DeedCollectBooks = "Thu thập đủ cả 2 Sách Phép từ hai vị Pháp Sư";
    public const string DeedSpeakBlacksmith = "Gặp Thợ Rèn trong thị trấn để hỏi về thanh Aether Blade";
    public const string DeedHuntSpider = "Hạ Nhện Khổng Lồ ở ruộng rộng phía Tây lấy Lõi Aether";
    public const string DeedForgeBlade = "Rèn Aether Blade tại Nhà Thợ Rèn (2 Sách, Lõi Nhện, 1500G)";
    public const string DeedSlayDragon = "Phá phong ấn Đấu trường Tây Bắc và hạ gục Rồng Xanh Cổ Đại";

    // Story progression state (persisted via SaveScript JSON)
    public static bool aetherQuestAccepted = false;
    public static bool spiderCoreCollected = false;
    public static bool aetherBladeForged = false;
    public static bool arenaSealBroken = false;
    public static bool dragonDefeated = false;

    public GameObject bannerPanel;
    public Text bannerTitleText;
    public Text bannerBodyText;
    public GameObject victoryPanel;
    public Text victoryStatsText;
    public AudioClip achievementSound;
    public AudioClip lockedSound;
    public AudioClip unlockGateSound;

    private static AetherQuestManager instance;
    private Coroutine bannerCoroutine;
    private Coroutine victoryDelayCoroutine;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        instance = this;
        if (bannerPanel != null) bannerPanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
    }

    public static void ResetProgress()
    {
        aetherQuestAccepted = false;
        spiderCoreCollected = false;
        aetherBladeForged = false;
        arenaSealBroken = false;
        dragonDefeated = false;
        SaveScript.hasAetherBlade = false;
        InventoryItems.aetherCore = 0;
        ArenaGateController.RefreshAllGates();
    }

    public static bool HasBothWizardBooks()
    {
        return BookCollect.spellsCollected && BookCollect.magicCollected;
    }

    public static int CountWizardBooks()
    {
        int count = 0;
        if (BookCollect.spellsCollected) count++;
        if (BookCollect.magicCollected) count++;
        return count;
    }

    public static bool HasSpiderCore()
    {
        return InventoryItems.aetherCore > 0 || spiderCoreCollected;
    }

    public static bool HasAetherBlade()
    {
        if (aetherBladeForged || SaveScript.hasAetherBlade) return true;
        InventoryItems inv = FindObjectOfType<InventoryItems>(true);
        if (inv != null && inv.weapons != null && inv.weapons.Length > AetherBladeWeaponIndex && inv.weapons[AetherBladeWeaponIndex])
        {
            aetherBladeForged = true;
            SaveScript.hasAetherBlade = true;
            return true;
        }
        return false;
    }

    public static bool CanForgeAetherBlade()
    {
        if (HasAetherBlade()) return false;
        return HasBothWizardBooks() && HasSpiderCore() && InventoryItems.gold >= AetherBladeGoldCost;
    }

    public static string GetForgeRequirementStatus()
    {
        if (HasAetherBlade())
        {
            return "ĐÃ RÈN AETHER BLADE!  Hãy mang kiếm tới Đấu trường Tây Bắc!";
        }
        int books = CountWizardBooks();
        int core = HasSpiderCore() ? 1 : 0;
        return "AETHER BLADE:  2 Sách Phép (" + books + "/2)  +  Lõi Nhện (" + core + "/1)  +  " + AetherBladeGoldCost + " Vàng";
    }

    public static string GetMissingRequirementsMessage()
    {
        List<string> missing = new List<string>();
        if (!HasBothWizardBooks())
        {
            missing.Add("Đủ 2 Sách Phép (" + CountWizardBooks() + "/2)");
        }
        if (!HasSpiderCore())
        {
            missing.Add("Lõi Nhện Aether (0/1)");
        }
        if (InventoryItems.gold < AetherBladeGoldCost)
        {
            missing.Add(AetherBladeGoldCost + " Vàng (hiện có " + InventoryItems.gold + ")");
        }
        if (missing.Count == 0) return "Đã đủ điều kiện rèn kiếm Aether Blade!";
        return "Còn thiếu: " + string.Join(" + ", missing.ToArray());
    }

    public static string HandleBlacksmithDialogue()
    {
        if (dragonDefeated)
        {
            return "Chào mừng anh hùng của Aether Blade! Ngươi đã phá vỡ phong ấn và tiêu diệt Rồng Xanh Cổ Đại!";
        }

        if (HasAetherBlade())
        {
            InventoryItems.CompleteDeedGlobal(DeedSpeakBlacksmith);
            InventoryItems.CompleteDeedGlobal(DeedForgeBlade);
            InventoryItems.ReplaceOrAddDeedGlobal(DeedSlayDragon, DeedSlayDragon);
            return "Thanh Aether Blade đã thuộc về ngươi! Hãy mang nó tới Đấu trường Tây Bắc để phá phong ấn và hạ gục Rồng Xanh!";
        }

        aetherQuestAccepted = true;
        InventoryItems.CompleteDeedGlobal(DeedSpeakBlacksmith);

        if (!HasBothWizardBooks())
        {
            InventoryItems.ReplaceOrAddDeedGlobal(DeedCollectBooks, DeedCollectBooks);
            return "Rồng Xanh đã phong ấn Đấu trường Tây Bắc! Ta có thể rèn thanh Aether Blade, nhưng trước hết ngươi phải lấy đủ cả 2 Sách Phép từ hai vị Pháp Sư!";
        }

        InventoryItems.CompleteDeedGlobal(DeedCollectBooks);

        if (!HasSpiderCore())
        {
            InventoryItems.ReplaceOrAddDeedGlobal(DeedHuntSpider, DeedHuntSpider);
            return "Ngươi đã lĩnh hội đủ 2 Sách Phép! Giờ hãy tới khu ruộng rộng phía Tây hạ Nhện Khổng Lồ lấy Lõi Nhện Aether cùng 1500 Vàng về đây!";
        }

        InventoryItems.CompleteDeedGlobal(DeedHuntSpider);
        InventoryItems.ReplaceOrAddDeedGlobal(DeedForgeBlade, DeedForgeBlade);
        return "Ngươi đã có đủ 2 Sách Phép và Lõi Nhện Aether! Hãy mở cửa hàng của ta với 1500 Vàng để rèn kiếm huyền thoại Aether Blade!";
    }

    public static void NotifyWizardBooksUpdated()
    {
        if (!HasBothWizardBooks()) return;

        InventoryItems.CompleteDeedGlobal(DeedCollectBooks);
        InventoryItems.CompleteDeedGlobal("find a wizards book");

        if (HasAetherBlade()) return;

        if (!HasSpiderCore())
        {
            InventoryItems.ReplaceOrAddDeedGlobal(DeedHuntSpider, DeedHuntSpider);
            ShowBanner(
                "ĐÃ THU THẬP ĐỦ 2 SÁCH PHÉP!",
                "Hãy tiêu diệt Nhện Khổng Lồ ở khu ruộng rộng phía Tây để lấy Lõi Nhện Aether!",
                4.2f,
                BannerSoundType.Achievement
            );
        }
        else
        {
            InventoryItems.ReplaceOrAddDeedGlobal(DeedForgeBlade, DeedForgeBlade);
            ShowBanner(
                "SẴN SÀNG RÈN AETHER BLADE!",
                "Bạn đã có đủ 2 Sách Phép và Lõi Nhện Aether! Mang 1500 Vàng tới Nhà Thợ Rèn.",
                4.5f,
                BannerSoundType.Achievement
            );
        }
    }

    public static void RegisterSpiderBossDefeated()
    {
        InventoryItems.CompleteDeedGlobal(DeedHuntSpider);
        InventoryItems.CompleteDeedGlobal("a giant spider lurks in the western clearing");
        InventoryItems.CompleteDeedGlobal("Một con Nhện Khổng Lồ đang canh giữ Lõi Aether tại khu ruộng rộng phía Tây.");

        if (HasAetherBlade())
        {
            ShowBanner("ĐÃ HẠ GỤC NHỆN KHỔNG LỒ!", "Khu ruộng rộng phía Tây đã an toàn trở lại.", 3.0f, BannerSoundType.Achievement);
            return;
        }

        if (!spiderCoreCollected || InventoryItems.aetherCore <= 0)
        {
            spiderCoreCollected = true;
            InventoryItems.aetherCore = Mathf.Max(1, InventoryItems.aetherCore);

            InventoryItems inv = FindObjectOfType<InventoryItems>(true);
            if (inv != null)
            {
                inv.AddItemIcon(AetherCoreIconIndex);
            }
        }

        if (HasBothWizardBooks())
        {
            InventoryItems.ReplaceOrAddDeedGlobal(DeedForgeBlade, DeedForgeBlade);
            ShowBanner(
                "NHẬN ĐƯỢC: LÕI NHỆN AETHER!",
                "Đã tự động thêm vào túi đồ! Mang cùng 1500 Vàng tới Nhà Thợ Rèn để rèn Aether Blade.",
                4.8f,
                BannerSoundType.Achievement
            );
        }
        else
        {
            InventoryItems.ReplaceOrAddDeedGlobal(DeedCollectBooks, DeedCollectBooks);
            ShowBanner(
                "NHẬN ĐƯỢC: LÕI NHỆN AETHER!",
                "Đã thêm vào túi đồ! Hãy thu thập đủ 2 Sách Phép (" + CountWizardBooks() + "/2) & 1500 Vàng rồi gặp Thợ Rèn.",
                4.8f,
                BannerSoundType.Achievement
            );
        }
    }

    public static bool TryForgeAetherBlade(InventoryItems inv)
    {
        if (inv == null || inv.weapons == null || inv.weapons.Length <= AetherBladeWeaponIndex) return false;

        if (HasAetherBlade())
        {
            ShowBanner("ĐÃ RÈN THÀNH CÔNG AETHER BLADE", "Hãy trang bị kiếm trong mục Stats và tiến tới Đấu trường Tây Bắc!", 3.2f, BannerSoundType.None);
            return false;
        }

        if (!CanForgeAetherBlade())
        {
            ShowBanner("CHƯA THỂ RÈN AETHER BLADE", GetMissingRequirementsMessage(), 3.8f, BannerSoundType.Locked);
            return false;
        }

        InventoryItems.gold -= AetherBladeGoldCost;
        InventoryItems.aetherCore = Mathf.Max(0, InventoryItems.aetherCore - 1);
        if (InventoryItems.aetherCore <= 0)
        {
            inv.RemoveIcon(AetherCoreIconIndex);
        }

        inv.weapons[AetherBladeWeaponIndex] = true;
        aetherBladeForged = true;
        SaveScript.hasAetherBlade = true;

        // Auto-equip the legendary Aether Blade immediately
        SaveScript.weaponChoice = AetherBladeWeaponIndex;
        SaveScript.carryingWeapon = true;
        SaveScript.weaponChange = true;

        InventoryItems.CompleteDeedGlobal(DeedSpeakBlacksmith);
        InventoryItems.CompleteDeedGlobal(DeedCollectBooks);
        InventoryItems.CompleteDeedGlobal(DeedHuntSpider);
        InventoryItems.CompleteDeedGlobal(DeedForgeBlade);
        InventoryItems.CompleteDeedGlobal("buy a weapon from the blacksmith");
        InventoryItems.ReplaceOrAddDeedGlobal(DeedSlayDragon, DeedSlayDragon);

        if (inv.statsScreen != null)
        {
            StatsUpdate su = inv.statsScreen.GetComponent<StatsUpdate>();
            if (su != null)
            {
                su.UpdateWeaponButtons();
                su.RefreshStats();
            }
        }
        PlayerDisplay pd = FindObjectOfType<PlayerDisplay>(true);
        if (pd != null)
        {
            pd.ChangeDisplay();
        }

        ArenaGateController.RefreshAllGates();

        ShowBanner(
            "RÈN THÀNH CÔNG AETHER BLADE!",
            "Đã trang bị! Khi đầy năng lượng, bấm W để chém tia sáng tầm xa. Hãy phá phong ấn Đấu trường Tây Bắc!",
            5.2f,
            BannerSoundType.Achievement
        );
        return true;
    }

    public static void RegisterDragonBossDefeated()
    {
        dragonDefeated = true;
        AudioManager.PlayVictoryJingle();
        InventoryItems.CompleteDeedGlobal(DeedSlayDragon);
        InventoryItems.CompleteDeedGlobal("be careful of the dragon behind the blacksmith");
        InventoryItems.gold += 1000;

        ShowBanner(
            "RỒNG XANH CỔ ĐẠI ĐÃ GỤC NGÃ!",
            "Bạn đã giải phóng hòn đảo với tư cách Anh Hùng Aether Blade! (+1000 Vàng)",
            4.5f,
            BannerSoundType.Achievement
        );

        AetherQuestManager mgr = GetOrFind();
        if (mgr != null)
        {
            if (mgr.victoryDelayCoroutine != null) mgr.StopCoroutine(mgr.victoryDelayCoroutine);
            mgr.victoryDelayCoroutine = mgr.StartCoroutine(mgr.ShowVictoryDelayed(2.4f));
        }
    }

    public enum BannerSoundType
    {
        None = 0,
        Achievement = 1,
        Locked = 2,
        UnlockGate = 3
    }

    public static void ShowBanner(string title, string body, float duration = 3.8f, BannerSoundType soundType = BannerSoundType.None)
    {
        AetherQuestManager mgr = GetOrFind();
        if (mgr == null) return;
        mgr.DisplayBannerInternal(title, body, duration, soundType);
    }

    private static AetherQuestManager GetOrFind()
    {
        if (instance == null)
        {
            instance = FindObjectOfType<AetherQuestManager>(true);
        }
        return instance;
    }

    private void DisplayBannerInternal(string title, string body, float duration, BannerSoundType soundType)
    {
        PlayFeedbackSound(soundType);

        if (bannerPanel == null) return;
        if (bannerTitleText != null) bannerTitleText.text = title;
        if (bannerBodyText != null) bannerBodyText.text = body;
        bannerPanel.SetActive(true);

        if (bannerCoroutine != null)
        {
            StopCoroutine(bannerCoroutine);
        }
        bannerCoroutine = StartCoroutine(HideBannerAfter(duration));
    }

    private void PlayFeedbackSound(BannerSoundType soundType)
    {
        AudioClip clip = null;
        if (soundType == BannerSoundType.Achievement) clip = achievementSound;
        else if (soundType == BannerSoundType.Locked) clip = lockedSound;
        else if (soundType == BannerSoundType.UnlockGate) clip = unlockGateSound != null ? unlockGateSound : achievementSound;

        if (clip == null) return;

        GameObject invObj = GameObject.Find("InventoryCanvas");
        AudioSource src = invObj != null ? invObj.GetComponent<AudioSource>() : GetComponent<AudioSource>();
        if (src != null)
        {
            src.PlayOneShot(clip, OptionsScript.sfxVolumeMultiplier);
        }
    }

    private IEnumerator HideBannerAfter(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        if (bannerPanel != null) bannerPanel.SetActive(false);
        bannerCoroutine = null;
    }

    private IEnumerator ShowVictoryDelayed(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        if (victoryPanel != null)
        {
            if (victoryStatsText != null)
            {
                string heroName = string.IsNullOrEmpty(SaveScript.pname) || SaveScript.pname == "player" ? "Anh Hùng" : SaveScript.pname;
                victoryStatsText.text =
                    "Anh hùng: " + heroName + "\n" +
                    "Kẻ địch đã tiêu diệt: " + SaveScript.killAmt + "\n" +
                    "Vàng tích lũy: " + InventoryItems.gold + "\n" +
                    "Vũ khí: Thánh Kiếm Aether Blade";
            }
            victoryPanel.SetActive(true);
            PlayerMove.canMove = false;
            Time.timeScale = 0f;
        }
        victoryDelayCoroutine = null;
    }

    public void OnVictoryContinueExploring()
    {
        if (victoryPanel != null) victoryPanel.SetActive(false);
        Time.timeScale = 1f;
        PlayerMove.canMove = true;
        SaveScript.SaveNow();
    }

    public void OnVictoryReturnToMainMenu()
    {
        if (victoryPanel != null) victoryPanel.SetActive(false);
        Time.timeScale = 1f;
        PlayerMove.canMove = true;
        SaveScript.SaveNow();
        SceneManager.LoadScene(0);
    }
}
