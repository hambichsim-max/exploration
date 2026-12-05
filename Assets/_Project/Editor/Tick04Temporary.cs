using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class Tick04Temporary
{
    private const string ScenePath = "Assets/_Project/Scenes/modeling_main_exploration_route_tick04_motion.unity";
    private const string Pending = "Tick04MotionCheckPending";
    private static readonly string Output = Path.GetFullPath("Logs/Tick04Verification.txt");
    private static GameObject group;
    private static Transform cloud, ring;
    private static Mesh[] cloth;
    private static Vector3[] restTips;
    private static Vector3 cloudPosition;
    private static Quaternion ringRotation;
    private static double sampledAt;
    private static int step;
    static Tick04Temporary() => EditorApplication.playModeStateChanged += PlayChanged;

    [MenuItem("Below the Flame/TICK 04 Verify Motion")]
    private static void Verify()
    {
        if (SceneManager.GetActiveScene().path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        var obj = GameObject.Find("T04 Environment Motion");
        var component = obj.GetComponents<MonoBehaviour>().Single(b => b && b.GetType().Name == "IslandEnvironmentMotion");
        var serialized = new SerializedObject(component);
        var banners = serialized.FindProperty("banners");
        File.WriteAllText(Output, "Scene motion verification\n");
        var shader = Shader.Find("BelowTheFlame/Island Motion Palette");
        File.AppendAllText(Output, $"ShaderSupported={shader != null && shader.isSupported}; ShaderError={shader == null || ShaderUtil.ShaderHasError(shader)}\n");
        Physics.SyncTransforms();
        for (int i = 0; i < banners.arraySize; i++)
        {
            var prop = banners.GetArrayElementAtIndex(i).FindPropertyRelative("basePosition");
            Vector3 position = prop.vector3Value;
            var candidates = Enumerable.Range(-4, 9).SelectMany(x =>
                Enumerable.Range(-4, 9).Select(z => new Vector3(x * .18f, 0, z * .18f))).OrderBy(v => v.sqrMagnitude);
            var found = false;
            foreach (var offset in candidates)
            {
                if (!Physics.Raycast(position + offset + Vector3.up * .7f, Vector3.down, out var hit, .95f, ~0, QueryTriggerInteraction.Ignore)
                    || Mathf.Abs(hit.point.y - position.y) > .15f)
                    continue;
                found = true;
                prop.vector3Value = hit.point + Vector3.up * .01f;
                File.AppendAllText(Output, $"Banner{i + 1}={prop.vector3Value.ToString("F4")}; floor={hit.collider.name}; key={i}\n");
                break;
            }
            if (!found) File.AppendAllText(Output, $"Banner{i + 1}=No ground at {position.ToString("F4")}\n");
        }
        if (serialized.ApplyModifiedPropertiesWithoutUndo())
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        SessionState.SetBool(Pending, true);
        EditorApplication.isPlaying = true;
    }

    private static void PlayChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
        SessionState.SetBool(Pending, false);
        step = 0;
        EditorApplication.update += Update;
    }

    private static void Update()
    {
        try
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Update; return; }
            if (step == 0)
            {
                group = GameObject.Find("T04 Environment Motion");
                cloud = group.transform.Find("Cloud 1");
                ring = group.transform.Find("Plaza ornament ring");
                var renderers = group.GetComponentsInChildren<MeshRenderer>(true);
                cloth = renderers.Where(r => r.name == "Cloth").Select(r => r.GetComponent<MeshFilter>().sharedMesh).ToArray();
                File.AppendAllText(Output, $"Renderers={renderers.Length}; colliders={group.GetComponentsInChildren<Collider>(true).Length}; " +
                    $"banners={cloth.Length}; ring={ring != null}; crown={ring?.position.ToString("F3")}; " +
                    $"cloudMaxY={renderers.Where(r => r.name.StartsWith("Cloud ")).Max(r => r.bounds.max.y):F3}\n");
                var motion = group.GetComponents<MonoBehaviour>().Single(b => b.GetType().Name == "IslandEnvironmentMotion");
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var clouds = (Array)motion.GetType().GetField("clouds", flags).GetValue(motion);
                var first = clouds.GetValue(0);
                first.GetType().GetField("cycle").SetValue(first, 2f * Mathf.PI - .003f);
                motion.GetType().GetField("ringAngle", flags).SetValue(motion, 359.94f);
                step = -1;
                sampledAt = EditorApplication.timeSinceStartup;
                return;
            }
            if (step == -1)
            {
                if (EditorApplication.timeSinceStartup - sampledAt < .18) return;
                bool nearSeam = Mathf.Abs(cloud.position.z - 20f) < .2f && Vector3.Distance(cloud.position, new Vector3(1f,-8f,20f)) < .2f;
                File.AppendAllText(Output, $"CloudSeamNearAnalyticEndpoint={nearSeam}\n");
                Capture(); step = 1; return;
            }
            if (EditorApplication.timeSinceStartup - sampledAt < 0.8) return;
            if (step == 1)
            {
                var tips = cloth.Select(m => m.vertices[59].z).ToArray();
                var distinctPhases = Mathf.Abs(tips[0] - tips[1]) > 0.001f && Mathf.Abs(tips[1] - tips[2]) > 0.001f;
                var anchorStable = cloth.All(m => Mathf.Abs(m.vertices[0].z) < 0.00001f);
                File.AppendAllText(Output, $"CloudMoved={Vector3.Distance(cloud.position, cloudPosition) > .01f}; " +
                    $"RingMoved={Quaternion.Angle(ring.rotation, ringRotation) > .3f}; " +
                    $"ClothMoved={cloth.Select((m,i) => Vector3.Distance(restTips[i],m.vertices[59]) > .001f).All(v=>v)}; " +
                    $"DifferentPhases={distinctPhases}; AnchorStable={anchorStable}; CloudStep={Vector3.Distance(cloud.position, cloudPosition):F3}; RingStep={Quaternion.Angle(ring.rotation,ringRotation):F3}\n");
                group.SetActive(false);
                Capture();
            }
            else if (step == 2)
            {
                File.AppendAllText(Output, $"DisabledFrozen={cloud.position == cloudPosition && ring.rotation == ringRotation && !cloud.gameObject.activeInHierarchy}\n");
                group.SetActive(true);
                Capture();
            }
            else
            {
                File.AppendAllText(Output, $"Reenabled={cloud.gameObject.activeInHierarchy && Vector3.Distance(cloud.position, cloudPosition) > .01f && Quaternion.Angle(ring.rotation, ringRotation) > .3f}\n");
                EditorApplication.update -= Update;
                EditorApplication.isPlaying = false;
            }
            step++;
        }
        catch (Exception e)
        {
            File.AppendAllText(Output, e.ToString() + "\n");
            EditorApplication.update -= Update;
            EditorApplication.isPlaying = false;
        }
    }

    private static void Capture()
    {
        restTips = cloth.Select(m => m.vertices[59]).ToArray();
        cloudPosition = cloud.position;
        ringRotation = ring.rotation;
        sampledAt = EditorApplication.timeSinceStartup;
    }

    [MenuItem("Below the Flame/TICK 04 Preview Plaza")]
    private static void PreviewPlaza()
    {
        SetView(new Vector3(5.8f, 6.45f, 39.2f), new Vector3(8.6f, 5.65f, 43.96f));
    }

    [MenuItem("Below the Flame/TICK 04 Preview Clouds")]
    private static void PreviewClouds()
    {
        SetView(new Vector3(-4f, 4.7f, 8f), new Vector3(-8f, -4.5f, 25f));
    }

    private static void SetView(Vector3 position, Vector3 target)
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath) return;
        var camera = Camera.main;
        var brain = camera.GetComponents<MonoBehaviour>().FirstOrDefault(b => b && b.GetType().Name == "CinemachineBrain");
        if (brain) brain.enabled = false;
        camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target-position));
    }
}
