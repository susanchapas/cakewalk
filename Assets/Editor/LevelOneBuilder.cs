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
    const string ParkScene = "Assets/Palmov Island/Low Poly Environment Park/Scenes/Park Scenes.unity";
    static readonly (string ground, Vector2 offset, float yaw)[] ParkPieces =
    {
        ("ground park 7", new(-5, 2.5f), 20), ("ground park 2", new(9, -5), -35),
        ("ground park 3", new(14.5f, 7.5f), 50), ("ground park 4", new(-17, -8), 10),
    };
    const float Cell = 10, Half = 5, Curb = 4.2f, Front = Half + ButterhillBuilder.Sidewalk;
    static readonly string[] Packs = { "Assets/Pandazole_Ultimate_Pack", "Assets/SimpleTownLite", "Assets/Loading Games/Toon City Pack", "Assets/Palmov Island" };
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
    static readonly string[] Trees = { "Prop_Tree_02", "Prop_Tree_03", "Prop_Tree_04", "Prop_Tree_08", "tree-type-A", "tree-type-B", "tree-type-C" };
    static readonly string[] WildTrees = Trees.Concat(new[] { "birch tree", "deciduous tree", "elongated tree", "japanese deciduous tree", "spherical tree", "tree oak", "tree round foliage", "tree orange foliage" }).ToArray();
    static readonly (string name, Vector2 at, float yaw, float scale)[][] Groves =
    {
        new (string, Vector2, float, float)[]
        {
            ("tree oak", new(0, 0), 0, 1.25f), ("birch tree", new(3.4f, 1.2f), 40, 1.1f), ("Prop_Tree_03", new(-2.8f, 2.4f), 110, .9f),
            ("tree round foliage", new(-1, -3.6f), 200, 1), ("Prop_Bush_02", new(1.6f, -1.8f), 0, 1), ("bush-type-A", new(-3.2f, -.6f), 70, 1.25f),
            ("grass 4", new(2.2f, 2.8f), 0, 1.1f), ("stone 4", new(4.2f, -1.6f), 30, .8f),
        },
        new (string, Vector2, float, float)[]
        {
            ("deciduous tree", new(0, 0), 0, 1.1f), ("tree orange foliage", new(2.8f, -2), 90, .9f), ("elongated tree", new(-2.4f, -1.4f), 15, 1.25f),
            ("spherical tree", new(.6f, 3.4f), 250, .8f), ("Prop_Bush_01", new(-1, 1.8f), 0, 1.1f), ("bush-type-B", new(3.2f, 1.4f), 120, .9f),
            ("grass 2", new(-3.4f, 1.2f), 0, 1), ("stone 2", new(1.5f, -3.6f), 60, .9f),
        },
        new (string, Vector2, float, float)[]
        {
            ("tree-type-A", new(0, 0), 0, 1.25f), ("tree white foliage", new(2.6f, 2.2f), 140, .9f), ("Prop_Tree_04", new(-2.2f, 2.8f), 0, 1),
            ("japanese deciduous tree", new(-3, -1.6f), 300, 1.1f), ("tree-type-C", new(2.8f, -2.4f), 75, 1.4f), ("bush-type-A", new(.4f, -3), 0, 1.25f),
            ("Prop_Bush_02", new(-.8f, -.6f), 210, 1), ("grass 3", new(1.2f, 1), 0, 1),
        },
    };
    static readonly string[] Bushes = { "Prop_Bush_01", "Prop_Bush_02", "bush-type-A", "bush-type-B" };
    static readonly string[] Rocks = { "rock-type-A", "rock-type-B" };
    static readonly string[] Furniture = { "lemonade-stand", "ice-cream-stand", "hot-dog-stand", "atm-A", "atm-B", "public-bench", "public-bench", "outdoor-seating" };
    static readonly string[] TrashBags = { "Prop_TrashBag_01", "Prop_TrashBag_02", "Prop_TrashBag_03" };
    static readonly string[] Bins = { "Prop_Bin", "Prop_CTPTrashCan_01", "Prop_CTPTrashCan_02", "garbage-bin" };
    static readonly string[] Plants = { "Prop_Plant_01", "Prop_Plant_03" };
    static readonly string[] HomeMarks = { "Resident", "suburban-house", "cb-apartment" };
    static readonly string[] ParkTrees =
    {
        "birch tree", "deciduous tree", "elongated tree", "japanese deciduous tree",
        "sakura tree", "spherical tree", "tree oak", "tree orange foliage", "tree round foliage", "tree white foliage",
    };
    static readonly string[] Stones = Enumerable.Range(1, 5).Select(i => $"stone {i}").ToArray();
    static readonly string[] Grass = Enumerable.Range(1, 4).Select(i => $"grass {i}").ToArray();
    static readonly string[] Signs = { "Prop_StreetSign_Stop", "Prop_StreetSign_Speed_15", "Prop_StreetSign_Bump", "Prop_StreetSign_MiniBumps", "Prop_StreetSign_NoParking", "Prop_StreetSign_Slope", "Prop_StreetSign_Staggered" };
    static readonly (float hue, Color tint)[] Palettes =
        { (0, Color.white), (.08f, PeonyBundle), (.5f, AirplaneView), (.75f, PureSun), (.33f, Limeade), (.9f, AutumnLavender) };

    static Terrain terrain;
    static Dictionary<string, GameObject> prefabs;
    static readonly List<Bounds> Occupied = new(), Shops = new();
    static readonly string[] ShopMarks = { "Commercial", "commercial", "Company", "store", "Shop", "bank" };
    static readonly Dictionary<(Material, int), Material> Variants = new();
    static readonly float[] Sizes = { .7f, .8f, .9f, 1, 1.1f, 1.25f, 1.4f, 1.6f };
    static readonly float[] Gaps = { .5f, 1, 1.5f, 2.5f, 3.5f, 5, 7 };
    static System.Random rng, variety;

    [MenuItem("Cakewalk/Build Level 1 (Bakery Row)")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single), ScenePath);
        ConvertMaterials(Packs);
        prefabs = AssetDatabase.FindAssets("t:Prefab", Packs).Select(AssetDatabase.GUIDToAssetPath)
            .ToDictionary(p => Path.GetFileNameWithoutExtension(p), p => AssetDatabase.LoadAssetAtPath<GameObject>(p));
        Occupied.Clear();
        Shops.Clear();
        Variants.Clear();
        rng = new System.Random(1);
        variety = new System.Random(2);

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
                string plant = Pick(Plants), bin = Pick(Bins);
                for (int k = 0; k < slots; k++)
                {
                    var at = edge + along * (2.5f + 7 * k);
                    if (hydrants.Contains(k)) Put(props, "fire-hydrant", at + p * Curb, Yaw(-p));
                    else if (k % 2 == 1 && Shop(at + p * (Front + 1))) Furnish(props, Pick(Furniture), at + p * Front, -p);
                    else if ((k + 2 * side) % 4 == 0) Put(props, bin, at + p * Curb, Yaw(-p));
                    else if (k % 2 == 1) Put(props, Pick(Trees, variety), at + p * (Curb + Front) / 2, variety.Next(360), Pick(Sizes, variety));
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
        Grove(nature, 24);
        Scatter(nature, WildTrees, 90);
        Scatter(nature, Bushes, 140);
        Scatter(nature, Rocks, 40);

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
        var c = ButterhillBuilder.ParkCenter;
        var source = EditorSceneManager.OpenScene(ParkScene, OpenSceneMode.Additive);
        var roots = source.GetRootGameObjects();
        foreach (var (ground, offset, yaw) in ParkPieces)
        {
            var piece = roots.First(r => r.name == ground);
            SceneManager.MoveGameObjectToScene(piece, SceneManager.GetActiveScene());
            piece.transform.SetParent(parent);
            piece.transform.SetPositionAndRotation(Ground(c + offset) + Vector3.up * .02f, Quaternion.Euler(0, yaw, 0));
            Occupied.Add(WorldBounds(piece));
            AddColliders(piece);
        }
        EditorSceneManager.CloseScene(source, true);

        var e = ButterhillBuilder.Park;
        foreach (var (names, count) in new[] { (ParkTrees, 20), (Stones, 12), (Grass, 80) })
            for (int placed = 0, tries = 0; placed < count && tries < count * 30; tries++)
            {
                var q = c + new Vector2(Range(-e.x + 1.5f, e.x - 1.5f), Range(-e.y + 1.5f, e.y - 1.5f));
                if (ButterhillBuilder.RoadDistance(q.x, q.y) < 3) continue;
                if (Fit(parent, Pick(names), q, rng.Next(360), names == ParkTrees ? 1 : Range(.6f, 1.6f))) placed++;
            }
        Occupied.Add(new Bounds(new Vector3(c.x, 0, c.y), new Vector3(e.x * 2, 200, e.y * 2)));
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
                var f = rng.Next(2) == 0 ? d : -d;
                Put(parent, rng.Next(2) == 0 ? "Vehicles_PizzaCar" : "Vehicles_HotdogTruck", c + new Vector2(f.y, -f.x) * 1.5f, Yaw(f));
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
        Fit(parent, Pick(WildTrees), spot - facing, rng.Next(360), Pick(Sizes));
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

    static bool Fit(Transform parent, string name, Vector2 xz, float yaw, float scale = 1)
    {
        var go = Spawn(parent, name, xz, yaw, scale);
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

    static void Grove(Transform parent, int count)
    {
        for (int placed = 0, tries = 0; placed < count && tries < count * 40; tries++)
        {
            var set = Groves[placed % Groves.Length];
            float radius = set.Max(m => m.at.magnitude) + 3;
            var c = new Vector2(Range(10, 190), Range(10, 190));
            if (ButterhillBuilder.RoadDistance(c.x, c.y) < radius + 3) continue;
            if (Blocked(new Bounds(new Vector3(c.x, 0, c.y), new Vector3(radius * 2, 1, radius * 2)))) continue;
            var group = new GameObject($"Grove{placed % Groves.Length}").transform;
            group.SetParent(parent);
            float yaw = rng.Next(360);
            var turn = Quaternion.Euler(0, yaw, 0);
            foreach (var (name, at, spin, scale) in set)
            {
                var o = turn * new Vector3(at.x, 0, at.y);
                Put(group, name, c + new Vector2(o.x, o.z), yaw + spin, scale);
            }
            placed++;
        }
    }

    static void Scatter(Transform parent, string[] names, int count)
    {
        for (int placed = 0, tries = 0; placed < count && tries < count * 20; tries++)
        {
            var p = new Vector2(Range(10, 190), Range(10, 190));
            if (ButterhillBuilder.RoadDistance(p.x, p.y) < 3) continue;
            float clearance = Pick(Gaps);
            if (Occupied.Any(b => b.SqrDistance(new Vector3(p.x, b.center.y, p.y)) < clearance * clearance)) continue;
            Put(parent, Pick(names), p, rng.Next(360), Pick(Sizes));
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

    static GameObject Put(Transform parent, string name, Vector2 xz, float yaw, float scale = 1)
    {
        var go = Spawn(parent, name, xz, yaw, scale);
        Drop(go);
        return go;
    }

    static GameObject Spawn(Transform parent, string name, Vector2 xz, float yaw, float scale = 1)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[name], parent);
        go.transform.SetPositionAndRotation(new Vector3(xz.x, 0, xz.y), Quaternion.Euler(0, yaw + FrontYaw.GetValueOrDefault(name), 0));
        go.transform.localScale *= scale;
        return go;
    }

    static void Drop(GameObject go)
    {
        var b = WorldBounds(go);
        float ground = new Vector3[] { b.center, b.min, b.max, new(b.min.x, 0, b.max.z), new(b.max.x, 0, b.min.z) }.Min(terrain.SampleHeight);
        go.transform.position += Vector3.up * (ground - b.min.y - 0.05f);
        Occupied.Add(WorldBounds(go));
        AddColliders(go);
    }

    static void AddColliders(GameObject go)
    {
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

    static T Pick<T>(T[] items, System.Random from = null) => items[(from ?? rng).Next(items.Length)];

    static float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

    static Vector2 Jitter(float r) => new((float)rng.NextDouble() * 2 * r - r, (float)rng.NextDouble() * 2 * r - r);

    static Vector2 Center(Vector2Int cell) => new(15 + cell.x * Cell, 15 + cell.y * Cell);

    static Vector3 Ground(Vector2 xz) => new(xz.x, terrain.SampleHeight(new Vector3(xz.x, 0, xz.y)), xz.y);

    static float Yaw(Vector2 facing) => Mathf.Atan2(facing.x, facing.y) * Mathf.Rad2Deg;
}
