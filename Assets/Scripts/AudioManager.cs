using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static float musicVolumeMultiplier = 0.85f;
    public static AudioSource MusicSource;

    private static AudioManager instance;

    private AudioSource audioPlayer;
    private AudioSource crossfadePlayer;
    private AudioSource jinglePlayer;

    public AudioClip mainLoop;
    public AudioClip tavernLoop;
    public AudioClip battleLoop;
    public AudioClip blacksmithLoop;
    public AudioClip wizardLoop;

    [Header("Dedicated Boss & Event Audio (C1)")]
    public AudioClip spiderBossLoop;
    public AudioClip dragonPhase1Loop;
    public AudioClip dragonPhase2Loop;
    public AudioClip victoryJingle;
    public AudioClip defeatJingle;

    public float crossFadeDuration = 0.85f;
    public int musicState = 1;

    [HideInInspector]
    public bool canPlay = true;

    // Boss priority override (6 = Spider Boss, 7 = Dragon Phase 1, 8 = Dragon Phase 2, 0 = none)
    private int activeBossState = 0;
    private int lastAppliedEffectiveState = -1;
    private float currentBaseVolume = 0.6f;
    private Coroutine crossFadeCoroutine;
    private bool usingPrimary = true;

    void Awake()
    {
        instance = this;
        audioPlayer = GetComponent<AudioSource>();
        MusicSource = audioPlayer;
        EnsureCompanionSources();
    }

    void Start()
    {
        instance = this;
        if (audioPlayer == null) audioPlayer = GetComponent<AudioSource>();
        MusicSource = audioPlayer;
        EnsureCompanionSources();
        RefreshVolumeNow();
    }

    private void EnsureCompanionSources()
    {
        if (audioPlayer == null) return;

        if (crossfadePlayer == null)
        {
            AudioSource[] existing = GetComponents<AudioSource>();
            if (existing.Length >= 2)
            {
                crossfadePlayer = existing[1];
            }
            else
            {
                crossfadePlayer = gameObject.AddComponent<AudioSource>();
            }
            crossfadePlayer.outputAudioMixerGroup = audioPlayer.outputAudioMixerGroup;
            crossfadePlayer.playOnAwake = false;
            crossfadePlayer.loop = true;
            crossfadePlayer.spatialBlend = 0f;
            crossfadePlayer.volume = 0f;
        }

        if (jinglePlayer == null)
        {
            AudioSource[] existing = GetComponents<AudioSource>();
            if (existing.Length >= 3)
            {
                jinglePlayer = existing[2];
            }
            else
            {
                jinglePlayer = gameObject.AddComponent<AudioSource>();
            }
            jinglePlayer.playOnAwake = false;
            jinglePlayer.loop = false;
            jinglePlayer.spatialBlend = 0f;
        }
    }

    public static void SetBossMusicState(int bossState)
    {
        if (instance == null)
        {
            instance = FindObjectOfType<AudioManager>();
        }
        if (instance == null) return;

        if (instance.activeBossState == bossState) return;
        instance.activeBossState = bossState;
        instance.canPlay = true;
    }

    public static void PlayVictoryJingle()
    {
        if (instance == null) instance = FindObjectOfType<AudioManager>();
        if (instance == null) return;
        instance.activeBossState = 0;
        instance.musicState = 1;
        instance.canPlay = true;
        if (instance.jinglePlayer != null && instance.victoryJingle != null)
        {
            instance.jinglePlayer.PlayOneShot(instance.victoryJingle, Mathf.Clamp01(OptionsScript.sfxVolumeMultiplier) * 0.95f);
        }
    }

    public static void PlayDefeatJingle()
    {
        if (instance == null) instance = FindObjectOfType<AudioManager>();
        if (instance == null) return;
        instance.activeBossState = 0;
        if (instance.crossFadeCoroutine != null)
        {
            instance.StopCoroutine(instance.crossFadeCoroutine);
            instance.crossFadeCoroutine = null;
        }
        if (instance.audioPlayer != null) instance.audioPlayer.volume *= 0.25f;
        if (instance.crossfadePlayer != null) instance.crossfadePlayer.volume *= 0.25f;
        if (instance.jinglePlayer != null && instance.defeatJingle != null)
        {
            instance.jinglePlayer.PlayOneShot(instance.defeatJingle, Mathf.Clamp01(OptionsScript.sfxVolumeMultiplier) * 0.95f);
        }
    }

    public void RefreshVolumeNow()
    {
        float vol = currentBaseVolume * Mathf.Clamp01(musicVolumeMultiplier);
        AudioSource active = GetActiveMusicSource();
        if (active != null && crossFadeCoroutine == null)
        {
            active.volume = vol;
        }
    }

    private AudioSource GetActiveMusicSource()
    {
        return usingPrimary ? audioPlayer : crossfadePlayer;
    }

    private AudioSource GetInactiveMusicSource()
    {
        return usingPrimary ? crossfadePlayer : audioPlayer;
    }

    void Update()
    {
        if (canPlay && audioPlayer != null)
        {
            canPlay = false;
            int effectiveState = activeBossState > 0 ? activeBossState : musicState;
            if (effectiveState == lastAppliedEffectiveState && GetActiveMusicSource() != null && GetActiveMusicSource().isPlaying)
            {
                return;
            }

            AudioClip targetClip = ResolveClipForState(effectiveState, out float targetVol);
            if (targetClip == null)
            {
                // Clean fallback to standard battle/main loop if optional clip is unassigned
                targetClip = effectiveState >= 6 ? (battleLoop != null ? battleLoop : mainLoop) : mainLoop;
                targetVol = effectiveState >= 6 ? 0.42f : 0.6f;
            }

            if (targetClip != null)
            {
                lastAppliedEffectiveState = effectiveState;
                currentBaseVolume = targetVol;
                StartSmoothCrossFade(targetClip, targetVol);
            }
        }
    }

    private AudioClip ResolveClipForState(int state, out float targetVol)
    {
        switch (state)
        {
            case 1: targetVol = 0.58f; return mainLoop;
            case 2: targetVol = 0.42f; return tavernLoop;
            case 3: targetVol = 0.36f; return battleLoop;
            case 4: targetVol = 0.42f; return blacksmithLoop;
            case 5: targetVol = 0.42f; return wizardLoop;
            case 6: targetVol = 0.95f; return spiderBossLoop;
            case 7: targetVol = 0.58f; return dragonPhase1Loop;
            case 8: targetVol = 0.62f; return dragonPhase2Loop;
            default: targetVol = 0.58f; return mainLoop;
        }
    }

    private void StartSmoothCrossFade(AudioClip nextClip, float targetBaseVol)
    {
        EnsureCompanionSources();
        AudioSource outgoing = GetActiveMusicSource();
        AudioSource incoming = GetInactiveMusicSource();

        // If outgoing is already playing this exact clip, just adjust volume cleanly
        if (outgoing != null && outgoing.clip == nextClip && outgoing.isPlaying)
        {
            RefreshVolumeNow();
            return;
        }

        // First track startup (no music playing yet): play directly on primary with gentle fade-in
        if (outgoing == null || !outgoing.isPlaying || incoming == null)
        {
            if (audioPlayer != null)
            {
                usingPrimary = true;
                MusicSource = audioPlayer;
                audioPlayer.clip = nextClip;
                audioPlayer.loop = true;
                audioPlayer.volume = targetBaseVol * Mathf.Clamp01(musicVolumeMultiplier);
                audioPlayer.Play();
            }
            return;
        }

        if (crossFadeCoroutine != null)
        {
            StopCoroutine(crossFadeCoroutine);
        }
        crossFadeCoroutine = StartCoroutine(CrossFadeRoutine(outgoing, incoming, nextClip, targetBaseVol));
    }

    private IEnumerator CrossFadeRoutine(AudioSource outgoing, AudioSource incoming, AudioClip nextClip, float targetBaseVol)
    {
        usingPrimary = !usingPrimary;
        MusicSource = incoming;

        incoming.clip = nextClip;
        incoming.loop = true;
        incoming.volume = 0f;
        incoming.Play();

        float startOutVol = outgoing.volume;
        float duration = Mathf.Max(0.15f, crossFadeDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float targetFinalVol = targetBaseVol * Mathf.Clamp01(musicVolumeMultiplier);
            outgoing.volume = Mathf.Lerp(startOutVol, 0f, t);
            incoming.volume = Mathf.Lerp(0f, targetFinalVol, t);
            yield return null;
        }

        outgoing.volume = 0f;
        outgoing.Stop();
        incoming.volume = targetBaseVol * Mathf.Clamp01(musicVolumeMultiplier);
        crossFadeCoroutine = null;
    }
}
