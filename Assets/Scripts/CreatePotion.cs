using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CreatePotion : MonoBehaviour
{
    public int[] values;

    [HideInInspector]
    public int expectedValue;
    [HideInInspector]
    public int value;

    public Image[] emptySlots;
    public Sprite[] icons;
    public Sprite emptyIcon;

    [HideInInspector]
    public int itemID = 0;
    private int max;

    [HideInInspector]
    public int thisValue;
    private int maxTwo;

    public GameObject inventoryObject;
    public AudioSource audioPlayer;
    private List<int> pendingIngredients = new List<int>();

    void Awake()
    {
        if (values != null && values.Length > 0)
        {
            expectedValue = values[0];
        }
        if (emptySlots != null)
        {
            max = emptySlots.Length;
            maxTwo = emptySlots.Length;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        if (inventoryObject != null)
        {
            audioPlayer = inventoryObject.GetComponent<AudioSource>();
        }
        if (values != null && values.Length > 0)
        {
            expectedValue = values[itemID];
        }
        max = emptySlots.Length;
        maxTwo = emptySlots.Length;
        Create();
    }

    public bool TryAddIngredient(int objID)
    {
        if (objID <= 0 || values == null || itemID < 0 || itemID >= values.Length)
        {
            return false;
        }

        InventoryItems inv = inventoryObject != null ? inventoryObject.GetComponent<InventoryItems>() : null;
        if (inv != null && !inv.HasItem(objID))
        {
            return false;
        }

        MagicBook mb = GetComponent<MagicBook>();
        if (mb != null && mb.iconSets != null && itemID < mb.iconSets.Length && mb.iconSets[itemID] != null)
        {
            PotionItems[] reqs = mb.iconSets[itemID].GetComponentsInChildren<PotionItems>(true);
            PotionItems match = null;
            for (int i = 0; i < reqs.Length; i++)
            {
                if (reqs[i].objID == objID && !reqs[i].IsSelected)
                {
                    match = reqs[i];
                    break;
                }
            }

            // Ignore clicks on items not needed by the current recipe or already selected
            if (match == null)
            {
                return false;
            }

            thisValue = objID;
            UpdateValues();
            pendingIngredients.Add(objID);
            match.SelectIngredient();
            return true;
        }

        // Fallback if MagicBook is not present
        thisValue = objID;
        UpdateValues();
        pendingIngredients.Add(objID);
        return true;
    }

    public void ResetRecipeSelection(bool refundIngredients = true)
    {
        if (refundIngredients && pendingIngredients.Count > 0 && inventoryObject != null)
        {
            InventoryItems inv = inventoryObject.GetComponent<InventoryItems>();
            if (inv != null)
            {
                for (int i = 0; i < pendingIngredients.Count; i++)
                {
                    inv.RefundItem(pendingIngredients[i]);
                }
            }
        }
        pendingIngredients.Clear();

        value = 0;
        thisValue = 0;
        if (values != null && itemID >= 0 && itemID < values.Length)
        {
            expectedValue = values[itemID];
        }
        PotionItems[] allItems = GetComponentsInChildren<PotionItems>(true);
        for (int i = 0; i < allItems.Length; i++)
        {
            allItems[i].ResetIngredient();
        }
    }

    public void Create()
    {
        if (values != null && itemID >= 0 && itemID < values.Length)
        {
            expectedValue = values[itemID];
        }

        bool recipeComplete = false;
        MagicBook mb = GetComponent<MagicBook>();
        if (mb != null && mb.iconSets != null && itemID >= 0 && itemID < mb.iconSets.Length && mb.iconSets[itemID] != null)
        {
            PotionItems[] reqs = mb.iconSets[itemID].GetComponentsInChildren<PotionItems>(true);
            if (reqs.Length > 0)
            {
                recipeComplete = true;
                for (int i = 0; i < reqs.Length; i++)
                {
                    if (!reqs[i].IsSelected)
                    {
                        recipeComplete = false;
                        break;
                    }
                }
            }
        }
        else
        {
            recipeComplete = (expectedValue == value && value > 0);
        }

        if (recipeComplete)
        {
            bool crafted = false;
            max = emptySlots.Length;
            for (int i = 0; i < max; i++)
            {
                if (emptySlots[i].sprite == emptyIcon)
                {
                    max = i;
                    emptySlots[i].sprite = icons[itemID];
                    emptySlots[i].color = Color.white;
                    HintMessage hm = emptySlots[i].transform.gameObject.GetComponent<HintMessage>();
                    if (hm != null)
                    {
                        hm.objectType = itemID + 20;
                        hm.RefreshSkillLabel(true);
                    }
                    crafted = true;
                    if (audioPlayer != null && inventoryObject != null)
                    {
                        InventoryItems inv = inventoryObject.GetComponent<InventoryItems>();
                        if (inv != null && inv.createPotionSound != null)
                        {
                            audioPlayer.clip = inv.createPotionSound;
                            audioPlayer.Play();
                        }
                    }
                }
            }
            max = emptySlots.Length;

            if (crafted)
            {
                // Ingredients were successfully consumed to craft the potion -> do NOT refund
                ResetRecipeSelection(false);
            }
        }
    }

    public void Removed(int index)
    {
        if (emptySlots == null || icons == null || index < 0 || index >= icons.Length)
        {
            return;
        }
        maxTwo = emptySlots.Length;
        for (int i = 0; i < maxTwo; i++)
        {
            if (emptySlots[i] == null) continue;
            HintMessage hm = emptySlots[i].GetComponent<HintMessage>();
            if (emptySlots[i].sprite == icons[index] || (hm != null && hm.objectType == index + 20))
            {
                maxTwo = i;
                emptySlots[i].sprite = emptyIcon;
                if (hm != null)
                {
                    hm.objectType = 0;
                    hm.RefreshSkillLabel(true);
                }
            }
        }
        maxTwo = emptySlots.Length;
    }

    /// <summary>
    /// Returns a crafted potion (potionIndex 0..5) back to the first available Magic slot.
    /// Prevents losing potions when overwriting an occupied Hotbar slot (1-8)!
    /// </summary>
    public bool TryReturnPotion(int potionIndex)
    {
        if (emptySlots == null || icons == null || potionIndex < 0 || potionIndex >= icons.Length)
        {
            return false;
        }
        for (int i = 0; i < emptySlots.Length; i++)
        {
            if (emptySlots[i] == null) continue;
            HintMessage hm = emptySlots[i].GetComponent<HintMessage>();
            bool isEmpty = (emptySlots[i].sprite == emptyIcon) || (hm != null && hm.objectType == 0);
            if (isEmpty)
            {
                emptySlots[i].sprite = icons[potionIndex];
                emptySlots[i].color = Color.white;
                if (hm != null)
                {
                    hm.objectType = potionIndex + 20;
                    hm.RefreshSkillLabel(true);
                }
                return true;
            }
        }
        return false;
    }

    public void UpdateValues()
    {
        value += thisValue;
        expectedValue = values[itemID];
    }
}
