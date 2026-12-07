using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AmbientPlay : MonoBehaviour
{
    private AudioSource audioPlayer;
    public float delaySeconds = 4f;
    private WaitForSeconds waitTime;

    // Start is called before the first frame update
    void Start()
    {
        audioPlayer = GetComponent<AudioSource>();
        waitTime = new WaitForSeconds(delaySeconds);
        StartCoroutine(AnimalSound());
    }

    IEnumerator AnimalSound()
    {
        yield return waitTime;
        if (audioPlayer != null && audioPlayer.clip != null)
        {
            audioPlayer.Play();
        }
        StartCoroutine(AnimalSound());
    }
}
