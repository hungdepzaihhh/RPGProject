using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class StoryPrologueUI : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    public Text chapterTagText;
    public Text titleText;
    public Text bodyText;
    public Text pageIndicatorText;
    public Text nextButtonLabel;
    public Button nextButton;
    public Button skipButton;

    private static readonly string[] PageChapters = new string[]
    {
        "CHƯƠNG MỞ ĐẦU",
        "CHƯƠNG MỞ ĐẦU"
    };

    private static readonly string[] PageTitles = new string[]
    {
        "VÙNG ĐẤT AETHERIA",
        "KHỞI ĐẦU HÀNH TRÌNH"
    };

    private static readonly string[] PageBodies = new string[]
    {
        "Thuở xưa, hòn đảo này là miền đất thanh bình nơi con người và ma thuật cổ xưa cùng tồn tại.\n\nThế nhưng sự yên bình ấy đã tan vỡ vào ngày Rồng Xanh Cổ Đại giáng xuống phương Bắc.",
        "Bóng tối lan rộng, lũ quái vật trỗi dậy khắp các nẻo đường, còn Đấu trường Tây Bắc bị giam cầm dưới một kết giới huyền bí.\n\nHành trình khám phá và giải phóng hòn đảo của ngươi bắt đầu từ chính bờ biển này."
    };

    private static bool shownThisPlaythrough = false;

    private int currentPage = 0;
    private bool isOpen = false;
    private bool isClosing = false;
    private GameObject miniMapView;
    private GameObject miniMapCompass;

    public static void ResetForNewGame()
    {
        shownThisPlaythrough = false;
    }

    void Awake()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        if (nextButton != null)
        {
            nextButton.onClick.RemoveListener(OnNextClicked);
            nextButton.onClick.AddListener(OnNextClicked);
        }
        if (skipButton != null)
        {
            skipButton.onClick.RemoveListener(OnSkipClicked);
            skipButton.onClick.AddListener(OnSkipClicked);
        }

        // Show Prologue strictly on New Game (never when Continuing from a Save File!)
        bool shouldShow = SaveScript.showPrologueOnStart
            || (!SaveScript.isContinuing && !SaveScript.continueData && !SaveScript.hasSavedPosition && !shownThisPlaythrough);

        if (shouldShow)
        {
            SaveScript.showPrologueOnStart = false;
            shownThisPlaythrough = true;
            isOpen = true;
            isClosing = false;
            currentPage = 0;
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
            gameObject.SetActive(true);
            RenderCurrentPage();
        }
        else
        {
            isOpen = false;
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            gameObject.SetActive(false);
        }
    }

    void Start()
    {
        if (!isOpen) return;

        miniMapView = GameObject.FindGameObjectWithTag("MiniMapItem");
        miniMapCompass = GameObject.FindGameObjectWithTag("Compass");
        if (miniMapView != null) miniMapView.SetActive(false);
        if (miniMapCompass != null) miniMapCompass.SetActive(false);

        PlayerMove.canMove = false;
        Time.timeScale = 0f;
        StartCoroutine(FadeCanvas(0f, 1f, 0.35f, false));
    }

    void Update()
    {
        if (!isOpen || isClosing) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
        {
            OnSkipClicked();
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            OnNextClicked();
        }
    }

    private void RenderCurrentPage()
    {
        int idx = Mathf.Clamp(currentPage, 0, PageTitles.Length - 1);
        if (chapterTagText != null) chapterTagText.text = PageChapters[idx];
        if (titleText != null) titleText.text = PageTitles[idx];
        if (bodyText != null) bodyText.text = PageBodies[idx];
        if (pageIndicatorText != null) pageIndicatorText.text = (idx + 1) + " / " + PageTitles.Length;
        if (nextButtonLabel != null)
        {
            nextButtonLabel.text = (idx >= PageTitles.Length - 1) ? "BẮT ĐẦU PHIÊU LƯU" : "TIẾP TỤC";
        }
    }

    public void OnNextClicked()
    {
        if (!isOpen || isClosing) return;
        if (currentPage < PageTitles.Length - 1)
        {
            currentPage++;
            RenderCurrentPage();
        }
        else
        {
            ClosePrologue();
        }
    }

    public void OnSkipClicked()
    {
        if (!isOpen || isClosing) return;
        ClosePrologue();
    }

    private void ClosePrologue()
    {
        if (isClosing) return;
        isClosing = true;
        canvasGroup.interactable = false;
        StartCoroutine(FadeCanvas(canvasGroup.alpha, 0f, 0.28f, true));
    }

    private IEnumerator FadeCanvas(float from, float to, float duration, bool hideOnDone)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));
            yield return null;
        }
        canvasGroup.alpha = to;

        if (hideOnDone)
        {
            isOpen = false;
            isClosing = false;
            canvasGroup.blocksRaycasts = false;
            if (miniMapView != null) miniMapView.SetActive(true);
            if (miniMapCompass != null) miniMapCompass.SetActive(true);
            Time.timeScale = 1f;
            PlayerMove.canMove = true;
            gameObject.SetActive(false);
        }
    }
}
