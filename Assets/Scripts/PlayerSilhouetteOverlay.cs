using UnityEngine;

public class PlayerSilhouetteOverlay : MonoBehaviour
{
    public Material silhouetteMaterial;

    void Awake()
    {
        // Cleanly disable legacy silhouette mirrors so characters render naturally with zero cyan overlay artifacts
        Transform old = transform.Find("SilhouetteMirrors");
        if (old != null)
        {
            Destroy(old.gameObject);
        }
        enabled = false;
    }
}
