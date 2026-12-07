using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    private AudioSource audioPlayer;
    public AudioClip mainLoop;
    public AudioClip tavernLoop;
    public AudioClip battleLoop;

    public int musicState = 1;

    [HideInInspector]
    public bool canPlay = true;

    // Start is called before the first frame update
    void Start()
    {
        audioPlayer = GetComponent<AudioSource>();
    }

    // Update is called once per frame
    void Update()
    {
        if (canPlay == true && audioPlayer != null)
        {
            canPlay = false;
            if (musicState == 1 && mainLoop != null)
            {
                audioPlayer.clip = mainLoop;
                audioPlayer.Play();
            }
            else if (musicState == 2 && tavernLoop != null)
            {
                audioPlayer.clip = tavernLoop;
                audioPlayer.Play();
            }
            else if (musicState == 3 && battleLoop != null)
            {
                audioPlayer.clip = battleLoop;
                audioPlayer.Play();
            }
        }
    }
}
