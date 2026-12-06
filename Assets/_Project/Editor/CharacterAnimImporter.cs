using UnityEditor;
using UnityEngine;

namespace BelowTheFlame.EditorTools
{
    /// <summary>
    /// Art/Characters/폴더/Models/폴더@이름.fbx (Mixamo "Without Skin" 애니메이션)을 처음 가져올 때
    /// Humanoid + 같은 폴더 모델의 Avatar 복사 + 클립 이름을 "이름"으로, 반복 재생으로 맞춘다.
    /// 그러면 Apply Character Models가 그 클립(Idle, Walk, Hit …)을 바로 찾아 쓴다.
    /// 이미 설정을 손댄 파일(meta가 있던 파일)은 건드리지 않는다.
    /// </summary>
    public class CharacterAnimImporter : AssetPostprocessor
    {
        private const string Root = "Assets/_Project/Art/Characters/";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root) || !assetPath.Contains("@") || !assetImporter.importSettingsMissing) return;
            var imp = (ModelImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            string folder = file.Substring(0, file.IndexOf('@'));
            string clipName = file.Substring(file.IndexOf('@') + 1);
            string dir = System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/');

            imp.animationType = ModelImporterAnimationType.Human;
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;   // 애니메이션 파일의 메시·재질은 쓰지 않는다
            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(dir + "/" + folder + ".fbx");
            if (avatar != null)
            {
                imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                imp.sourceAvatar = avatar;
            }

            // 클립 이름은 테이크 정보가 생긴 뒤(가져오기 직후)에 한 번 더 가져오며 바꾼다
            string path = assetPath;
            EditorApplication.delayCall += () => NameClip(path, clipName);
            Debug.Log($"{assetPath}: Humanoid로 가져옴" + (avatar == null ? " (모델 Avatar를 못 찾아 자체 Avatar 생성)" : ""));
        }

        private static void NameClip(string path, string clipName)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null || imp.clipAnimations.Length > 0) return;
            var takes = imp.importedTakeInfos;
            if (takes == null || takes.Length == 0) return;
            var t = takes[0];
            bool loop = clipName == "Idle" || clipName == "Walk";
            imp.clipAnimations = new[]
            {
                new ModelImporterClipAnimation
                {
                    name = clipName,
                    takeName = t.name,
                    firstFrame = t.startTime * t.sampleRate,
                    lastFrame = t.stopTime * t.sampleRate,
                    loopTime = loop,
                    loopPose = loop,
                    lockRootRotation = true,
                    lockRootHeightY = true,
                    lockRootPositionXZ = clipName == "Idle",
                    keepOriginalOrientation = true,
                    keepOriginalPositionY = false,
                    heightFromFeet = true,
                }
            };
            imp.SaveAndReimport();
            Debug.Log($"{path}: 클립 이름 '{clipName}'" + (loop ? " (반복)" : ""));
        }
    }
}
