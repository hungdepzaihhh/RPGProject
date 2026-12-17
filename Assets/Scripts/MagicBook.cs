using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MagicBook : MonoBehaviour
{
    public Image magicIcon;
    public Text magicName;
    public Text description;

    public Sprite[] magicSprites;
    public string[] names;
    public string[] descriptions;
    public GameObject[] iconSets;

    private int currentIcon = 0;
    public GameObject theCanvas;

    // Start is called before the first frame update
    void Start()
    {
        SwitchOff();
        if (magicSprites != null && magicSprites.Length > 0)
        {
            magicIcon.sprite = magicSprites[0];
            magicName.text = names[0];
            description.text = descriptions[0];
            iconSets[0].SetActive(true);
        }
    }

    public void Next()
    {
        if (currentIcon < magicSprites.Length - 1)
        {
            CreatePotion cp = theCanvas.GetComponent<CreatePotion>();
            if (cp != null)
            {
                cp.ResetRecipeSelection(true);
            }
            currentIcon++;
            magicIcon.sprite = magicSprites[currentIcon];
            magicName.text = names[currentIcon];
            description.text = descriptions[currentIcon];
            SwitchOff();
            iconSets[currentIcon].SetActive(true);
            if (cp != null)
            {
                cp.itemID = currentIcon;
                cp.expectedValue = cp.values != null && currentIcon < cp.values.Length ? cp.values[currentIcon] : 0;
            }
        }
    }

    public void Back()
    {
        if (currentIcon > 0)
        {
            CreatePotion cp = theCanvas.GetComponent<CreatePotion>();
            if (cp != null)
            {
                cp.ResetRecipeSelection(true);
            }
            currentIcon--;
            magicIcon.sprite = magicSprites[currentIcon];
            magicName.text = names[currentIcon];
            description.text = descriptions[currentIcon];
            SwitchOff();
            iconSets[currentIcon].SetActive(true);
            if (cp != null)
            {
                cp.itemID = currentIcon;
                cp.expectedValue = cp.values != null && currentIcon < cp.values.Length ? cp.values[currentIcon] : 0;
            }
        }
    }

    void SwitchOff()
    {
        for (int i = 0; i < iconSets.Length; i++)
        {
            if (iconSets[i] != null)
            {
                iconSets[i].SetActive(false);
            }
        }
    }
}
