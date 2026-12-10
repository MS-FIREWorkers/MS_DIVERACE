/*
    Effect_AirCone.shader
    20261209  hanaue sho
*/

Shader "Custom/Effect_AirCone"
{
    Properties
    {
        [Header(Color)]
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _BaseAlpha ("Base Alpha", Range(0, 1)) = 0.5

        [Header(Fresnel)]
        _FresnelPower ("Fresnel Power", Range(0.1, 10)) = 10.0
        _FresnelStrength ("Fresnel Strength", Range(0, 1)) = 1.0

        [Header(Length Fade)]
        _FadeStart ("Fade Start", Range(0, 0.99)) = 0.1
        _FadePower ("Fade Power", Range(0.1, 10)) = 10.0

        [Header(Noise)]
        _NoiseScaleX ("Noise Scale X", Range(1, 128)) = 32.0
        _NoiseScaleY ("Noise Scale Y", Range(0.1, 32)) = 4.0
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.85
        _NoisePower ("Noise Power", Range(0.1, 10)) = 2.0

        [Header(Scroll)]
        _ScrollSpeed ("Scroll Speed", Float) = 3.0

        [Header(Intensity)]
        _Intensity ("Intensity", Range(0, 1)) = 1.0

        [Header(Scroll)]
        _ScrollOffset ("Scroll Offset", Float) = 0.0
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
            ZTest LEqual
            Cull Off

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // ==================================================
            // ----- Properties -----
            // ==================================================

            CBUFFER_START(UnityPerMaterial)

                float4 _BaseColor;
                float _BaseAlpha;

                float _FresnelPower;
                float _FresnelStrength;

                float _FadeStart;
                float _FadePower;

                float _NoiseScaleX;
                float _NoiseScaleY;
                float _NoiseStrength;
                float _NoisePower;

                float _ScrollSpeed;

                float _Intensity;

                float _ScrollOffset;
            CBUFFER_END

            // ==================================================
            // ----- Structures -----
            // ==================================================

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
            };

            // ==================================================
            // ----- Noise -----
            // ==================================================

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);

                return frac(p.x * p.y);
            }

            float ValueNoise(float2 uv, float periodX)
            {
                float2 cell = floor(uv);
                float2 local = frac(uv);

                // ----- Smooth Interpolation -----
                float2 weight = local * local * (3.0 - 2.0 * local);

                // ----- Seamless U -----
                float x0 = cell.x - floor(cell.x / periodX) * periodX;
                float x1 = x0 + 1.0;

                x1 = x1 - floor(x1 / periodX) * periodX;

                // ----- Sample -----
                float a = Hash(float2(x0, cell.y));
                float b = Hash(float2(x1, cell.y));
                float c = Hash(float2(x0, cell.y + 1.0));
                float d = Hash(float2(x1, cell.y + 1.0));

                float lower = lerp(a, b, weight.x);
                float upper = lerp(c, d, weight.x);

                return lerp(lower, upper, weight.y);
            }

            // ==================================================
            // ----- Vertex Shader -----
            // ==================================================

            Varyings vert(Attributes input)
            {
                Varyings output;

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;

                return output;
            }

            // ==================================================
            // ----- Fragment Shader -----
            // ==================================================

            half4 frag(Varyings input) : SV_Target
            {
                // ----- Fresnel -----
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                float ndotv = saturate(abs(dot(normalWS, viewDirWS)));

                float fresnel = pow(1.0 - ndotv, _FresnelPower);
                fresnel *= _FresnelStrength;

                // ----- Length Fade -----
                float fadeT = saturate((input.uv.y - _FadeStart) / max(1.0 - _FadeStart, 0.0001));
                float lengthFade = pow(1.0 - fadeT, _FadePower);

                // ----- UV Scroll -----
                float2 noiseUV = input.uv;
                noiseUV.y -= _ScrollOffset;

                // ----- Noise -----
                float noiseScaleX = max(1.0, round(_NoiseScaleX));
                noiseUV *= float2(noiseScaleX, _NoiseScaleY);

                float noise = ValueNoise(noiseUV, noiseScaleX);
                noise = pow(saturate(noise), _NoisePower);

                // ----- Noise Mask -----
                float noiseMask = lerp(1.0, noise, _NoiseStrength);

                // ----- Alpha -----
                float alpha = _BaseAlpha + fresnel;

                alpha *= lengthFade;
                alpha *= noiseMask;
                alpha *= _BaseColor.a;
                alpha *= _Intensity;

                alpha = saturate(alpha);

                // ----- Output -----
                return half4(_BaseColor.rgb, alpha);
            }

            ENDHLSL
        }
    }
}