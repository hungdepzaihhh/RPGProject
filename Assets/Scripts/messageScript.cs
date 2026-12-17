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
    public GameObject inventoryObj;

    [HideInInspector]
    public int shopNum = 0;

    [HideInInspector]
    public string shopMessage = "";

    [HideInInspector]
    public TalkScript currentTalk;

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
        if (inventoryObj == null)
        {
            inventoryObj = GameObject.Find("InventoryCanvas");
        }
        ResetGreeting();
    }

    public void ResetGreeting()
    {
        if (shopOwnerMessage != null)
        {
            if (!shopOwnerMessage.gameObject.activeSelf) shopOwnerMessage.gameObject.SetActive(true);
            string playerName = string.IsNullOrEmpty(SaveScript.pname) || SaveScript.pname == "player" ? "lữ khách" : SaveScript.pname;
            shopOwnerMessage.text = "Xin chào " + playerName + ", ta có thể giúp gì cho ngươi?";
        }
    }

    public void Message1()
    {
        if (shopOwnerMessage != null && !shopOwnerMessage.gameObject.activeSelf)
        {
            shopOwnerMessage.gameObject.SetActive(true);
        }

        // Dynamic quest dialogue for Blacksmith (Aether Blade storyline) and Spells/Magic Wizards
        if (currentTalk != null && currentTalk.wizardQuest != TalkScript.WizardQuestType.None)
        {
            string dynamicReply = (currentTalk.wizardQuest == TalkScript.WizardQuestType.BlacksmithQuest)
                ? AetherQuestManager.HandleBlacksmithDialogue()
                : BookCollect.HandleWizardDialogue(currentTalk.wizardQuest);
            if (shopOwnerMessage != null)
            {
                shopOwnerMessage.text = dynamicReply;
            }
            return;
        }

        string reply = "Hiện quanh đây chưa có tin tức gì mới.";
        if (currentTalk != null)
        {
            bool alreadyDone = !string.IsNullOrEmpty(currentTalk.answer) && InventoryItems.IsDeedCompleted(currentTalk.answer);
            if (!currentTalk.IsRead && !alreadyDone && !string.IsNullOrEmpty(currentTalk.answer))
            {
                reply = currentTalk.answer;
                currentTalk.MarkRead();
                shopMessage = reply;
            }
            else
            {
                shopMessage = reply;
            }
        }
        else if (!string.IsNullOrEmpty(shopMessage))
        {
            reply = shopMessage;
        }

        if (shopOwnerMessage != null)
        {
            shopOwnerMessage.text = reply;
        }

        if (inventoryObj != null && reply != "Hiện quanh đây chưa có tin tức gì mới." && reply != "not much going on around here")
        {
            InventoryItems inv = inventoryObj.GetComponent<InventoryItems>();
            if (inv != null)
            {
                inv.UpdateMessages(reply);
            }
        }
    }

    public void Message2()
    {
        if (shopOwnerMessage != null)
        {
            shopOwnerMessage.text = "Hãy chọn vật phẩm ngươi cần từ danh sách.";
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
