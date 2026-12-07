using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PotionItems : MonoBehaviour
{
    public GameObject theCanvas;
    public int objID;

    [HideInInspector]
    public Image thisImage;

    [HideInInspector]
    public Color32 startColor = new Color32(255, 255, 255, 160);
    [HideInInspector]
    public Color32 endColor = new Color32(255, 255, 255, 255);

    public GameObject inventory;
    private bool check = true;

    public bool IsSelected
    {
        get { return !check; }
    }

    void Awake()
    {
        thisImage = GetComponent<Image>();
    }

    // Start is called before the first frame update
    void Start()
    {
        if (thisImage == null) thisImage = GetComponent<Image>();
        thisImage.color = check ? startColor : endColor;
    }

    public void SelectIngredient()
    {
        if (!check) return;
        check = false;
        if (thisImage == null) thisImage = GetComponent<Image>();
        if (thisImage != null)
        {
            thisImage.color = endColor;
        }
        if (inventory != null)
        {
            InventoryItems inv = inventory.GetComponent<InventoryItems>();
            if (inv != null)
            {
                inv.currentID = objID;
                inv.CheckStatics();
            }
        }
    }

    public void ResetIngredient()
    {
        check = true;
        if (thisImage == null) thisImage = GetComponent<Image>();
        if (thisImage != null)
        {
            thisImage.color = startColor;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (theCanvas == null) return;
        CreatePotion cp = theCanvas.GetComponent<CreatePotion>();
        if (cp == null) return;

        if (cp.thisValue == objID && check == true)
        {
            SelectIngredient();
        }
        if (cp.thisValue == 0 && check == false)
        {
            ResetIngredient();
        }
    }
}
