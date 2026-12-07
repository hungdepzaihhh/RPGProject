using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BookCollect : MonoBehaviour
{
    public GameObject spellsUI;
    public GameObject magicUI;

    public static bool magicCollected = false;
    public static bool spellsCollected = false;

    public bool magicBook = false;
    public bool spellsBook = false;

    // Start is called before the first frame update
    void Start()
    {
        if (magicBook == true && magicUI != null && !magicCollected)
        {
            magicUI.SetActive(false);
        }
        if (spellsBook == true && spellsUI != null && !spellsCollected)
        {
            spellsUI.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (magicBook == true)
            {
                if (magicCollected == false)
                {
                    if (magicUI != null)
                    {
                        magicUI.SetActive(true);
                    }
                    magicCollected = true;
                    Destroy(gameObject);
                }
            }
            if (spellsBook == true)
            {
                if (spellsCollected == false)
                {
                    if (spellsUI != null)
                    {
                        spellsUI.SetActive(true);
                    }
                    spellsCollected = true;
                    Destroy(gameObject);
                }
            }
        }
    }
}
