using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerDisplay : MonoBehaviour
{
    public GameObject[] playersDisplay;

    void OnEnable()
    {
        RefreshDisplay();
    }

    void Start()
    {
        RefreshDisplay();
    }

    public void RefreshDisplay()
    {
        if (playersDisplay == null || playersDisplay.Length == 0) return;

        for (int i = 0; i < playersDisplay.Length; i++)
        {
            if (playersDisplay[i] != null)
            {
                playersDisplay[i].SetActive(false);
            }
        }

        int idx = Mathf.Clamp(SaveScript.pchar, 0, playersDisplay.Length - 1);
        if (playersDisplay[idx] != null)
        {
            playersDisplay[idx].SetActive(true);
        }
    }

    public void ChangeDisplay()
    {
        RefreshDisplay();
        if (playersDisplay == null || playersDisplay.Length == 0) return;
        int idx = Mathf.Clamp(SaveScript.pchar, 0, playersDisplay.Length - 1);
        if (playersDisplay[idx] != null)
        {
            DisplayArmor da = playersDisplay[idx].GetComponent<DisplayArmor>();
            if (da != null)
            {
                da.UpdateArmor();
            }
        }
    }
}
