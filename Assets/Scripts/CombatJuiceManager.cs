using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Centralized Combat "Game Juice" controller:
/// 1. Crisp World-Space Floating Damage & Status Numbers (Normal, Combo Finisher, Spell/Aether, Heal/Mana, Level Up)
/// 2. Post-Cinemachine Camera Shake (runs at DefaultExecutionOrder(200) so it never fights CinemachineBrain)
/// 3. Dodge Roll Dust Puff & Level-Up Golden Burst VFX + Audio
/// </summary>
[DefaultExecutionOrder(200)]
public class CombatJuiceManager : MonoBehaviour
{
    public enum PopupKind
    {
        MeleeNormal,
        ComboFinisher,
        SpellOrAether,
        Heal,
        Mana,
        LevelUp,
        PlayerDamaged
    }

    public static CombatJuiceManager Instance { get; private set; }

    [Header("Assets wired by Editor Setup")]
    public Font popupFont;
    public GameObject rollDustPrefab;
    public GameObject finisherSparkPrefab;
    public GameObject levelUpVfxPrefab;
    public AudioClip levelUpClip;

    private float shakeIntensity = 0f;
    private float shakeDuration = 0f;
    private float shakeTimer = 0f;
    private Vector3 lastAppliedShakeOffset = Vector3.zero;
    private AudioSource sfxSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private static CombatJuiceManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        Camera cam = Camera.main;
        GameObject host = cam != null ? cam.gameObject : new GameObject("CombatJuiceManager");
        CombatJuiceManager existing = host.GetComponent<CombatJuiceManager>();
        Instance = existing != null ? existing : host.AddComponent<CombatJuiceManager>();
        return Instance;
    }

    private void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // First undo previous frame's offset in case Cinemachine isn't overwriting this frame
        if (lastAppliedShakeOffset.sqrMagnitude > 0.000001f)
        {
            lastAppliedShakeOffset = Vector3.zero;
        }

        if (shakeTimer > 0f && Time.timeScale > 0f)
        {
            shakeTimer -= Time.deltaTime;
            float norm = Mathf.Clamp01(shakeTimer / Mathf.Max(0.01f, shakeDuration));
            float amp = shakeIntensity * norm * norm;
            float sx = (Mathf.PerlinNoise(Time.time * 38f, 1.3f) - 0.5f) * 2f * amp;
            float sy = (Mathf.PerlinNoise(7.1f, Time.time * 38f) - 0.5f) * 2f * amp;
            Vector3 offset = cam.transform.right * sx + cam.transform.up * sy;
            cam.transform.position += offset;
            lastAppliedShakeOffset = offset;
        }
    }

    public static void TriggerCameraShake(float intensity, float duration)
    {
        CombatJuiceManager mgr = EnsureInstance();
        if (intensity >= mgr.shakeIntensity || mgr.shakeTimer <= 0f)
        {
            mgr.shakeIntensity = Mathf.Clamp(intensity, 0.03f, 0.65f);
            mgr.shakeDuration = Mathf.Max(0.05f, duration);
            mgr.shakeTimer = mgr.shakeDuration;
        }
    }

    public static void SpawnDamagePopup(Vector3 worldPos, int damageAmount, PopupKind kind)
    {
        if (damageAmount <= 0) return;
        string label = damageAmount.ToString();
        Color col = Color.white;
        float scale = 1.0f;

        switch (kind)
        {
            case PopupKind.ComboFinisher:
                label = damageAmount + "!";
                col = new Color32(255, 218, 72, 255);
                scale = 1.32f;
                break;
            case PopupKind.SpellOrAether:
                col = new Color32(110, 243, 255, 255);
                scale = 1.12f;
                break;
            case PopupKind.Heal:
                label = "+" + damageAmount + "% HP";
                col = new Color32(95, 255, 145, 255);
                scale = 1.05f;
                break;
            case PopupKind.Mana:
                label = "+" + damageAmount + "% MP";
                col = new Color32(116, 200, 255, 255);
                scale = 1.05f;
                break;
            case PopupKind.PlayerDamaged:
                label = "-" + damageAmount;
                col = new Color32(255, 95, 85, 255);
                scale = 0.96f;
                break;
            default:
                col = new Color32(255, 252, 240, 255);
                scale = 1.0f;
                break;
        }

        SpawnTextPopup(worldPos, label, col, scale);
    }

    public static void SpawnTextPopup(Vector3 worldPos, string textValue, Color color, float scaleMultiplier = 1.0f)
    {
        CombatJuiceManager mgr = EnsureInstance();
        if (mgr == null || string.IsNullOrEmpty(textValue)) return;

        Vector3 jitter = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.05f, 0.28f), Random.Range(-0.35f, 0.35f));
        GameObject root = new GameObject("FloatingPopup");
        root.transform.position = worldPos + jitter;

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 55;

        RectTransform crt = root.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(260f, 80f);
        crt.localScale = Vector3.one * (0.0155f * scaleMultiplier);

        GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        txtGo.transform.SetParent(root.transform, false);
        RectTransform trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        Text txt = txtGo.GetComponent<Text>();
        txt.font = mgr.popupFont != null ? mgr.popupFont : Resources.GetBuiltinResource<Font>("Arial.ttf");
        txt.fontSize = 44;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.raycastTarget = false;
        txt.color = color;
        txt.text = textValue;

        UnityEngine.UI.Outline outline = txtGo.AddComponent<UnityEngine.UI.Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.92f);
        outline.effectDistance = new Vector2(2.4f, -2.4f);

        FloatingPopupMotion motion = root.AddComponent<FloatingPopupMotion>();
        motion.Init(txt, outline, 0.85f, 1.35f, scaleMultiplier);
    }

    public static void SpawnRollDust(Vector3 footPos)
    {
        CombatJuiceManager mgr = EnsureInstance();
        if (mgr != null && mgr.rollDustPrefab != null)
        {
            GameObject dust = Instantiate(mgr.rollDustPrefab, footPos + Vector3.up * 0.12f, Quaternion.identity);
            dust.transform.localScale = Vector3.one * 0.65f;
            Destroy(dust, 1.15f);
        }
    }

    public static void SpawnFinisherVfx(Vector3 hitPos)
    {
        CombatJuiceManager mgr = EnsureInstance();
        if (mgr != null && mgr.finisherSparkPrefab != null)
        {
            GameObject vfx = Instantiate(mgr.finisherSparkPrefab, hitPos + Vector3.up * 0.9f, Quaternion.identity);
            vfx.transform.localScale = Vector3.one * 0.85f;
            Destroy(vfx, 1.0f);
        }
        TriggerCameraShake(0.11f, 0.12f);
    }

    public static void TriggerLevelUpEffect()
    {
        CombatJuiceManager mgr = EnsureInstance();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        Vector3 pos = player.transform.position;
        if (mgr.levelUpVfxPrefab != null)
        {
            GameObject burst = Instantiate(mgr.levelUpVfxPrefab, pos + Vector3.up * 1.1f, Quaternion.identity);
            burst.transform.SetParent(player.transform, true);
            burst.transform.localScale = Vector3.one * 1.35f;
            Destroy(burst, 2.2f);
        }

        SpawnTextPopup(pos + Vector3.up * 2.5f, "LÊN CẤP!", new Color32(255, 232, 92, 255), 1.48f);
        TriggerCameraShake(0.14f, 0.16f);

        if (mgr.sfxSource != null && mgr.levelUpClip != null)
        {
            mgr.sfxSource.PlayOneShot(mgr.levelUpClip, Mathf.Clamp01(OptionsScript.sfxVolumeMultiplier) * 0.85f);
        }
    }
}

