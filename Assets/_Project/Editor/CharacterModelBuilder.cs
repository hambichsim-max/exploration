using BelowTheFlame.Enemy;
using BelowTheFlame.Visual;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BelowTheFlame.EditorTools
{
    /// <summary>
    /// T31·T34: Art/Characters의 모델과 애니메이션을 씬의 플레이어·몬스터에 붙인다.
    /// 캡슐 렌더러는 끄고(콜라이더·판정은 그대로) 자식 "Model"에 FBX를 넣는다. 다시 실행하면 Model만 새로 만든다.
    /// Animator Controller는 각 캐릭터 폴더에 만든다 (파라미터: Speed, MoveScale, Attack, Stunned).
    /// 모델 파일이 없는 캐릭터(예: 불꽃 추적자)는 컨트롤러만 만들고 캡슐을 그대로 둔다.
    /// </summary>
    public static class CharacterModelBuilder
    {
        private const string Root = "Assets/_Project/Art/Characters/";
        // 캐릭터 폴더 안 종류별 하위 폴더
        private const string ModelsDir = "Models/";
        private const string AnimDir = "Animations/";

        private struct Spec
        {
            public string folder;        // Art/Characters 아래 폴더 = 모델 파일 이름
            public string sceneObject;   // 씬 오브젝트 이름 (Player는 태그로 찾음)
            public float height;         // 모델 높이 (m)
            public float groundLocalY;   // 호스트 기준 바닥 높이
            public bool player;
        }

        private static readonly Spec[] Specs =
        {
            new Spec { folder = "Player", sceneObject = "Player", height = 1.7f, groundLocalY = -1.08f, player = true },
            new Spec { folder = "ShadowGuardian", sceneObject = "ShadowGuardian", height = 2.1f, groundLocalY = -1f },
            new Spec { folder = "FlameStalker", sceneObject = "FlameStalker", height = 1.4f, groundLocalY = -1f },
        };

        [MenuItem("BelowTheFlame/Apply Character Models")]
        public static void ApplyAll()
        {
            if (Application.isPlaying) { Debug.LogError("플레이 모드에서는 적용할 수 없습니다."); return; }
            foreach (var s in Specs) Apply(s);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }

        /// <summary>레벨 빌더가 몬스터를 새로 만든 뒤 호출한다. 이미 있는 컨트롤러는 다시 만들지 않는다.</summary>
        public static void ApplyEnemies()
        {
            foreach (var s in Specs) if (!s.player) Apply(s, rebuildController: false);
        }

        private static void Apply(Spec s, bool rebuildController = true)
        {
            string dir = Root + s.folder + "/";
            var ctrl = rebuildController ? null : AssetDatabase.LoadAssetAtPath<AnimatorController>(dir + AnimDir + s.folder + ".controller");
            if (ctrl == null) ctrl = BuildController(dir, s);
            if (ctrl == null) return;

            var host = s.player ? GameObject.FindWithTag("Player") : GameObject.Find(s.sceneObject);
            if (host == null) { Debug.LogWarning($"씬에 {s.sceneObject} 없음"); return; }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(dir + ModelsDir + s.folder + ".fbx");
            if (model == null) { Debug.Log($"{s.folder}: 모델 파일 없음, 캡슐 유지 (컨트롤러만 준비)"); return; }

            var old = host.transform.Find("Model");
            if (old != null)
            {
                // 손에 붙어 있던 횃불(FireController가 참조)은 지우지 않고 호스트로 되돌린다
                foreach (var t in old.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Torch") { t.SetParent(host.transform, false); t.localPosition = new Vector3(0.45f, 0.1f, 0.25f); t.localRotation = Quaternion.identity; t.localScale = Vector3.one; break; }
                Object.DestroyImmediate(old.gameObject);
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, host.transform);
            inst.name = "Model";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            // 높이 맞추기 + 발을 바닥에
            var b = Bounds(inst);
            float k = b.size.y > 0.01f ? s.height / b.size.y : 1f;
            inst.transform.localScale = Vector3.one * k;
            b = Bounds(inst);
            float groundWorld = host.transform.TransformPoint(new Vector3(0f, s.groundLocalY, 0f)).y;
            bool humanoid = inst.GetComponentInChildren<SkinnedMeshRenderer>() != null;
            if (humanoid)
                // Humanoid 애니메이션은 발을 모델 원점에 둔다 (heightFromFeet). 바인드 포즈 경계로 맞추면 재생 중 공중에 뜬다
                inst.transform.position = new Vector3(inst.transform.position.x, groundWorld, inst.transform.position.z);
            else
                inst.transform.position += Vector3.up * (groundWorld - b.min.y);

            SetLayer(inst, host.layer);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

            // 발광 눈(감지 기준점)이 모델 머리 위로 뜨면 머리 높이로 내린다 (몸이 작은 불꽃 추적자)
            var eye = host.transform.Find("Eye");
            float top = Bounds(inst).max.y;
            if (eye != null && eye.position.y > top - 0.1f)
                eye.position = new Vector3(eye.position.x, top - 0.2f, eye.position.z);

            var hostRenderer0 = host.GetComponent<MeshRenderer>();
            var ca = host.GetComponent<CharacterAnimator>();
            if (ca == null) ca = host.AddComponent<CharacterAnimator>();
            var so = new SerializedObject(ca);

            // 뼈대 없는 모델: Animator 없이 코드로 움직인다 (몸통을 한 단계 감싸 기준 위치를 고정)
            if (inst.GetComponentInChildren<SkinnedMeshRenderer>() == null)
            {
                var existing = inst.GetComponent<Animator>();
                if (existing != null) Object.DestroyImmediate(existing);
                var pivot = new GameObject("Model");
                pivot.layer = host.layer;
                pivot.transform.SetParent(host.transform, false);
                inst.name = "Body";
                inst.transform.SetParent(pivot.transform, true);
                if (hostRenderer0 != null) hostRenderer0.enabled = false;
                so.FindProperty("animator").objectReferenceValue = null;
                so.FindProperty("body").objectReferenceValue = inst.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
                return;
            }

            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            // 캡슐 표시만 끈다 (콜라이더·CharacterController·NavMeshAgent는 그대로)
            var hostRenderer = host.GetComponent<MeshRenderer>();
            if (hostRenderer != null) hostRenderer.enabled = false;
            if (s.player)
            {
                var facing = host.transform.Find("Facing");
                if (facing != null && facing.GetComponent<Renderer>() != null) facing.GetComponent<Renderer>().enabled = false;
                AttachTorch(host.transform, anim);
            }
            else AttachEyeGlow(host, anim);

            so.FindProperty("animator").objectReferenceValue = anim;
            so.FindProperty("body").objectReferenceValue = null;
            so.FindProperty("walkClipSpeed").floatValue = NormalizedWalkSpeed(Clip(dir, s.folder, "Walk"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// 몬스터 발광 눈을 머리 뼈에 붙인다. 기존 Eye는 감지 기준점(Raycast)으로만 남기고 렌더러는 끈다
        /// (몸통에 고정된 Eye는 애니메이션 중 다리·허리 쪽에 빨갛게 보였다).
        /// </summary>
        private static void AttachEyeGlow(GameObject host, Animator anim)
        {
            var ec = host.GetComponent<EnemyController>();
            var eye = host.transform.Find("Eye");
            var head = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (ec == null || eye == null || head == null) return;
            var eyeRenderer = eye.GetComponent<Renderer>();

            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.name = "EyeGlow";
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.layer = host.layer;
            glow.transform.SetParent(head, false);
            glow.transform.position = head.position + host.transform.forward * 0.22f + Vector3.up * 0.05f;   // 얼굴 앞
            var ls = head.lossyScale;
            glow.transform.localScale = new Vector3(0.18f / ls.x, 0.18f / ls.y, 0.18f / ls.z);
            var glowRenderer = glow.GetComponent<Renderer>();
            if (eyeRenderer != null)
            {
                glowRenderer.sharedMaterial = eyeRenderer.sharedMaterial;
                eyeRenderer.enabled = false;
            }
            glowRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var so = new SerializedObject(ec);
            so.FindProperty("eyeRenderer").objectReferenceValue = glowRenderer;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>횃불을 왼손 뼈에 붙여 걷기 동작을 따라가게 한다 (횃불 걷기 애니메이션이 왼손으로 든다).</summary>
        private static void AttachTorch(Transform host, Animator anim)
        {
            var torch = host.Find("Torch");
            var hand = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            if (torch == null || hand == null) return;
            torch.SetParent(hand, true);
            torch.localPosition = Vector3.zero;
            torch.rotation = host.rotation;   // 불꽃은 위를 향하게
            // 손 크기에 상관없이 원래 크기 유지
            var ls = torch.lossyScale;
            torch.localScale = new Vector3(torch.localScale.x / ls.x, torch.localScale.y / ls.y, torch.localScale.z / ls.z);
        }

        // ---------- Animator Controller ----------

        private static AnimatorController BuildController(string dir, Spec s)
        {
            var walk = Clip(dir, s.folder, "Walk");
            if (walk == null) { Debug.LogWarning($"{s.folder}: Walk 클립 없음"); return null; }
            string path = dir + AnimDir + s.folder + ".controller";
            AssetDatabase.DeleteAsset(path);
            var c = AnimatorController.CreateAnimatorControllerAtPath(path);
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter("MoveScale", AnimatorControllerParameterType.Float);
            c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Stunned", AnimatorControllerParameterType.Bool);
            var sm = c.layers[0].stateMachine;

            var move = sm.AddState("Walk");
            move.motion = walk;
            move.speedParameterActive = true;
            move.speedParameter = "MoveScale";

            var idleClip = Clip(dir, s.folder, "Idle") ?? CreateIdleClip(dir, s.folder, walk);
            if (idleClip != null)
            {
                var idle = sm.AddState("Idle");
                idle.motion = idleClip;
                sm.defaultState = idle;
                var toWalk = idle.AddTransition(move); toWalk.hasExitTime = false; toWalk.duration = 0.15f;
                toWalk.AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed");
                var toIdle = move.AddTransition(idle); toIdle.hasExitTime = false; toIdle.duration = 0.2f;
                toIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");
            }
            else sm.defaultState = move;

            var attackClip = Clip(dir, s.folder, "Punch") ?? Clip(dir, s.folder, "JumpAttack");
            if (attackClip != null)
            {
                var attack = sm.AddState("Attack");
                attack.motion = attackClip;
                attack.speed = Mathf.Max(1f, attackClip.length / 1.2f);   // 1.2초 안에 끝나게 (준비 0.4초 + 휘두름)
                var t = sm.AddAnyStateTransition(attack); t.hasExitTime = false; t.duration = 0.08f; t.canTransitionToSelf = false;
                t.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
                var back = attack.AddTransition(move); back.hasExitTime = true; back.exitTime = 0.9f; back.duration = 0.15f;
            }

            var hitClip = Clip(dir, s.folder, "Hit");
            if (hitClip != null)
            {
                var hit = sm.AddState("Stunned");
                hit.motion = hitClip;
                var t = sm.AddAnyStateTransition(hit); t.hasExitTime = false; t.duration = 0.05f; t.canTransitionToSelf = false;
                t.AddCondition(AnimatorConditionMode.If, 0f, "Stunned");
                var back = hit.AddTransition(move); back.hasExitTime = false; back.duration = 0.2f;
                back.AddCondition(AnimatorConditionMode.IfNot, 0f, "Stunned");
            }
            EditorUtility.SetDirty(c);
            return c;
        }

        /// <summary>
        /// 대기 애니메이션이 없는 Humanoid 캐릭터용: 걷기 중 두 다리가 가장 모인 순간의 자세를 고정하고
        /// 몸통·팔에 느린 숨쉬기 움직임을 더해 "폴더_Idle.anim"으로 만든다. 실제 대기 애니메이션이 오면 FBX 클립이 우선한다.
        /// </summary>
        private static AnimationClip CreateIdleClip(string dir, string folder, AnimationClip walk)
        {
            if (!walk.humanMotion) return null;
            var bindings = AnimationUtility.GetCurveBindings(walk);
            AnimationCurve legL = null, legR = null;
            foreach (var b in bindings)
            {
                if (b.propertyName == "Left Upper Leg Front-Back") legL = AnimationUtility.GetEditorCurve(walk, b);
                if (b.propertyName == "Right Upper Leg Front-Back") legR = AnimationUtility.GetEditorCurve(walk, b);
            }
            float pose = 0f, best = float.MaxValue;
            if (legL != null && legR != null)
                for (float t = 0f; t <= walk.length; t += 1f / 30f)
                {
                    float d = Mathf.Abs(legL.Evaluate(t) - legR.Evaluate(t));
                    if (d < best) { best = d; pose = t; }
                }

            const float len = 3f;   // 숨 한 번 3초
            var idle = new AnimationClip { name = "Idle", frameRate = 30f };
            foreach (var b in bindings)
            {
                float v = AnimationUtility.GetEditorCurve(walk, b).Evaluate(pose);
                float amp = 0f;
                string p = b.propertyName;
                if (p == "Spine Front-Back" || p == "Chest Front-Back") amp = 0.04f;
                else if (p == "Left Arm Down-Up" || p == "Right Arm Down-Up") amp = 0.03f;
                else if (p == "Head Nod Down-Up") amp = -0.03f;
                else if (p == "RootT.y") amp = -0.004f;
                AnimationCurve c;
                if (amp == 0f) c = new AnimationCurve(new Keyframe(0f, v), new Keyframe(len, v));
                else c = new AnimationCurve(new Keyframe(0f, v), new Keyframe(len * 0.5f, v + amp), new Keyframe(len, v));
                for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
                AnimationUtility.SetEditorCurve(idle, b, c);
            }
            var settings = AnimationUtility.GetAnimationClipSettings(idle);
            settings.loopTime = true;
            settings.loopBlend = true;
            settings.loopBlendOrientation = true;
            settings.loopBlendPositionY = true;
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = false;
            settings.heightFromFeet = true;
            settings.keepOriginalPositionXZ = false;
            AnimationUtility.SetAnimationClipSettings(idle, settings);

            string path = dir + AnimDir + folder + "_Idle.anim";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(idle, path);
            return idle;
        }

        /// <summary>모델 FBX 안의 클립 또는 "폴더@이름.fbx"의 클립. (만들어 둔 _Idle.anim은 매번 새로 만든다)</summary>
        private static AnimationClip Clip(string dir, string folder, string name)
        {
            foreach (var p in new[] { dir + ModelsDir + folder + ".fbx", dir + ModelsDir + folder + "@" + name + ".fbx" })
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(p))
                    if (a is AnimationClip clip && clip.name == name) return clip;
            return null;
        }

        private static float NormalizedWalkSpeed(AnimationClip clip)
        {
            if (clip == null || clip.length <= 0f) return 1f;
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                if (b.propertyName != "RootT.z") continue;
                var cv = AnimationUtility.GetEditorCurve(clip, b);
                return Mathf.Abs(cv.Evaluate(clip.length) - cv.Evaluate(0f)) / clip.length;
            }
            return 1f;
        }

        private static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }
    }
}
