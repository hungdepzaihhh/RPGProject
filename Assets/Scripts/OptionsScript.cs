using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class OptionsScript : MonoBehaviour
{
    public Slider musicSlider;
    public Slider soundFXSlider;
    public AudioMixer musicMixer;
    public AudioMixer soundFXMixer;

    public static float sfxVolumeMultiplier = 1.0f;
    private static readonly Dictionary<int, float> baseSfxVolumes = new Dictionary<int, float>();

    private const string MusicPrefKey = "AetherBlade_MusicVol";
    private const string SfxPrefKey = "AetherBlade_SfxVol";

    void Awake()
    {
        ApplyDefaultVeryHighQuality();
        float savedMusic = PlayerPrefs.GetFloat(MusicPrefKey, 0.85f);
        float savedSfx = PlayerPrefs.GetFloat(SfxPrefKey, 0.85f);
        AudioManager.musicVolumeMultiplier = Mathf.Clamp01(savedMusic);
        sfxVolumeMultiplier = Mathf.Clamp01(savedSfx);
    }

    void OnEnable()
    {
        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(AudioManager.musicVolumeMultiplier);
        }
        if (soundFXSlider != null)
        {
            soundFXSlider.SetValueWithoutNotify(sfxVolumeMultiplier);
        }
    }

    void Start()
    {
        ApplyDefaultVeryHighQuality();
        ApplyMusicVolume(AudioManager.musicVolumeMultiplier);
        ApplySFXVolume(sfxVolumeMultiplier);
    }

    private static void ApplyDefaultVeryHighQuality()
    {
        string[] names = QualitySettings.names;
        if (names == null || names.Length == 0) return;

        int targetIndex = Mathf.Min(4, names.Length - 1);
        for (int i = 0; i < names.Length; i++)
        {
            if (string.Equals(names[i].Trim(), "Very High", System.StringComparison.OrdinalIgnoreCase))
            {
                targetIndex = i;
                break;
            }
        }
        if (QualitySettings.GetQualityLevel() != targetIndex)
        {
            QualitySettings.SetQualityLevel(targetIndex, true);
        }
    }

    public void ChangeMusicVolume()
    {
        if (musicSlider == null) return;
        float val = Mathf.Clamp01(musicSlider.value);
        ApplyMusicVolume(val);
        PlayerPrefs.SetFloat(MusicPrefKey, val);
    }

    public void ChangeSoundFXVolume()
    {
        if (soundFXSlider == null) return;
        float val = Mathf.Clamp01(soundFXSlider.value);
        ApplySFXVolume(val);
        PlayerPrefs.SetFloat(SfxPrefKey, val);
    }

    private void ApplyMusicVolume(float val)
    {
        AudioManager.musicVolumeMultiplier = val;
        if (musicMixer != null)
        {
            float dummy;
            if (musicMixer.GetFloat("MusicVol", out dummy))
            {
                float db = val <= 0.001f ? -80f : Mathf.Log10(val) * 20f;
                musicMixer.SetFloat("MusicVol", db);
            }
        }
        AudioManager am = FindObjectOfType<AudioManager>();
        if (am != null)
        {
            am.RefreshVolumeNow();
        }
    }

    private void ApplySFXVolume(float val)
    {
        sfxVolumeMultiplier = val;
        if (soundFXMixer != null)
        {
            float dummy;
            if (soundFXMixer.GetFloat("SFXVol", out dummy))
            {
                float db = val <= 0.001f ? -80f : Mathf.Log10(val) * 20f;
                soundFXMixer.SetFloat("SFXVol", db);
            }
        }

        AudioSource[] sources = FindObjectsOfType<AudioSource>(true);
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource src = sources[i];
            if (src == null || src == AudioManager.MusicSource || src.GetComponent<AudioManager>() != null) continue;
            int id = src.GetInstanceID();
            if (!baseSfxVolumes.ContainsKey(id))
            {
                baseSfxVolumes[id] = src.volume > 0.001f ? src.volume : 1f;
            }
            src.volume = baseSfxVolumes[id] * val;
        }
    }

    public void BackToMainMenu()
    {
        PlayerPrefs.Save();
        Time.timeScale = 1f;
        PlayerMove.canMove = true;
        SaveScript.aggroEnemies = 0;
        SaveScript.enemiesOnScreen = 0;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        SceneManager.LoadScene(0);
    }
}
