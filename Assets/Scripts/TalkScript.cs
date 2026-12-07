using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TalkScript : MonoBehaviour
{
    public GameObject messageBox;
    public int tavernNumber = 0;

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (messageBox != null)
            {
                messageBox.SetActive(true);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (messageBox != null)
            {
                messageScript[] scripts = messageBox.GetComponentsInChildren<messageScript>(true);
                for (int i = 0; i < scripts.Length; i++)
                {
                    scripts[i].shopNum = tavernNumber;
                }
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (messageBox != null)
            {
                messageBox.SetActive(false);
            }
        }
    }
}
