Shader "Diverace/GoalCelebration"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination", Float) = 10
        [NoScaleOffset] _SmokeLookup ("Smoke lookup", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha [_Dst]
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma shader_feature_local _ GOAL_SMOKE
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_SmokeLookup);
            SAMPLER(sampler_SmokeLookup);
            struct V { float4 pos : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct F { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            F vert(V v)
            {
                F o;
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            half4 frag(F i) : SV_Target
            {
                half4 c = i.color;
                #ifdef GOAL_SMOKE
                    // R stores noise, G stores the radial opacity divided by its maximum.
                    half2 smoke = SAMPLE_TEXTURE2D(_SmokeLookup, sampler_SmokeLookup, i.uv).rg;
                    c.a *= smoke.g * 1.4h;
                    c.rgb *= 0.65h + smoke.r;
                #else
                    float2 p = i.uv * 2 - 1;
                    float r = dot(p,p);
                    c.rgb = lerp(c.rgb*2.2, float3(3,3,3), saturate(1-r*12));
                    c.a *= exp2(-6*r)*saturate(1-r);
                #endif
                return c;
            }
            ENDHLSL
        }
    }
}
