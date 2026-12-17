using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuScript : MonoBehaviour
{
    public GameObject continueButton;
    public GameObject loadingScreen;
    public GameObject saveObject;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (loadingScreen != null)
        {
            loadingScreen.SetActive(false);
        }

        if (continueButton != null)
        {
            continueButton.SetActive(SaveScript.HasSaveFile());
        }
    }

    public void ContinueGame()
    {
        if (!SaveScript.HasSaveFile()) return;

        if (loadingScreen != null)
        {
            loadingScreen.SetActive(true);
        }
        if (saveObject != null)
        {
            saveObject.SetActive(true);
        }

        SaveScript.continueData = true;
        SaveScript.LoadFromFileEarly();
        StartCoroutine(WaitToLoad(2));
    }

    public void NewGame()
    {
        if (loadingScreen != null)
        {
            loadingScreen.SetActive(true);
        }
        SaveScript.StartNewGameReset();
        StartCoroutine(WaitToLoad(1));
    }

    public void QuitGame()
    {
        Debug.Log("[MainMenu] Quit Game clicked.");
        Application.Quit();
    }

    IEnumerator WaitToLoad(int sceneIndex)
    {
        yield return new WaitForSecondsRealtime(0.45f);
        SceneManager.LoadScene(sceneIndex);
    }
}
