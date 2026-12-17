using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TalkScript : MonoBehaviour
{
    public enum WizardQuestType
    {
        None = 0,
        SpellsWizard = 1,
        MagicWizard = 2,
        BlacksmithQuest = 3
    }

    public GameObject messageBox;
    public GameObject question;
    public int tavernNumber = 0;
    public string answer = "Hiện quanh đây chưa có tin tức gì mới.";
    public WizardQuestType wizardQuest = WizardQuestType.None;
    public static bool inShopTalk = false;

    private bool read = false;
    private GameObject miniMapView;
    private GameObject miniMapCompass;

    public bool IsRead { get { return read; } }

    void Awake()
    {
        if (wizardQuest == WizardQuestType.None && transform.parent != null)
        {
            string pName = transform.parent.name;
            if (pName.Contains("Spells Wizard"))
            {
                wizardQuest = WizardQuestType.SpellsWizard;
            }
            else if (pName.Contains("Magic Wizard"))
            {
                wizardQuest = WizardQuestType.MagicWizard;
            }
            else if (pName.Contains("Blacksmith"))
            {
                wizardQuest = WizardQuestType.BlacksmithQuest;
            }
        }
    }

    void Start()
    {
        inShopTalk = false;
        miniMapView = GameObject.FindGameObjectWithTag("MiniMapItem");
        miniMapCompass = GameObject.FindGameObjectWithTag("Compass");
    }

    public void MarkRead()
    {
        read = true;
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (messageBox != null)
            {
                messageBox.SetActive(true);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            inShopTalk = true;
            if (miniMapView != null) miniMapView.SetActive(false);
            if (miniMapCompass != null) miniMapCompass.SetActive(false);

            if (messageBox != null)
            {
                messageScript[] scripts = messageBox.GetComponentsInChildren<messageScript>(true);
                for (int i = 0; i < scripts.Length; i++)
                {
                    scripts[i].shopNum = tavernNumber;
                    scripts[i].currentTalk = this;
                    scripts[i].shopMessage = read ? "Hiện quanh đây chưa có tin tức gì mới." : answer;
                    if (i == 0)
                    {
                        scripts[i].ResetGreeting();
                    }
                }
            }
            if (question != null)
            {
                messageScript qms = question.GetComponent<messageScript>();
                if (qms != null)
                {
                    qms.currentTalk = this;
                    qms.shopMessage = read ? "Hiện quanh đây chưa có tin tức gì mới." : answer;
                }
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            inShopTalk = false;
            if (messageBox != null)
            {
                messageBox.SetActive(false);
            }
            if (miniMapView != null) miniMapView.SetActive(true);
            if (miniMapCompass != null) miniMapCompass.SetActive(true);
        }
    }
}
