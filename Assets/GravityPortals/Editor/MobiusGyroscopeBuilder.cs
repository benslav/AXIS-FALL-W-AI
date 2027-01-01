using GravityPortals;
using UnityEditor;
using UnityEngine;

/// <summary>
/// "Möbius Gyroscope": builds the scene from <see cref="MobiusGyroscopeLayout"/> (three
/// perpendicular concentric rings, walked on both faces, joined into one loop by gates) in the
/// station style with a colour per ring, plus its gravity and the void bounds.
/// </summary>
[InitializeOnLoad]
public static class MobiusGyroscopeBuilder
{
    const string ScenePath = "Assets/GravityPortals/Scenes/MobiusGyroscope.unity";
    const string VersionKey = "ClaudeTest.MobiusGyroscope.Version";
    const int Version = 2; // 2 = solid core, space pushed out
    const string MeshPath = "Assets/GravityPortals/Meshes/MobiusGyroscopeGeometry.asset";

    static MobiusGyroscopeBuilder()
    {
        if (EditorPrefs.GetInt(VersionKey, 0) >= Version) return;
        EditorPrefs.SetInt(VersionKey, Version);
        EditorApplication.delayCall += Build;
    }

    [MenuItem("Tools/Gravity Portals/Build Mobius Gyroscope")]
    public static void Build()
    {
        GravityArenaBuilder.CameraBackground = new Color(0.01f, 0.012f, 0.025f);
        GravityArenaBuilder.CameraFarClip = MobiusGyroscopeLayout.ViewDistance;
        // Overview from a corner, so all three rings show as open hoops.
        GravityArenaBuilder.BuildScene(ScenePath, Layout, new Vector3(-62f, 48f, -78f), Vector3.zero);
    }

    static void Layout()
    {
        var materials = SkybridgeBuilder.Materials();
        System.Array.Resize(ref materials, MobiusGyroscopeLayout.MaterialCount);
        materials[MobiusGyroscopeLayout.MatGlass] = MobiusSpinBuilder.GlassMaterial();
        var grid = GravityArenaBuilder.GridTexture();
        string[] names = { "Outer", "Middle", "Inner" };
        for (int i = 0; i < MobiusGyroscopeLayout.RingCount; i++)
        {
            Color c = MobiusGyroscopeLayout.RingColor[i];
            materials[MobiusGyroscopeLayout.MatRingHull + i] = GravityArenaBuilder.LitMaterial($"Gyroscope {names[i]} Hull",
                Color.Lerp(new Color(0.44f, 0.45f, 0.47f), c, 0.15f), grid, new Vector2(2, 1));
            materials[MobiusGyroscopeLayout.MatRingGlow + i] = GravityArenaBuilder.EmissiveMaterial($"Gyroscope {names[i]} Glow", c * 1.2f);
        }
        SkybridgeBuilder.Atmosphere();

        var layout = MobiusGyroscopeLayout.Generate();
        var result = PavilionBuilder.Build(layout, GravityArenaBuilder.GeometryRoot, materials,
            GravityArenaBuilder.PortalMaterial, GravityArenaBuilder.PortalViewMaterialAsset);
        foreach (var go in result.Boxes)
        {
            if (go.name == MobiusGyroscopeLayout.CoreName)
            {
                go.AddComponent<SphereCollider>().radius = MobiusGyroscopeLayout.CoreRadius;
                go.AddComponent<ShootThrough>(); // like the floor glass
            }
            GameObjectUtility.SetStaticEditorFlags(go, (StaticEditorFlags)~0);
            // Floor glass: solid to walk on, but shots (and portal sight checks) go straight through.
            if (go.name.EndsWith(": Glass") && go.GetComponent<Collider>() != null) go.AddComponent<ShootThrough>();
        }

        GravityArenaBuilder.EnsureFolder("Assets/GravityPortals", "Meshes");
        AssetDatabase.DeleteAsset(MeshPath);
        AssetDatabase.CreateAsset(result.Meshes[0], MeshPath);
        for (int i = 1; i < result.Meshes.Count; i++) AssetDatabase.AddObjectToAsset(result.Meshes[i], MeshPath);
        AssetDatabase.SaveAssets();

        var gravity = new GameObject("Gyroscope Gravity").AddComponent<SpinGravity>();
        gravity.axisPoint = Vector3.zero;
        gravity.gyro = MobiusGyroscopeLayout.Field();

        new GameObject("Void Bounds").AddComponent<ArenaBounds>().bounds = MobiusGyroscopeLayout.VoidBounds;

        Debug.Log($"[MobiusGyroscope] {layout.Boxes.Count} parts, {layout.Portals.Count} portals, {layout.Spawns.Count} spawns.");
    }
}
