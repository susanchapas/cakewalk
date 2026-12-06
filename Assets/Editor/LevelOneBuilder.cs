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
    static readonly string[] Bins = { "Prop_Bin", "Prop_CTPTrashCan_01", "Prop_CTPTrashCan_02", "garbage-bin" };
    static readonly string[] Plants = { "Prop_Plant_01", "Prop_Plant_03" };
    static readonly string[] HomeMarks = { "Resident", "suburban-house", "cb-apartment" };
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
        Place(town, "Env_CommercialBuilding_03", Center(path[0]) - startDir * Front, startDir, 1.5f).name = "Le Pawtisserie";
        Place(town, "Building_Apartment", Center(path[^1]) + endDir * Front, -endDir, 1.5f).name = "Orphanage";
        Plaza(Group("Plaza"));

        var props = Group("Props");
        var decor = Group("Decor");
        foreach (var run in Runs(path))
        {
            var a = Center(run[0]);
            int idx = path.IndexOf(run[0]);
            Vector2 along = idx < path.Count - 1 ? path[idx + 1] - path[idx] : path[idx] - path[idx - 1];
            var edge = a - along * Half;
            var sides = new[] { new Vector2(-along.y, along.x), new Vector2(along.y, -along.x) };
            for (int side = 0; side < 2; side++)
            {
                var p = sides[side];
                Row(town, decor, edge - along * Cell + p * Front, along, -p, (run.Count + 2) * Cell);
                float length = run.Count * Cell;
                for (float s = 6; s < length; s += 14)
                    Put(props, "street-light-single", edge + along * s + p * Curb, Yaw(new Vector2(-p.y, p.x)));
                int slots = Mathf.CeilToInt((length - 2.5f) / 7), count = length >= 60 ? 2 : 1;
                var hydrants = Enumerable.Range(0, count).Select(k => Mathf.RoundToInt((slots - 1) * (2f * k + 1 + side) / (2 * count + 1))).ToArray();
                string plant = Pick(Plants), bin = Pick(Bins), tree = Pick(Trees);
                for (int k = 0; k < slots; k++)
                {
                    var at = edge + along * (2.5f + 7 * k);
                    if (hydrants.Contains(k)) Put(props, "fire-hydrant", at + p * Curb, Yaw(-p));
                    else if (k % 2 == 1 && Shop(at + p * (Front + 1))) Furnish(props, Pick(Furniture), at + p * Front, -p);
                    else if ((k + 2 * side) % 4 == 0) Put(props, bin, at + p * Curb, Yaw(-p));
                    else if (k % 2 == 1) Put(props, tree, at + p * (Curb + Front) / 2, rng.Next(360));
                    else Put(props, plant, at + p * Curb, Yaw(-p));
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
        Water(parent, p);

        for (float a = 0; a < 360; a += 7)
            Put(parent, Pick(Rocks), Ring(a + Range(-2, 2), Range(.85f, 1f)), rng.Next(360), Range(.8f, 1.8f));
        for (float a = 3; a < 360; a += 18)
            Put(parent, Pick(Rocks), Ring(a, Range(1.05f, 1.15f)), rng.Next(360), Range(.4f, .8f));
        for (float a = 0; a < 360; a += 9)
        {
            if (Mathf.Abs(Mathf.DeltaAngle(a, 90)) < 10 || Mathf.Abs(Mathf.DeltaAngle(a, 270)) < 10) continue;
            Put(parent, Pick(Bushes), Ring(a + Range(-3, 3), Range(1.1f, 1.3f)), rng.Next(360), Range(1f, 2.2f));
        }
        for (int i = 0; i < 5; i++)
            Put(parent, Pick(Rocks), Ring(rng.Next(360), Range(.2f, .6f)), rng.Next(360), Range(1f, 1.6f));

        for (float a = 15; a < 360; a += 60)
            Put(parent, "street-light-single", Ring(a, ButterhillBuilder.PathIn - .1f), Yaw(p - Ring(a, 1)));
        foreach (float a in new[] { 0f, 35, 145, 180, 215, 325 })
        {
            var at = Ring(a, ButterhillBuilder.PathOut + .2f);
            Put(parent, "public-bench", at, Yaw(p - at));
            Put(parent, Pick(Bins), Ring(a + 7, ButterhillBuilder.PathOut + .2f), rng.Next(360));
        }
        foreach (var (stand, a) in new[] { ("ice-cream-stand", 120f), ("lemonade-stand", 300f), ("outdoor-seating", 60f) })
        {
            var at = Ring(a, 1.95f);
            Put(parent, stand, at, Yaw(p - at));
        }

        var e = ButterhillBuilder.Park;
        foreach (var (names, count, size) in new[] { (Trees, 28, 0f), (Bushes, 40, 1.4f), (Rocks, 14, 1f) })
            for (int placed = 0, tries = 0; placed < count && tries < count * 30; tries++)
            {
                var q = p + new Vector2(Range(-e.x + 2, e.x - 2), Range(-e.y + 2, e.y - 2));
                if (ButterhillBuilder.PondDistance(q.x, q.y) < 1.2f || ButterhillBuilder.OnParkPath(q.x, q.y) || ButterhillBuilder.RoadDistance(q.x, q.y) < 3) continue;
                if (Fit(parent, Pick(names), q, rng.Next(360), size == 0 ? 0 : size * Range(.6f, 1.4f))) placed++;
            }
        Occupied.Add(new Bounds(new Vector3(p.x, 0, p.y), new Vector3(e.x * 2, 200, e.y * 2)));
    }

    static void Water(Transform parent, Vector2 p)
    {
        var e = ButterhillBuilder.PondRadii * 1.4f;
        int nx = Mathf.CeilToInt(e.x * 2), nz = Mathf.CeilToInt(e.y * 2);
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int z = 0; z <= nz; z++)
        for (int x = 0; x <= nx; x++)
            verts.Add(new Vector3(x - e.x, 0, z - e.y));
        for (int z = 0; z < nz; z++)
        for (int x = 0; x < nx; x++)
        {
            int i = z * (nx + 1) + x;
            if (new[] { i, i + 1, i + nx + 1, i + nx + 2 }.All(v => ButterhillBuilder.WaterMask(p.x + verts[v].x, p.y + verts[v].z) == 0)) continue;
            tris.AddRange(new[] { i, i + nx + 1, i + 1, i + 1, i + nx + 1, i + nx + 2 });
        }
        var mesh = new Mesh { name = "PondWater", vertices = verts.ToArray(), triangles = tris.ToArray(), uv = verts.Select(v => new Vector2(v.x, v.z) / 10).ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var water = new GameObject("PondWater", typeof(MeshFilter), typeof(MeshRenderer));
        water.transform.SetParent(parent);
        water.transform.position = new Vector3(p.x, ButterhillBuilder.WaterLevel, p.y);
        water.GetComponent<MeshFilter>().sharedMesh = ButterhillBuilder.SaveAsset(mesh, "PondWater.asset");
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = AirplaneView };
        mat.SetFloat("_Smoothness", .9f);
        water.GetComponent<MeshRenderer>().sharedMaterial = ButterhillBuilder.SaveAsset(mat, "Water.mat");
    }

    static Vector2 Ring(float degrees, float d) =>
        ButterhillBuilder.Pond + new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * ButterhillBuilder.PondRadii * d;

    static void Obstacle(Transform parent, Vector2 c, Vector2 d)
    {
        var o = c + new Vector2(-d.y, d.x) * (rng.Next(2) == 0 ? 1.5f : -1.5f);
        switch (rng.Next(6))
        {
            case 0:
                for (int i = -1; i <= 1; i++) Put(parent, "Prop_RoadCone_01", o + d * i * 1.2f, rng.Next(360));
                break;
            case 1:
                for (int i = 0; i < 3; i++) Bag(parent, o + Jitter(.8f));
                break;
            case 2:
                Put(parent, "Prop_OilBerrel_01", o, 0);
                Put(parent, "Prop_RoadCone_03", o + d * 1.5f, 0);
                break;
            case 3:
                Put(parent, "Prop_Dumpster", o, Yaw(d)).name = "FleaSource_Dumpster";
                Bag(parent, o + d * 2.4f);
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
            float width = Building(parent, decor, start, along, facing, s, length);
            if (width == 0 || rng.NextDouble() < .2)
            {
                Filler(decor, start + along * (s + width + 1.5f), facing);
                s += width + 3;
            }
            else s += width + .3f + (float)rng.NextDouble() * .9f;
        }
    }

    static float Building(Transform parent, Transform decor, Vector2 start, Vector2 along, Vector2 facing, float s, float length)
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
                if (HomeMarks.Any(go.name.Contains)) Fit(decor, "mailbox", start + along * (s + width * .2f) + facing * 1.2f, Yaw(facing));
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

    static bool Fit(Transform parent, string name, Vector2 xz, float yaw, float size = 0)
    {
        var go = Spawn(parent, name, xz, yaw, size);
        if (Blocked(WorldBounds(go)))
        {
            Object.DestroyImmediate(go);
            return false;
        }
        Drop(go);
        return true;
    }

    static void Bag(Transform parent, Vector2 xz)
    {
        var go = Spawn(parent, Pick(TrashBags), xz, rng.Next(360));
        go.transform.localScale *= Mathf.Min(1.8f, .9f / WorldBounds(go).size.y);
        Drop(go);
    }

    static GameObject Place(Transform parent, string name, Vector2 front, Vector2 facing, float scale = 1)
    {
        var go = Spawn(parent, name, Vector2.zero, Yaw(facing));
        go.transform.localScale *= scale;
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

    static GameObject Put(Transform parent, string name, Vector2 xz, float yaw, float size = 0)
    {
        var go = Spawn(parent, name, xz, yaw, size);
        Drop(go);
        return go;
    }

    static GameObject Spawn(Transform parent, string name, Vector2 xz, float yaw, float size = 0)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[name], parent);
        go.transform.SetPositionAndRotation(new Vector3(xz.x, 0, xz.y), Quaternion.Euler(0, yaw + FrontYaw.GetValueOrDefault(name), 0));
        if (size > 0)
        {
            var b = WorldBounds(go);
            go.transform.localScale *= size / Mathf.Max(b.size.x, b.size.z);
            var c = WorldBounds(go).center;
            go.transform.position += new Vector3(xz.x - c.x, 0, xz.y - c.z);
        }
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

    static float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

    static Vector2 Jitter(float r) => new((float)rng.NextDouble() * 2 * r - r, (float)rng.NextDouble() * 2 * r - r);

    static Vector2 Center(Vector2Int cell) => new(15 + cell.x * Cell, 15 + cell.y * Cell);

    static Vector3 Ground(Vector2 xz) => new(xz.x, terrain.SampleHeight(new Vector3(xz.x, 0, xz.y)), xz.y);

    static float Yaw(Vector2 facing) => Mathf.Atan2(facing.x, facing.y) * Mathf.Rad2Deg;
}
