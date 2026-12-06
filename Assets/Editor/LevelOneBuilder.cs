using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static CakewalkColors;

/// <summary>Builds Level 1: a winding street through all of Butterhill, from Le Pawtisserie (start) to Emma's orphanage (finish).</summary>
public static class LevelOneBuilder
{
    const string ScenePath = "Assets/Scenes/Butterhill_L1_BakeryRow.unity";
    const float Cell = 10, Half = 5, Curb = 4.2f, Front = Half + ButterhillBuilder.Sidewalk;
    static readonly string[] Packs = { "Assets/Pandazole_Ultimate_Pack", "Assets/SimpleTownLite", "Assets/Loading Games/Toon City Pack" };
    static readonly Vector2Int[] Waypoints =
    {
        new(1, 2), new(16, 2), new(16, 6), new(9, 6), new(9, 8), new(2, 8),
        new(2, 12), new(10, 12), new(10, 10), new(16, 10), new(16, 15), new(1, 15),
    };
    static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
    static readonly Dictionary<string, float> FrontYaw = new()
    {
        ["Building_Apartment"] = 180,
        ["store_small_drug"] = 180,
        ["Building_PizzaShop"] = 90,
        ["Vehicles_PizzaCar"] = 180,
        ["Vehicles_HotdogTruck"] = 180,
    };
    static readonly string[] Buildings =
        new[] { "Building_PizzaShop", "store_small_drug" }
        .Concat(Enumerable.Range(1, 4).SelectMany(i => new[] { $"Env_CommercialBuilding_0{i}", $"Env_CompanyBuilding_0{i}" }))
        .Concat(Enumerable.Range(1, 5).Select(i => $"Env_Motel_0{i}"))
        .Concat(Enumerable.Range(1, 6).SelectMany(i => new[] { $"Env_ResidentBuilding_0{i}", $"Env_ResidentBuilding_0{i}" }))
        .Concat("ABCDEFGHJ".Select(c => $"cb-apartment-{c}"))
        .Concat("ABCDE".SelectMany(c => new[] { $"suburban-house-{c}", $"suburban-house-{c}" }))
        .Concat(new[] { "coffee-shop", "ice-cream-shop", "pizza-shop", "cinema", "hotel" }.Select(n => $"commercial-building-{n}"))
        .Concat(new[] { "bank", "police-station", "museum", "school" }.Select(n => $"government-building-{n}"))
        .ToArray();
    static readonly string[] Trees = { "Prop_Tree_01", "Prop_Tree_02", "Prop_Tree_03", "Prop_Tree_04", "Prop_Tree_05", "Prop_Tree_08", "tree-type-A", "tree-type-B", "tree-type-C", "tree-type-D" };
    static readonly string[] Bushes = { "Prop_Bush_01", "Prop_Bush_02", "bush-type-A", "bush-type-B" };
    static readonly string[] Rocks = { "rock-type-A", "rock-type-B" };
    static readonly string[] Furniture = { "lemonade-stand", "ice-cream-stand", "hot-dog-stand", "atm-A", "atm-B", "public-bench", "public-bench", "outdoor-seating" };
    static readonly string[] TrashBags = { "Prop_TrashBag_01", "Prop_TrashBag_02", "Prop_TrashBag_03" };
    static readonly string[] Sidewalk = { "Prop_Intel_01", "Prop_Bin", "Prop_CTPTrashCan_01", "Prop_CTPTrashCan_02", "Prop_ElectracityCabinet_01", "Prop_ElectracityCabinet_02", "Prop_Plant_01", "Prop_Plant_03", "fire-hydrant", "mailbox", "garbage-bin" };
    static readonly string[] Signs = { "Prop_StreetSign_Stop", "Prop_StreetSign_Speed_15", "Prop_StreetSign_Bump", "Prop_StreetSign_MiniBumps", "Prop_StreetSign_NoParking", "Prop_StreetSign_Slope", "Prop_StreetSign_Staggered" };
    static readonly (float hue, Color tint)[] Palettes =
        { (0, Color.white), (.08f, PeonyBundle), (.5f, AirplaneView), (.75f, PureSun), (.33f, Limeade), (.9f, AutumnLavender) };

