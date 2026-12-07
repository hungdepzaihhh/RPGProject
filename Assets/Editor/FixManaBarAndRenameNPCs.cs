using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class FixManaBarAndRenameNPCs
{
    private const string DoneMarkerPath = "Library/FixManaBarAndRenameNPCs.done";
    private const string ScenePath = "Assets/Scenes/Terrain1.unity";

    static FixManaBarAndRenameNPCs()
    {
        EditorApplication.delayCall += RunOnceOnLoad;
    }

    private static void RunOnceOnLoad()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Application.isBatchMode) return;
        if (File.Exists(DoneMarkerPath)) return;

        try
        {
            RunFix();
            File.WriteAllText(DoneMarkerPath, "ok");
        }
        catch (Exception ex)
        {
            Debug.LogError("[FixManaAndNPCs] Failed: " + ex);
        }
    }

    [MenuItem("Tools/Fix Mana Bar & Rename NPCs")]
    public static void RunFixMenu()
    {
        if (File.Exists(DoneMarkerPath)) File.Delete(DoneMarkerPath);
        RunFix();
        File.WriteAllText(DoneMarkerPath, "ok");
    }

    public static void RunFix()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 1. Fix InventoryItems.manaBar reference (UIBar/Mana is under Canvas, not InventoryCanvas!)
        FixManaBar(scene);

        // 2. Rename all NPCs in Hierarchy by "<HouseName> - <Role>"
        RenameAllNPCs(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[FixManaAndNPCs] Done! Mana bar is wired & animated, and all NPCs are renamed by House + Role.");
    }

    private static void FixManaBar(Scene scene)
    {
        GameObject invCanvas = FindRoot(scene, "InventoryCanvas");
        if (invCanvas == null)
        {
            Debug.LogError("[FixManaAndNPCs] InventoryCanvas not found!");
            return;
        }

        InventoryItems inv = invCanvas.GetComponent<InventoryItems>();
        if (inv == null)
        {
            Debug.LogError("[FixManaAndNPCs] InventoryItems component missing!");
            return;
        }

        // Search across ALL scene roots to find UIBar -> Mana (and ManaEmpty)
        Transform uiBar = FindDeepInScene(scene, "UIBar");
        if (uiBar == null)
        {
            Debug.LogError("[FixManaAndNPCs] UIBar not found anywhere in scene!");
            return;
        }

        Transform manaTf = FindDeepChild(uiBar, "Mana");
        Transform manaEmptyTf = FindDeepChild(uiBar, "ManaEmpty");
        if (manaTf == null)
        {
            Debug.LogError("[FixManaAndNPCs] Mana child not found under UIBar!");
            return;
        }

        Image manaImg = manaTf.GetComponent<Image>();
        if (manaImg == null)
        {
            Debug.LogError("[FixManaAndNPCs] Mana has no Image component!");
            return;
        }

        // Ensure Mana renders AFTER (on top of) ManaEmpty so fillAmount cleanly reveals ManaEmpty underneath
        if (manaEmptyTf != null && manaEmptyTf.parent == manaTf.parent)
        {
            if (manaTf.GetSiblingIndex() < manaEmptyTf.GetSiblingIndex())
            {
                manaTf.SetSiblingIndex(manaEmptyTf.GetSiblingIndex() + 1);
            }
        }

        manaImg.type = Image.Type.Filled;
        manaImg.fillMethod = Image.FillMethod.Horizontal;
        manaImg.fillOrigin = 0; // Left (shrinks toward center gem as mana drains)
        manaImg.fillAmount = 1f;
        EditorUtility.SetDirty(manaImg);

        inv.manaBar = manaImg;
        EditorUtility.SetDirty(inv);

        // Also ensure SaveObject with SaveScript exists in Terrain1.unity
        SaveScript existingSave = UnityEngine.Object.FindObjectOfType<SaveScript>(true);
        if (existingSave == null)
        {
            GameObject saveObj = new GameObject("SaveObject");
            saveObj.AddComponent<SaveScript>();
        }

        Debug.Log("[FixManaAndNPCs] Wired UIBar/Mana (" + GetPath(manaTf) + ") to InventoryItems.manaBar! FillType=" + manaImg.type + ", Method=" + manaImg.fillMethod);
    }

    private static void RenameAllNPCs(Scene scene)
    {
        RoofScript[] allRoofs = UnityEngine.Object.FindObjectsOfType<RoofScript>(true);
        TalkScript[] allTalks = UnityEngine.Object.FindObjectsOfType<TalkScript>(true);

        int renamed = 0;
        foreach (TalkScript talk in allTalks)
        {
            GameObject npcObj = talk.gameObject;
            string oldName = npcObj.name;

            // Find nearest building via RoofScript
            RoofScript nearestRoof = null;
            float bestDist = float.MaxValue;
            foreach (RoofScript rs in allRoofs)
            {
                Vector3 buildingPos = rs.transform.parent != null ? rs.transform.parent.position : rs.transform.position;
                float d = Vector3.Distance(npcObj.transform.position, buildingPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    nearestRoof = rs;
                }
            }

            string houseName = "Village";
            if (nearestRoof != null)
            {
                houseName = nearestRoof.transform.parent != null
                    ? nearestRoof.transform.parent.name
                    : nearestRoof.name;
            }

            // Determine role from nearest building + TalkScript tavernNumber + BookCollect
            string role;
            if (talk.tavernNumber >= 4 || houseName.IndexOf("Wizard", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                BookCollect book = nearestRoof != null && nearestRoof.transform.parent != null
                    ? nearestRoof.transform.parent.GetComponentInChildren<BookCollect>(true)
                    : null;

                if (book != null && book.magicBook)
                {
                    role = "Magic Wizard";
                }
                else if (book != null && book.spellsBook)
                {
                    role = "Spells Wizard";
                }
                else
                {
                    role = "Wizard";
                }
            }
            else if (houseName.IndexOf("Blacksmith", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                role = "Blacksmith";
            }
            else
            {
                role = "Tavern Keeper";
            }

            string newName = houseName + " - " + role;
            npcObj.name = newName;
            EditorUtility.SetDirty(npcObj);
            renamed++;
            Debug.Log("[FixManaAndNPCs] Renamed NPC: '" + oldName + "' -> '" + newName + "' (shopNum=" + talk.tavernNumber + ", dist=" + bestDist.ToString("F1") + "m)");
        }

        Debug.Log("[FixManaAndNPCs] Renamed " + renamed + " NPCs by House + Role.");
    }

    private static Transform FindDeepInScene(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root.transform;
            Transform found = FindDeepChild(root.transform, name);
            if (found != null) return found;
        }
        return null;
    }

    private static Transform FindDeepChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeepChild(child, name);
            if (found != null) return found;
        }
        return null;
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root;
        }
        return null;
    }

    private static string GetPath(Transform t)
    {
        string p = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            p = t.name + "/" + p;
        }
        return p;
    }
}
