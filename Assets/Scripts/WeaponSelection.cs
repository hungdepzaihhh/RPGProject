using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponSelection : MonoBehaviour
{
    public int weaponNumber;
    public AudioSource soundPlayer;
    public AudioClip selection;

    public void ChooseWeapon()
    {
        SaveScript.weaponChoice = weaponNumber;
        SaveScript.weaponChange = true;
        SaveScript.carryingWeapon = true;

        if (soundPlayer != null && selection != null)
        {
            soundPlayer.clip = selection;
            soundPlayer.Play();
        }

        // Immediately update the 3D preview character and equipped highlight in the Stats screen!
        PlayerDisplay pd = FindObjectOfType<PlayerDisplay>();
        if (pd != null)
        {
            pd.ChangeDisplay();
        }
        StatsUpdate su = FindObjectOfType<StatsUpdate>();
        if (su != null)
        {
            su.UpdateWeaponButtons();
        }
    }
}
