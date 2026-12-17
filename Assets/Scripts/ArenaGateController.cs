using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ArenaGateController : MonoBehaviour
{
    public GameObject barrierVisual;
    public Collider blockingCollider;
    public NavMeshObstacle navObstacle;
    public GameObject shatterVfxPrefab;

    private static readonly List<ArenaGateController> activeGates = new List<ArenaGateController>();
    private float nextLockedNoticeTime = 0f;

    void OnEnable()
    {
        if (!activeGates.Contains(this))
        {
            activeGates.Add(this);
        }
    }

    void OnDisable()
    {
        activeGates.Remove(this);
    }

    void Start()
    {
        ApplyGateVisualState();
    }

    public static void RefreshAllGates()
    {
        for (int i = activeGates.Count - 1; i >= 0; i--)
        {
            if (activeGates[i] == null)
            {
                activeGates.RemoveAt(i);
            }
            else
            {
                activeGates[i].ApplyGateVisualState();
            }
        }
    }

    public void ApplyGateVisualState()
    {
        bool unlocked = AetherQuestManager.arenaSealBroken;
        if (barrierVisual != null) barrierVisual.SetActive(!unlocked);
        if (blockingCollider != null) blockingCollider.enabled = !unlocked;
        if (navObstacle != null) navObstacle.enabled = !unlocked;
    }

    void Update()
    {
        if (!AetherQuestManager.arenaSealBroken && barrierVisual != null && barrierVisual.activeSelf)
        {
            Renderer r = barrierVisual.GetComponent<Renderer>();
            if (r != null && r.material != null && r.material.HasProperty("_Color"))
            {
                Color c = r.material.color;
                c.a = 0.34f + Mathf.Sin(Time.time * 3.0f) * 0.12f;
                r.material.color = c;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        HandlePlayerApproach(other.gameObject);
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (!AetherQuestManager.arenaSealBroken && AetherQuestManager.HasAetherBlade())
        {
            HandlePlayerApproach(other.gameObject);
        }
    }

    private void HandlePlayerApproach(GameObject playerObj)
    {
        if (AetherQuestManager.arenaSealBroken) return;

        if (AetherQuestManager.HasAetherBlade())
        {
            AetherQuestManager.arenaSealBroken = true;
            ApplyGateVisualState();

            if (shatterVfxPrefab != null)
            {
                Vector3 fxPos = barrierVisual != null ? barrierVisual.transform.position : transform.position + Vector3.up * 1.6f;
                GameObject fx = Instantiate(shatterVfxPrefab, fxPos, Quaternion.identity);
                Destroy(fx, 2.5f);
            }

            AetherQuestManager.ShowBanner(
                "PHONG ẤN ĐẤU TRƯỜNG ĐÃ VỠ!",
                "Thanh Aether Blade đã phá tan kết giới! Hãy tiến vào khiêu chiến Rồng Xanh Cổ Đại!",
                4.5f,
                AetherQuestManager.BannerSoundType.UnlockGate
            );
            return;
        }

        // Gate remains sealed: stop player walking into barrier and display clear requirement
        NavMeshAgent agent = playerObj.GetComponent<NavMeshAgent>();
        if (agent != null && agent.isOnNavMesh)
        {
            agent.ResetPath();
        }

        if (Time.time >= nextLockedNoticeTime)
        {
            nextLockedNoticeTime = Time.time + 2.8f;
            InventoryItems.ReplaceOrAddDeedGlobal(
                AetherQuestManager.DeedSpeakBlacksmith,
                AetherQuestManager.DeedSpeakBlacksmith
            );
            AetherQuestManager.ShowBanner(
                "ĐẤU TRƯỜNG RỒNG ĐANG BỊ PHONG ẤN!",
                "Chỉ người sở hữu Aether Blade mới có thể bước vào! " + AetherQuestManager.GetMissingRequirementsMessage(),
                4.2f,
                AetherQuestManager.BannerSoundType.Locked
            );
        }
    }
}
