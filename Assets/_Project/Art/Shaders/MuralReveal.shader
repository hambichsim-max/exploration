// 벽화 연출용 UI 셰이더.
// - 불(커서) 주변만 밝게 보이고, 한 번 비춘 자리(_MaskTex)는 선이 서서히 빛난다.
// - _Warm: 회색 그림을 금빛·주황 그라디언트로 물들인다(채색본이 없는 조각용).
// - _Desat: 채색 원본을 회색으로 바꾼다(06처럼 채색본만 있는 벽화용).
// - 출력은 프리멀티플라이드 알파. _DstBlend를 One으로 바꾸면 가산(빛 번짐)으로 쓴다.
Shader "BelowTheFlame/UI/MuralReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _MaskTex ("Reveal Mask", 2D) = "black" {}
        _LightPos ("Light Pos (uv)", Vector) = (-10,-10,0,0)
        _LightRadius ("Light Radius (uv height)", Float) = 0.25
        _Aspect ("Aspect (w/h)", Float) = 1
        _Dim ("Unlit Brightness", Range(0,1)) = 0.16
        _Reveal ("Reveal", Range(0,1)) = 0
        _Warm ("Warm Gradient Amount", Range(0,1)) = 0
        _Desat ("Desaturate", Range(0,1)) = 0
        _LineColor ("Line Glow Color", Color) = (1,0.62,0.25,1)
        _LineGlow ("Line Glow", Float) = 1.6
        _EdgeScale ("Edge Sample Scale", Float) = 2.5
        _Afterglow ("Finale Warm Glow", Range(0,1)) = 0
        _Flash ("Progress Flash", Range(0,1)) = 0

        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 10

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend [_SrcBlend] [_DstBlend]
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            sampler2D _MainTex; float4 _MainTex_TexelSize; float4 _MainTex_ST;
            sampler2D _MaskTex;
            fixed4 _Color;
            float4 _LightPos;
            float _LightRadius, _Aspect, _Dim, _Reveal, _Warm, _Desat, _LineGlow, _EdgeScale, _Afterglow, _Flash;
            fixed4 _LineColor;
            float4 _ClipRect;

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            float Lum(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }

            float3 WarmMap(float l)
            {
                float3 dark = float3(0.16, 0.07, 0.04);
                float3 mid  = float3(0.80, 0.40, 0.16);
                float3 lite = float3(1.00, 0.90, 0.70);
                return l < 0.5 ? lerp(dark, mid, l * 2) : lerp(mid, lite, l * 2 - 1);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float4 tex = tex2D(_MainTex, i.uv);
                float3 c = tex.rgb;
                float l = Lum(c);
                c = lerp(c, l.xxx, _Desat);
                c = lerp(c, WarmMap(l), _Warm);

                // 커서 불빛
                float2 d = (i.uv - _LightPos.xy) * float2(_Aspect, 1);
                float light = saturate(1 - length(d) / max(_LightRadius, 1e-4));
                light = light * light * (3 - 2 * light);

                float mask = tex2D(_MaskTex, i.uv).r;

                // 선(가장자리) 검출: 소벨
                float2 t = _MainTex_TexelSize.xy * _EdgeScale;
                float a0 = Lum(tex2D(_MainTex, i.uv + float2(-t.x, -t.y)).rgb);
                float a1 = Lum(tex2D(_MainTex, i.uv + float2( 0,   -t.y)).rgb);
                float a2 = Lum(tex2D(_MainTex, i.uv + float2( t.x, -t.y)).rgb);
                float a3 = Lum(tex2D(_MainTex, i.uv + float2(-t.x,  0)).rgb);
                float a5 = Lum(tex2D(_MainTex, i.uv + float2( t.x,  0)).rgb);
                float a6 = Lum(tex2D(_MainTex, i.uv + float2(-t.x,  t.y)).rgb);
                float a7 = Lum(tex2D(_MainTex, i.uv + float2( 0,    t.y)).rgb);
                float a8 = Lum(tex2D(_MainTex, i.uv + float2( t.x,  t.y)).rgb);
                float gx = (a2 + 2 * a5 + a8) - (a0 + 2 * a3 + a6);
                float gy = (a6 + 2 * a7 + a8) - (a0 + 2 * a1 + a2);
                // 돌 질감의 잔노이즈는 버리고 굵은 선만 남긴다
                float edge = smoothstep(0.35, 0.9, sqrt(gx * gx + gy * gy));

                // 칠한 자리(마스크)는 확실히 밝아지고 따뜻한 빛이 돈다. 안 칠한 곳은 어둡게 남는다.
                float lit = saturate(mask * 0.85 + light * 0.95 + _Reveal);
                float bright = lerp(_Dim, 1.05, lit);
                float3 col = c * bright;
                float painted = mask * (1 - _Reveal);
                col = lerp(col, col * float3(1.12, 0.98, 0.82) + float3(0.05, 0.025, 0.0), painted);

                // 칠한 경계가 불씨처럼 은은하게 빛난다 (마스크가 차오르는 중간값)
                float rim = saturate(1 - abs(mask - 0.5) * 2.2) * (1 - _Reveal);
                col += float3(1.0, 0.5, 0.15) * rim * 0.22;

                // 비춘 자리의 선이 서서히 빛난다. 완성되면 은은하게 남는다.
                float lineAmt = saturate(mask * 1.0 + light * 0.35) * (1 - _Reveal * 0.55);
                col += edge * _LineColor.rgb * lineAmt * _LineGlow;

                // 클리어율 단계마다 한 번 번쩍임
                col += (edge * _LineColor.rgb * 1.2 + c * 0.25) * _Flash * mask;

                // 불빛 자체의 따뜻한 색
                col += float3(1.0, 0.55, 0.2) * light * 0.12 * (1 - _Reveal);

                // 피날레: 벽 전체가 따뜻하게 빛남
                col = lerp(col, col * float3(1.18, 1.0, 0.78) + float3(0.10, 0.05, 0.0), _Afterglow);
                col += edge * _LineColor.rgb * _Afterglow * 0.6;

                float a = tex.a * i.color.a;
                col *= i.color.rgb;
                #ifdef UNITY_UI_CLIP_RECT
                a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                return float4(col * a, a);
            }
            ENDCG
        }
    }
}
