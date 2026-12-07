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
    private const string StageFloor = "Assets/_Project/Art/Stage2/Floor/";
    private const int TileSeed = 202602;
    private const string Review = "Assets/_Project/Scenes/UndergroundReview.unity";
    private const string Output = "Assets/_Project/Scenes/modeling_underground_B1_B6.unity";
    private const string Logs = "Logs/UndergroundReview";
    private const float FlightLength = 2.8f;
    private const float TileDepth = 0.24f;
    private const float FlightHeight = 0.435f * 2.5f;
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
        var scene = OpenReviewCopy();
        var root = scene.GetRootGameObjects().Single(obj => obj.name == "UNDERGROUND").transform;
        var connections = root.Find("FLOOR_CONNECTIONS");
        var models = new[] { "Plain", "Stone", "Diamond", "MetalTrim" }
            .Select(name => ReadTile(root, name)).ToArray();
        var counts = new int[models.Length];
        var random = new System.Random(TileSeed);
        var lengths = new[] { 24, 27, 27, 26, 29, 24 };
        var route = new List<Vector3>();
        var flights = new List<Landing>();
        var results = new List<string>();
        var firstRow = 0f;
        for (var i = 0; i < Plans.Length; i++)
        {
            var floor = root.Find(FloorNames[i]);
            var oldFloor = floor.Find("Floor");
            var oldPlan = Plans[i];
            var rows = Enumerable.Range(0, lengths[i]).Select(z => oldPlan[z * oldPlan.Length / lengths[i]]).ToArray();
            var y = -i * FlightHeight;
            var incoming = i == 0 ? 7 : ConnectionColumns[i - 1];
            var outgoing = i == Plans.Length - 1 ? 7 : ConnectionColumns[i];
            if (oldFloor.GetChild(0).name.StartsWith("Tile ", StringComparison.Ordinal))
                StretchExistingEdges(floor, oldPlan.Length, rows.Length);
            Object.DestroyImmediate(oldFloor.gameObject);
            floor.position = new Vector3(0, y, firstRow);

            var tiles = Group(floor, "Floor");
            var variants = new Dictionary<Vector2Int, int>();
            for (var z = 0; z < rows.Length; z++)
            for (var x = 0; x < rows[z].Length; x++)
            {
                if (rows[z][x] == ' ')
                    continue;
                var cell = new Vector2Int(x, z);
                var variant = ChooseTile(variants, cell, random, models.Length);
                variants.Add(cell, variant);
                counts[variant]++;
                Tile(models[variant], tiles, new Vector3(x - 7, 0, z));
            }

            var walkable = new HashSet<Vector2Int>(variants.Keys);
            var architecture = floor.Find("Architecture");
            if (architecture != null)
                foreach (Transform part in architecture)
                    if (part.name == "Arch pier")
                        walkable.Remove(new Vector2Int(Mathf.RoundToInt(part.localPosition.x) + 7,
                            Mathf.RoundToInt(part.localPosition.z + architecture.localPosition.z)));
            route.AddRange(WalkPath(walkable, new Vector2Int(incoming, 0), new Vector2Int(outgoing, rows.Length - 1))
                .Select(cell => new Vector3(cell.x - 7, y, firstRow + cell.y)));

            var exit = new Landing(outgoing, firstRow + rows.Length - 0.5f, y);
            if (i < Plans.Length - 1)
            {
                MoveFlight(connections.Find($"B{i + 1}_to_B{i + 2}"), exit);
                flights.Add(exit);
            }

            var count = variants.Count;
            if (i == 0 || i == Plans.Length - 1)
            {
                var entry = i == 0
                    ? new Landing(incoming, firstRow - 0.5f - FlightLength, y + FlightHeight)
                    : exit;
                MoveFlight(floor.Find("Internal_Stairs/Landing staircase"), entry);
                flights.Add(entry);
                var start = i == 0 ? entry.Edge - 1.5f : entry.Edge + FlightLength + 0.5f;
                var height = i == 0 ? y + FlightHeight : y - FlightHeight;
                var terminal = Group(tiles, "Terminal landing");
                var variantsAtLanding = new Dictionary<Vector2Int, int>();
                for (var row = 0; row < 2; row++)
                for (var x = -1; x <= 1; x++)
                {
                    var cell = new Vector2Int(x, row);
                    var variant = ChooseTile(variantsAtLanding, cell, random, models.Length);
                    variantsAtLanding.Add(cell, variant);
                    counts[variant]++;
                    Tile(models[variant], terminal, new Vector3(x, height - y, start + row - firstRow));
                }
                foreach (Transform wall in floor.Find("Walls"))
                    if (wall.name == "Landing parapet")
                    {
                        var position = wall.localPosition;
                        position.z = start + 0.5f - firstRow;
                        wall.localPosition = position;
                    }
                if (i == 0)
                    route.Insert(0, new Vector3(0, height, start + 1));
                else
                    route.Add(new Vector3(0, height, start));
                count += 6;
            }

            var width = variants.Keys.Max(cell => cell.x) - variants.Keys.Min(cell => cell.x) + 1;
            var depth = rows.Length + (i == 0 || i == Plans.Length - 1 ? FlightLength + 2 : 0);
            results.Add($"{FloorNames[i]}: {width} x {depth:F1} m, 1:{depth / width:F2}, {count} tiles");
            firstRow = exit.Edge + FlightLength + 0.5f;
        }

        var length = firstRow - FlightLength;
        Physics.SyncTransforms();
        var allTiles = root.GetComponentsInChildren<BoxCollider>().Where(c => c.name.StartsWith("Stage2 Tile ", StringComparison.Ordinal)).ToArray();
        var map = allTiles[0].bounds;
        foreach (var tile in allTiles)
            map.Encapsulate(tile.bounds);
        results.Add($"Overall: {map.size.x:F1} x {map.size.z:F1} m, 1:{map.size.z / map.size.x:F2}; {counts.Sum()} tiles");
        for (var i = 0; i < models.Length; i++)
            results.Add($"{models[i].Prefab.name}: {counts[i]} tiles; {models[i].MaterialReport}");
        var camera = Object.FindFirstObjectByType<Camera>();
        var centerPoint = new Vector3(0, -2, length * 0.50f);
        Frame(camera, centerPoint, new Vector3(0.85f, 0.85f, -0.65f), length * 0.32f);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the underground review scene.");

        scene = EditorSceneManager.OpenScene(Review);
        Physics.SyncTransforms();
        var checks = Validate(scene, flights, route);
        results.AddRange(checks);
        File.WriteAllLines(Logs + "/stage2-floor-results.txt", results);

        camera = Object.FindFirstObjectByType<Camera>();
        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            CaptureViews(camera, centerPoint, length);
        Frame(camera, centerPoint, new Vector3(0.85f, 0.85f, -0.65f), length * 0.32f);

        if (!EditorSceneManager.SaveScene(scene, Output))
            throw new InvalidOperationException("Could not save the final underground scene.");
        AssetDatabase.DeleteAsset(Review);
    }

    private static Scene OpenReviewCopy()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Review) != null)
            throw new InvalidOperationException("A previous underground review scene still exists: " + Review);
        if (!AssetDatabase.CopyAsset(Output, Review))
            throw new InvalidOperationException("Could not duplicate the existing underground scene.");
        return EditorSceneManager.OpenScene(Review);
    }

    private static float MapRow(float z, int oldLength, int newLength)
    {
        var source = (z + 0.5f) * newLength / oldLength;
        return Mathf.Ceil(source - 0.0001f) - 0.5f;
    }

    private static void StretchExistingEdges(Transform floor, int oldLength, int newLength)
    {
        foreach (Transform wall in floor.Find("Walls"))
        {
            if (wall.name != "Stone parapet")
                continue;
            var position = wall.localPosition;
            var scale = wall.localScale;
            var row = Mathf.Round(position.z);
            if (scale.z > 0.5f)
            {
                var near = MapRow(row - 0.5f, oldLength, newLength);
                var far = MapRow(row + 0.5f, oldLength, newLength);
                position.z = (near + far) * 0.5f;
                scale.z = far - near;
            }
            else
            {
                var side = Mathf.Sign(position.z - row);
                position.z = MapRow(row + side * 0.5f, oldLength, newLength) - side * scale.z * 0.5f;
            }
            wall.localPosition = position;
            wall.localScale = scale;
        }
        var architecture = floor.Find("Architecture");
        if (architecture != null)
            architecture.localPosition += Vector3.forward * (Mathf.Floor(newLength * 0.5f) - 3);
    }

    private static int ChooseTile(Dictionary<Vector2Int, int> variants, Vector2Int cell,
        System.Random random, int modelCount)
    {
        var left = variants.TryGetValue(cell + Vector2Int.left, out var a) ? a : -1;
        var previous = variants.TryGetValue(cell + Vector2Int.down, out var b) ? b : -1;
        var choice = random.Next(modelCount - (left < 0 ? 0 : 1) - (previous < 0 || previous == left ? 0 : 1));
        for (var variant = 0; variant < modelCount; variant++)
            if (variant != left && variant != previous && choice-- == 0)
                return variant;
        throw new InvalidOperationException("No floor variant was available.");
    }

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

    private sealed class FloorModel
    {
        public GameObject Prefab;
        public Bounds Bounds;
        public string MaterialReport;
    }

    private static FloorModel ReadTile(Transform root, string name)
    {
        var prefab = Model(StageFloor + "Floor_" + name + ".fbx");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
        try
        {
            var renderers = instance.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            var report = string.Join(", ", renderers.SelectMany(r => r.sharedMaterials).Distinct()
                .Select(mat => $"{mat.name}, texture: {AssetDatabase.GetAssetPath(mat.mainTexture)}"));
            return new FloorModel { Prefab = prefab, Bounds = bounds, MaterialReport = report };
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    private static void Tile(FloorModel model, Transform parent, Vector3 surface)
    {
        var tile = Group(parent, $"Stage2 Tile {surface.x:g3}, {surface.z:g3}");
        tile.localPosition = surface;
        var mount = Group(tile, "Model");
        var mesh = model.Bounds;
        mount.localScale = new Vector3(1 / mesh.size.x, TileDepth / mesh.size.y, 1 / mesh.size.z);
        mount.localPosition = -Vector3.Scale(new Vector3(mesh.center.x, mesh.max.y, mesh.center.z), mount.localScale);
        PrefabUtility.InstantiatePrefab(model.Prefab, mount);
        var collider = tile.gameObject.AddComponent<BoxCollider>();
        collider.center = Vector3.down * (TileDepth * 0.5f);
        collider.size = new Vector3(1, TileDepth, 1);
    }

    private static void MoveFlight(Transform flight, Landing high)
    {
        flight.position = new Vector3(high.Column - 7, high.Height - FlightHeight, high.Edge + FlightLength * 0.5f);
        var scale = flight.localScale;
        scale.x = FlightLength;
        flight.localScale = scale;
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

        if (passes != total || routePasses != 2)
            throw new InvalidOperationException($"Underground traversal failed: {passes}/{total} stair directions, {routePasses}/2 routes.");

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
        camera.transform.position = center + offset.normalized * 150;
        camera.transform.rotation = Quaternion.LookRotation(-offset.normalized,
            Mathf.Abs(offset.normalized.y) > 0.999f ? Vector3.forward : Vector3.up);
        camera.farClipPlane = 350;
    }

    private static void CaptureViews(Camera camera, Vector3 center, float length)
    {
        Frame(camera, center, new Vector3(0.85f, 0.85f, -0.65f), length * 0.34f);
        SaveImage(Capture(camera, 1440, 900), "01-overview");
        Frame(camera, center, new Vector3(1, 0, 0), length * 0.24f);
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
            Frame(camera, bounds.center, Vector3.up, bounds.extents.z + 0.8f);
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
