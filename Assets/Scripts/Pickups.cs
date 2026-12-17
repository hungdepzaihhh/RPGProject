using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Pickups : MonoBehaviour
{
    public int number;
    public bool redMushroom = false;
    public bool purpleMushroom = false;
    public bool brownMushroom = false;
    public bool blueFlower = false;
    public bool redFlower = false;
    public bool key = false;
    public bool coins = false;
    public bool isDragon = false;

    public GameObject inventoryObject;
    public AudioSource audioPlayer;

    private float coinReadyTime = 0f;
    private bool pickedUp = false;

    private void Awake()
    {
        InitRefs();
        if (coins)
        {
            coinReadyTime = Time.time + 0.55f;
        }
    }

    private void Start()
    {
        InitRefs();
        if (coins == true)
        {
            Destroy(gameObject, 15f);
        }
    }

    private void InitRefs()
    {
        if (inventoryObject == null)
        {
            inventoryObject = GameObject.Find("InventoryCanvas");
        }
        if (audioPlayer == null && inventoryObject != null)
        {
            audioPlayer = inventoryObject.GetComponent<AudioSource>();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryCollect(other);
    }

    private void OnTriggerStay(Collider other)
    {
        if (coins)
        {
            TryCollect(other);
        }
    }

    private void TryCollect(Collider other)
    {
        if (pickedUp) return;
        if (!other.CompareTag("Player")) return;
        if (coins && Time.time < coinReadyTime) return;

        pickedUp = true;
        InitRefs();
        PlayPickupSound();

        if (redMushroom == true)
        {
            if (InventoryItems.redMushrooms == 0)
            {
                DisplayIcons();
            }
            InventoryItems.redMushrooms++;
            Destroy(gameObject);
        }
        else if (blueFlower == true)
        {
            if (InventoryItems.blueFlowers == 0)
            {
                DisplayIcons();
            }
            InventoryItems.blueFlowers++;
            Destroy(gameObject);
        }
        else if (purpleMushroom == true)
        {
            if (InventoryItems.purpleMushrooms == 0)
            {
                DisplayIcons();
            }
            InventoryItems.purpleMushrooms++;
            Destroy(gameObject);
        }
        else if (brownMushroom == true)
        {
            if (InventoryItems.brownMushrooms == 0)
            {
                DisplayIcons();
            }
            InventoryItems.brownMushrooms++;
            Destroy(gameObject);
        }
        else if (redFlower == true)
        {
            if (InventoryItems.redFlowers == 0)
            {
                DisplayIcons();
            }
            InventoryItems.redFlowers++;
            Destroy(gameObject);
        }
        else if (key == true)
        {
            InventoryItems.keyCount++;
            InventoryItems.key = true;
            DisplayIcons();
            Destroy(gameObject);
        }
        else if (coins == true)
        {
            int reward = isDragon ? 500 : Random.Range(25, 250);
            InventoryItems.gold += reward;
            Destroy(gameObject);
        }
        else
        {
            DisplayIcons();
            Destroy(gameObject);
        }
    }

    void PlayPickupSound()
    {
        if (audioPlayer != null && inventoryObject != null)
        {
            InventoryItems inv = inventoryObject.GetComponent<InventoryItems>();
            if (inv != null && inv.pickupSound != null)
            {
                audioPlayer.clip = inv.pickupSound;
                audioPlayer.Play();
            }
        }
    }

    void DisplayIcons()
    {
        if (inventoryObject != null)
        {
            InventoryItems inv = inventoryObject.GetComponent<InventoryItems>();
            if (inv != null)
            {
                inv.AddItemIcon(number);
                return;
            }
        }
        InventoryItems.newIcon = number;
        InventoryItems.iconUpdate = true;
    }
}
