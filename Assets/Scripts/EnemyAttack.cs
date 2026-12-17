using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    public float damageAmt = 0.04f;
    private WaitForSeconds delayTime = new WaitForSeconds(0.85f);
    private bool canAttack = true;
    private AudioSource audioPlayer;

    private void Start()
    {
        audioPlayer = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        canAttack = true;
    }

    private void OnDisable()
    {
        canAttack = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            TryDamagePlayer();
        }
    }

    public void TryDamagePlayer()
    {
        if (canAttack && !SaveScript.IsPlayerInvulnerable())
        {
            canAttack = false;
            float finalDamage = SaveScript.ApplyIncomingDamageReduction(damageAmt, 0.005f);
            SaveScript.playerHealth = Mathf.Max(0f, SaveScript.playerHealth - finalDamage);
            if (audioPlayer != null && audioPlayer.clip != null)
            {
                audioPlayer.Play();
            }
            StartCoroutine(ResetDamage());
        }
    }

    IEnumerator ResetDamage()
    {
        yield return delayTime;
        canAttack = true;
    }
}
