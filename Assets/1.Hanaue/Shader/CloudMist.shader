/*
    CloudMist.shader
    20261216  hanaue sho
*/

Shader "Custom/CloudMist"
{
    Properties
    {
        [Header(Cloud Appearance)]
        _CloudColor ("Cloud Color", Color) = (0.9, 0.95, 1, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.8
        _NoiseScale ("Noise Scale", Float) = 0.015
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.4

        [Header(Animation)]
        _WindDirection ("Wind Direction XZ", Vector) = (1, 0.3, 0, 0)
        _WindSpeed ("Wind Speed", Float) = 2.0

        [Header(Drawing Area)]
        _CenterPosition ("Center Position XZ", Vector) = (0, 0, 0, 0)
        _ClearAreaSize ("Clear Area Size XZ", Vector) = (1000, 1000, 0, 0)
        _FadeDistance ("Fade Distance", Float) = 100
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CloudColor;
                float _Opacity;
                float _NoiseScale;
                float _NoiseStrength;

                float4 _WindDirection;
                float _WindSpeed;

                float4 _CenterPosition;
                float4 _ClearAreaSize;
                float _FadeDistance;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            // ----- Vertex Shader -----

            Varyings vert(Attributes input)
            {
                Varyings output;

                output.positionWS =
                    TransformObjectToWorld(input.positionOS.xyz);

                output.positionCS =
                    TransformObjectToHClip(input.positionOS.xyz);

                return output;
            }

            // ----- Noise -----

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);

                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);

                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));

                return lerp(
                    lerp(a, b, u.x),
                    lerp(c, d, u.x),
                    u.y
                );
            }

            float CloudNoise(float2 p)
            {
                float n = 0;

                n += Noise(p) * 0.65;
                n += Noise(p * 2.0) * 0.25;
                n += Noise(p * 4.0) * 0.10;

                return n;
            }

            // ----- Boundary Mask -----

            float BoundaryMask(float2 positionXZ)
            {
                float2 p = abs(positionXZ - _CenterPosition.xy);

                float2 halfSize = _ClearAreaSize.xy * 0.5;

                float2 q = p - halfSize;

                // ‹éŒ`‚ÌŠO‘¤‚Ü‚Å‚Ì‹——£
                float distanceOutside = length(max(q, 0.0));

                // ‹«ŠE‚©‚çŠO‘¤‚ÉŒü‚©‚Á‚Ä”Z‚­‚·‚é
                return smoothstep(
                    0.0,
                    max(_FadeDistance, 0.001),
                    distanceOutside
                );
            }

            // ----- Fragment Shader -----

            half4 frag(Varyings input) : SV_Target
            {
                float2 positionXZ = input.positionWS.xz;

                float2 wind =
                    _WindDirection.xy * _WindSpeed * _Time.y;

                float2 noiseUV =
                    (positionXZ - wind) * _NoiseScale;

                float noise = CloudNoise(noiseUV);

                // Šî–{‚Æ‚È‚é‰_‚ÉƒmƒCƒY‚É‚æ‚é”Z’W‚ð‰Á‚¦‚é
                float cloud = lerp(1.0, noise, _NoiseStrength);

                float mask = BoundaryMask(positionXZ);

                float alpha = cloud * mask * _Opacity;

                return half4(_CloudColor.rgb, alpha);
            }

            ENDHLSL
        }
    }
}