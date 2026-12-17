using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DeedsScript : MonoBehaviour
{
    public GameObject inventoryObj;
    public Text[] deeds;
    public bool canUpdate = false;

    void OnEnable()
    {
        RefreshDeeds();
    }

    void Update()
    {
        if (canUpdate == true)
        {
            canUpdate = false;
            RefreshDeeds();
        }
    }

    public void RefreshDeeds()
    {
        if (inventoryObj == null || deeds == null)
        {
            return;
        }

        InventoryItems inv = inventoryObj.GetComponent<InventoryItems>();
        if (inv == null || inv.messages == null)
        {
            return;
        }

        int count = Mathf.Min(deeds.Length, inv.messages.Length);
        for (int i = 0; i < count; i++)
        {
            if (deeds[i] == null || inv.messages[i] == null)
            {
                continue;
            }

            string msg = inv.messages[i].text;
            if (!string.IsNullOrEmpty(msg) && msg != "blank")
            {
                deeds[i].text = msg;
                deeds[i].color = new Color32(255, 255, 255, 255);
            }
            else
            {
                deeds[i].text = "blank";
                deeds[i].color = new Color32(255, 255, 255, 0);
            }
        }
    }
}
