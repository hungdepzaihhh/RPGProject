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
    public bool crate = false;
    public GameObject keyDropPrefab;
    [Range(0f, 1f)]
    public float keyDropChance = 0.15f;

    private bool crateOpened = false;
    private bool chestOpened = false;
    private string displayOverride = null;

    // Start is called before the first frame update
    void Start()
    {
        if (crate == false)
        {
            anim = GetComponent<Animator>();
        }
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
                goldAmtText.text = !string.IsNullOrEmpty(displayOverride) ? displayOverride : goldDisplay.ToString();
            }
            if (mainCam != null)
            {
                canvasText.transform.LookAt(2f * canvasText.transform.position - mainCam.transform.position);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (crate == false && !chestOpened && other.CompareTag("Player"))
        {
            if (InventoryItems.ConsumeKey())
            {
                chestOpened = true;
                if (anim != null) anim.SetTrigger("open");
                InventoryItems.gold += goldAmt;
                goldAmt = 0;
                PlayOpenSound();
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (crate == false && !chestOpened && other.CompareTag("Player"))
        {
            if (InventoryItems.key == true && anim != null)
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
        if (crate && crateOpened) return;
        if (crate) crateOpened = true;

        if (particleEfffect != null && spawnPoint != null)
        {
            Instantiate(particleEfffect, spawnPoint.transform.position, spawnPoint.transform.rotation);
        }
        if (crate == true && goldAmt > 0)
        {
            int reward = goldAmt;
            bool luckyGold = (Random.value < 0.15f);
            if (luckyGold)
            {
                reward *= 2;
                goldDisplay = reward;
                displayOverride = reward + " (x2!)";
            }
            InventoryItems.gold += reward;
            goldAmt = 0;

            // Small RNG chance to drop a Chest Key from smashed crates (single-use keys, cap 2 carried)
            if (InventoryItems.keyCount < 2 && keyDropPrefab != null && Random.value < keyDropChance)
            {
                Vector3 dropPos = spawnPoint != null ? spawnPoint.transform.position : transform.position;
                if (Terrain.activeTerrain != null)
                {
                    dropPos.y = Terrain.activeTerrain.SampleHeight(dropPos) + Terrain.activeTerrain.transform.position.y + 0.35f;
                }
                else
                {
                    dropPos.y += 0.35f;
                }
                Instantiate(keyDropPrefab, dropPos, Quaternion.identity);
                displayOverride = "+" + reward + " & KEY!";
            }

            PlayOpenSound();
        }
        if (canvasText != null)
        {
            canvasText.SetActive(true);
        }
    }

    private void PlayOpenSound()
    {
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
