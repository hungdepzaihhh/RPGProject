using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DeathScreen : MonoBehaviour
{
    public CanvasGroup canvasGroup;
    public AudioClip deathSound;
    public float fadeDuration = 0.85f;
    public float holdDuration = 1.6f;

    private bool isDying = false;

    void Awake()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    void Update()
    {
        if (!isDying && SaveScript.playerHealth <= 0f)
        {
            isDying = true;
            PlayerMove.canMove = false;
            StartCoroutine(FadeAndReturnToMenu());
        }
    }

    IEnumerator FadeAndReturnToMenu()
    {
        AudioManager.PlayDefeatJingle();
        if (deathSound != null)
        {
            GameObject invObj = GameObject.Find("InventoryCanvas");
            AudioSource src = invObj != null ? invObj.GetComponent<AudioSource>() : null;
            if (src != null)
            {
                src.PlayOneShot(deathSound, OptionsScript.sfxVolumeMultiplier);
            }
        }

        canvasGroup.blocksRaycasts = true;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, fadeDuration));
            yield return null;
        }
        canvasGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(holdDuration);

        SaveScript.playerHealth = 1.0f;
        SaveScript.aggroEnemies = 0;
        SaveScript.enemiesOnScreen = 0;
        Time.timeScale = 1f;
        PlayerMove.canMove = true;
        Cursor.visible = true;
        SceneManager.LoadScene(0);
    }
}
