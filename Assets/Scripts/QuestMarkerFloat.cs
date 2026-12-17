using UnityEngine;
using UnityEngine.UI;

public class QuestMarkerFloat : MonoBehaviour
{
    public TalkScript linkedTalk;
    public Text symbolText;
    public Image badgeImage;
    public CanvasGroup canvasGroup;

    public float bobAmplitude = 0.09f;
    public float bobSpeed = 3.0f;

    private Vector3 baseLocalPos;
    private Camera cachedCam;
    private float nextRefreshTime = 0f;
    private bool shouldPulse = false;

    private static readonly Color32 ColorNewQuest = new Color32(255, 214, 72, 255);     // Bright Gold (!)
    private static readonly Color32 ColorReadyQuest = new Color32(95, 248, 255, 255);   // Glowing Cyan (?)
    private static readonly Color32 ColorInProgress = new Color32(185, 198, 215, 215);  // Muted Silver (?)
    private static readonly Color32 ColorRumour = new Color32(255, 232, 168, 225);      // Warm Cream (!)

    private static readonly Color32 BgNewQuest = new Color32(36, 22, 6, 220);
    private static readonly Color32 BgReadyQuest = new Color32(8, 34, 46, 230);
    private static readonly Color32 BgInProgress = new Color32(24, 28, 36, 180);

    void Awake()
    {
        baseLocalPos = transform.localPosition;
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        ResolveTalkRef();
    }

    void OnEnable()
    {
        ResolveTalkRef();
        RefreshMarkerState();
    }

    private void ResolveTalkRef()
    {
        if (linkedTalk == null && transform.parent != null)
        {
            linkedTalk = transform.parent.GetComponentInChildren<TalkScript>(true);
        }
    }

    void Update()
    {
        if (Time.unscaledTime >= nextRefreshTime)
        {
            nextRefreshTime = Time.unscaledTime + 0.25f;
            RefreshMarkerState();
        }

        float bob = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        transform.localPosition = baseLocalPos + new Vector3(0f, bob, 0f);

        if (shouldPulse)
        {
            float pulse = 1.0f + Mathf.Sin(Time.time * 5.0f) * 0.10f;
            transform.localScale = Vector3.one * (0.0115f * pulse);
        }
        else
        {
            transform.localScale = Vector3.one * 0.0115f;
        }
    }

    void LateUpdate()
    {
        if (cachedCam == null || !cachedCam.isActiveAndEnabled)
        {
            cachedCam = Camera.main;
        }
        if (cachedCam != null)
        {
            transform.rotation = cachedCam.transform.rotation;
        }
    }

    public void RefreshMarkerState()
    {
        if (symbolText == null || canvasGroup == null) return;
        ResolveTalkRef();

        // Hide marker cleanly while dialogue box is open so it doesn't clutter conversation
        if (TalkScript.inShopTalk || linkedTalk == null)
        {
            canvasGroup.alpha = 0f;
            shouldPulse = false;
            return;
        }

        string sym = "";
        Color32 textCol = ColorNewQuest;
        Color32 bgCol = BgNewQuest;
        bool visible = false;
        shouldPulse = false;

        if (linkedTalk.wizardQuest == TalkScript.WizardQuestType.SpellsWizard)
        {
            if (BookCollect.spellsCollected)
            {
                visible = false;
            }
            else if (BookCollect.spellsBookUnlocked)
            {
                sym = "?";
                textCol = ColorReadyQuest;
                bgCol = BgReadyQuest;
                visible = true;
                shouldPulse = true;
            }
            else if (BookCollect.spellsQuestAccepted)
            {
                sym = "?";
                textCol = ColorInProgress;
                bgCol = BgInProgress;
                visible = true;
            }
            else
            {
                sym = "!";
                textCol = ColorNewQuest;
                bgCol = BgNewQuest;
                visible = true;
                shouldPulse = true;
            }
        }
        else if (linkedTalk.wizardQuest == TalkScript.WizardQuestType.MagicWizard)
        {
            if (BookCollect.magicCollected)
            {
                visible = false;
            }
            else if (BookCollect.magicBookUnlocked)
            {
                sym = "?";
                textCol = ColorReadyQuest;
                bgCol = BgReadyQuest;
                visible = true;
                shouldPulse = true;
            }
            else if (BookCollect.magicQuestAccepted)
            {
                sym = "?";
                textCol = ColorInProgress;
                bgCol = BgInProgress;
                visible = true;
            }
            else
            {
                sym = "!";
                textCol = ColorNewQuest;
                bgCol = BgNewQuest;
                visible = true;
                shouldPulse = true;
            }
        }
        else if (linkedTalk.wizardQuest == TalkScript.WizardQuestType.BlacksmithQuest)
        {
            if (AetherQuestManager.HasAetherBlade())
            {
                visible = false;
            }
            else if (AetherQuestManager.CanForgeAetherBlade())
            {
                sym = "?";
                textCol = ColorReadyQuest;
                bgCol = BgReadyQuest;
                visible = true;
                shouldPulse = true;
            }
            else if (AetherQuestManager.aetherQuestAccepted)
            {
                sym = "?";
                textCol = ColorInProgress;
                bgCol = BgInProgress;
                visible = true;
            }
            else
            {
                sym = "!";
                textCol = ColorNewQuest;
                bgCol = BgNewQuest;
                visible = true;
                shouldPulse = true;
            }
        }
        else
        {
            // Tavern Keeper: subtle cream '!' when they still have an unread story rumour
            if (!linkedTalk.IsRead)
            {
                sym = "!";
                textCol = ColorRumour;
                bgCol = BgNewQuest;
                visible = true;
            }
        }

        if (visible)
        {
            symbolText.text = sym;
            symbolText.color = textCol;
            if (badgeImage != null) badgeImage.color = bgCol;
            canvasGroup.alpha = 1f;
        }
        else
        {
            canvasGroup.alpha = 0f;
        }
    }
}
