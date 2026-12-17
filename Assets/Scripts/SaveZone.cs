using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SaveZone : MonoBehaviour
{
    public GameObject saveScreen;
    public GameObject saveText;

    private bool savePause = false;
    private static SaveZone activeZone;

    void Start()
    {
        if (saveScreen != null)
        {
            saveScreen.SetActive(false);
        }
        if (saveText != null)
        {
            saveText.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Time.timeSinceLevelLoad < 1.2f) return;

        if (other.CompareTag("Player") && !savePause)
        {
            activeZone = this;
            savePause = true;
            PlayerMove.canMove = false;
            if (saveText != null) saveText.SetActive(false);
            if (saveScreen != null) saveScreen.SetActive(true);
            Time.timeScale = 0f;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && savePause)
        {
            savePause = false;
        }
    }

    public void ChooseYes()
    {
        SaveZone target = activeZone != null ? activeZone : this;
        target.ExecuteSave();
    }

    public void ChooseNo()
    {
        SaveZone target = activeZone != null ? activeZone : this;
        target.CloseSaveDialog();
    }

    private void ExecuteSave()
    {
        SaveScript.SaveNow();
        if (saveText != null)
        {
            saveText.SetActive(true);
        }
        StartCoroutine(ContinueAfterSave());
    }

    private void CloseSaveDialog()
    {
        if (saveText != null) saveText.SetActive(false);
        if (saveScreen != null) saveScreen.SetActive(false);
        Time.timeScale = 1f;
        PlayerMove.canMove = true;
    }

    IEnumerator ContinueAfterSave()
    {
        // Use Realtime so coroutine completes cleanly while Time.timeScale == 0!
        yield return new WaitForSecondsRealtime(0.6f);
        CloseSaveDialog();
    }
}
