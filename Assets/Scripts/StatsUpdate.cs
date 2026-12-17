using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class StatsUpdate : MonoBehaviour
{
    public Text nameText;
    public Text currencyText;
    public Text killAmtText;
    public Image strengthBar;
    public Image manaBar;
    public Image staminaBar;

    public GameObject[] weaponButtons;
    public GameObject inventoryObj;
    public GameObject[] items;
    public bool updateWeapons = true;

    void Start()
    {
        SyncBlacksmithGenderItems();
        RefreshStats();
    }

    void OnEnable()
    {
        updateWeapons = true;
        SyncBlacksmithGenderItems();
        RefreshStats();
        UpdateWeaponButtons();
    }

    void Update()
    {
        RefreshStats();
        if (updateWeapons)
        {
            UpdateWeaponButtons();
            if (isActiveAndEnabled)
            {
                updateWeapons = false;
            }
        }
    }

    public void SyncBlacksmithGenderItems()
    {
        if (items == null || items.Length < 2) return;
        // PlayerSpawn order: 0..2 = Female A/B/C, 3..5 = Male A/B/C
        bool isMale = (SaveScript.pchar >= 3);
        if (items[0] != null) items[0].SetActive(isMale);   // ItemsMale
        if (items[1] != null) items[1].SetActive(!isMale);  // ItemsFemale
    }

    public void UpdateWeaponButtons()
    {
        if (weaponButtons == null || inventoryObj == null) return;
        InventoryItems inv = inventoryObj.GetComponent<InventoryItems>();
        if (inv == null || inv.weapons == null) return;

        int count = Mathf.Min(weaponButtons.Length, inv.weapons.Length);
        for (int i = 0; i < count; i++)
        {
            GameObject btnGo = weaponButtons[i];
            if (btnGo == null) continue;

            bool owned = inv.weapons[i];
            btnGo.SetActive(owned);

            if (owned)
            {
                Image img = btnGo.GetComponent<Image>();
                Button btn = btnGo.GetComponent<Button>();
                if (img != null && btn != null)
                {
                    bool isEquipped = SaveScript.carryingWeapon && SaveScript.weaponChoice == i;
                    Sprite onSprite = btn.spriteState.highlightedSprite != null ? btn.spriteState.highlightedSprite : img.sprite;
                    Sprite offSprite = btn.spriteState.disabledSprite != null ? btn.spriteState.disabledSprite : img.sprite;
                    if (i == AetherQuestManager.AetherBladeWeaponIndex)
                    {
                        // Keep Aether Blade visibly glowing once unlocked even while another weapon is equipped
                        img.sprite = onSprite;
                        img.color = isEquipped ? Color.white : new Color(0.88f, 0.96f, 1f, 1f);
                    }
                    else
                    {
                        img.sprite = isEquipped ? onSprite : offSprite;
                        img.color = Color.white;
                    }
                }
            }
        }
    }

    public void RefreshStats()
    {
        if (nameText != null) nameText.text = SaveScript.pname;
        if (currencyText != null) currencyText.text = InventoryItems.gold.ToString();
        if (killAmtText != null) killAmtText.text = SaveScript.killAmt.ToString();
        if (strengthBar != null) strengthBar.fillAmount = SaveScript.strengthAmt;
        if (manaBar != null) manaBar.fillAmount = SaveScript.manaPowerAmt;
        if (staminaBar != null) staminaBar.fillAmount = SaveScript.staminaPowerAmt;
    }
}
