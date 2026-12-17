using UnityEngine;
using UnityEngine.UI;

public class DragonBossHealthUI : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    public Image healthFill;
    public Image damageTrailFill;
    public Text bossNameText;
    public Text phaseBadgeText;
    public Text hpValueText;

    private static DragonBossHealthUI instance;

    private bool isVisible = false;
    private float targetFill = 1f;
    private float trailDelayTimer = 0f;

    void Awake()
    {
        instance = this;
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        isVisible = false;
        gameObject.SetActive(false);
    }

    private static DragonBossHealthUI GetOrFind()
    {
        if (instance == null)
        {
            instance = FindObjectOfType<DragonBossHealthUI>(true);
        }
        return instance;
    }

    public static void ShowBossBar(int currentHp, float maxHp, bool isPhase2)
    {
        DragonBossHealthUI ui = GetOrFind();
        if (ui == null) return;
        ui.gameObject.SetActive(true);
        ui.isVisible = true;
        ui.SetValuesInternal(currentHp, maxHp, isPhase2, true);
    }

    public static void UpdateBossHealth(int currentHp, float maxHp, bool isPhase2)
    {
        DragonBossHealthUI ui = GetOrFind();
        if (ui == null) return;
        if (!ui.gameObject.activeSelf) ui.gameObject.SetActive(true);
        ui.isVisible = true;
        ui.SetValuesInternal(currentHp, maxHp, isPhase2, false);
    }

    public static void HideBossBar()
    {
        DragonBossHealthUI ui = GetOrFind();
        if (ui == null) return;
        ui.isVisible = false;
    }

    private void SetValuesInternal(int currentHp, float maxHp, bool isPhase2, bool snapTrail)
    {
        int clampedHp = Mathf.Max(0, currentHp);
        int maxInt = Mathf.Max(1, Mathf.RoundToInt(maxHp));
        float newFill = Mathf.Clamp01((float)clampedHp / Mathf.Max(1f, maxHp));

        if (newFill < targetFill - 0.001f)
        {
            trailDelayTimer = 0.28f;
        }
        targetFill = newFill;

        if (healthFill != null)
        {
            healthFill.fillAmount = targetFill;
            healthFill.color = isPhase2
                ? new Color32(235, 58, 38, 255)
                : new Color32(198, 28, 42, 255);
        }
        if (snapTrail && damageTrailFill != null)
        {
            damageTrailFill.fillAmount = targetFill;
        }
        if (bossNameText != null)
        {
            bossNameText.text = "RỒNG XANH CỔ ĐẠI";
        }
        if (phaseBadgeText != null)
        {
            phaseBadgeText.text = isPhase2 ? "GIAI ĐOẠN 2 - CUỒNG NỘ" : "KẺ CANH GIỮ ĐẤU TRƯỜNG";
            phaseBadgeText.color = isPhase2
                ? new Color32(255, 115, 75, 255)
                : new Color32(135, 225, 255, 235);
        }
        if (hpValueText != null)
        {
            hpValueText.text = clampedHp + " / " + maxInt;
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (canvasGroup != null)
        {
            float targetAlpha = isVisible ? 1f : 0f;
            float fadeSpeed = isVisible ? 3.5f : 2.2f;
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, fadeSpeed * dt);
            if (!isVisible && canvasGroup.alpha <= 0.01f)
            {
                canvasGroup.alpha = 0f;
                gameObject.SetActive(false);
                return;
            }
        }

        if (damageTrailFill != null)
        {
            if (trailDelayTimer > 0f)
            {
                trailDelayTimer -= dt;
            }
            else if (damageTrailFill.fillAmount > targetFill)
            {
                damageTrailFill.fillAmount = Mathf.MoveTowards(damageTrailFill.fillAmount, targetFill, 0.55f * dt);
            }
            else
            {
                damageTrailFill.fillAmount = targetFill;
            }
        }
    }
}
