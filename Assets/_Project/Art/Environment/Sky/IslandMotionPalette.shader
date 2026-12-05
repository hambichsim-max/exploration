Shader "BelowTheFlame/Island Motion Palette"
{
    Properties
    {
        _BaseTint ("Tint", Color) = (1,1,1,1)
        _LitAmount ("Sun Response", Range(0,1)) = 0.45
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "IslandDecoration"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseTint;
                half _LitAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                half3 color : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color.rgb;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 pigment = input.color;
                if (input.uv.y >= 2.0)
                {
                    float2 cloth = float2(input.uv.x, input.uv.y - 2.0);
                    float edge = min(min(cloth.x, 1.0 - cloth.x), min(cloth.y, 1.0 - cloth.y));
                    float diamond = dot(abs(cloth - float2(0.5, 0.48)), float2(1.0, 1.45));
                    float hem = 1.0 - smoothstep(0.036, 0.055, edge);
                    float mark = 1.0 - smoothstep(0.11, 0.135, diamond);
                    pigment = lerp(half3(0.18, 0.075, 0.047), half3(0.74, 0.46, 0.14), max(hem, mark));
                }

                Light sun = GetMainLight();
                half ndl = dot(normalize(input.normalWS), sun.direction);
                if (input.uv.y >= 2.0)
                    ndl = abs(ndl);
                half3 lighting = half3(0.52, 0.55, 0.62) + sun.color * saturate(ndl) * 0.55;
                return half4(pigment * _BaseTint.rgb * lerp(half3(1,1,1), lighting, _LitAmount), 1);
            }
            ENDHLSL
        }
    }
}
