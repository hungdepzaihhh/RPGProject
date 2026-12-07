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
            match.SelectIngredient();
            return true;
        }

        // Fallback if MagicBook is not present
        thisValue = objID;
        UpdateValues();
        return true;
    }

    public void ResetRecipeSelection()
    {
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

        if (expectedValue == value && value > 0)
        {
            bool crafted = false;
            max = emptySlots.Length;
            for (int i = 0; i < max; i++)
            {
                if (emptySlots[i].sprite == emptyIcon)
                {
                    max = i;
                    emptySlots[i].sprite = icons[itemID];
                    emptySlots[i].transform.gameObject.GetComponent<HintMessage>().objectType = itemID + 20;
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
                ResetRecipeSelection();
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
            if (emptySlots[i].sprite == icons[index])
            {
                maxTwo = i;
                emptySlots[i].sprite = emptyIcon;
                emptySlots[i].transform.gameObject.GetComponent<HintMessage>().objectType = 0;
            }
        }
        maxTwo = emptySlots.Length;
    }

    public void UpdateValues()
    {
        value += thisValue;
        expectedValue = values[itemID];
    }
}
