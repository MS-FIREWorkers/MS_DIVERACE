/*
    UI_Glitch.shader
    20261218  hanaue sho
*/

Shader "Custom/UI/Glitch"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)

        [Header(Glitch)]
        _GlitchStrength ("Glitch Strength", Range(0, 1)) = 0
        _GlitchOffset ("Glitch Offset", Range(0, 0.5)) = 0.1
        _GlitchDensity ("Glitch Density", Range(1, 200)) = 30
        _GlitchSpeed ("Glitch Speed", Range(0, 60)) = 20
        _GlitchProbability ("Glitch Probability", Range(0, 1)) = 0.5

        [Header(RGB Shift)]
        _RGBShift ("RGB Shift", Range(0, 0.1)) = 0.015

        [Header(Alpha)]
        _NoiseThreshold ("Noise Threshold", Range(0, 1)) = 0.3
        _Alpha ("Alpha", Range(0, 1)) = 1

        [Header(Time)]
        [Toggle] _UseCustomTime ("Use Custom Time", Float) = 0
        _EffectTime ("Effect Time", Float) = 0

        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)]
        _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "False"
        }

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

        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "UI_Glitch"

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 localPosition : TEXCOORD1;
            };

            sampler2D _MainTex;

            float4 _Color;
            float4 _ClipRect;
            float4 _TextureSampleAdd;

            float _GlitchStrength;
            float _GlitchOffset;
            float _GlitchDensity;
            float _GlitchSpeed;
            float _GlitchProbability;

            float _RGBShift;

            float _NoiseThreshold;
            float _Alpha;

            float _UseCustomTime;
            float _EffectTime;


            // ==================================================
            // ----- Random -----
            // ==================================================
            float Random(float2 seed)
            {
                return frac(sin(dot(seed, float2(127.1, 311.7))) * 43758.5453);
            }


            // ==================================================
            // ----- Texture Sampling -----
            // ==================================================
            float4 SampleTexture(float2 uv)
            {
                // UV範囲外は透明として扱う
                float2 inside = step(0.0, uv) * step(uv, 1.0);

                float4 col = tex2D(_MainTex, saturate(uv));
                col += _TextureSampleAdd;

                return col * inside.x * inside.y;
            }


            // ==================================================
            // ----- Vertex -----
            // ==================================================
            v2f vert(appdata v)
            {
                v2f o;

                o.vertex = UnityObjectToClipPos(v.vertex);
                o.localPosition = v.vertex;
                o.uv = v.uv;
                o.color = v.color * _Color;

                return o;
            }


            // ==================================================
            // ----- Fragment -----
            // ==================================================
            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;

                float strength = saturate(_GlitchStrength);


                // --------------------------------------------------
                // ----- Time -----
                // --------------------------------------------------
                float time = lerp(_Time.y, _EffectTime, saturate(_UseCustomTime));
                float timeStep = floor(time * _GlitchSpeed);


                // --------------------------------------------------
                // ----- Horizontal Glitch -----
                // --------------------------------------------------
                float band = floor(uv.y * _GlitchDensity);

                float bandRandom = Random(float2(band, timeStep));
                float offsetRandom = Random(float2(band + 13.7, timeStep));

                float glitchMask = step(1.0 - _GlitchProbability, bandRandom);

                float offset = offsetRandom * 2.0 - 1.0;

                uv.x += offset * _GlitchOffset * strength * glitchMask;


                // --------------------------------------------------
                // ----- RGB Shift -----
                // --------------------------------------------------
                float rgbShift = _RGBShift * strength;

                float4 colR = SampleTexture(uv + float2(rgbShift, 0.0));
                float4 colG = SampleTexture(uv);
                float4 colB = SampleTexture(uv - float2(rgbShift, 0.0));

                // RGBごとにアルファを反映
                float3 rgb = float3(
                    colR.r * colR.a,
                    colG.g * colG.a,
                    colB.b * colB.a
                );

                float alpha = max(colR.a, max(colG.a, colB.a));


                // --------------------------------------------------
                // ----- Noise Trimming -----
                // --------------------------------------------------
                float noise = Random(float2(band + 57.3, timeStep + 19.1));

                float threshold = _NoiseThreshold * strength;
                float noiseMask = step(threshold, noise);


                // --------------------------------------------------
                // ----- Alpha -----
                // --------------------------------------------------
                float opacity = noiseMask * _Alpha * i.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                opacity *= UnityGet2DClipping(i.localPosition.xy, _ClipRect);
                #endif

                alpha *= opacity;
                rgb *= i.color.rgb * opacity;

                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - 0.001);
                #endif

                return float4(rgb, alpha);
            }

            ENDHLSL
        }
    }
}