public class FloatingPopupMotion : MonoBehaviour
{
    private Text textComp;
    private UnityEngine.UI.Outline outlineComp;
    private float duration = 0.85f;
    private float riseHeight = 1.35f;
    private float baseScale = 0.0155f;
    private float elapsed = 0f;
    private Vector3 startPos;
    private Color baseTextColor;
    private Color baseOutlineColor;

    public void Init(Text txt, UnityEngine.UI.Outline outl, float dur, float rise, float scaleMult)
    {
        textComp = txt;
        outlineComp = outl;
        duration = dur;
        riseHeight = rise;
        baseScale = 0.0155f * scaleMult;
        startPos = transform.position;
        baseTextColor = txt.color;
        baseOutlineColor = outl != null ? outl.effectColor : Color.black;
    }

    private void LateUpdate()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));

        // Ease-out upward float
        float easeY = 1f - (1f - t) * (1f - t);
        transform.position = startPos + Vector3.up * (riseHeight * easeY);

        // Quick punch-in scale then settle
        float pop = t < 0.16f
            ? Mathf.Lerp(0.65f, 1.24f, t / 0.16f)
            : Mathf.Lerp(1.24f, 0.96f, (t - 0.16f) / 0.84f);
        transform.localScale = Vector3.one * (baseScale * pop);

        // Always face camera cleanly
        Camera cam = Camera.main;
        if (cam != null)
        {
            transform.rotation = cam.transform.rotation;
        }

        // Fade out during last 38% of lifetime
        float alpha = t > 0.62f ? Mathf.Clamp01(1f - (t - 0.62f) / 0.38f) : 1f;
        if (textComp != null)
        {
            Color c = baseTextColor;
            c.a = alpha;
            textComp.color = c;
        }
        if (outlineComp != null)
        {
            Color oc = baseOutlineColor;
            oc.a = alpha * 0.92f;
            outlineComp.effectColor = oc;
        }

        if (elapsed >= duration)
        {
            Destroy(gameObject);
        }
    }
}
