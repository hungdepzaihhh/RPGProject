using UnityEngine;

/// <summary>
/// Dynamically transitions Skybox, Directional Light, and Ambient Light during the Ancient Blue Dragon boss fight:
/// - Normal exploration: default terrain skybox & sunlight
/// - Dragon Phase 1 / Phase 2: dramatic crimson-storm Doomsday skybox & fiery lighting
/// - Dragon Victory: bright celebratory Newdawn golden skybox & warm sunlight
/// </summary>
public class BossAtmosphereController : MonoBehaviour
{
    public static BossAtmosphereController Instance { get; private set; }

    [Header("Skyboxes (from TGU Skybox Pack)")]
    public Material doomsdaySkybox;
    public Material victorySkybox;

    [Header("Lighting Reference")]
    public Light mainDirectionalLight;

    [Header("Transition Speed")]
    public float lerpSpeed = 2.2f;

    private Material defaultSkybox;
    private Color defaultLightColor = Color.white;
    private float defaultLightIntensity = 1.0f;
    private Color defaultAmbientColor = new Color(0.55f, 0.55f, 0.6f);
    private Color defaultFogColor = new Color(0.5f, 0.6f, 0.7f);

    private enum AtmosphereMode { Normal, DragonPhase1, DragonPhase2, Victory }
    private AtmosphereMode currentMode = AtmosphereMode.Normal;
    private bool victoryLocked = false;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        defaultSkybox = RenderSettings.skybox;
        defaultAmbientColor = RenderSettings.ambientLight;
        defaultFogColor = RenderSettings.fogColor;

        if (mainDirectionalLight == null)
        {
            Light[] lights = FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    mainDirectionalLight = lights[i];
                    break;
                }
            }
        }

        if (mainDirectionalLight != null)
        {
            defaultLightColor = mainDirectionalLight.color;
            defaultLightIntensity = mainDirectionalLight.intensity;
        }

        if (AetherQuestManager.dragonDefeated)
        {
            ApplyVictoryAtmosphere();
        }
    }

    private void Update()
    {
        Color targetLightCol = defaultLightColor;
        float targetLightInt = defaultLightIntensity;
        Color targetAmbient = defaultAmbientColor;
        Color targetFog = defaultFogColor;

        switch (currentMode)
        {
            case AtmosphereMode.DragonPhase1:
                targetLightCol = new Color(1.0f, 0.62f, 0.44f);
                targetLightInt = Mathf.Max(0.75f, defaultLightIntensity * 0.84f);
                targetAmbient = new Color(0.32f, 0.18f, 0.22f);
                targetFog = new Color(0.36f, 0.16f, 0.14f);
                break;

            case AtmosphereMode.DragonPhase2:
                targetLightCol = new Color(1.0f, 0.40f, 0.26f);
                targetLightInt = Mathf.Max(0.68f, defaultLightIntensity * 0.74f);
                targetAmbient = new Color(0.38f, 0.13f, 0.16f);
                targetFog = new Color(0.44f, 0.12f, 0.10f);
                break;

            case AtmosphereMode.Victory:
                targetLightCol = new Color(1.0f, 0.95f, 0.82f);
                targetLightInt = Mathf.Min(1.25f, defaultLightIntensity * 1.12f);
                targetAmbient = new Color(0.62f, 0.60f, 0.54f);
                targetFog = new Color(0.72f, 0.78f, 0.86f);
                break;
        }

        float t = Mathf.Clamp01(Time.deltaTime * lerpSpeed);
        if (mainDirectionalLight != null)
        {
            mainDirectionalLight.color = Color.Lerp(mainDirectionalLight.color, targetLightCol, t);
            mainDirectionalLight.intensity = Mathf.Lerp(mainDirectionalLight.intensity, targetLightInt, t);
        }
        RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, targetAmbient, t);
        RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, targetFog, t);
    }

    public static void SetDragonBattleState(bool active, bool phase2)
    {
        if (Instance == null || Instance.victoryLocked) return;

        AtmosphereMode next = !active
            ? AtmosphereMode.Normal
            : (phase2 ? AtmosphereMode.DragonPhase2 : AtmosphereMode.DragonPhase1);

        if (Instance.currentMode == next) return;
        Instance.currentMode = next;

        Material targetSky = (next == AtmosphereMode.Normal) ? Instance.defaultSkybox : Instance.doomsdaySkybox;
        if (targetSky != null && RenderSettings.skybox != targetSky)
        {
            RenderSettings.skybox = targetSky;
            DynamicGI.UpdateEnvironment();
        }
    }

    public static void OnDragonVictory()
    {
        if (Instance == null) return;
        Instance.ApplyVictoryAtmosphere();
    }

    private void ApplyVictoryAtmosphere()
    {
        victoryLocked = true;
        currentMode = AtmosphereMode.Victory;
        if (victorySkybox != null && RenderSettings.skybox != victorySkybox)
        {
            RenderSettings.skybox = victorySkybox;
            DynamicGI.UpdateEnvironment();
        }
    }
}
