// AI-319: the plain alpha-blended sprite (what Sprites-Default draws) plus a stencil write of 1 on opaque pixels. Trees, rocks, mines, quarries and default-art structures use it,
// so OcclusionSilhouette can redraw a unit's covered part on top.
Shader "AshAndIron/OccluderSprite"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} _StencilRef ("Stencil", Float) = 1 _StencilComp ("AI-397 compare", Float) = 8 _StencilPass ("AI-397 pass", Float) = 2 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Stencil { Ref [_StencilRef] Comp [_StencilComp] Pass [_StencilPass] }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                clip(c.a - .2);
                return c * i.color;
            }
            ENDCG
        }
    }
}