    static Terrain terrain;
    static Dictionary<string, GameObject> prefabs;
    static readonly List<Bounds> Occupied = new(), Shops = new();
    static readonly string[] ShopMarks = { "Commercial", "commercial", "Company", "store", "Shop", "bank" };
    static readonly Dictionary<(Material, int), Material> Variants = new();
    static System.Random rng;

    [MenuItem("Cakewalk/Build Level 1 (Bakery Row)")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        ConvertMaterials(Packs);
        prefabs = AssetDatabase.FindAssets("t:Prefab", Packs).Select(AssetDatabase.GUIDToAssetPath)
            .ToDictionary(p => Path.GetFileNameWithoutExtension(p), p => AssetDatabase.LoadAssetAtPath<GameObject>(p));
        Occupied.Clear();
        Shops.Clear();
        Variants.Clear();
        rng = new System.Random(1);

        var path = Trace(Waypoints);
        terrain = ButterhillBuilder.Build(path.Select(c => new Rect(Center(c) - Vector2.one * Half, Vector2.one * Cell)).ToArray()).GetComponent<Terrain>();
        AssetDatabase.CreateFolder(ButterhillBuilder.Root, "Variants");

        var streets = Group("Streets");
        for (int i = 0; i < path.Count; i++)
        {
            int mask = (i > 0 ? Bit(path[i - 1] - path[i]) : 0) | (i < path.Count - 1 ? Bit(path[i + 1] - path[i]) : 0);
            var (tile, yaw) = Tile(mask, i == path.Count - 1);
            Put(streets, tile, Center(path[i]), yaw);
        }

        Vector2 startDir = path[1] - path[0], endDir = path[^1] - path[^2];
        var town = Group("Buildings");
        Place(town, "Env_CommercialBuilding_03", Center(path[0]) - startDir * Front, startDir).name = "Le Pawtisserie";
        Place(town, "Building_Apartment", Center(path[^1]) + endDir * Front, -endDir).name = "Orphanage";
        Plaza(Group("Plaza"));

        var props = Group("Props");
        var decor = Group("Decor");
        foreach (var run in Runs(path))
        {
            var a = Center(run[0]);
            int at = path.IndexOf(run[0]);
            Vector2 along = at < path.Count - 1 ? path[at + 1] - path[at] : path[at] - path[at - 1];
            var edge = a - along * Half;
            foreach (var p in new[] { new Vector2(-along.y, along.x), new Vector2(along.y, -along.x) })
            {
                Row(town, decor, edge - along * Cell + p * Front, along, -p, (run.Count + 2) * Cell);
                for (float s = 6; s < run.Count * Cell; s += 14)
                    Put(props, "street-light-single", edge + along * s + p * Curb, Yaw(new Vector2(-p.y, p.x)));
                for (float s = 3; s < run.Count * Cell; s += 5 + (float)rng.NextDouble() * 5)
                {
                    var at = edge + along * s;
                    double roll = rng.NextDouble();
                    if (roll < .15) Put(props, Pick(Trees), at + p * (Curb + Front) / 2, rng.Next(360));
                    else if (roll < .55 && Shop(at + p * (Front + 1))) Furnish(props, Pick(Furniture), at + p * Front, -p);
                    else Put(props, Pick(Sidewalk), at + p * Curb, Yaw(-p));
                }
            }
        }

        var obstacles = Group("Obstacles");
        var signs = Group("Signs");
        for (int i = 2; i < path.Count - 2; i++)
        {
            Vector2 c = Center(path[i]), into = path[i] - path[i - 1], next = path[i + 1] - path[i];
            if (next != into) Put(signs, Pick(Signs), c + (into - next) * Curb, Yaw(-into));
            else if (rng.NextDouble() < .45) Obstacle(obstacles, c, next);
        }

        var nature = Group("Nature");
        Scatter(nature, Trees, 320, 3);
        Scatter(nature, Bushes, 220, 1.5f);
        Scatter(nature, Rocks, 60, 1.5f);

        var spawn = new GameObject("PlayerSpawn").transform;
        spawn.SetPositionAndRotation(Ground(Center(path[0])), Quaternion.Euler(0, Yaw(startDir), 0));

        var zone = new GameObject("DeliveryZone");
        zone.transform.SetPositionAndRotation(Ground(Center(path[^1]) + endDir * (Front - 1)), Quaternion.Euler(0, Yaw(endDir), 0));
        var box = zone.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(6, 3, 2);
        box.center = Vector3.up * 1.5f;

        PlayerBuilder.Build(spawn.position, spawn.rotation);

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
        if (EditorBuildSettings.scenes.All(s => s.path != ScenePath))
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        Selection.activeGameObject = spawn.gameObject;
    }

