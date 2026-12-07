// AI-151 instance ladder self-test (ai-150 2.10). Each instance writes one pixel of a 32x32 target at its slot
// (slot = instance matrix translation x). R = drawn, G = the RGBA32F instance texture returned the slot (VTF works),
// B = unity_InstanceID + _SelfBase equals the slot (instance id is reliable for this batch size).
Shader "AshAndIron/Scale/SelfTest"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap nolodfade
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_InstTex);
            float4 _InstTexSize;
            float _SelfBase;

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; half4 col : COLOR; };

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                float4x4 m = UNITY_MATRIX_M;
                int slot = (int)(m._m03 + 0.5);
                int w = (int)_InstTexSize.x;
                float4 t = LOAD_TEXTURE2D_LOD(_InstTex, int2((slot * 2) % w, (slot * 2) / w), 0);
                float px = (slot % 32) + v.positionOS.x;
                float py = (slot / 32) + v.positionOS.y;
                o.positionCS = float4(px / 16.0 - 1.0, py / 16.0 - 1.0, 0.5, 1.0);
                #if defined(UNITY_INSTANCING_ENABLED)
                    float idOk = (int)(unity_InstanceID + _SelfBase + 0.5) == slot ? 1.0 : 0.0;
                #else
                    float idOk = 0.0;
                #endif
                o.col = half4(1.0, abs(t.x - slot) < 0.5 ? 1.0 : 0.0, idOk, 1.0);
                return o;
            }

            half4 frag(Varyings i) : SV_Target { return i.col; }
            ENDHLSL
        }
    }
}
