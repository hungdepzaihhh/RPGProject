using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ChestScript : MonoBehaviour
{
    private Animator anim;
    public int goldAmt = 50;
    public GameObject particleEfffect;
    public GameObject spawnPoint;
    public GameObject canvasText;
    public Text goldAmtText;
    public float speed = 1.0f;
    public GameObject mainCam;
    private int goldDisplay;
    public GameObject inventoryObj;
    public AudioClip openChest;

    // Start is called before the first frame update
    void Start()
    {
        anim = GetComponent<Animator>();
        if (canvasText != null)
        {
            canvasText.SetActive(false);
        }
        goldDisplay = goldAmt;
    }

    private void Update()
    {
        if (canvasText != null && canvasText.activeSelf == true)
        {
            canvasText.transform.Translate(Vector3.up * speed * Time.deltaTime);
            if (goldAmtText != null)
            {
                goldAmtText.text = goldDisplay.ToString();
            }
            if (mainCam != null)
            {
                canvasText.transform.LookAt(2f * canvasText.transform.position - mainCam.transform.position);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (InventoryItems.key == true)
            {
                anim.SetTrigger("open");
                InventoryItems.gold += goldAmt;
                goldAmt = 0;
                if (inventoryObj != null && openChest != null)
                {
                    AudioSource audioSrc = inventoryObj.GetComponent<AudioSource>();
                    if (audioSrc != null)
                    {
                        audioSrc.clip = openChest;
                        audioSrc.Play();
                    }
                }
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (InventoryItems.key == true)
            {
                anim.SetTrigger("close");
            }
        }
    }

    public void DestroyChest()
    {
        Destroy(gameObject);
    }

    public void Particles()
    {
        if (particleEfffect != null && spawnPoint != null)
        {
            Instantiate(particleEfffect, spawnPoint.transform.position, spawnPoint.transform.rotation);
        }
        if (canvasText != null)
        {
            canvasText.SetActive(true);
        }
    }
}
