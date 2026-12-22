// AI-319: WC3-style occlusion silhouette. Drawn last over a unit's own sprite shape, only where the stencil still holds 1 (an occluder was drawn after the unit),
// as a flat seat colour at _Alpha. Pixels where the unit stands in front keep stencil 0 and show nothing.
Shader "AshAndIron/OcclusionSilhouette"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} _Colour ("Seat colour", Color) = (.2, .4, .9, 1) _Alpha ("Alpha", Float) = .55 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Stencil { Ref 1 Comp Equal Pass Keep }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Colour; float _Alpha;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a;
                clip(a - .08);
                return fixed4(_Colour.rgb, _Alpha * i.color.a);
            }
            ENDCG
        }
    }
}
