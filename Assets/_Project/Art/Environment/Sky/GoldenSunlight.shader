Shader "BelowTheFlame/Golden Sunlight"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,0.77,0.38,1)
        [Toggle(_GOLDEN_DUST)] _Dust ("Dust Billboard", Float) = 0
        _ShaftControls ("Opacity, Pulse Amount, Pulse Rate, Pulse Phase", Vector) = (0.065,0.14,0.065,0)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "GoldenSunlight"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha One
            ColorMask RGB

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _GOLDEN_DUST
            #pragma multi_compile_fragment _ DEBUG_DISPLAY
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #if defined(DEBUG_DISPLAY)
                #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Debug/DebugViewEnums.cs.hlsl"
                int _DebugSceneOverrideMode;
                float4 _DebugColor;
            #endif

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float4 _ShaftControls;
                float _Dust;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv.xyz;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #if defined(DEBUG_DISPLAY)
                    if (_DebugSceneOverrideMode == DEBUGSCENEOVERRIDEMODE_OVERDRAW)
                        return _DebugColor;
                #endif

                #if defined(_GOLDEN_DUST)
                    float seed = input.uv.z;
                    float twinkle = pow(0.5 + 0.5 * sin(_Time.y * 2.7 + seed * 57.0), 5.0);
                    float radius = 0.58 + step(0.8, seed) * twinkle * 0.32;
                    float distanceFromCenter = length(input.uv.xy * 2.0 - 1.0);
                    half alpha = (1.0 - smoothstep(0.07, radius, distanceFromCenter)) * input.color.a;
                    return half4(_Tint.rgb * input.color.rgb, alpha * _Tint.a);
                #else
                    float height = input.uv.y;
                    float beamWidth = lerp(1.0, 0.38, height);
                    float across = abs(input.uv.x * 2.0 - 1.0) / beamWidth;
                    float edge = 1.0 - smoothstep(0.0, 1.0, across);
                    float ends = smoothstep(0.0, 0.44, height) * (1.0 - smoothstep(0.68, 1.0, height));
                    float pulse = 1.0 + _ShaftControls.y * sin(_Time.y * TWO_PI * _ShaftControls.z + _ShaftControls.w);
                    return half4(_Tint.rgb, edge * edge * ends * _Tint.a * _ShaftControls.x * pulse);
                #endif
            }
            ENDHLSL
        }
    }
}
