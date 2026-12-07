using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class messageScript : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Text buttonText;
    public Text shopOwnerMessage;
    public Color32 messageOff;
    public Color32 messageOn;
    public GameObject[] shopUI;

    [HideInInspector]
    public int shopNum = 0;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (buttonText != null)
        {
            buttonText.color = messageOn;
        }
        PlayerMove.canMove = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (buttonText != null)
        {
            buttonText.color = messageOff;
        }
        PlayerMove.canMove = true;
    }

    private void OnDisable()
    {
        if (buttonText != null)
        {
            buttonText.color = messageOff;
        }
        PlayerMove.canMove = true;
    }

    // Start is called before the first frame update
    void Start()
    {
        if (shopOwnerMessage != null)
        {
            string playerName = string.IsNullOrEmpty(SaveScript.pname) ? "traveler" : SaveScript.pname;
            shopOwnerMessage.text = "hello " + playerName + " how can i help you";
        }
    }

    public void Message1()
    {
        if (shopOwnerMessage != null)
        {
            shopOwnerMessage.text = "not much going on around here";
        }
    }

    public void Message2()
    {
        if (shopOwnerMessage != null)
        {
            shopOwnerMessage.text = "select items from the list";
        }
        if (shopUI != null && shopNum >= 0 && shopNum < shopUI.Length && shopUI[shopNum] != null)
        {
            shopUI[shopNum].SetActive(true);
            BuyScript buy = shopUI[shopNum].GetComponent<BuyScript>();
            if (buy != null)
            {
                buy.UpdateGold();
            }
        }
    }

    void Update()
    {
        if (PlayerMove.canMove == true && PlayerMove.moving == true)
        {
            if (shopUI != null && shopNum >= 0 && shopNum < shopUI.Length && shopUI[shopNum] != null)
            {
                shopUI[shopNum].SetActive(false);
            }
        }
    }
}