    static List<Vector2Int> Trace(Vector2Int[] points)
    {
        var cells = new List<Vector2Int> { points[0] };
        for (int i = 1; i < points.Length; i++)
            while (cells[^1] != points[i])
                cells.Add(cells[^1] + new Vector2Int(System.Math.Sign(points[i].x - cells[^1].x), System.Math.Sign(points[i].y - cells[^1].y)));
        return cells;
    }

    static IEnumerable<List<Vector2Int>> Runs(List<Vector2Int> path)
    {
        var run = new List<Vector2Int>();
        for (int i = 0; i < path.Count; i++)
        {
            bool corner = i > 0 && i < path.Count - 1 && path[i + 1] - path[i] != path[i] - path[i - 1];
            if (!corner) run.Add(path[i]);
            if ((corner || i == path.Count - 1) && run.Count > 0)
            {
                yield return run;
                run = new List<Vector2Int>();
            }
        }
    }

    static int Bit(Vector2Int d) => 1 << System.Array.IndexOf(Dirs, d);

    static (string, float) Tile(int mask, bool finish)
    {
        var tiles = new (string name, int mask)[]
        {
            ("Env_Road_Straight_01", 0b1010), ("Env_Road_Cornor_01", 0b0011), (finish ? "Env_Road_End_02" : "Env_Road_End_01", 0b0010),
        };
        foreach (var (name, baseMask) in tiles)
            for (int k = 0; k < 4; k++)
                if ((((baseMask << k) | (baseMask >> (4 - k))) & 0xF) == mask)
                    return (name, k * 90);
        throw new System.ArgumentException($"No road tile for mask {mask}");
    }

    static void Plaza(Transform parent)
    {
        var p = ButterhillBuilder.Pond;
        Occupied.Add(new Bounds(new Vector3(p.x, 0, p.y), new Vector3(46, 200, 29)));
        var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
        water.name = "PondWater";
        water.transform.SetParent(parent);
        water.transform.position = new Vector3(p.x, 2.4f, p.y);
        water.transform.localScale = Vector3.one * 1.3f;
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = AirplaneView };
        mat.SetFloat("_Smoothness", .9f);
        water.GetComponent<Renderer>().sharedMaterial = ButterhillBuilder.SaveAsset(mat, "Water.mat");
        Object.DestroyImmediate(water.GetComponent<Collider>());

