// AI-151 lab terrain. Base: painted vertex colour with baked AO (rgb), AO also in alpha.
// SCALE_LOOKS: 4-layer painted splat (grass, dirt/road, rock, water) from vertex weights (uv1, smoothed per corner), one fetch of a procedural
// painted detail texture (r grass strokes, g dirt grain, b rock cracks, a water ripple), baked half-Lambert from one fixed light. No real-time lights.
Shader "AshAndIron/Scale/Terrain"
{
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Terrain"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ SCALE_LOOKS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_Detail); SAMPLER(sampler_Detail);
            half4 _LightDir;   // xyz towards light, w ambient
            float _ScaleTime;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half4 splat : TEXCOORD1; half3 normalWS : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.color.rgb = SRGBToLinear(v.color.rgb);
                o.uv = v.uv0;
                o.splat = v.uv1;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
            #if defined(SCALE_LOOKS)
                half4 d = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, i.uv * 0.25);
                half4 d2 = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, i.uv * 0.061 + 0.37);
                half3 grass = lerp(half3(0.075, 0.16, 0.035), half3(0.20, 0.31, 0.075), saturate(d.r * 0.8 + d2.r * 0.4));
                half3 dirt = lerp(half3(0.20, 0.13, 0.065), half3(0.36, 0.26, 0.15), d.g);
                half3 rock = lerp(half3(0.13, 0.12, 0.11), half3(0.30, 0.28, 0.25), d.b);
                half ripple = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, i.uv * 0.2 + float2(_ScaleTime * 0.02, _ScaleTime * 0.011)).a;
                half3 water = lerp(half3(0.02, 0.07, 0.11), half3(0.10, 0.22, 0.28), ripple);
                half4 w = i.splat / max(0.001, dot(i.splat, half4(1, 1, 1, 1)));
                half3 albedo = grass * w.x + dirt * w.y + rock * w.z + water * w.w;
                // 40 % of the per-kind base colour keeps forest (impassable) dark and the grass value below the ochre team.
                albedo = lerp(albedo, i.color.rgb, 0.4h);
                half ndl = dot(normalize(i.normalWS), normalize(_LightDir.xyz)) * 0.5h + 0.5h;
                half3 col = albedo * (_LightDir.w + (1.0h - _LightDir.w) * ndl * ndl) * 1.15h * i.color.a;   // gain keeps painted grass near the unlit palette value (sRGB ~0.4,0.5,0.25)
                return half4(col, 1);
            #else
                return half4(i.color.rgb, 1);
            #endif
            }
            ENDHLSL
        }
    }
}
