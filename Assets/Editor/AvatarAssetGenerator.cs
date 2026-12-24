using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CosmicRumble.Economy;

public class AvatarAssetGenerator
{
    [MenuItem("CosmicRumble/Economy/Generate Avatar Assets")]
    public static void GenerateAll()
    {
        var avatars = GenerateAvatarDefinitions();
        GenerateAvatarDatabase(avatars);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[AvatarAssetGenerator] Done — {avatars.Count} avatars generated.");
    }

    private static List<AvatarDefinition> GenerateAvatarDefinitions()
    {
        const string dir = "Assets/Resources/Avatars";
        EnsureDir(dir);

        // (id, name, color) — the color+letter is only the fallback for a missing icon.
        var defs = new List<(string id, string name, Color color)>
        {
            ("av01", "Nova",     new Color(0.28f, 0.52f, 0.75f, 1f)),
            ("av02", "Ember",    new Color(0.91f, 0.47f, 0.30f, 1f)),
            ("av03", "Tika",     new Color(0.51f, 0.81f, 0.77f, 1f)),
            ("av04", "Grav",     new Color(0.85f, 0.66f, 0.20f, 1f)),
            ("av05", "Vell",     new Color(0.53f, 0.30f, 0.86f, 1f)),
            ("av06", "Blaster",  new Color(0.91f, 0.47f, 0.30f, 1f)),
            ("av07", "Boom",     new Color(0.85f, 0.66f, 0.20f, 1f)),
            ("av08", "Slugger",  new Color(0.51f, 0.81f, 0.77f, 1f)),
            ("av09", "Quackers", new Color(0.28f, 0.52f, 0.75f, 1f)),
            ("av10", "Goggles",  new Color(0.51f, 0.81f, 0.77f, 1f)),
            ("av11", "Pizza",    new Color(0.53f, 0.30f, 0.86f, 1f)),
            ("av12", "Toasty",   new Color(0.28f, 0.52f, 0.75f, 1f)),
            ("av13", "Inky",     new Color(0.91f, 0.47f, 0.30f, 1f)),
            ("av14", "Hopper",   new Color(0.53f, 0.30f, 0.86f, 1f)),
            ("av15", "Fuzzy",    new Color(0.47f, 0.72f, 0.36f, 1f)),
            ("av16", "Banana",   new Color(0.53f, 0.30f, 0.86f, 1f)),
        };

        var result = new List<AvatarDefinition>();
        foreach (var (id, name, color) in defs)
        {
            string path = $"{dir}/{id}.asset";
            var def = AssetDatabase.LoadAssetAtPath<AvatarDefinition>(path);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<AvatarDefinition>();
                AssetDatabase.CreateAsset(def, path);
            }
            def.avatarId         = id;
            def.displayName      = name;
            def.placeholderColor = color;
            EditorUtility.SetDirty(def);
            result.Add(def);
        }
        return result;
    }

    private static void GenerateAvatarDatabase(List<AvatarDefinition> avatars)
    {
        const string dir  = "Assets/Resources/Economy";
        const string path = dir + "/AvatarDatabase.asset";
        EnsureDir(dir);

        var db = AssetDatabase.LoadAssetAtPath<AvatarDatabase>(path);
        if (db == null)
        {
            db = ScriptableObject.CreateInstance<AvatarDatabase>();
            AssetDatabase.CreateAsset(db, path);
        }
        db.allAvatars = avatars;
        EditorUtility.SetDirty(db);
        Debug.Log("[AvatarAssetGenerator] AvatarDatabase.asset ready.");
    }

    private static void EnsureDir(string assetPath)
    {
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
