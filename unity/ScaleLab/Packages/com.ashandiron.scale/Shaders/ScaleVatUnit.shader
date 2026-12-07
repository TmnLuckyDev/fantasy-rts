// AI-151 VAT army shader (URP, unlit-based, one pass, no real-time lights, no shadow casting).
// Per-instance data: the instance matrix only carries the slot index in its translation x (so internal batch splits cannot
// shift it); everything else is read from _InstTex with texelFetch: texel 2s = (worldX, worldY, worldZ, heading rad),
// texel 2s+1 = (clip id, clip start time s, team, flags). Clip time uses _ScaleTime = (tick + alpha) * 0.05.
Shader "AshAndIron/Scale/VatUnit"
{
    Properties
    {
        _Scale ("Model scale", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "VatUnit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap nolodfade
            #pragma multi_compile_local _ SCALE_LOOKS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            TEXTURE2D(_PosTex);
            TEXTURE2D(_NrmTex);
            TEXTURE2D(_InstTex);
            float4 _VatInfo;          // vertex count, frame count, fps
            float4 _Clips[8];         // first frame, frame count, loop, hit frame
            float4 _InstTexSize;      // width, height
            float _ScaleTime;
            float _Scale;
            half4 _TeamColors[2];
            half4 _LightDir;          // xyz = direction towards the light (world), w = ambient
            half4 _RimColor;          // rgb, a = strength

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 albedo : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half3 viewWS : TEXCOORD2;
                half4 extra : TEXCOORD3;    // x = team, y = flags
            };

            float4 FetchInst(int texel)
            {
                int w = (int)_InstTexSize.x;
                return LOAD_TEXTURE2D_LOD(_InstTex, int2(texel % w, texel / w), 0);
            }

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                float4x4 m = UNITY_MATRIX_M;
                int slot = (int)(m._m03 + 0.5);
                float4 a = FetchInst(slot * 2);
                float4 b = FetchInst(slot * 2 + 1);

                int clip = (int)(b.x + 0.5);
                float4 ci = _Clips[clip];
                float ft = max(0.0, _ScaleTime - b.y) * _VatInfo.z;
                int count = (int)(ci.y + 0.5);
                float f = ci.z > 0.5 ? fmod(ft, ci.y) : min(ft, ci.y - 1.0);
                int f0 = (int)floor(f);
                float fr = f - f0;
                int f1 = ci.z > 0.5 ? (f0 + 1) % count : min(f0 + 1, count - 1);
                int first = (int)(ci.x + 0.5);
                int vid = (int)(v.uv1.x + 0.5);
                float3 p = lerp(LOAD_TEXTURE2D_LOD(_PosTex, int2(vid, first + f0), 0).xyz, LOAD_TEXTURE2D_LOD(_PosTex, int2(vid, first + f1), 0).xyz, fr);
                float3 n = lerp(LOAD_TEXTURE2D_LOD(_NrmTex, int2(vid, first + f0), 0).xyz, LOAD_TEXTURE2D_LOD(_NrmTex, int2(vid, first + f1), 0).xyz, fr) * 2.0 - 1.0;

                float sh, ch;
                sincos(a.w, sh, ch);
                // Model forward +Z rotated to heading (0 = +Z, clockwise seen from above).
                float3 pr = float3(p.x * ch + p.z * sh, p.y, -p.x * sh + p.z * ch) * _Scale;
                float3 nr = float3(n.x * ch + n.z * sh, n.y, -n.x * sh + n.z * ch);
                float3 world = a.xyz + pr;
                o.positionCS = TransformWorldToHClip(world);

                half3 baseCol = SRGBToLinear(v.color.rgb);
                int team = (int)(b.z + 0.5);
                o.albedo = lerp(baseCol, baseCol * _TeamColors[team].rgb * 1.15, v.color.a);
                o.normalWS = normalize(nr);
                o.viewWS = normalize(GetCameraPositionWS() - world);
                o.extra = half4(team, b.w, 0, 0);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                // Cheap half-Lambert from one fixed light direction (no real-time lights).
                half ndl = dot(n, normalize(_LightDir.xyz)) * 0.5h + 0.5h;
                half3 col = i.albedo * (_LightDir.w + (1.0h - _LightDir.w) * ndl * ndl);
            #if defined(SCALE_LOOKS)
                // Rim term from the VAT normal for silhouette separation (ai-150 2.12).
                half rim = pow(saturate(1.0h - dot(n, normalize(i.viewWS))), 3.0h);
                col += _RimColor.rgb * rim * _RimColor.a;
            #endif
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
