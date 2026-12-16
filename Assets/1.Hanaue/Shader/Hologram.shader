/*
    Hologram.shader
    20261207  hanaue sho
*/


Shader "Custom/Hologram"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}

        [HDR] _Color ("Color", Color) = (0, 0.8, 1, 1)
        _Opacity ("Opacity", Range(0, 1)) = 0.8

        _ScanlineDensity ("Scanline Density", Range(1, 256)) = 32
        _ScanlineWidth ("Scanline Width", Range(0, 1)) = 0.6
        _ScanlineStrength ("Scanline Strength", Range(0, 1)) = 0.8

        _NoiseFrequency ("Noise Frequency", Range(0, 60)) = 12
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.3

        _NoiseDensity ("Noise Density", Range(1, 128)) = 12
        _NoiseThreshold ("Noise Threshold", Range(0, 1)) = 0.2

        _GlitchDensity ("Glitch Density", Range(1, 128)) = 16
        _GlitchThreshold ("Glitch Threshold", Range(0, 1)) = 0.1
        _GlitchFrequency ("Glitch Frequency", Range(0, 60)) = 8
        _GlitchStrength ("Glitch Strength", Range(0, 0.2)) = 0.03
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float _Opacity;

                float _ScanlineDensity;
                float _ScanlineWidth;
                float _ScanlineStrength;

                float _NoiseFrequency;
                float _NoiseStrength;

                float _NoiseDensity;
                float _NoiseThreshold;

                float _GlitchDensity;
                float _GlitchThreshold;
                float _GlitchFrequency;
                float _GlitchStrength;
            CBUFFER_END

            // 疑似乱数
            float Random(float2 value)
            {
                return frac(sin(dot(value, float2(12.9898, 78.233))) * 43758.5453);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;

                // ==================================================
                // ----- Glitch -----
                // ==================================================
                // グリッチの帯を生成
                float glitchUV = uv.y * _GlitchDensity;
                float glitchID = floor(glitchUV);

                // 時間によるグリッチの更新
                float glitchTime = floor(_Time.y * _GlitchFrequency);

                // グリッチの発生判定
                float glitchRandom = Random(float2(glitchID, glitchTime));
                float glitchMask = 1.0 - step(_GlitchThreshold, glitchRandom);

                // ずれる方向と大きさを決定（-1 ～ 1）
                float glitchDirection = Random(float2(glitchID + 100.0, glitchTime)) * 2.0 - 1.0;

                // UV座標をずらす
                float2 sampleUV = uv;
                sampleUV.x += glitchDirection * glitchMask * _GlitchStrength;

                // テクスチャを取得
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(sampleUV));

                // UV範囲外は透明にする
                tex.a *= step(0.0, sampleUV.x) * step(sampleUV.x, 1.0);

                // ==================================================
                // ----- Scanline -----
                // ==================================================
                float scanlineUV = uv.y * _ScanlineDensity;

                float scanlineID = floor(scanlineUV);
                float scanlineLocal = frac(scanlineUV);

                // 画面上の1ピクセルあたりの変化量
                float pixelWidth = max(fwidth(scanlineUV), 0.0001);

                // 走査線の中心からの距離
                float scanlineDistance = abs(scanlineLocal - 0.5);
                float scanlineHalfWidth = _ScanlineWidth * 0.5;

                // 走査線の境界を滑らかにする
                float scanline = 1.0 - smoothstep(
                    scanlineHalfWidth - pixelWidth * 0.5,
                    scanlineHalfWidth + pixelWidth * 0.5,
                    scanlineDistance
                );

                // 解像できない細かさでは平均値に近づける
                float fade = smoothstep(0.5, 1.0, pixelWidth);
                scanline = lerp(scanline, _ScanlineWidth, fade);

                float scanlineFactor = lerp(1.0, scanline, _ScanlineStrength);

                // ==================================================
                // ----- Noise -----
                // ==================================================
                // ノイズの帯を生成
                float noiseUV = uv.y * _NoiseDensity;
                float noiseID = floor(noiseUV);

                // 時間によるノイズの更新
                float noiseTime = floor(_Time.y * _NoiseFrequency);

                // 帯ごとの乱数
                float noise = Random(float2(noiseID, noiseTime));

                // ノイズの発生判定
                float noiseMask = 1.0 - step(_NoiseThreshold, noise);

                // 透明度への反映
                float noiseFactor = 1.0 - noiseMask * _NoiseStrength;

                // ==================================================
                // ----- Color -----
                // ==================================================
                float3 color = tex.rgb * _Color.rgb;

                float alpha = tex.a
                            * _Color.a
                            * _Opacity
                            * scanlineFactor
                            * noiseFactor;

                return half4(color, alpha);
            }

            ENDHLSL
        }
    }
}