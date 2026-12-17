using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class PlayerSpawn : MonoBehaviour
{
    public GameObject[] Characters;
    public Transform spawnPoint;

    void Awake()
    {
        if (Characters == null || Characters.Length == 0) return;

        int idx = Mathf.Clamp(SaveScript.pchar, 0, Characters.Length - 1);
        Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
        Quaternion rot = spawnPoint != null ? spawnPoint.rotation : transform.rotation;

        // Check hasSavedPosition directly (in Awake, before InventoryItems.Start clears isContinuing!)
        bool useSavedPos = SaveScript.hasSavedPosition;
        if (useSavedPos)
        {
            Vector3 targetPos = SaveScript.savedPlayerPos;
            if (NavMesh.SamplePosition(targetPos, out NavMeshHit hit, 8f, NavMesh.AllAreas))
            {
                pos = hit.position;
            }
            else
            {
                pos = targetPos;
            }
            SaveScript.hasSavedPosition = false;
        }

        GameObject spawned = Instantiate(Characters[idx], pos, rot);
        if (useSavedPos && spawned != null)
        {
            NavMeshAgent nav = spawned.GetComponentInChildren<NavMeshAgent>(true);
            if (nav != null)
            {
                nav.Warp(pos);
            }
        }
    }
}
