using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoofScript : MonoBehaviour
{
    public GameObject roof;
    public GameObject props;
    public GameObject myCamera;
    public bool tavern = true;
    public bool wizard = false;
    public bool blacksmith = false;

    // Start is called before the first frame update
    void Start()
    {
        roof.SetActive(true);
        props.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            roof.SetActive(false);
            props.SetActive(true);
            if (myCamera != null)
            {
                AudioManager am = myCamera.GetComponent<AudioManager>();
                if (am != null)
                {
                    if (tavern == true)
                    {
                        am.musicState = 2;
                        am.canPlay = true;
                    }
                    else if (blacksmith == true)
                    {
                        am.musicState = 4;
                        am.canPlay = true;
                    }
                    else if (wizard == true)
                    {
                        am.musicState = 5;
                        am.canPlay = true;
                    }
                }
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            roof.SetActive(true);
            props.SetActive(false);
            if (myCamera != null)
            {
                AudioManager am = myCamera.GetComponent<AudioManager>();
                if (am != null && (tavern || blacksmith || wizard))
                {
                    am.musicState = 1;
                    am.canPlay = true;
                }
            }
        }
    }
}
