using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InventoryItems : MonoBehaviour
{
    public GameObject inventoryMenu;
    public GameObject openBook;
    public GameObject closedBook;
    public GameObject potionBook;
    public GameObject messageBox;

    public Image[] emptySlots;
    public Sprite[] icons;
    public Sprite emptyIcon;

    public static int redMushrooms = 0;
    public static int purpleMushrooms = 0;
    public static int brownMushrooms = 0;
    public static int blueFlowers = 0;
    public static int redFlowers = 0;
    public static int roots = 0;
    public static int leafDew = 0;
    public static int dragonEgg = 0;
    public static int redPotion = 0;
    public static int bluePotion = 0;
    public static int greenPotion = 0;
    public static int purplePotion = 0;
    public static int bread = 0;
    public static int cheese = 0;
    public static int meat = 0;
    public static bool key = false;

    public static int newIcon = 0;
    public static int gold = 30000;
    public static bool iconUpdate = false;
    private int max;

    public GameObject theCanvas;
    [HideInInspector]
    public string entry;
    public string[] items;
    [HideInInspector]
    public int currentID = 0;
    [HideInInspector]
    public int checkAmt = 0;
    private int maxTwo;
    private int maxThree;

    public Image[] UISlots;
    public Sprite[] magicIcons;
    public Sprite[] spellIcons;
    public KeyCode[] keys;
    public bool set = false;
    public bool setTwo = false;
    [HideInInspector]
    public int selected = 0;
    public int[] magicAttack;

    private AudioSource audioPlayer;
    public AudioClip bookOpenSound;
    public AudioClip selectSound;
    public AudioClip buySound;
    public AudioClip createPotionSound;
    public AudioClip pickupSound;

    private GameObject playerObj;
    private Animator playerAnim;
    private float weightAmt = 1.0f;
    private bool changeWeight = false;
    private AnimatorStateInfo playerInfo;

    public GameObject[] magicParticles;
    public AudioClip[] magicSounds;
    public Image manaBar;

    // Start is called before the first frame update
    void Start()
    {
        audioPlayer = GetComponent<AudioSource>();
        playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerAnim = playerObj.GetComponent<Animator>();
        }
        inventoryMenu.SetActive(false);
        openBook.SetActive(false);
        closedBook.SetActive(true);
        if (potionBook != null)
        {
            potionBook.SetActive(false);
        }
        max = emptySlots.Length;
        maxTwo = items != null ? items.Length : 0;
        maxThree = emptySlots.Length;

        // Temp reset on play
        redMushrooms = 0;
        purpleMushrooms = 0;
        brownMushrooms = 0;
        blueFlowers = 0;
        redFlowers = 0;
        roots = 0;
        leafDew = 0;
        dragonEgg = 0;
        bluePotion = 0;
        greenPotion = 0;
        purplePotion = 0;
        redPotion = 0;
        bread = 0;
        cheese = 0;
        meat = 0;
        key = false;
        gold = 30000;
        BookCollect.magicCollected = false;
        BookCollect.spellsCollected = false;
        SaveScript.manaAmt = 1.0f;
        SaveScript.invisible = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (playerAnim == null)
        {
            playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerAnim = playerObj.GetComponent<Animator>();
            }
        }
        if (playerAnim != null && playerAnim.layerCount > 1)
        {
            playerInfo = playerAnim.GetCurrentAnimatorStateInfo(1);
        }

        if (iconUpdate == true)
        {
            for (int i = 0; i < max; i++)
            {
                if (emptySlots[i].sprite == emptyIcon)
                {
                    max = i;
                    emptySlots[i].sprite = icons[newIcon];
                    emptySlots[i].transform.gameObject.GetComponent<HintMessage>().objectType = newIcon;
                }
            }
            StartCoroutine(Reset());
        }

        if (set == true)
        {
            for (int i = 0; i < UISlots.Length; i++)
            {
                if (Input.GetKeyDown(keys[i]))
                {
                    set = false;
                    UISlots[i].sprite = magicIcons[selected];
                    UISlots[i].color = Color.white;
                    magicAttack[i] = selected;
                    if (theCanvas != null)
                    {
                        theCanvas.GetComponent<CreatePotion>().Removed(selected);
                    }
                }
            }
        }

        if (setTwo == true)
        {
            for (int i = 0; i < UISlots.Length; i++)
            {
                if (Input.GetKeyDown(keys[i]))
                {
                    setTwo = false;
                    UISlots[i].sprite = spellIcons[selected];
                    UISlots[i].color = Color.white;
                    magicAttack[i] = selected + 6;
                }
            }
        }

        if (Input.anyKey && Time.timeScale == 1)
        {
            for (int i = 0; i < UISlots.Length; i++)
            {
                if (Input.GetKeyDown(keys[i]))
                {
                    if (UISlots[i].sprite != emptyIcon)
                    {
                        if (SaveScript.manaAmt > 0.1f)
                        {
                            int attackIndex = magicAttack[i];
                            if (magicParticles != null && attackIndex >= 0 && attackIndex < magicParticles.Length && magicParticles[attackIndex] != null && SaveScript.spawnPoint != null)
                            {
                                Instantiate(magicParticles[attackIndex], SaveScript.spawnPoint.transform.position, SaveScript.spawnPoint.transform.rotation);
                            }
                            if (audioPlayer != null && magicSounds != null && attackIndex >= 0 && attackIndex < magicSounds.Length && magicSounds[attackIndex] != null)
                            {
                                audioPlayer.clip = magicSounds[attackIndex];
                                audioPlayer.Play();
                            }
                            if (playerAnim != null)
                            {
                                playerAnim.SetTrigger("magicAttack");
                                if (playerAnim.layerCount > 1)
                                {
                                    playerAnim.SetLayerWeight(1, 1f);
                                }
                                weightAmt = 1f;
                            }
                        }
                        if (magicAttack[i] < 6 && SaveScript.manaAmt > 0.1f)
                        {
                            UISlots[i].sprite = emptyIcon;
                        }
                    }
                }
            }
        }

        if (manaBar != null)
        {
            manaBar.fillAmount = SaveScript.manaAmt;
        }

        if (playerAnim != null && playerAnim.layerCount > 1)
        {
            if (playerInfo.IsTag("magic"))
            {
                changeWeight = true;
            }

            if (changeWeight == true)
            {
                weightAmt -= 0.4f * Time.deltaTime;
                playerAnim.SetLayerWeight(1, Mathf.Max(0f, weightAmt));
                if (weightAmt <= 0f)
                {
                    changeWeight = false;
                }
            }
        }
    }

    public void CheckStatics()
    {
        if (items == null) return;
        maxTwo = items.Length;
        for (int i = 0; i < maxTwo; i++)
        {
            if (i == currentID)
            {
                maxTwo = i;
                entry = items[i];
                if (!string.IsNullOrEmpty(entry))
                {
                    var field = typeof(InventoryItems).GetField(entry);
                    if (field != null && field.FieldType == typeof(int))
                    {
                        checkAmt = System.Convert.ToInt32(field.GetValue(null));
                        if (checkAmt > 0)
                        {
                            checkAmt--;
                            field.SetValue(null, checkAmt);
                        }
                        if (checkAmt <= 0)
                        {
                            RemoveIcon(i);
                        }
                    }
                }
            }
        }
        maxTwo = items.Length;
    }

    public void RemoveIcon(int iconType)
    {
        maxThree = emptySlots.Length;
        for (int i = 0; i < maxThree; i++)
        {
            if (emptySlots[i].sprite == icons[iconType])
            {
                maxThree = i;
                emptySlots[i].sprite = icons[0];
                emptySlots[i].transform.gameObject.GetComponent<HintMessage>().objectType = 0;
            }
        }
        maxThree = emptySlots.Length;
    }

    public void OpenMenu()
    {
        if (messageBox != null)
        {
            messageBox.SetActive(false);
        }
        inventoryMenu.SetActive(true);
        openBook.SetActive(true);
        closedBook.SetActive(false);
        if (audioPlayer != null && bookOpenSound != null)
        {
            audioPlayer.clip = bookOpenSound;
            audioPlayer.Play();
        }
        SaveScript.theTarget = null;
        Time.timeScale = 0;
    }

    public void CloseMenu()
    {
        if (potionBook != null && potionBook.activeSelf)
        {
            ClosePotionBook();
        }
        inventoryMenu.SetActive(false);
        openBook.SetActive(false);
        closedBook.SetActive(true);
        if (audioPlayer != null && bookOpenSound != null)
        {
            audioPlayer.clip = bookOpenSound;
            audioPlayer.Play();
        }
        Time.timeScale = 1;
    }

    public void OpenPotionBook()
    {
        if (potionBook != null)
        {
            potionBook.SetActive(true);
        }
    }

    public void ClosePotionBook()
    {
        if (theCanvas != null)
        {
            CreatePotion cp = theCanvas.GetComponent<CreatePotion>();
            if (cp != null)
            {
                cp.ResetRecipeSelection();
            }
        }
        if (potionBook != null)
        {
            potionBook.SetActive(false);
        }
    }

    IEnumerator Reset()
    {
        yield return new WaitForSecondsRealtime(0.1f);
        iconUpdate = false;
        max = emptySlots.Length;
    }
}
