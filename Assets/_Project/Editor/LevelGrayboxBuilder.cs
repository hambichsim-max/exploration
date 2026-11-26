using System.Collections.Generic;
using BelowTheFlame.Core;
using BelowTheFlame.Enemy;
using BelowTheFlame.Fire;
using BelowTheFlame.Puzzle;
using BelowTheFlame.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace BelowTheFlame.EditorTools
{
    /// <summary>
    /// D9 (T25·T26): 4구역 그레이박스 레벨을 지금 열린 씬에 만든다.
    /// 씬에 Player·카메라·GameManager가 이미 있어야 한다 (Main.unity).
    /// 기존 "Level" 오브젝트는 지우고 다시 만든다. 배치 수치는 Docs/GDD.md 레벨 표 기준 초안.
    ///
    /// 진행 방향은 +Z. 구역: 입구 → 석재 보관실 → 봉인의 회랑 → 최종 제단.
    /// NavMesh는 Level/Geometry(바닥·벽)만 베이크하고, 문·블록·화로·석판은 NavMeshObstacle(Carve)로 처리한다.
    /// </summary>
    public static class LevelGrayboxBuilder
    {
        private const string NavMeshPath = "Assets/_Project/Scenes/Main_NavMesh.asset";
        private const float WallH = 4f, WallT = 0.6f, DoorW = 3f;

        private static int obstacleLayer, enemyLayer, interactableLayer;
        private static Transform geometry, gameplay;
        private static Dictionary<string, Material> mats;

        [MenuItem("BelowTheFlame/Build Graybox Level")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.LogError("플레이 모드에서는 레벨을 만들 수 없습니다."); return; }
            var gm = Object.FindFirstObjectByType<GameManager>();
            var player = GameObject.FindWithTag("Player");
            if (gm == null || player == null) { Debug.LogError("씬에 GameManager와 Player가 있어야 합니다."); return; }

            obstacleLayer = LayerMask.NameToLayer("Obstacle");
            enemyLayer = LayerMask.NameToLayer("Enemy");
            interactableLayer = LayerMask.NameToLayer("Interactable");
            LoadMaterials();

            var old = GameObject.Find("Level");
            if (old != null) Object.DestroyImmediate(old);
            var level = new GameObject("Level");
            geometry = new GameObject("Geometry").transform; geometry.SetParent(level.transform);
            gameplay = new GameObject("Gameplay").transform; gameplay.SetParent(level.transform);

            BuildZone1Entrance(out var spawn);
            BuildZone2Storage();
            BuildZone3Corridor();
            BuildZone4Altar(gm);
            CharacterModelBuilder.ApplyEnemies();   // 새로 만든 몬스터 캡슐에 모델 붙이기

            // 플레이어를 시작 재점화 지점에 세운다
            player.transform.SetPositionAndRotation(spawn.position, Quaternion.identity);
            var camTarget = player.transform.Find("CameraTarget");
            if (camTarget != null) camTarget.rotation = Quaternion.identity;

            BakeNavMesh();
            StoryBuilder.WireLevel();   // 스토리 UI가 있으면 회상·엔딩을 다시 연결
            EditorSceneManager.MarkSceneDirty(level.scene);
            Debug.Log("그레이박스 레벨 생성 완료");
        }

        // ---------------------------------------------------------------- 구역

        // 입구 (z 0~28): 시작 재점화 지점, 보급품, 화로 하나로 여는 튜토리얼 문
        private static void BuildZone1Entrance(out Transform spawn)
        {
            var z = Zone("Zone1_Entrance");
            Room(z, "Room", -8f, 8f, 0f, 28f, southOpen: false, northOpen: true);
            spawn = Checkpoint(z, "Checkpoint_Start", new Vector3(0f, 0f, 3f), "입구");
            Fuel(z, new Vector3(5f, 0f, 14f));

            var puzzle = Puzzle(z, "Puzzle_Tutorial", "zone1_brazier", "");
            var b = Brazier(z, "Brazier_Tutorial", new Vector3(0f, 0f, 22f), puzzle);
            SetParts(puzzle, b);
            Wire(puzzle, Door(z, "Door_1", new Vector3(0f, 0f, 28f)).Open);

            Corridor(z, "Corridor_1", 28f, 36f);
        }

        // 석재 보관실 (z 36~66): 압력판 2 + 블록 2 → 문, 그림자 수호자
        private static void BuildZone2Storage()
        {
            var z = Zone("Zone2_Storage");
            Room(z, "Room", -12f, 12f, 36f, 66f, southOpen: true, northOpen: true);
            Checkpoint(z, "Checkpoint_Storage", new Vector3(0f, 0f, 39f), "석재 보관실");
            Fuel(z, new Vector3(10f, 0f, 40f));
            Fuel(z, new Vector3(-10f, 0f, 63f));

            var puzzle = Puzzle(z, "Puzzle_Plates", "zone2_plates", "압력판");
            var blockA = Block(z, "Block_A", new Vector3(-6f, 0f, 50f));
            var blockB = Block(z, "Block_B", new Vector3(6f, 0f, 50f));
            var plateA = Plate(z, "Plate_A", new Vector3(-6f, 0f, 60f), puzzle, blockA);
            var plateB = Plate(z, "Plate_B", new Vector3(6f, 0f, 60f), puzzle, blockB);
            SetParts(puzzle, plateA, plateB);
            Wire(puzzle, Door(z, "Door_2", new Vector3(0f, 0f, 66f)).Open);

            Enemy(z, "ShadowGuardian", "Assets/_Project/Data/ShadowGuardian.asset", "M_Dev_Enemy",
                new Vector3(-9f, 0f, 45f), new Vector3(9f, 0f, 45f), new Vector3(9f, 0f, 56f), new Vector3(-9f, 0f, 56f));

            Corridor(z, "Corridor_2", 66f, 74f);
        }

        // 봉인의 회랑 (z 74~124): 함정 통로 → 석판 3 → 중간 문 → 화로 3(순서) → 출구 문, 불꽃 추적자
        private static void BuildZone3Corridor()
        {
            var z = Zone("Zone3_Corridor");
            Room(z, "Room", -6f, 6f, 74f, 124f, southOpen: true, northOpen: true);
            Checkpoint(z, "Checkpoint_Corridor", new Vector3(0f, 0f, 77f), "봉인의 회랑");

            // 함정 통로: z 80~100을 폭 4m(x -2~2)로 좁힌다
            Box(geometry, "Lane_WallL", new Vector3(-4f, WallH / 2f, 90f), new Vector3(4f, WallH, 20f), obstacleLayer, null);
            Box(geometry, "Lane_WallR", new Vector3(4f, WallH / 2f, 90f), new Vector3(4f, WallH, 20f), obstacleLayer, null);
            Spike(z, "Spike_1", new Vector3(0f, 0f, 84f), 4f, 2f);
            Spike(z, "Spike_2", new Vector3(0f, 0f, 89f), 4f, 2f);
            Pendulum(z, "Pendulum_1", new Vector3(0f, 0f, 94f), 0f);
            Pendulum(z, "Pendulum_2", new Vector3(0f, 0f, 97.5f), 1.5f);

            // 석판 3개 (서쪽 벽, 동쪽을 봄) → 중간 문
            Fuel(z, new Vector3(5f, 0f, 102f));
            var stones = Puzzle(z, "Puzzle_Stones", "zone3_stones", "석판");
            var s1 = Stone(z, "Stone_1", new Vector3(-5f, 1.5f, 104f), -90f, stones, 0, 2);
            var s2 = Stone(z, "Stone_2", new Vector3(-5f, 1.5f, 107.5f), -90f, stones, 1, 2);
            var s3 = Stone(z, "Stone_3", new Vector3(-5f, 1.5f, 111f), -90f, stones, 3, 0);
            SetParts(stones, s1, s2, s3);
            Box(geometry, "MidWall_L", new Vector3(-3.75f, WallH / 2f, 114f), new Vector3(4.5f, WallH, WallT), obstacleLayer, null);
            Box(geometry, "MidWall_R", new Vector3(3.75f, WallH / 2f, 114f), new Vector3(4.5f, WallH, WallT), obstacleLayer, null);
            Wire(stones, Door(z, "Door_3a", new Vector3(0f, 0f, 114f)).Open);

            // 재앙 4컷 벽화 (동쪽 벽, 서쪽을 봄). 강불을 비추면 발광 (T44)
            string[] murals = { "S2_1_left_with_fire", "S2_2_fading_fire", "S2_3_dead_brazier", "S2_4_frozen_time" };
            for (int i = 0; i < murals.Length; i++)
                Mural(z, "Mural_" + (i + 1), murals[i], new Vector3(5.98f, 2f, 102.5f + i * 3.2f), 90f);

            Enemy(z, "FlameStalker", "Assets/_Project/Data/FlameStalker.asset", "M_Dev_Stalker",
                new Vector3(-3f, 0f, 102f), new Vector3(3f, 0f, 102f), new Vector3(3f, 0f, 112f), new Vector3(-3f, 0f, 112f));

            // 화로 3개 순서 퍼즐 (정답 B2 → B1 → B3) + 근처 재점화 지점 → 출구 문
            Checkpoint(z, "Checkpoint_Braziers", new Vector3(0f, 0f, 116.5f), "봉인의 회랑 · 화로");
            Fuel(z, new Vector3(-5f, 0f, 117f));
            var braziers = Puzzle(z, "Puzzle_Braziers", "zone3_braziers", "화로");
            var b1 = Brazier(z, "Brazier_B1", new Vector3(-4f, 0f, 121f), braziers);
            var b2 = Brazier(z, "Brazier_B2", new Vector3(0f, 0f, 121f), braziers);
            var b3 = Brazier(z, "Brazier_B3", new Vector3(4f, 0f, 121f), braziers);
            SetParts(braziers, b1, b2, b3);
            SetBrazierOrder(braziers, b2, b1, b3);
            Wire(braziers, Door(z, "Door_3b", new Vector3(0f, 0f, 124f)).Open);

            Corridor(z, "Corridor_3", 124f, 132f);
        }

        // 최종 제단 (z 132~158): 압력판 + 석판 + 화로 조합 → 첫 불씨 복원(클리어)
        private static void BuildZone4Altar(GameManager gm)
        {
            var z = Zone("Zone4_Altar");
            Room(z, "Room", -10f, 10f, 132f, 158f, southOpen: true, northOpen: false);
            Checkpoint(z, "Checkpoint_Altar", new Vector3(0f, 0f, 135f), "최종 제단");
            Fuel(z, new Vector3(8f, 0f, 137f));

            var puzzle = Puzzle(z, "Puzzle_FinalAltar", "zone4_altar", "제단");
            var block = Block(z, "Block_Altar", new Vector3(-6f, 0f, 142f));
            var plate = Plate(z, "Plate_Altar", new Vector3(-6f, 0f, 150f), puzzle, block);
            var stone = Stone(z, "Stone_Altar", new Vector3(9f, 1.5f, 146f), 90f, puzzle, 1, 3);
            var brazier = Brazier(z, "Brazier_Altar", new Vector3(0f, 0f, 150f), puzzle);
            SetParts(puzzle, plate, stone, brazier);

            // 제단: 풀리면 큰 불이 켜지고 게임 클리어
            var altar = Box(geometry, "Altar", new Vector3(0f, 0.6f, 155f), new Vector3(3f, 1.2f, 2f), obstacleLayer, Mat("M_Dev_Brazier"));
            var firstFlame = new GameObject("FirstFlame");
            firstFlame.transform.SetParent(z, false);
            firstFlame.transform.position = new Vector3(0f, 2.2f, 155f);
            var l = firstFlame.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.65f, 0.3f); l.range = 25f; l.intensity = 12f;
            AddFlameParticles(firstFlame.transform, 4f);
            firstFlame.SetActive(false);
            Wire(puzzle, firstFlame.SetActive, true);
            Wire(puzzle, gm.ClearGame);
        }

        // ---------------------------------------------------------------- 지형

        private static Transform Zone(string name)
        {
            var z = new GameObject(name).transform;
            z.SetParent(gameplay);
            return z;
        }

        /// <summary>바닥 + 벽 4면. 남·북 벽은 열려 있으면 가운데 폭 3m 문 자리를 남긴다.</summary>
        private static void Room(Transform zone, string name, float x0, float x1, float z0, float z1, bool southOpen, bool northOpen)
        {
            string n = zone.name + "_" + name;
            float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f, w = x1 - x0, d = z1 - z0;
            Box(geometry, n + "_Floor", new Vector3(cx, -0.5f, cz), new Vector3(w + WallT * 2f, 1f, d + WallT), 0, null);
            Box(geometry, n + "_WallW", new Vector3(x0 - WallT / 2f, WallH / 2f, cz), new Vector3(WallT, WallH, d + WallT), obstacleLayer, null);
            Box(geometry, n + "_WallE", new Vector3(x1 + WallT / 2f, WallH / 2f, cz), new Vector3(WallT, WallH, d + WallT), obstacleLayer, null);
            EndWall(n + "_WallS", x0, x1, z0, southOpen);
            EndWall(n + "_WallN", x0, x1, z1, northOpen);
        }

        private static void EndWall(string name, float x0, float x1, float z, bool open)
        {
            if (!open)
            {
                Box(geometry, name, new Vector3((x0 + x1) / 2f, WallH / 2f, z), new Vector3(x1 - x0, WallH, WallT), obstacleLayer, null);
                return;
            }
            float half = DoorW / 2f;
            float lw = -half - x0, rw = x1 - half;
            Box(geometry, name + "_L", new Vector3(x0 + lw / 2f, WallH / 2f, z), new Vector3(lw, WallH, WallT), obstacleLayer, null);
            Box(geometry, name + "_R", new Vector3(half + rw / 2f, WallH / 2f, z), new Vector3(rw, WallH, WallT), obstacleLayer, null);
        }

        /// <summary>구역 사이 폭 3m 통로.</summary>
        private static void Corridor(Transform zone, string name, float z0, float z1)
        {
            string n = zone.name + "_" + name;
            float cz = (z0 + z1) / 2f, d = z1 - z0, half = DoorW / 2f;
            Box(geometry, n + "_Floor", new Vector3(0f, -0.5f, cz), new Vector3(DoorW + WallT * 2f, 1f, d), 0, null);
            Box(geometry, n + "_WallW", new Vector3(-half - WallT / 2f, WallH / 2f, cz), new Vector3(WallT, WallH, d), obstacleLayer, null);
            Box(geometry, n + "_WallE", new Vector3(half + WallT / 2f, WallH / 2f, cz), new Vector3(WallT, WallH, d), obstacleLayer, null);
        }

        private static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, int layer, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name; g.layer = layer; g.isStatic = parent == geometry;
            g.transform.SetParent(parent, false);
            g.transform.position = center; g.transform.localScale = size;
            if (mat != null) g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        // ---------------------------------------------------------------- 게임플레이 오브젝트

        private static Transform Checkpoint(Transform zone, string name, Vector3 pos, string zoneName)
        {
            var cp = new GameObject(name); cp.transform.SetParent(zone, false); cp.transform.position = pos;
            var trig = cp.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.center = new Vector3(0f, 1f, 0f); trig.size = new Vector3(4f, 2f, 3f);
            var brazier = Box(cp.transform, "Brazier", pos + new Vector3(2.6f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.9f), obstacleLayer, Mat("M_Dev_Brazier"));
            AddCarve(brazier);
            var lit = new GameObject("LitVisual"); lit.transform.SetParent(cp.transform, false); lit.transform.position = pos + new Vector3(2.6f, 1.3f, 0f);
            var l = lit.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.25f); l.range = 7f; l.intensity = 5f;
            AddFlameParticles(lit.transform, 2.5f);
            var spawn = new GameObject("SpawnPoint"); spawn.transform.SetParent(cp.transform, false); spawn.transform.position = pos + new Vector3(0f, 1.08f, 0f);
            var c = cp.AddComponent<Checkpoint>();
            Set(c, "spawnPoint", spawn.transform);
            Set(c, "zoneName", zoneName);
            Set(c, "litVisual", lit);
            return spawn.transform;
        }

        private static void Fuel(Transform zone, Vector3 pos)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = "FuelPickup"; Object.DestroyImmediate(g.GetComponent<CapsuleCollider>());
            g.transform.SetParent(zone, false);
            g.transform.position = pos + new Vector3(0f, 0.4f, 0f); g.transform.localScale = new Vector3(0.35f, 0.25f, 0.35f);
            g.GetComponent<Renderer>().sharedMaterial = Mat("M_Dev_Fuel");
            var sc = g.AddComponent<SphereCollider>(); sc.isTrigger = true; sc.radius = 1.6f;
            g.AddComponent<FuelPickup>();
        }

        private static PuzzleController Puzzle(Transform zone, string name, string id, string label)
        {
            var g = new GameObject(name); g.transform.SetParent(zone, false);
            var p = g.AddComponent<PuzzleController>();
            Set(p, "puzzleId", id);
            Set(p, "progressLabel", label);
            return p;
        }

        private static void SetParts(PuzzleController p, params MonoBehaviour[] parts)
        {
            var so = new SerializedObject(p);
            var arr = so.FindProperty("parts"); arr.arraySize = parts.Length;
            for (int i = 0; i < parts.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBrazierOrder(PuzzleController p, params Brazier[] order)
        {
            var so = new SerializedObject(p);
            var arr = so.FindProperty("brazierOrder"); arr.arraySize = order.Length;
            for (int i = 0; i < order.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = order[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static UnityEvent OnSolved(PuzzleController p)
        {
            var f = typeof(PuzzleController).GetField("onSolved", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var e = (UnityEvent)f.GetValue(p);
            if (e == null) { e = new UnityEvent(); f.SetValue(p, e); }
            return e;
        }

        private static void Wire(PuzzleController p, UnityAction action)
        {
            UnityEventTools.AddPersistentListener(OnSolved(p), action);
            EditorUtility.SetDirty(p);
        }

        private static void Wire(PuzzleController p, UnityAction<bool> action, bool arg)
        {
            UnityEventTools.AddBoolPersistentListener(OnSolved(p), action, arg);
            EditorUtility.SetDirty(p);
        }

        private static Door Door(Transform zone, string name, Vector3 pos)
        {
            var d = new GameObject(name); d.transform.SetParent(zone, false); d.transform.position = pos;
            var panel = Box(d.transform, "Panel", pos + new Vector3(0f, 1.75f, 0f), new Vector3(DoorW, 3.5f, 0.4f), obstacleLayer, Mat("M_Dev_Door"));
            AddCarve(panel);
            var door = d.AddComponent<Door>();
            Set(door, "panel", panel.transform);
            Set(door, "blocker", panel.GetComponent<BoxCollider>());
            Set(door, "openOffset", new Vector3(0f, -3.6f, 0f));  // 바닥 아래로 완전히
            return door;
        }

        private static PushableBlock Block(Transform zone, string name, Vector3 pos)
        {
            var g = Box(zone, name, pos + new Vector3(0f, 0.6f, 0f), Vector3.one * 1.2f, interactableLayer, Mat("M_Dev_Block"));
            var rb = g.AddComponent<Rigidbody>(); rb.mass = 20f;
            var obs = AddCarve(g); obs.carveOnlyStationary = true;
            return g.AddComponent<PushableBlock>();
        }

        private static PressurePlate Plate(Transform zone, string name, Vector3 pos, PuzzleController puzzle, PushableBlock block)
        {
            var g = new GameObject(name); g.transform.SetParent(zone, false); g.transform.position = pos;
            var vis = Box(g.transform, "Visual", pos + new Vector3(0f, 0.03f, 0f), new Vector3(1.4f, 0.06f, 1.4f), 0, Mat("M_Dev_Plate"));
            Object.DestroyImmediate(vis.GetComponent<BoxCollider>());
            var col = g.AddComponent<BoxCollider>(); col.isTrigger = true; col.center = new Vector3(0f, 0.4f, 0f); col.size = new Vector3(1.2f, 0.8f, 1.2f);
            var pp = g.AddComponent<PressurePlate>();
            Set(pp, "puzzle", puzzle);
            Set(pp, "plateVisual", vis.transform);
            var so = new SerializedObject(pp);
            var arr = so.FindProperty("blocksToReset"); arr.arraySize = 1; arr.GetArrayElementAtIndex(0).objectReferenceValue = block;
            so.ApplyModifiedPropertiesWithoutUndo();
            return pp;
        }

        /// <summary>석판. yaw는 앞면 방향 (-90 = 동쪽을 봄, 90 = 서쪽을 봄).</summary>
        private static RotatingStone Stone(Transform zone, string name, Vector3 pos, float yaw, PuzzleController puzzle, int start, int target)
        {
            var s = new GameObject(name); s.transform.SetParent(zone, false);
            s.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var rotor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rotor.name = "Rotor"; rotor.layer = interactableLayer;
            rotor.transform.SetParent(s.transform, false); rotor.transform.localScale = new Vector3(1.4f, 1.4f, 0.25f);
            rotor.GetComponent<Renderer>().sharedMaterial = Mat("M_Dev_Stone");
            AddCarve(rotor);
            var glyph = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glyph.name = "Glyph"; Object.DestroyImmediate(glyph.GetComponent<BoxCollider>());
            glyph.transform.SetParent(rotor.transform, false);
            glyph.transform.localPosition = new Vector3(0f, 0.25f, -0.55f); glyph.transform.localScale = new Vector3(0.12f, 0.45f, 0.1f);
            glyph.GetComponent<Renderer>().sharedMaterial = Mat("M_Dev_Glyph");
            var rs = s.AddComponent<RotatingStone>();
            Set(rs, "puzzle", puzzle);
            Set(rs, "rotor", rotor.transform);
            Set(rs, "startState", start);
            Set(rs, "targetState", target);
            Set(rs, "glyphRenderer", glyph.GetComponent<Renderer>());
            return rs;
        }

        private static Brazier Brazier(Transform zone, string name, Vector3 pos, PuzzleController puzzle)
        {
            var b = new GameObject(name); b.transform.SetParent(zone, false); b.transform.position = pos;
            var bowl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bowl.name = "Bowl"; bowl.transform.SetParent(b.transform, false);
            bowl.transform.localPosition = new Vector3(0f, 0.45f, 0f); bowl.transform.localScale = new Vector3(0.9f, 0.45f, 0.9f);
            bowl.GetComponent<Renderer>().sharedMaterial = Mat("M_Dev_Brazier");
            AddCarve(bowl);
            var flame = new GameObject("Flame"); flame.transform.SetParent(b.transform, false); flame.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            AddFlameParticles(flame.transform, 2f);
            var lgo = new GameObject("FlameLight"); lgo.transform.SetParent(b.transform, false); lgo.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            var l = lgo.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.25f); l.range = 6f; l.intensity = 5f;
            var br = b.AddComponent<Brazier>();
            Set(br, "puzzle", puzzle);
            Set(br, "flameVisual", flame);
            Set(br, "flameLight", l);
            return br;
        }

        /// <summary>가시 발판. w×d 크기 (통로 폭에 맞춘다).</summary>
        private static void Spike(Transform zone, string name, Vector3 pos, float w, float d)
        {
            var g = new GameObject(name); g.transform.SetParent(zone, false); g.transform.position = pos;
            var plate = Box(g.transform, "Plate", pos + new Vector3(0f, 0.03f, 0f), new Vector3(w, 0.06f, d), 0, Mat("M_Dev_TrapPlate"));
            Object.DestroyImmediate(plate.GetComponent<BoxCollider>());
            var sense = g.AddComponent<BoxCollider>(); sense.isTrigger = true; sense.center = new Vector3(0f, 0.5f, 0f); sense.size = new Vector3(w, 1f, d);
            var spikes = new GameObject("Spikes"); spikes.transform.SetParent(g.transform, false); spikes.transform.localPosition = new Vector3(0f, -0.55f, 0f);
            int nx = Mathf.Max(2, Mathf.RoundToInt(w * 2f)), nz = Mathf.Max(2, Mathf.RoundToInt(d * 2f));
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    var sp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    sp.name = "Spike"; Object.DestroyImmediate(sp.GetComponent<BoxCollider>());
                    sp.transform.SetParent(spikes.transform, false);
                    sp.transform.localPosition = new Vector3(-w / 2f + 0.25f + 0.5f * x, 0.3f, -d / 2f + 0.25f + 0.5f * z);
                    sp.transform.localScale = new Vector3(0.08f, 0.6f, 0.08f);
                    sp.GetComponent<Renderer>().sharedMaterial = Mat("M_Dev_Spike");
                }
            var hb = spikes.AddComponent<BoxCollider>(); hb.isTrigger = true; hb.center = new Vector3(0f, 0.3f, 0f); hb.size = new Vector3(w - 0.2f, 0.6f, d - 0.2f);
            var warn = Box(g.transform, "WarningGlow", pos + new Vector3(0f, 0.065f, 0f), new Vector3(w - 0.1f, 0.01f, d - 0.1f), 0, Mat("M_Dev_Warning"));
            Object.DestroyImmediate(warn.GetComponent<BoxCollider>());
            var wl = new GameObject("WarningLight"); wl.transform.SetParent(warn.transform, false); wl.transform.position = pos + new Vector3(0f, 0.4f, 0f);
            var l = wl.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.15f, 0.05f); l.range = 3f; l.intensity = 3f;
            var audio = g.AddComponent<AudioSource>(); audio.playOnAwake = false; audio.spatialBlend = 1f; audio.maxDistance = 15f;
            var tc = g.AddComponent<TrapController>();
            Set(tc, "type", (int)TrapType.Spike);
            Set(tc, "spikes", spikes.transform);
            Set(tc, "warningVisual", warn);
            Set(tc, "warningSound", audio);
            var th = spikes.AddComponent<TrapHitbox>();
            Set(th, "trap", tc);
        }

        private static void Pendulum(Transform zone, string name, Vector3 pos, float phase)
        {
            var g = new GameObject(name); g.transform.SetParent(zone, false); g.transform.position = pos;
            var pivot = new GameObject("Pivot"); pivot.transform.SetParent(g.transform, false); pivot.transform.localPosition = new Vector3(0f, 4.6f, 0f);
            var arm = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            arm.name = "Arm"; Object.DestroyImmediate(arm.GetComponent<CapsuleCollider>());
            arm.transform.SetParent(pivot.transform, false); arm.transform.localPosition = new Vector3(0f, -1.75f, 0f); arm.transform.localScale = new Vector3(0.08f, 1.75f, 0.08f);
            arm.GetComponent<Renderer>().sharedMaterial = Mat("M_Dev_Pendulum");
            var w = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            w.name = "Weight"; w.transform.SetParent(pivot.transform, false); w.transform.localPosition = new Vector3(0f, -3.6f, 0f); w.transform.localScale = Vector3.one * 0.9f;
            w.GetComponent<Renderer>().sharedMaterial = Mat("M_Dev_Pendulum");
            w.GetComponent<SphereCollider>().isTrigger = true;
            var tc = g.AddComponent<TrapController>();
            Set(tc, "type", (int)TrapType.Pendulum);
            Set(tc, "pivot", pivot.transform);
            Set(tc, "phaseOffset", phase);
            var th = w.AddComponent<TrapHitbox>();
            Set(th, "trap", tc);
            Set(th, "knockback", 2f);
        }

        private static void Enemy(Transform zone, string name, string configPath, string matName, params Vector3[] patrol)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<EnemyConfig>(configPath);
            var points = new Transform[patrol.Length];
            for (int i = 0; i < patrol.Length; i++)
            {
                var p = new GameObject(name + "_Point" + (i + 1)); p.transform.SetParent(zone, false); p.transform.position = patrol[i];
                points[i] = p.transform;
            }
            var e = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            e.name = name; e.layer = enemyLayer;
            e.transform.SetParent(zone, false); e.transform.position = patrol[0] + Vector3.up;
            e.GetComponent<Renderer>().sharedMaterial = Mat(matName);
            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "Eye"; Object.DestroyImmediate(eye.GetComponent<SphereCollider>());
            eye.transform.SetParent(e.transform, false); eye.transform.localPosition = new Vector3(0f, 0.5f, 0.35f); eye.transform.localScale = Vector3.one * 0.2f;
            eye.GetComponent<Renderer>().sharedMaterial = Mat("M_Dev_EnemyEye");
            var agent = e.AddComponent<NavMeshAgent>();
            agent.baseOffset = 1f; agent.radius = 0.4f; agent.height = 2f; agent.speed = cfg.moveSpeed; agent.angularSpeed = 360f; agent.acceleration = 12f;
            agent.enabled = false;   // EnemyController.Start에서 켠다 (빌드에서 NavMesh보다 먼저 생성되는 문제)
            var ec = e.AddComponent<EnemyController>();
            Set(ec, "config", cfg);
            var so = new SerializedObject(ec);
            var arr = so.FindProperty("patrolPoints"); arr.arraySize = points.Length;
            for (int i = 0; i < points.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            so.FindProperty("eye").objectReferenceValue = eye.transform;
            so.FindProperty("obstacleMask").intValue = 1 << obstacleLayer;
            so.FindProperty("eyeRenderer").objectReferenceValue = eye.GetComponent<Renderer>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>벽화 한 장. yaw 90 = 서쪽(-X)을 봄. 그림은 Art/Story, 머티리얼은 Materials/Murals에 만든다.</summary>
        private static void Mural(Transform zone, string name, string art, Vector3 pos, float yaw)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Story/{art}.png");
            if (tex == null) { Debug.LogWarning($"벽화 그림 없음: {art}"); return; }
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials/Murals")) AssetDatabase.CreateFolder("Assets/_Project/Materials", "Murals");
            string path = $"Assets/_Project/Materials/Murals/M_Mural_{art}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.45f));   // 어둠 속 벽화라 어둡게
                mat.SetFloat("_Smoothness", 0.1f);
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", tex);
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                AssetDatabase.CreateAsset(mat, path);
            }
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Object.DestroyImmediate(q.GetComponent<MeshCollider>());
            q.transform.SetParent(zone, false);
            q.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            float aspect = (float)tex.width / Mathf.Max(1, tex.height);
            q.transform.localScale = new Vector3(2.4f, 2.4f / Mathf.Max(0.4f, aspect), 1f);
            q.GetComponent<Renderer>().sharedMaterial = mat;
            q.AddComponent<Mural>();
        }

        // ---------------------------------------------------------------- 공통

        private static NavMeshObstacle AddCarve(GameObject g)
        {
            var o = g.AddComponent<NavMeshObstacle>();
            o.carving = true;
            o.shape = NavMeshObstacleShape.Box;
            return o;
        }

        private static void AddFlameParticles(Transform parent, float scale)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/M_Flame.mat");
            var go = new GameObject("FlameParticles");
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            go.transform.localScale = Vector3.one * scale;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.3f), new Color(1f, 0.4f, 0.1f));
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 80;
            var em = ps.emission; em.rateOverTime = 30f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = 0.04f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.3f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = src;
            psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        private static void BakeNavMesh()
        {
            var surface = geometry.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.BuildNavMesh();
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);   // 같은 경로면 덮어쓴다
            surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath);
            surface.RemoveData(); surface.AddData();
            EditorUtility.SetDirty(surface);
        }

        private static void LoadMaterials()
        {
            mats = new Dictionary<string, Material>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Materials" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m != null) mats[m.name] = m;
            }
        }

        private static Material Mat(string name) => mats.TryGetValue(name, out var m) ? m : null;

        private static void Set(Object target, string prop, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogError($"{target.GetType().Name}.{prop} 속성을 찾지 못했습니다", target); return; }
            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case string s: p.stringValue = s; break;
                case int i when p.propertyType == SerializedPropertyType.Enum: p.enumValueIndex = i; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case bool b: p.boolValue = b; break;
                case Vector3 v: p.vector3Value = v; break;
                default: Debug.LogError($"지원하지 않는 값 형식: {value}"); return;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
