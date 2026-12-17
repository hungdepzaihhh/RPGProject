using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class CameraOcclusionFader : MonoBehaviour
{
    public float minTreeHeight = 6.5f;
    public float targetHeightOffset = 1.2f;
    public Material invisibleCanopyMaterial;

    private class RendererSlotEntry
    {
        public Renderer renderer;
        public Material[] originalMaterials;
        public Material[] canopyHiddenMaterials;
        public ShadowCastingMode originalShadowMode;
        public bool hasSeparateLeafSlot;
    }

    private class TreeEntry
    {
        public Transform root;
        public List<RendererSlotEntry> renderers;
        public Bounds canopyBounds;
        public bool isHidden;
    }

    private Transform playerTransform;
    private readonly List<TreeEntry> treeEntries = new List<TreeEntry>();
    private Material invisibleLeafMat;
    private bool cacheBuilt = false;

    void Start()
    {
        CreateInvisibleLeafMaterial();
        BuildTreeCache();
    }

    private void CreateInvisibleLeafMaterial()
    {
        if (invisibleCanopyMaterial != null)
        {
            invisibleLeafMat = invisibleCanopyMaterial;
            return;
        }

        // Use zero-variant Custom/InvisibleCanopy shader (ColorMask 0, ZWrite Off) so Unity standalone shader stripping can NEVER turn leaves opaque white!
        Shader sh = Shader.Find("Custom/InvisibleCanopy");
        if (sh != null)
        {
            invisibleLeafMat = new Material(sh);
            return;
        }

        // Safe fallback: leave invisibleLeafMat null so ApplyTreeVisibility falls back to ShadowCastingMode.ShadowsOnly (never opaque white Standard!)
        invisibleLeafMat = null;
    }

    private void BuildTreeCache()
    {
        treeEntries.Clear();
        HashSet<Transform> seen = new HashSet<Transform>();

        GameObject treesRoot = GameObject.Find("Trees");
        if (treesRoot != null)
        {
            foreach (Transform child in treesRoot.transform)
            {
                AddTreeEntry(child, seen);
            }
        }

        cacheBuilt = true;
    }

    private void AddTreeEntry(Transform treeRoot, HashSet<Transform> seen)
    {
        if (treeRoot == null || seen.Contains(treeRoot)) return;
        seen.Add(treeRoot);

        // Strictly skip stumps, fallen trunks, logs, and bushes!
        string rootLower = treeRoot.name.ToLowerInvariant();
        if (rootLower.Contains("stump") || rootLower.Contains("trunk") || rootLower.Contains("bush") || rootLower.Contains("log"))
        {
            return;
        }

        Renderer[] rends = treeRoot.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0) return;

        Bounds combined = new Bounds();
        bool hasBounds = false;
        List<RendererSlotEntry> slotEntries = new List<RendererSlotEntry>(rends.Length);

        for (int i = 0; i < rends.Length; i++)
        {
            Renderer r = rends[i];
            if (r == null || r is ParticleSystemRenderer) continue;

            if (!hasBounds)
            {
                combined = r.bounds;
                hasBounds = true;
            }
            else
            {
                combined.Encapsulate(r.bounds);
            }

            Material[] origMats = r.sharedMaterials;
            bool foundLeafSlot = false;
            Material[] hiddenMats = null;

            if (origMats != null && origMats.Length >= 2 && invisibleLeafMat != null)
            {
                hiddenMats = new Material[origMats.Length];
                for (int m = 0; m < origMats.Length; m++)
                {
                    string mName = origMats[m] != null ? origMats[m].name.ToLowerInvariant() : "";
                    bool isBark = mName.Contains("bark") || mName.Contains("trunk") || mName.Contains("wood");
                    bool isLeaf = mName.Contains("branch") || mName.Contains("leaf") || mName.Contains("leaves") || mName.Contains("foliage") || mName.Contains("crown") || mName.Contains("needle");
                    if (isLeaf && !isBark)
                    {
                        hiddenMats[m] = invisibleLeafMat;
                        foundLeafSlot = true;
                    }
                    else
                    {
                        hiddenMats[m] = origMats[m];
                    }
                }
            }

            slotEntries.Add(new RendererSlotEntry
            {
                renderer = r,
                originalMaterials = origMats,
                canopyHiddenMaterials = foundLeafSlot ? hiddenMats : null,
                originalShadowMode = r.shadowCastingMode,
                hasSeparateLeafSlot = foundLeafSlot
            });
        }

        if (!hasBounds || slotEntries.Count == 0) return;

        // Only track genuinely TALL trees whose high crown can obscure the overhead camera!
        if (combined.size.y < minTreeHeight)
        {
            return;
        }

        // Build tight UPPER CANOPY bounds only (bottom at 32% height, shrunk horizontally to 76% so outer empty air never triggers early!)
        float minY = combined.min.y + combined.size.y * 0.32f;
        float maxY = combined.max.y;
        Vector3 canopyCenter = new Vector3(combined.center.x, (minY + maxY) * 0.5f, combined.center.z);
        Vector3 canopySize = new Vector3(
            Mathf.Max(1.8f, combined.size.x * 0.76f),
            Mathf.Max(2.0f, maxY - minY),
            Mathf.Max(1.8f, combined.size.z * 0.76f)
        );

        treeEntries.Add(new TreeEntry
        {
            root = treeRoot,
            renderers = slotEntries,
            canopyBounds = new Bounds(canopyCenter, canopySize),
            isHidden = false
        });
    }

    void LateUpdate()
    {
        if (!cacheBuilt) BuildTreeCache();

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
            else return;
        }

        Vector3 camPos = transform.position;
        Vector3 playerPos = playerTransform.position + Vector3.up * targetHeightOffset;
        Vector3 toPlayer = playerPos - camPos;
        float distToPlayer = toPlayer.magnitude;
        if (distToPlayer < 1.5f) return;

        Ray sightRay = new Ray(camPos, toPlayer / distToPlayer);
        Vector3 mid = (camPos + playerPos) * 0.5f;

        for (int i = 0; i < treeEntries.Count; i++)
        {
            TreeEntry te = treeEntries[i];
            if (te.root == null) continue;

            float dx = te.canopyBounds.center.x - mid.x;
            float dz = te.canopyBounds.center.z - mid.z;
            bool shouldHide = false;

            if (dx * dx + dz * dz <= 529f) // within 23m of camera-player midpoint
            {
                // Strictly hide ONLY if camera is inside the upper leafy crown OR sightline hits the canopy strictly IN FRONT of the player!
                if (te.canopyBounds.Contains(camPos))
                {
                    shouldHide = true;
                }
                else if (te.canopyBounds.IntersectRay(sightRay, out float hitDist))
                {
                    if (hitDist > 0.05f && hitDist < distToPlayer - 1.6f)
                    {
                        shouldHide = true;
                    }
                }
            }

            if (shouldHide != te.isHidden)
            {
                te.isHidden = shouldHide;
                ApplyTreeVisibility(te, shouldHide);
            }
        }
    }

    private void ApplyTreeVisibility(TreeEntry te, bool hideCanopy)
    {
        for (int i = 0; i < te.renderers.Count; i++)
        {
            RendererSlotEntry re = te.renderers[i];
            if (re.renderer == null) continue;

            if (re.hasSeparateLeafSlot)
            {
                // Keep wooden trunk 100% solid and visible; hide ONLY the obstructing leafy canopy!
                re.renderer.sharedMaterials = hideCanopy ? re.canopyHiddenMaterials : re.originalMaterials;
            }
            else
            {
                re.renderer.shadowCastingMode = hideCanopy ? ShadowCastingMode.ShadowsOnly : re.originalShadowMode;
            }
        }
    }

    void OnDisable()
    {
        for (int i = 0; i < treeEntries.Count; i++)
        {
            if (treeEntries[i].isHidden)
            {
                ApplyTreeVisibility(treeEntries[i], false);
                treeEntries[i].isHidden = false;
            }
        }
    }
}
