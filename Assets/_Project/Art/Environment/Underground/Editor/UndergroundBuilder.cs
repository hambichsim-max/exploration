using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class UndergroundBuilder
{
    private const string Town = "Assets/_Project/Art/Environment/Town/";
    private const string Arch = "Assets/_Project/Art/Props/Arch/Models/Prop_Arch";
    private const string Review = "Assets/_Project/Scenes/UndergroundReview.unity";
    private const string Output = "Assets/_Project/Scenes/modeling_underground_B1_B6.unity";
    private const string Logs = "Logs/UndergroundReview";
    private const float FlightLength = 2.6f;
    private const float FlightHeight = 0.435f * 2.5f;
    private const int LandingWidth = 3;
    private static readonly string[] FloorNames =
    {
        "B1_Arrival", "B2_Unloading", "B3_Residential", "B4_Workshop",
        "B5_CentralPlaza", "B6_LowerEntrance"
    };

    // Rows run from the north edge to the south edge. Spaces are voids.
    // The three cells around each connection column form its landing.
    private static readonly string[][] Plans =
    {
        new[] { "    ########   ", " ############# ", "###############", "###############", "###############", " ############# " },
        new[] { " #########     ", "###############", "######x##   ###", "#####xxx#   ###",
                "######x##   ###", "#########   ###", "  #############", "        #######" },
        new[] { " ############# ", "###############", "####       ####", "###         ###",
                "###         ###", "####       ####", "###############", " ############# " },
        new[] { " ######        ", " ########  ##  ", "############## ", "###############",
                "###############", "####### #######", "  #####  ##### ", "         ##### " },
        new[] { "   #########   ", "  ###########  ", " ############# ", "###############",
                "#######x#######", "###############", " ############# ", "  ###########  ",
                "   #######     " },
        new[] { "  ###########  ", "###############", "###############", "###############",
                "###############", " ############# " }
    };

    private static readonly int[] ConnectionColumns = { 4, 10, 4, 10, 4 };
    private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

    private readonly struct Landing
    {
        public readonly int Column;
        public readonly float Edge;
        public readonly float Height;

        public Landing(int column, float edge, float height)
        {
            Column = column;
            Edge = edge;
            Height = height;
        }
    }

    [MenuItem("BelowTheFlame/Underground/Generate B1–B6")]
    private static void GenerateFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        if (File.Exists(Output) && !EditorUtility.DisplayDialog("Rebuild B1–B6",
                "Replace the generated scene, including manual edits in that scene?", "Rebuild", "Cancel"))
            return;
        Build();
    }

    public static void Build()
    {
        Directory.CreateDirectory(Logs);
        var scene = File.Exists(Logs + "/Base.unity")
            ? OpenReviewCopy()
            : EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var root = Group(null, "UNDERGROUND");
        var connections = Group(root, "FLOOR_CONNECTIONS");
        var stone = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/_Project/Art/Materials/Props/M_Prop_StoneWarmDark.mat");
        var tiles = new[] { "01_Plain", "02_SmallRune", "03_LargeRune", "04_ConnectionRune" }
            .Select(name => Model(Town + "Floor/Models/Floor_Tile_" + name + ".fbx")).ToArray();
        var stair = Model(Town + "Stairs/Models/Stairs.fbx");
        var piers = Model(Arch + "Pier.fbx");
        var voussoirs = Model(Arch + "Voussoir.fbx");
        var keystone = Model(Arch + "Keystone.fbx");

        var route = new List<Vector3>();
        var flights = new List<Landing>();
        var results = new List<string>();
        var firstRow = 0f;
        for (var i = 0; i < Plans.Length; i++)
        {
            var y = -i * FlightHeight;
            var plan = Plans[i];
            var incoming = i == 0 ? 7 : ConnectionColumns[i - 1];
            var outgoing = i == Plans.Length - 1 ? 7 : ConnectionColumns[i];
            var floor = Group(root, FloorNames[i]);
            floor.position = new Vector3(0, y, firstRow);

            var cells = new Dictionary<Vector2Int, char>();
            for (var z = 0; z < plan.Length; z++)
            for (var x = 0; x < plan[z].Length; x++)
                if (plan[z][x] != ' ')
                    cells.Add(new Vector2Int(x, z), plan[z][x]);

            var entryCell = new Vector2Int(incoming, 0);
            var exitCell = new Vector2Int(outgoing, plan.Length - 1);
            var walkable = new HashSet<Vector2Int>(cells.Keys);
            if (i == Plans.Length - 1)
                foreach (var pierColumn in new[] { 3, 7, 11 })
                    walkable.Remove(new Vector2Int(pierColumn, 3));
            route.AddRange(WalkPath(walkable, entryCell, exitCell).Select(
                cell => new Vector3(cell.x - 7, y, firstRow + cell.y)));
            var floorTiles = Group(floor, "Floor");
            var edges = Group(floor, "Walls");
            foreach (var cell in cells)
            {
                var x = cell.Key.x;
                var z = cell.Key.y;
                var port = (z == 0 && IsLanding(x, incoming)) ||
                    (z == plan.Length - 1 && IsLanding(x, outgoing));
                var variant = port ? 3 : cell.Value == 'x' ? (x == 6 || i == 4 ? 2 : 1) : 0;
                Tile(tiles[variant], floorTiles, new Vector3(x - 7, -0.2f, z));
                foreach (var direction in Directions)
                {
                    if (cells.ContainsKey(cell.Key + direction) ||
                        (z == 0 && direction == Vector2Int.down && IsLanding(x, incoming)) ||
                        (z == plan.Length - 1 && direction == Vector2Int.up && IsLanding(x, outgoing)))
                        continue;
                    var center = new Vector3(x - 7 + direction.x * 0.46f, 0.43f, z + direction.y * 0.46f);
                    var size = direction.x == 0 ? new Vector3(1, 0.86f, 0.08f) : new Vector3(0.08f, 0.86f, 1);
                    Block(edges, "Stone parapet", center, size, stone);
                }
            }

            var exit = new Landing(outgoing, firstRow + plan.Length - 0.5f, y);
            if (i < Plans.Length - 1)
            {
                Flight(stair, connections, $"B{i + 1}_to_B{i + 2}", exit);
                flights.Add(exit);
            }

            var count = cells.Count;
            if (i == 0 || i == Plans.Length - 1)
            {
                var annex = Group(floor, "Internal_Stairs");
                var entry = i == 0
                    ? new Landing(incoming, firstRow - 0.5f - FlightLength, y + FlightHeight)
                    : exit;
                Flight(stair, annex, "Landing staircase", entry);
                flights.Add(entry);
                var start = i == 0 ? entry.Edge - 1.5f : entry.Edge + FlightLength + 0.5f;
                var height = i == 0 ? y + FlightHeight : y - FlightHeight;
                var terminal = Group(floorTiles, "Terminal landing");
                for (var row = 0; row < 2; row++)
                for (var x = -1; x <= 1; x++)
                    Tile(tiles[row == 0 ? 3 : 0], terminal,
                        new Vector3(x, height - y - 0.2f, start + row - firstRow));
                for (var side = -1; side <= 1; side += 2)
                    Block(edges, "Landing parapet", new Vector3(side * 1.46f, height - y + 0.43f,
                        start + 0.5f - firstRow), new Vector3(0.08f, 0.86f, 2), stone);
                count += 6;
            }
            if (i == Plans.Length - 1)
            {
                var architecture = Group(floor, "Architecture");
                DoubleArch(architecture, piers, voussoirs, keystone);
            }

            results.Add($"{FloorNames[i]}\t{count}\t{y:F3} m");
            firstRow = exit.Edge + FlightLength + 0.5f;
        }

        connections.SetAsLastSibling();
        var camera = Object.FindFirstObjectByType<Camera>();
        if (camera == null)
            camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
        camera.gameObject.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.10f, 0.13f, 0.17f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.49f, 0.47f);
        var length = firstRow - FlightLength - 0.5f;
        var centerPoint = new Vector3(0, -2, length * 0.50f);
        Frame(camera, centerPoint, new Vector3(0.85f, 0.85f, -0.65f), length * 0.34f);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, Review))
            throw new InvalidOperationException("Could not save the underground review scene.");

        scene = EditorSceneManager.OpenScene(Review);
        Physics.SyncTransforms();
        var checks = Validate(scene, flights, route);
        results.AddRange(checks);
        File.WriteAllLines(Logs + "/results.txt", results);

        camera = Object.FindFirstObjectByType<Camera>();
        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            CaptureViews(camera, centerPoint, length);
        Frame(camera, centerPoint, new Vector3(0.85f, 0.85f, -0.65f), length * 0.34f);

        if (!EditorSceneManager.SaveScene(scene, Output))
            throw new InvalidOperationException("Could not save the final underground scene.");
        AssetDatabase.DeleteAsset(Review);
    }

    private static Scene OpenReviewCopy()
    {
        File.Copy(Logs + "/Base.unity", Review, true);
        AssetDatabase.Refresh();
        return EditorSceneManager.OpenScene(Review);
    }

    private static bool IsLanding(int column, int center) => Mathf.Abs(column - center) <= LandingWidth / 2;

    private static Transform Group(Transform parent, string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    private static GameObject Model(string path)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(path)
            ?? throw new InvalidOperationException("Missing model: " + path);
    }

    private static GameObject Place(GameObject model, Transform parent, string name, Vector3 center,
        Quaternion rotation, Vector3 scale)
    {
        var placement = Group(parent, name);
        placement.SetLocalPositionAndRotation(center, rotation);
        placement.localScale = scale;
        PrefabUtility.InstantiatePrefab(model, placement);
        return placement.gameObject;
    }

    private static void Tile(GameObject model, Transform parent, Vector3 bottom)
    {
        var obj = Place(model, parent, $"Tile {bottom.x:g3}, {bottom.z:g3}", bottom, Quaternion.identity, Vector3.one);
        var collider = obj.AddComponent<BoxCollider>();
        collider.center = Vector3.up * 0.1f;
        collider.size = new Vector3(1, 0.2f, 1);
    }

    private static void Block(Transform parent, string name, Vector3 center, Vector3 size, Material material)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = center;
        obj.transform.localScale = size;
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void Flight(GameObject model, Transform parent, string name, Landing high)
    {
        // The imported stair descends along local +X and has integral side rails.
        // Set rise and run independently to keep the risers below the player's 0.3 m step offset.
        var world = new Vector3(high.Column - 7, high.Height - FlightHeight, high.Edge + FlightLength * 0.5f);
        var obj = Place(model, parent, name, parent.InverseTransformPoint(world),
            Quaternion.Euler(0, -90, 0), new Vector3(FlightLength, 2.5f, 3f / 0.8826f));
        foreach (var filter in obj.GetComponentsInChildren<MeshFilter>())
            if (filter.GetComponent<Collider>() == null)
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
    }

    private static void DoubleArch(Transform parent, GameObject pier, GameObject wedge, GameObject key)
    {
        for (var x = -4; x <= 4; x += 4)
        {
            var obj = Place(pier, parent, "Arch pier", new Vector3(x, 1.44f, 3),
                Quaternion.identity, new Vector3(0.56f, 2.88f, 0.65f));
            obj.AddComponent<BoxCollider>().size = Vector3.one;
        }

        foreach (var x in new[] { -2f, 2f })
        for (var segment = 0; segment <= 8; segment++)
        {
            var angle = segment * 22.5f;
            var radial = Quaternion.Euler(0, 0, angle) * Vector3.right;
            var position = new Vector3(x, 2.82f, 3) + radial * 2f;
            var obj = Place(segment == 4 ? key : wedge, parent, "Arch stone", position,
                Quaternion.Euler(0, 0, angle - 90), new Vector3(0.84f, 0.48f, 0.65f));
            obj.AddComponent<BoxCollider>().size = Vector3.one;
        }
    }

    private static IEnumerable<string> Validate(Scene scene, IEnumerable<Landing> flights, List<Vector3> route)
    {
        var root = scene.GetRootGameObjects().Single(obj => obj.name == "UNDERGROUND");
        var modelCount = root.GetComponentsInChildren<MeshFilter>().Length;
        var missing = root.GetComponentsInChildren<Transform>().Sum(t =>
            GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
        missing += root.GetComponentsInChildren<Renderer>().Sum(r => r.sharedMaterials.Count(m => m == null));
        missing += root.GetComponentsInChildren<MeshFilter>().Count(f => f.sharedMesh == null);
        if (missing != 0 || root.transform.childCount != FloorNames.Length + 1)
            throw new InvalidOperationException($"Scene references or hierarchy are invalid (missing: {missing}).");

        for (var i = 0; i < FloorNames.Length; i++)
        {
            var floor = root.transform.Find(FloorNames[i]).Find("Floor");
            var colliders = floor.GetComponentsInChildren<BoxCollider>();
            var centers = new HashSet<Vector3>();
            foreach (var collider in colliders)
            {
                var center = collider.bounds.center;
                if (!centers.Add(center) || !collider.Raycast(
                    new Ray(center + Vector3.up, Vector3.down), out var hit, 2) ||
                    Mathf.Abs(hit.point.y - collider.bounds.max.y) > 0.001f)
                    throw new InvalidOperationException("Floor tile collision or duplication: " + collider.name);
            }
        }

        var player = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Project/Prefabs/Player/Player_Torch.prefab").GetComponentInChildren<CharacterController>(true);
        var probe = new GameObject("Temporary movement probe", typeof(CharacterController));
        var controller = probe.GetComponent<CharacterController>();
        controller.height = player.height;
        controller.radius = player.radius;
        controller.center = player.center;
        controller.stepOffset = player.stepOffset;
        controller.skinWidth = player.skinWidth;
        controller.slopeLimit = player.slopeLimit;
        controller.minMoveDistance = player.minMoveDistance;
        probe.transform.localScale = Vector3.one * 0.8f;
        var footOffset = 0.8f * (controller.height * 0.5f - controller.center.y);
        var passes = 0;
        var total = 0;
        var routePasses = 0;
        try
        {
            foreach (var flight in flights)
            {
                var x = flight.Column - 7;
                CheckLanding(x, flight.Edge - 0.25f, flight.Height);
                CheckLanding(x, flight.Edge + FlightLength + 0.25f, flight.Height - FlightHeight);
                foreach (var forward in new[] { true, false })
                {
                    total++;
                    var from = flight.Edge + (forward ? -0.72f : FlightLength + 0.72f);
                    var to = flight.Edge + (forward ? FlightLength + 0.72f : -0.72f);
                    var fromY = flight.Height - (forward ? 0 : FlightHeight);
                    var toY = flight.Height - (forward ? FlightHeight : 0);
                    controller.enabled = false;
                    probe.transform.position = new Vector3(x, fromY + footOffset + 0.03f, from);
                    controller.enabled = true;
                    Physics.SyncTransforms();
                    for (var step = 0; step < 125 && Mathf.Abs(probe.transform.position.z - to) > 0.045f; step++)
                    {
                        controller.Move(Vector3.forward * Mathf.Clamp(to - probe.transform.position.z, -0.06f, 0.06f));
                        controller.Move(Vector3.down * 0.045f);
                    }
                    for (var settle = 0; settle < 12; settle++)
                        controller.Move(Vector3.down * 0.04f);
                    var position = probe.transform.position;
                    var foot = position.y - footOffset;
                    if (Mathf.Abs(position.z - to) < 0.07f && Mathf.Abs(foot - toY) < 0.15f)
                        passes++;
                    else
                        Debug.LogWarning($"B1–B6 movement check at z={flight.Edge:F2}, forward={forward}, ended at z={position.z:F2}, foot={foot:F2}");
                }
            }
            if (Traverse(controller, route, footOffset))
                routePasses++;
            route.Reverse();
            if (Traverse(controller, route, footOffset))
                routePasses++;
        }
        finally
        {
            Object.DestroyImmediate(probe);
        }

        return new[]
        {
            $"Mesh objects: {modelCount}; missing references: {missing}",
            $"Flight landing surfaces: {total} checked; CharacterController traversal: {passes}/{total}",
            $"Complete B1–B6 CharacterController routes: {routePasses}/2",
        };
    }

    private static IEnumerable<Vector2Int> WalkPath(HashSet<Vector2Int> walkable, Vector2Int start, Vector2Int end)
    {
        var previous = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var direction in Directions)
            {
                var next = current + direction;
                if (walkable.Contains(next) && previous.TryAdd(next, current))
                    queue.Enqueue(next);
            }
        }

        if (!walkable.Contains(start) || !previous.ContainsKey(end) || previous.Count != walkable.Count)
            throw new InvalidOperationException("The floor plan has inaccessible cells.");
        var path = new List<Vector2Int> { end };
        while (path[path.Count - 1] != start)
            path.Add(previous[path[path.Count - 1]]);
        path.Reverse();
        return path;
    }

    private static bool Traverse(CharacterController controller, List<Vector3> route, float footOffset)
    {
        controller.enabled = false;
        controller.transform.position = route[0] + Vector3.up * (footOffset + 0.03f);
        controller.enabled = true;
        Physics.SyncTransforms();
        foreach (var target in route)
        {
            for (var step = 0; step < 125; step++)
            {
                var delta = target - controller.transform.position;
                delta.y = 0;
                if (delta.sqrMagnitude < 0.0009f)
                    break;
                controller.Move(Vector3.ClampMagnitude(delta, 0.06f) + Vector3.down * 0.04f);
            }
            for (var settle = 0; settle < 8; settle++)
                controller.Move(Vector3.down * 0.04f);
            if (Vector3.Distance(controller.transform.position, target + Vector3.up * footOffset) > 0.15f)
            {
                Debug.LogWarning($"B1–B6 route check stopped at {controller.transform.position:F2}, target {target:F2}");
                return false;
            }
        }
        return true;
    }

    private static void CheckLanding(float x, float z, float y)
    {
        if (!Physics.Raycast(new Vector3(x, y + 0.2f, z), Vector3.down, out var hit, 0.4f) ||
            Mathf.Abs(hit.point.y - y) > 0.025f)
            throw new InvalidOperationException($"Incorrect landing level at z={z:F2}, expected {y:F2} m.");
    }

    private static void Frame(Camera camera, Vector3 center, Vector3 offset, float size)
    {
        camera.orthographic = true;
        camera.orthographicSize = size;
        camera.transform.position = center + offset.normalized * 100;
        camera.transform.rotation = Quaternion.LookRotation(-offset.normalized,
            Mathf.Abs(offset.normalized.y) > 0.999f ? Vector3.forward : Vector3.up);
        camera.farClipPlane = 200;
    }

    private static void CaptureViews(Camera camera, Vector3 center, float length)
    {
        Frame(camera, center, new Vector3(0.85f, 0.85f, -0.65f), length * 0.34f);
        SaveImage(Capture(camera, 1440, 900), "01-overview");
        Frame(camera, center, new Vector3(1, 0, 0), length * 0.27f);
        SaveImage(Capture(camera, 1440, 620), "02-side");
        var root = GameObject.Find("UNDERGROUND").transform;
        const int width = 480;
        const int height = 320;
        var chart = new Texture2D(width * 3, height * 2, TextureFormat.RGB24, false);
        for (var i = 0; i < FloorNames.Length; i++)
        {
            var floor = root.Find(FloorNames[i]);
            foreach (Transform group in root)
                group.gameObject.SetActive(group == floor);
            var colliders = floor.Find("Floor").GetComponentsInChildren<BoxCollider>();
            var bounds = colliders[0].bounds;
            foreach (var collider in colliders)
                bounds.Encapsulate(collider.bounds);
            Frame(camera, bounds.center, Vector3.up, 7.8f);
            var panel = Capture(camera, width, height);
            chart.SetPixels(i % 3 * width, (1 - i / 3) * height, width, height, panel.GetPixels());
            Object.DestroyImmediate(panel);
        }
        foreach (Transform group in root)
            group.gameObject.SetActive(true);
        chart.Apply();
        SaveImage(chart, "03-top-views");
    }

    private static Texture2D Capture(Camera camera, int width, int height)
    {
        var buffer = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture = buffer;
            camera.Render();
            RenderTexture.active = buffer;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            return image;
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(buffer);
        }
    }

    private static void SaveImage(Texture2D image, string name)
    {
        File.WriteAllBytes($"{Logs}/{name}.png", image.EncodeToPNG());
        Object.DestroyImmediate(image);
    }
}
