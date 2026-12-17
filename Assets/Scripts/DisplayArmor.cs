using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DisplayArmor : MonoBehaviour
{
    public GameObject[] armorTorso;
    public GameObject[] armorLegs;
    public GameObject[] weapons;

    void OnEnable()
    {
        UpdateArmor();
        UpdateWeapon();
    }

    public void UpdateArmor()
    {
        if (armorTorso != null && armorTorso.Length > 0)
        {
            for (int i = 0; i < armorTorso.Length; i++)
            {
                if (armorTorso[i] != null)
                {
                    armorTorso[i].SetActive(false);
                }
            }
            int torsoIdx = Mathf.Clamp(SaveScript.armor, 0, armorTorso.Length - 1);
            if (armorTorso[torsoIdx] != null)
            {
                armorTorso[torsoIdx].SetActive(true);
            }
        }

        if (armorLegs != null && armorLegs.Length > 0)
        {
            for (int i = 0; i < armorLegs.Length; i++)
            {
                if (armorLegs[i] != null)
                {
                    armorLegs[i].SetActive(false);
                }
            }
            int legsIdx = Mathf.Clamp(SaveScript.armor, 0, armorLegs.Length - 1);
            if (armorLegs[legsIdx] != null)
            {
                armorLegs[legsIdx].SetActive(true);
            }
        }

        UpdateWeapon();
    }

    public void UpdateWeapon()
    {
        if (weapons == null || weapons.Length == 0) return;
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null)
            {
                weapons[i].SetActive(false);
            }
        }
        if (SaveScript.carryingWeapon)
        {
            int wIdx = Mathf.Clamp(SaveScript.weaponChoice, 0, weapons.Length - 1);
            if (weapons[wIdx] != null)
            {
                weapons[wIdx].SetActive(true);
            }
        }
    }
}
