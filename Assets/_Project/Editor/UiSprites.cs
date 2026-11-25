using UnityEditor;
using UnityEngine;

namespace BelowTheFlame.EditorTools
{
    /// <summary>
    /// 임시 UI 그림을 에셋(PNG)으로 만들어 둔다. 코드에서 실행 중에 만들면 에디터에서 안 보이고 교체도 어렵기 때문.
    /// 디자인 그림이 오면 같은 이름으로 덮어쓰거나 Image의 sprite만 바꾸면 된다.
    /// </summary>
    public static class UiSprites
    {
        public const string Dir = "Assets/_Project/UI/Sprites";
        private const string SoftDotPath = Dir + "/UI_SoftDot.png";

        public static Sprite SoftDot()
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(SoftDotPath);
            if (s != null) return s;
            EnsureFolder(Dir);
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            System.IO.File.WriteAllBytes(SoftDotPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SoftDotPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(SoftDotPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(SoftDotPath);
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
