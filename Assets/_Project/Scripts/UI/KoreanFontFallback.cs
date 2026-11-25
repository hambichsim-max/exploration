using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BelowTheFlame.UI
{
    /// <summary>
    /// TMP 기본 폰트(LiberationSans)에는 한글이 없으므로, 실행 시 OS에 설치된 한글 폰트로
    /// 동적 TMP 폰트를 만들어 대체 폰트(fallback)로 붙인다.
    /// 폰트 파일을 저장소·빌드에 넣지 않으므로 라이선스 문제가 없다 (Windows 기본 "맑은 고딕").
    /// 런타임에 만든 폰트가 TMP Settings 에셋에 저장되지 않도록 종료 시 목록에서 뺀다.
    /// </summary>
    public static class KoreanFontFallback
    {
        private static readonly string[] Families = { "Malgun Gothic", "맑은 고딕", "NanumGothic", "Noto Sans KR", "Gulim" };
        private static TMP_FontAsset fallback;

        public static TMP_FontAsset Font => fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            if (fallback == null)
            {
                foreach (var family in Families)
                {
                    fallback = TMP_FontAsset.CreateFontAsset(family, "Regular", 90);
                    if (fallback != null) { fallback.name = "OS Korean Fallback (" + family + ")"; break; }
                }
            }
            if (fallback == null)
            {
                Debug.LogWarning("한글 OS 폰트를 찾지 못했습니다. HUD 한글이 네모로 보일 수 있습니다.");
                return;
            }

            var list = TMP_Settings.fallbackFontAssets ?? new List<TMP_FontAsset>();
            if (!list.Contains(fallback)) list.Add(fallback);
            TMP_Settings.fallbackFontAssets = list;
            Application.quitting -= Remove;
            Application.quitting += Remove;
        }

        private static void Remove()
        {
            if (fallback != null && TMP_Settings.fallbackFontAssets != null)
                TMP_Settings.fallbackFontAssets.Remove(fallback);
        }
    }
}
