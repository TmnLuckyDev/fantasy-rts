// AI-319: WC3-style occlusion silhouette. Drawn last over a unit's own sprite shape, only where the stencil still holds 1 (an occluder was drawn after the unit),
// as a seat colour fill at _Alpha with a seat colour outline and a light edge (AI-377; AI-448 keeps all of it inside the shape). Pixels where the unit stands in front keep stencil 0 and show nothing.
Shader "AshAndIron/OcclusionSilhouette"
{
    Properties { [PerRendererData] _MainTex ("Sprite", 2D) = "white" {} _Colour ("Seat colour", Color) = (.2, .4, .9, 1) _Alpha ("Alpha", Float) = .3 _Halo ("AI-448 comparison: the old edge outside the shape", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Stencil { Ref 1 Comp Equal Pass Zero } // AI-330: clears the stencil it draws on, so overlapping silhouettes never stack into a block
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Colour; float _Alpha, _Halo; float4 _MainTex_TexelSize;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            // AI-377: outline silhouette. Fill at _Alpha (.12-.15), a 2 screen px seat colour band just inside the shape edge, and a 1 screen px light edge just outside it.
            // Offsets come from the screen-space uv derivative, so the widths hold at every zoom. Only drawn where the stencil is 1, i.e. behind a building.
            float Sa(float2 uv) { return tex2D(_MainTex, uv).a; }
            float Ring(float2 uv, float2 s, bool wantMax)
            {
                float r = Sa(uv + float2(s.x, 0)); r = wantMax ? max(r, Sa(uv - float2(s.x, 0))) : min(r, Sa(uv - float2(s.x, 0)));
                float v = Sa(uv + float2(0, s.y)); v = wantMax ? max(v, Sa(uv - float2(0, s.y))) : min(v, Sa(uv - float2(0, s.y)));
                float dg = Sa(uv + s * .7071), dh = Sa(uv - s * .7071), di = Sa(uv + float2(s.x, -s.y) * .7071), dj = Sa(uv + float2(-s.x, s.y) * .7071);
                return wantMax ? max(max(r, v), max(max(dg, dh), max(di, dj))) : min(min(r, v), min(min(dg, dh), min(di, dj)));
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a;
                float2 px = float2(abs(ddx(i.uv.x)) + abs(ddy(i.uv.x)), abs(ddx(i.uv.y)) + abs(ddy(i.uv.y))); // uv per screen pixel
                if (a >= .08)
                {
                    if (_Halo < .5 && Ring(i.uv, px, false) < .08) return fixed4(.97, .94, .82, .95 * i.color.a); // AI-448: 1 px light edge, inside the shape
                    if (Ring(i.uv, px * (_Halo < .5 ? 3.5 : 2), false) < .08) return fixed4(_Colour.rgb, .95 * i.color.a); // seat colour outline
                    return fixed4(_Colour.rgb, _Alpha * i.color.a);
                }
                clip(_Halo - .5); // nothing is drawn outside the shape, so a unit in front of an occluder gets no halo
                clip(Ring(i.uv, px, true) - .08);
                return fixed4(.97, .94, .82, .9 * i.color.a);
            }
            ENDCG
        }
    }
}
