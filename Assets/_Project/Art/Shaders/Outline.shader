// 상호작용 대상 외곽선 (QuestGate) — 2단계 중 두 번째.
// OutlineMask가 물체 자리를 스텐실(비트 1)로 찍어 두면, 여기서 법선 방향으로 화면 픽셀만큼 부풀린 껍질을
// 스텐실이 찍히지 않은 곳에만 그린다 → 물체 바깥 테두리만 남는다.
// 매끈한 법선은 UV3(TEXCOORD3)에서 읽고, 없으면 원래 법선을 쓴다.
Shader "BelowTheFlame/Outline"
{
    Properties
    {
        _OutlineColor ("Color", Color) = (1, 0.78, 0.3, 1)
        _Width ("Width (px @1080p)", Float) = 3.5
        _ZPull ("Pull toward camera (m)", Float) = 0.12
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+11" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            ZTest LEqual
            Stencil
            {
                Ref 1
                ReadMask 1
                Comp NotEqual
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _Width;
                float4 _CenterWS;
                float _ZPull;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float3 smoothOS   : TEXCOORD3;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert (Attributes i)
            {
                Varyings o;
                float3 n = dot(i.smoothOS, i.smoothOS) > 0.01 ? i.smoothOS : i.normalOS;
                // 바닥에 누운 물건(공고)은 껍질 아래쪽이 바닥에 묻혀 안 보이므로, 카메라 쪽으로 조금 당겨 그린다
                float3 pWS = TransformObjectToWorld(i.positionOS.xyz);
                pWS += normalize(GetCameraPositionWS() - pWS) * _ZPull;
                float4 cs = TransformWorldToHClip(pWS);
                float3 nWS = TransformObjectToWorldNormal(n);
                float2 nCS = mul((float3x3)UNITY_MATRIX_VP, nWS).xy;
                // 모델에 따라 법선이 안쪽을 보는 경우가 있어, 부품 중심(_CenterWS)에서 바깥쪽이 되도록 방향을 맞춘다
                float4 cc = TransformWorldToHClip(_CenterWS.xyz);
                float2 rCS = cs.xy / cs.w - cc.xy / cc.w;
                if (dot(nCS, rCS) < 0) nCS = -nCS;
                // 법선만 쓰면 납작한 물건(바닥 공고: 윗면 법선이 전부 위)은 위아래로만 부푼다.
                // 중심에서 바깥쪽 방향을 섞어 어느 모양이든 사방으로 테두리가 생기게 한다.
                float2 nDir = length(nCS) > 1e-5 ? normalize(nCS) : float2(0, 0);
                float2 rDir = length(rCS) > 1e-6 ? normalize(rCS) : float2(0, 0);
                float2 sum = nDir + rDir;
                float2 dir = length(sum) > 1e-5 ? normalize(sum) : rDir;
                // 화면 높이 1080 기준 픽셀 → 클립 공간 (가로세로 비율 보정)
                float px = _Width * (_ScreenParams.y / 1080.0);
                cs.xy += dir * px * 2.0 / _ScreenParams.xy * cs.w;
                o.positionCS = cs;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
