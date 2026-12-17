using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BuyWeapons : MonoBehaviour
{
    public int weaponNumber;
    public int armorNumber;
    public int cost;
    public bool isAetherBladeButton = false;
    public Text currencyText;
    public Text forgeStatusText;
    public GameObject inventoryObj;
    public AudioSource audioPlayer;

    void Start()
    {
        InitRefs();
        UpdateCurrencyDisplay();
        RefreshAllShopButtonVisuals();
    }

    void OnEnable()
    {
        InitRefs();
        UpdateCurrencyDisplay();
        RefreshAllShopButtonVisuals();
    }

    void Update()
    {
        if (isAetherBladeButton || (weaponNumber == AetherQuestManager.AetherBladeWeaponIndex && armorNumber == 0))
        {
            RefreshAetherForgeVisuals();
        }
    }

    void InitRefs()
    {
        if (inventoryObj == null)
        {
            inventoryObj = GameObject.Find("InventoryCanvas");
        }
        if (audioPlayer == null && inventoryObj != null)
        {
            audioPlayer = inventoryObj.GetComponent<AudioSource>();
        }
    }

    void UpdateCurrencyDisplay()
    {
        if (currencyText != null)
        {
            currencyText.text = InventoryItems.gold.ToString();
        }
        RefreshAllShopButtonVisuals();
    }

    public static void RefreshAllShopButtonVisuals()
    {
        BuyWeapons[] allBtns = FindObjectsOfType<BuyWeapons>(true);
        for (int i = 0; i < allBtns.Length; i++)
        {
            if (allBtns[i] != null)
            {
                allBtns[i].RefreshOwnButtonVisuals();
            }
        }
    }

    public void RefreshOwnButtonVisuals()
    {
        bool isAether = isAetherBladeButton || (weaponNumber == AetherQuestManager.AetherBladeWeaponIndex && armorNumber == 0);
        if (isAether)
        {
            RefreshAetherForgeVisuals();
            Button aetherBtn = GetComponent<Button>();
            if (aetherBtn != null) aetherBtn.interactable = !AetherQuestManager.HasAetherBlade();
            return;
        }

        bool owned = false;
        if (armorNumber > 0)
        {
            // Owned if player already has this armor tier OR a higher tier!
            owned = (SaveScript.armor >= armorNumber);
        }
        else if (weaponNumber >= 0)
        {
            InitRefs();
            InventoryItems inv = inventoryObj != null ? inventoryObj.GetComponent<InventoryItems>() : null;
            if (inv != null && inv.weapons != null && weaponNumber < inv.weapons.Length)
            {
                owned = inv.weapons[weaponNumber];
            }
        }

        Button btn = GetComponent<Button>();
        if (btn != null)
        {
            btn.interactable = !owned;
        }
        Image img = GetComponent<Image>();
        if (img != null)
        {
            img.color = owned ? new Color32(125, 200, 155, 185) : Color.white;
        }
    }

    public void RefreshAetherForgeVisuals()
    {
        bool isAether = isAetherBladeButton || (weaponNumber == AetherQuestManager.AetherBladeWeaponIndex && armorNumber == 0);
        if (!isAether) return;

        if (forgeStatusText != null)
        {
            forgeStatusText.text = AetherQuestManager.GetForgeRequirementStatus();
            if (AetherQuestManager.HasAetherBlade())
            {
                forgeStatusText.color = new Color32(195, 240, 230, 255);
            }
            else if (AetherQuestManager.CanForgeAetherBlade())
            {
                forgeStatusText.color = new Color32(255, 228, 138, 255);
            }
            else
            {
                forgeStatusText.color = new Color32(236, 214, 182, 245);
            }
        }

        Image btnImg = GetComponent<Image>();
        if (btnImg != null)
        {
            if (AetherQuestManager.HasAetherBlade())
            {
                btnImg.color = new Color32(130, 235, 210, 255);
            }
            else if (AetherQuestManager.CanForgeAetherBlade())
            {
                btnImg.color = new Color32(140, 245, 255, 255);
            }
            else
            {
                btnImg.color = new Color32(145, 145, 155, 215);
            }
        }
    }

    public void BuyWeaponButton()
    {
        InitRefs();
        if (inventoryObj == null) return;
        InventoryItems inv = inventoryObj.GetComponent<InventoryItems>();
        if (inv == null || inv.weapons == null || weaponNumber < 0 || weaponNumber >= inv.weapons.Length) return;

        // Legendary Aether Blade replaces weapon slot 1 and requires Both Wizard Books + Spider Aether Core + 1500 Gold
        if (isAetherBladeButton || weaponNumber == AetherQuestManager.AetherBladeWeaponIndex)
        {
            if (AetherQuestManager.TryForgeAetherBlade(inv))
            {
                PlayBuySound(inv);
            }
            UpdateCurrencyDisplay();
            return;
        }

        if (inv.weapons[weaponNumber])
        {
            // Already purchased
            UpdateCurrencyDisplay();
            return;
        }

        if (InventoryItems.gold >= cost)
        {
            InventoryItems.gold -= cost;
            inv.weapons[weaponNumber] = true;
            InventoryItems.CompleteDeedGlobal("buy a weapon from the blacksmith");
            PlayBuySound(inv);
            UpdateCurrencyDisplay();
        }
    }

    public void BuyArmor()
    {
        InitRefs();
        // Prevent buying the same armor again OR accidentally downgrading from Tier 2 to Tier 1 and wasting gold!
        if (armorNumber <= 0 || SaveScript.armor >= armorNumber)
        {
            UpdateCurrencyDisplay();
            return;
        }

        if (InventoryItems.gold >= cost)
        {
            InventoryItems.gold -= cost;
            SaveScript.armor = armorNumber;
            SaveScript.armorValue = armorNumber >= 2 ? 0.45f : (armorNumber == 1 ? 0.25f : 0f);
            SaveScript.changeArmor = true;
            InventoryItems.CompleteDeedGlobal("buy armor for better protection against the dragon");
            if (inventoryObj != null)
            {
                PlayBuySound(inventoryObj.GetComponent<InventoryItems>());
            }
            UpdateCurrencyDisplay();
        }
    }

    public void CloseBlacksmithShop(GameObject shopRoot)
    {
        if (shopRoot != null)
        {
            shopRoot.SetActive(false);
        }
        PlayerMove.canMove = true;
    }

    void PlayBuySound(InventoryItems inv)
    {
        if (audioPlayer != null && inv != null && inv.buySound != null)
        {
            audioPlayer.clip = inv.buySound;
            audioPlayer.Play();
        }
    }
}
