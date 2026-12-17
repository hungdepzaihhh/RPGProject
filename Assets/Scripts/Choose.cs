using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class Choose : MonoBehaviour
{
    public GameObject[] characters;
    private int p = 0;
    public Text playerName;
    public InputField nameInputField;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        Input.imeCompositionMode = IMECompositionMode.Auto;

        if (nameInputField == null)
        {
            nameInputField = FindObjectOfType<InputField>(true);
        }
        if (nameInputField != null)
        {
            nameInputField.interactable = true;
            nameInputField.readOnly = false;
        }
    }

    public void Next()
    {
        if (p < characters.Length - 1)
        {
            characters[p].SetActive(false);
            p++;
            characters[p].SetActive(true);
        }
    }

    public void Back()
    {
        if (p > 0)
        {
            characters[p].SetActive(false);
            p--;
            characters[p].SetActive(true);
        }
    }

    public void Accept()
    {
        SaveScript.pchar = p;
        string rawName = nameInputField != null
            ? nameInputField.text
            : (playerName != null ? playerName.text : "");
        string enteredName = !string.IsNullOrEmpty(rawName) ? rawName.Trim() : "";
        SaveScript.pname = string.IsNullOrEmpty(enteredName) ? "player" : enteredName;
        SaveScript.isContinuing = false;
        SaveScript.continueData = false;
        SaveScript.newGame = true;
        SaveScript.showPrologueOnStart = true;
        StoryPrologueUI.ResetForNewGame();
        SaveScript.hasSavedPosition = false;
        SceneManager.LoadScene(2);
    }
}