        for (int a = 0; a < 360; a += 30)
        {
            var dir = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad));
            Put(parent, a % 60 == 0 ? "Prop_Plant_01" : "Prop_Plant_03", p + dir * 9, a + 180);
            Put(parent, Pick(Bushes), p + dir * 13, rng.Next(360));
            if (a % 60 == 0) Put(parent, "Prop_Intel_02", p + dir * 11, a);
        }
        for (int i = 0; i < 40; i++)
        {
            var q = p + new Vector2((float)rng.NextDouble() * 44 - 22, (float)rng.NextDouble() * 26 - 13);
            if (Vector2.Distance(q, p) > ButterhillBuilder.PlazaRadius + 1.5f)
                Put(parent, Pick(i % 3 == 0 ? Bushes : Trees), q, rng.Next(360));
        }
    }

    static void Obstacle(Transform parent, Vector2 c, Vector2 d)
    {
        var o = c + new Vector2(-d.y, d.x) * (rng.Next(2) == 0 ? 1.5f : -1.5f);
        switch (rng.Next(6))
        {
            case 0:
                for (int i = -1; i <= 1; i++) Put(parent, "Prop_RoadCone_01", o + d * i * 1.2f, rng.Next(360));
                break;
            case 1:
                for (int i = 0; i < 3; i++) Put(parent, Pick(TrashBags), o + Jitter(.8f), rng.Next(360));
                break;
            case 2:
                Put(parent, "Prop_OilBerrel_01", o, 0);
                Put(parent, "Prop_RoadCone_03", o + d * 1.5f, 0);
                break;
            case 3:
                Put(parent, "Prop_Dumpster", o, Yaw(d)).name = "FleaSource_Dumpster";
                Put(parent, Pick(TrashBags), o + d * 2.4f, rng.Next(360));
                break;
            case 4:
                Put(parent, rng.Next(2) == 0 ? "Vehicles_PizzaCar" : "Vehicles_HotdogTruck", o, Yaw(rng.Next(2) == 0 ? d : -d));
                break;
            default:
                Put(parent, "Prop_RoadCone_02", o - d, 0);
                Put(parent, "Prop_Bin", o + Jitter(.5f), rng.Next(360));
                Put(parent, "Prop_RoadCone_02", o + d, 0);
                break;
        }
    }

    static void Row(Transform parent, Transform decor, Vector2 start, Vector2 along, Vector2 facing, float length)
    {
        for (float s = 0; s < length;)
        {
            float width = Building(parent, start, along, facing, s, length);
            if (width == 0 || rng.NextDouble() < .2)
            {
                Filler(decor, start + along * (s + width + 1.5f), facing);
                s += width + 3;
            }
            else s += width + .3f + (float)rng.NextDouble() * .9f;
        }
    }

    static float Building(Transform parent, Vector2 start, Vector2 along, Vector2 facing, float s, float length)
    {
        for (int tries = 0; tries < 8; tries++)
        {
            var go = Spawn(parent, Pick(Buildings), Vector2.zero, Yaw(facing));
            var b = WorldBounds(go);
            float width = along.x != 0 ? b.size.x : b.size.z;
            Align(go, start + along * (s + width / 2), facing);
            if (s + width <= length && !Blocked(WorldBounds(go)))
            {
                Drop(go);
                Recolor(go, rng.Next(Palettes.Length));
                if (ShopMarks.Any(go.name.Contains)) Shops.Add(WorldBounds(go));
                return width;
            }
            Object.DestroyImmediate(go);
        }
        return 0;
    }

    static void Filler(Transform parent, Vector2 front, Vector2 facing)
    {
        var spot = front - facing * 1.5f;
        Fit(parent, Pick(Trees), spot - facing, rng.Next(360));
        Fit(parent, Pick(Bushes), spot + Jitter(1), rng.Next(360));
    }

    static bool Shop(Vector2 xz) => Shops.Any(b => b.Contains(new Vector3(xz.x, b.center.y, xz.y)));

    static void Furnish(Transform parent, string name, Vector2 back, Vector2 facing)
    {
        var go = Spawn(parent, name, Vector2.zero, Yaw(facing));
        Align(go, back, -facing);
        if (Blocked(WorldBounds(go))) Object.DestroyImmediate(go);
        else Drop(go);
    }

    static void Fit(Transform parent, string name, Vector2 xz, float yaw)
    {
        var go = Spawn(parent, name, xz, yaw);
        if (Blocked(WorldBounds(go))) Object.DestroyImmediate(go);
        else Drop(go);
    }

    static GameObject Place(Transform parent, string name, Vector2 front, Vector2 facing)
    {
        var go = Spawn(parent, name, Vector2.zero, Yaw(facing));
        Align(go, front, facing);
        Drop(go);
        return go;
    }

    static void Align(GameObject go, Vector2 front, Vector2 facing)
    {
        var b = WorldBounds(go);
        float depth = facing.x != 0 ? b.size.x : b.size.z;
        var c = front - facing * (depth / 2);
        go.transform.position += new Vector3(c.x - b.center.x, 0, c.y - b.center.z);
    }

    static bool Blocked(Bounds b)
    {
        b.Expand(new Vector3(-.6f, 0, -.6f));
        return Occupied.Any(o => b.min.x < o.max.x && b.max.x > o.min.x && b.min.z < o.max.z && b.max.z > o.min.z);
    }

    static void Scatter(Transform parent, string[] names, int count, float clearance)
    {
        for (int placed = 0, tries = 0; placed < count && tries < count * 20; tries++)
        {
            var p = new Vector2(10 + (float)rng.NextDouble() * 180, 10 + (float)rng.NextDouble() * 180);
            if (ButterhillBuilder.RoadDistance(p.x, p.y) < 3 || ButterhillBuilder.WaterMask(p.x, p.y) > 0) continue;
            if (Occupied.Any(b => b.SqrDistance(new Vector3(p.x, b.center.y, p.y)) < clearance * clearance)) continue;
            Put(parent, Pick(names), p, rng.Next(360));
            placed++;
        }
    }

    static void Recolor(GameObject go, int palette)
    {
        if (palette == 0) return;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => Variant(m, palette)).ToArray();
    }

    static Material Variant(Material source, int palette)
    {
        if (!source.mainTexture) return source;
        if (Variants.TryGetValue((source, palette), out var cached)) return cached;
        var srcPath = AssetDatabase.GetAssetPath(source.mainTexture);
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(srcPath));
        var (hue, tint) = Palettes[palette];
        tex.SetPixels(tex.GetPixels().Select(c =>
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if ((h > .52f && h < .64f && s > .3f) || v < .2f) return c;
            var shifted = s < .12f ? Color.Lerp(c, tint, .3f) : Color.HSVToRGB((h + hue) % 1, s, v);
            shifted.a = c.a;
            return shifted;
        }).ToArray());
        var pngPath = $"{ButterhillBuilder.Root}/Variants/{source.name}_{palette}.png";
        File.WriteAllBytes(pngPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(pngPath);
        var settings = new TextureImporterSettings();
        var srcImporter = (TextureImporter)AssetImporter.GetAtPath(srcPath);
        srcImporter.ReadTextureSettings(settings);
        var importer = (TextureImporter)AssetImporter.GetAtPath(pngPath);
        importer.SetTextureSettings(settings);
        importer.textureCompression = srcImporter.textureCompression;
        importer.SaveAndReimport();

        var mat = new Material(source) { mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath) };
        AssetDatabase.CreateAsset(mat, $"{ButterhillBuilder.Root}/Variants/{source.name}_{palette}.mat");
        return Variants[(source, palette)] = mat;
    }

    public static void ConvertMaterials(params string[] folders)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var path in AssetDatabase.FindAssets("t:Material", folders).Select(AssetDatabase.GUIDToAssetPath))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m.shader == lit) continue;
            var (tex, color) = (m.mainTexture, m.color);
            m.shader = lit;
            (m.mainTexture, m.color) = (tex, color);
            m.SetFloat("_Smoothness", 0.2f);
            if (m.GetTexture("_BumpMap")) m.EnableKeyword("_NORMALMAP");
            if (m.GetTexture("_MetallicGlossMap")) m.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
    }

    static GameObject Put(Transform parent, string name, Vector2 xz, float yaw)
    {
        var go = Spawn(parent, name, xz, yaw);
        Drop(go);
        return go;
    }

    static GameObject Spawn(Transform parent, string name, Vector2 xz, float yaw)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[name], parent);
        go.transform.SetPositionAndRotation(new Vector3(xz.x, 0, xz.y), Quaternion.Euler(0, yaw + FrontYaw.GetValueOrDefault(name), 0));
        return go;
    }

    static void Drop(GameObject go)
    {
        var b = WorldBounds(go);
        float ground = new Vector3[] { b.center, b.min, b.max, new(b.min.x, 0, b.max.z), new(b.max.x, 0, b.min.z) }.Min(terrain.SampleHeight);
        go.transform.position += Vector3.up * (ground - b.min.y - 0.05f);
        Occupied.Add(WorldBounds(go));
        if (!go.GetComponentInChildren<Collider>())
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>();
    }

    static Bounds WorldBounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Transform Group(string name) => new GameObject(name).transform;

    static string Pick(string[] names) => names[rng.Next(names.Length)];

    static Vector2 Jitter(float r) => new((float)rng.NextDouble() * 2 * r - r, (float)rng.NextDouble() * 2 * r - r);

    static Vector2 Center(Vector2Int cell) => new(15 + cell.x * Cell, 15 + cell.y * Cell);

    static Vector3 Ground(Vector2 xz) => new(xz.x, terrain.SampleHeight(new Vector3(xz.x, 0, xz.y)), xz.y);

    static float Yaw(Vector2 facing) => Mathf.Atan2(facing.x, facing.y) * Mathf.Rad2Deg;
}
