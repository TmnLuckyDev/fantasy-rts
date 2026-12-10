// AI-151 instanced overlay quads (ai-150 2.11). Slot = instance matrix translation x; data from _OvTex:
// texel 2s = (x, y, z, kind), texel 2s+1 = (sizeX, sizeY, fill, team). Kinds: 0 blob shadow (flat), 1 HP bar, 2 battalion banner, 3 hit flash (billboards).
Shader "AshAndIron/Scale/Overlay"
{
    Properties
    {
        _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "Overlay"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap nolodfade
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_OvTex);
            float4 _OvTexSize;
            half4 _TeamColors[2];

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation half4 info : TEXCOORD1; };

            float4 Fetch(int texel)
            {
                int w = (int)_OvTexSize.x;
                return LOAD_TEXTURE2D_LOD(_OvTex, int2(texel % w, texel / w), 0);
            }

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                float4x4 m = UNITY_MATRIX_M;
                int slot = (int)(m._m03 + 0.5);
                float4 a = Fetch(slot * 2);
                float4 b = Fetch(slot * 2 + 1);
                int kind = (int)(a.w + 0.5);
                float3 world;
                if (kind == 0)
                {
                    world = a.xyz + float3(v.positionOS.x * b.x, 0, v.positionOS.z * b.y);
                }
                else
                {
                    // Camera-facing billboard: right and up from the view matrix.
                    float3 right = UNITY_MATRIX_V[0].xyz;
                    float3 up = UNITY_MATRIX_V[1].xyz;
                    world = a.xyz + right * (v.positionOS.x * b.x) + up * (v.positionOS.z * b.y);
                }
                o.positionCS = TransformWorldToHClip(world);
                o.uv = v.uv;
                o.info = half4(kind, b.z, b.w, 0);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                int kind = (int)(i.info.x + 0.5);
                float2 c = i.uv * 2.0 - 1.0;
                int team = (int)(i.info.z + 0.5);
                half3 tc = _TeamColors[team & 1].rgb;
                if (kind == 0)
                {
                    // Soft blob shadow.
                    float r = saturate(1.0 - dot(c, c));
                    return half4(0.03, 0.05, 0.02, r * r * 0.55);
                }
                if (kind == 1)
                {
                    // HP bar: dark back, fill from per-instance data, green to red.
                    float fill = i.info.y;
                    half3 col = i.uv.x <= fill ? lerp(half3(0.85, 0.18, 0.1), half3(0.35, 0.85, 0.25), fill) : half3(0.08, 0.08, 0.08);
                    float border = step(0.12, i.uv.y) * step(i.uv.y, 0.88);
                    return half4(lerp(half3(0, 0, 0), col, border), 0.92);
                }
                if (kind == 2)
                {
                    // Battalion banner pip: team diamond with a dark rim; strength bar along the bottom; retreating banners pulse white.
                    float d = abs(c.x) + abs(c.y - 0.15);
                    float strength = i.info.y;
                    if (i.uv.y < 0.16) return i.uv.x <= strength ? half4(tc * 1.2, 0.95) : half4(0.05, 0.05, 0.05, 0.85);
                    if (d > 0.8) discard;
                    half3 col = d > 0.62 ? half3(0.04, 0.04, 0.04) : tc;
                    if (team >= 2) col = lerp(col, half3(1, 1, 1), 0.35);
                    return half4(col, 0.95);
                }
                // Hit flash: bright star fading out.
                float s = saturate(1.0 - length(c) * 1.2);
                float star = saturate(1.0 - min(abs(c.x), abs(c.y)) * 6.0) * saturate(1.0 - length(c));
                float alpha = saturate(s * s + star) * i.info.y;
                return half4(lerp(half3(1, 0.85, 0.5), tc, 0.25), alpha);
            }
            ENDHLSL
        }
    }
}
