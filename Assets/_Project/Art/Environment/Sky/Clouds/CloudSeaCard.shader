Shader "BelowTheFlame/Cloud Sea Card"
{
    Properties
    {
        [NoScaleOffset] _CloudTexture ("Cloud Texture", 2D) = "white" {}
        _Cream ("Cream", Color) = (1, 0.95, 0.84, 1)
        _Peach ("Peach", Color) = (0.94, 0.69, 0.59, 1)
        _Rose ("Rose", Color) = (0.79, 0.60, 0.66, 1)
        [HideInInspector] _CloudTint ("Cloud Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _CloudControls ("Texture Offset and Opacity", Vector) = (0, 0, 1, 0)
        [HideInInspector] _EdgeRange ("Edge Fade", Vector) = (-1, -0.5, 0.78, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }

        Pass
        {
            Name "CloudSeaCard"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

            TEXTURE2D(_CloudTexture);

            CBUFFER_START(UnityPerMaterial)
                half4 _Cream;
                half4 _Peach;
                half4 _Rose;
                half4 _CloudTint;
                float4 _CloudControls;
                float4 _EdgeRange;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 fade : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                float2 card = input.uv * 2.0 - 1.0;
                output.uv = card * float2(0.70, 0.89) + _CloudControls.xy;

                // The rounded cards are tessellated along their radial fade bands.
                float2 squared = card * card;
                float radius = sqrt(sqrt(dot(squared, squared)));
                output.fade.x = radius;
                output.fade.y = smoothstep(_EdgeRange.x, _EdgeRange.y, radius);
                output.fade.z = smoothstep(75.0, 220.0, -TransformWorldToView(positionWS).z) * 0.62;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 clouds = SAMPLE_TEXTURE2D(_CloudTexture, sampler_LinearRepeat, input.uv).rgb;
                half outerRadius = input.fade.x + (clouds.b - 0.5) * 0.12;
                half outerFade = 1.0 - smoothstep(_EdgeRange.z, _EdgeRange.w, outerRadius);
                half density = lerp(0.83, 1.0, clouds.r);
                half opacity = input.fade.y * outerFade * density * _CloudControls.z;

                half3 pigment = lerp(_Rose.rgb, _Peach.rgb, smoothstep(0.07, 0.66, clouds.r));
                pigment = lerp(pigment, _Cream.rgb, smoothstep(0.21, 0.86, clouds.g));

                // Reduce contrast at the horizon so the distant card blends into the sunset.
                pigment = lerp(pigment, lerp(_Peach.rgb, _Cream.rgb, 0.48), input.fade.z);
                return half4(pigment * _CloudTint.rgb * opacity, opacity);
            }
            ENDHLSL
        }
    }
}
