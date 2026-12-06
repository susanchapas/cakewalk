using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static CakewalkColors;

/// <summary>Builds the Butterhill ground: one Unity Terrain with border hills, a plaza pond and painted roads under the given road rects.</summary>
public static class ButterhillBuilder
{
    internal const string Root = "Assets/Town";
    internal const float PlazaRadius = 14f;
    internal static readonly Vector2 Pond = new(150, 95);
    const float Size = 200f, MaxHeight = 40f, Ground = 3f;
    const int HeightRes = 257, AlphaRes = 256;
    internal const float Sidewalk = 2f;

    static Rect[] roads;

    internal static GameObject Build(Rect[] roadRects)
    {
        roads = roadRects;
        var old = GameObject.Find("Butterhill");
        if (old) Object.DestroyImmediate(old);
        AssetDatabase.DeleteAsset(Root);
        AssetDatabase.CreateFolder("Assets", "Town");

        var data = new TerrainData { heightmapResolution = HeightRes, alphamapResolution = AlphaRes };
        data.size = new Vector3(Size, MaxHeight, Size);
        AssetDatabase.CreateAsset(data, $"{Root}/ButterhillTerrain.asset");

        var heights = new float[HeightRes, HeightRes];
        for (int z = 0; z < HeightRes; z++)
        for (int x = 0; x < HeightRes; x++)
            heights[z, x] = Height(x * Size / (HeightRes - 1), z * Size / (HeightRes - 1)) / MaxHeight;
        data.SetHeights(0, 0, heights);

        data.terrainLayers = new[]
        {
            Layer("Grass", Hex("#B4D86A")),
            Layer("Road", Hex("#C9B8AD")),
            Layer("Sidewalk", Latte),
            Layer("Bank", Hex("#FFE7B0")),
        };
        Paint(data);
        EditorUtility.SetDirty(data);

        var go = Terrain.CreateTerrainGameObject(data);
        go.name = "Butterhill";
        go.isStatic = true;
        go.GetComponent<Terrain>().materialTemplate = SaveAsset(new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")), "Terrain.mat");

        Undo.RegisterCreatedObjectUndo(go, "Build Butterhill Terrain");
        EditorSceneManager.MarkSceneDirty(go.scene);
        AssetDatabase.SaveAssets();
        return go;
    }

    static float Height(float x, float z)
    {
        float roadMask = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 8, RoadDistance(x, z)));
        float border = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(8, 0, Mathf.Min(Mathf.Min(x, Size - x), Mathf.Min(z, Size - z))));
        float land = Ground + Mathf.PerlinNoise(x * .04f + 7, z * .04f + 3) * 0.6f * (1 - roadMask) + border * 7;
        return Mathf.Lerp(land, Ground - 2.5f, WaterMask(x, z));
    }

    internal static float WaterMask(float x, float z) =>
        1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3, 7, Vector2.Distance(new(x, z), Pond)));

    internal static float RoadDistance(float x, float z) => roads.Min(r =>
        new Vector2(Mathf.Max(r.xMin - x, 0, x - r.xMax), Mathf.Max(r.yMin - z, 0, z - r.yMax)).magnitude);

    static void Paint(TerrainData data)
    {
        var map = new float[AlphaRes, AlphaRes, 4];
        for (int zi = 0; zi < AlphaRes; zi++)
        for (int xi = 0; xi < AlphaRes; xi++)
        {
            float x = (xi + .5f) * Size / AlphaRes, z = (zi + .5f) * Size / AlphaRes;
            float road = RoadDistance(x, z);
            int layer = road == 0 ? 1
                : WaterMask(x, z) > 0.02f && Height(x, z) < Ground + 1 ? 3
                : road < Sidewalk || Vector2.Distance(new(x, z), Pond) < PlazaRadius ? 2
                : 0;
            map[zi, xi, layer] = 1;
        }
        data.SetAlphamaps(0, 0, map);
    }

    static TerrainLayer Layer(string name, Color color)
    {
        var rng = new System.Random(name.GetHashCode());
        var tex = new Texture2D(64, 64) { name = name, wrapMode = TextureWrapMode.Repeat };
        tex.SetPixels(Enumerable.Range(0, 64 * 64).Select(_ => color * (.95f + (float)rng.NextDouble() * .08f)).ToArray());
        tex.Apply();
        var layer = new TerrainLayer { name = name, diffuseTexture = SaveAsset(tex, $"{name}.asset"), tileSize = new Vector2(4, 4) };
        return SaveAsset(layer, $"{name}.terrainlayer");
    }

    internal static T SaveAsset<T>(T asset, string path) where T : Object
    {
        AssetDatabase.CreateAsset(asset, $"{Root}/{path}");
        return asset;
    }
}
