using System.IO;
using GravityPortals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The pictures on the lobby's stage select cards: opens every map scene in the build, renders its overview
/// camera (the "PlayerCamera" every map builder places) to Resources/MapThumbnails/&lt;scene&gt;.png, and
/// reopens the scenes you had. Runs once on its own after a compile when <see cref="Version"/> goes up (only
/// if no open scene has unsaved changes); run it again from the menu after changing a map.
/// </summary>
[InitializeOnLoad]
public static class MapThumbnailRenderer
{
    const string Folder = "Assets/GravityPortals/Resources/" + MainMenuUI.MapThumbnailsFolder;
    const string VersionKey = "ClaudeTest.MapThumbnails.Version";
    const int Version = 1;
    const int Width = 480, Height = 270;

    static MapThumbnailRenderer()
    {
        if (EditorPrefs.GetInt(VersionKey, 0) >= Version) return;
        // After the map builders' own delayed rebuilds.
        EditorApplication.delayCall += () => EditorApplication.delayCall += AutoRender;
    }

    static void AutoRender()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.Log("[Thumbnails] Not rendering map thumbnails: a scene has unsaved changes. " +
                          "Use Tools > Gravity Portals > Render Map Thumbnails when you're ready.");
                return;
            }
        EditorPrefs.SetInt(VersionKey, Version);
        RenderAll();
    }

    [MenuItem("Tools/Gravity Portals/Render Map Thumbnails")]
    public static void Menu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorPrefs.SetInt(VersionKey, Version);
        RenderAll();
    }

    static void RenderAll()
    {
        var setup = EditorSceneManager.GetSceneManagerSetup();
        Directory.CreateDirectory(Folder);
        int made = 0;
        try
        {
            var scenes = EditorBuildSettings.scenes;
            for (int i = 0; i < scenes.Length; i++)
            {
                if (!scenes[i].enabled) continue;
                string path = scenes[i].path;
                string name = Path.GetFileNameWithoutExtension(path);
                if (name == MapList.MenuScene || name == "SampleScene") continue;
                EditorUtility.DisplayProgressBar("Map thumbnails", name, (float)i / scenes.Length);
                try
                {
                    if (RenderScene(path, Path.Combine(Folder, name + ".png"))) made++;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[Thumbnails] {name}: {e.Message}");
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            if (setup != null && setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            else EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        }
        AssetDatabase.Refresh();
        foreach (var file in Directory.GetFiles(Folder, "*.png"))
        {
            if (AssetImporter.GetAtPath(file.Replace('\\', '/')) is TextureImporter importer
                && (importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed))
            {
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }
        Debug.Log($"[Thumbnails] Rendered {made} map thumbnails to {Folder}.");
    }

    static bool RenderScene(string scenePath, string pngPath)
    {
        // Opening Single discards the previous (unsaved, thrown-away) scene; RenderAll restores yours after.
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        foreach (var pavilion in Object.FindObjectsByType<ShiftingPavilion>(FindObjectsSortMode.None))
            pavilion.BuildPreview(); // built at runtime otherwise

        Camera cam = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var c in root.GetComponentsInChildren<Camera>(true))
                if (c.CompareTag("MainCamera") || c.name == "PlayerCamera") { cam = c; break; }
            if (cam != null) break;
        }
        if (cam == null)
        {
            Debug.LogWarning($"[Thumbnails] {scenePath} has no overview camera; skipped.");
            return false;
        }

        var rt = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        var previousTarget = cam.targetTexture;
        var previousActive = RenderTexture.active;
        try
        {
            cam.targetTexture = rt;
            cam.aspect = (float)Width / Height;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(pngPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        finally
        {
            cam.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(rt);
        }
        return true;
    }
}
