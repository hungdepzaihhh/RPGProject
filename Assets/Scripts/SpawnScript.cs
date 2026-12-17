using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnScript : MonoBehaviour
{
    public GameObject[] enemies;
    public Transform[] spawnPoints;
    public GameObject myCamera;
    public bool reSpawn = true;
    public bool isDragonArenaBoss = false;
    public bool keepExactSpawnPoint = false;
    public float defeatedRespawnCooldown = 15f;

    private bool canSpawn = true;
    private bool spawnedByThis = false;
    private bool hadOutrun = false;
    private bool playerInsideZone = false;
    private bool waitingForPlayerExit = false;
    private float nextRespawnAllowedTime = 0f;

    private readonly List<GameObject> spawnedInstances = new List<GameObject>();

    public void NotifyOutrun()
    {
        hadOutrun = true;
    }

    private void Start()
    {
        if (myCamera == null)
        {
            myCamera = GameObject.Find("Main Camera");
        }
    }

    private void Update()
    {
        if (!spawnedByThis) return;

        // Clean up destroyed instances owned by THIS spawner
        for (int i = spawnedInstances.Count - 1; i >= 0; i--)
        {
            if (spawnedInstances[i] == null)
            {
                spawnedInstances.RemoveAt(i);
            }
        }

        if (spawnedInstances.Count == 0)
        {
            spawnedByThis = false;

            if (SaveScript.enemiesOnScreen <= 0 && myCamera != null)
            {
                SaveScript.enemiesOnScreen = 0;
                AudioManager am = myCamera.GetComponent<AudioManager>();
                if (am != null && am.musicState == 3)
                {
                    am.musicState = 1;
                    am.canPlay = true;
                }
            }

            if (reSpawn || hadOutrun)
            {
                float delay = hadOutrun ? 2f : defeatedRespawnCooldown;
                nextRespawnAllowedTime = Time.time + delay;
                // Require the player to leave the spawn zone before enemies can reappear!
                waitingForPlayerExit = playerInsideZone;
                canSpawn = !waitingForPlayerExit;
                hadOutrun = false;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInsideZone = true;

        if (!canSpawn || spawnedByThis || waitingForPlayerExit) return;
        if (Time.time < nextRespawnAllowedTime) return;
        if (enemies == null || spawnPoints == null) return;
        if (isDragonArenaBoss && (AetherQuestManager.dragonDefeated || !AetherQuestManager.arenaSealBroken)) return;

        int count = Mathf.Min(enemies.Length, spawnPoints.Length);
        if (count == 0) return;

        canSpawn = false;
        spawnedByThis = true;
        hadOutrun = false;
        spawnedInstances.Clear();

        for (int i = 0; i < count; i++)
        {
            if (enemies[i] != null && spawnPoints[i] != null)
            {
                Vector3 spawnPos = spawnPoints[i].position;
                if (!keepExactSpawnPoint && !isDragonArenaBoss)
                {
                    // Keep newly spawned regular enemies at least 14m away from the player
                    Vector3 away = spawnPos - other.transform.position;
                    away.y = 0f;
                    if (away.magnitude < 14f)
                    {
                        Vector3 dir = away.sqrMagnitude > 0.01f ? away.normalized : other.transform.forward;
                        Vector3 candidate = other.transform.position + dir * 16f;
                        if (UnityEngine.AI.NavMesh.SamplePosition(candidate, out UnityEngine.AI.NavMeshHit hit, 10f, UnityEngine.AI.NavMesh.AllAreas))
                        {
                            spawnPos = hit.position;
                        }
                    }
                }

                GameObject spawned = Instantiate(enemies[i], spawnPos, spawnPoints[i].rotation);
                spawnedInstances.Add(spawned);
                EnemyMove em = spawned.GetComponent<EnemyMove>();
                if (em != null) em.mySpawner = this;
                DragonScript ds = spawned.GetComponent<DragonScript>();
                if (ds != null) ds.mySpawner = this;
                SaveScript.enemiesOnScreen++;
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInsideZone = false;

        // Player has left the spawn zone -> unlock spawner (still enforces 15s cooldown via nextRespawnAllowedTime!)
        if (waitingForPlayerExit && !spawnedByThis)
        {
            waitingForPlayerExit = false;
            canSpawn = true;
        }
    }
}
