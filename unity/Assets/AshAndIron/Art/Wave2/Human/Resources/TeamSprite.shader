// AI-302b: team-recolour sprite. final = lerp(base, ramp(lum), mask.r), mask.g uses the light step, mask.b is added at 100 percent.
// One material per seat (four). Vertex colour (SpriteRenderer.color) stays free for hit flash, concealment and death fade.
Shader "AshAndIron/TeamSprite"
{
    Properties
    {
        _MainTex ("Colour atlas", 2D) = "white" {}
        _MaskTex ("Team mask atlas (R primary, G trim, B glow)", 2D) = "black" {}
        _Shadow ("Seat shadow", Color) = (.114, .247, .620, 1)
        _Base ("Seat base", Color) = (.184, .427, .878, 1)
        _Light ("Seat light", Color) = (.471, .659, 1, 1)
        _Paint ("AI-455: share of the seat colour on the masked parts", Float) = 1
        _Flash ("AI-455: hit flash towards white", Float) = 0
        _Rim ("AI-469: light seat outline round the body", Float) = 0
        _Dark ("Dark seat (1) or bright seat (0)", Float) = 1
        _StencilRef ("AI-319 occlusion stencil: 1 for buildings, 2 for units", Float) = 2
        _StencilComp ("AI-397: 8 always, 6 not equal (a faded roof skips unit pixels)", Float) = 8
        _StencilPass ("AI-397: 2 replace, 0 keep", Float) = 2
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Stencil { Ref [_StencilRef] Comp [_StencilComp] Pass [_StencilPass] } // AI-319: buildings write 1, units write 2 (not 1) where they stand in front; OcclusionSilhouette draws where 1 is left
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _MaskTex;
            fixed4 _Shadow, _Base, _Light;
            float _Dark, _Paint, _Flash, _Rim;
            float4 _MainTex_TexelSize;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            fixed3 Ramp(float lum)
            {
                float l = saturate((lum - .18) / .62);
                l = saturate(_Dark > .5 ? l * .8 - .04 : l + .4); // dark seats darker, Marigold lighter (AI-302b section 8)
                return l < .5 ? lerp(_Shadow.rgb, _Base.rgb, l * 2) : lerp(_Base.rgb, _Light.rgb, (l - .5) * 2);
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                clip(c.a - .08); // only the body writes stencil
                fixed3 m = tex2D(_MaskTex, i.uv).rgb;
                float lum = dot(c.rgb, float3(.2126, .7152, .0722));
                fixed3 rgb = lerp(c.rgb, Ramp(lum), m.r);
                rgb = lerp(rgb, Ramp(lum + .25), m.g);
                rgb = lerp(lerp(c.rgb, rgb, _Paint), fixed3(1, .97, .9), _Flash * (1 - .85 * max(m.r, m.g))); // AI-476: the seat's parts stay its colour
                if (_Rim > .5) // AI-469: texels at the edge of the body take the light seat step: own against enemy by value
                {
                    float2 t = _MainTex_TexelSize.xy * 2;
                    float edge = min(min(tex2D(_MainTex, i.uv + float2(t.x, 0)).a, tex2D(_MainTex, i.uv - float2(t.x, 0)).a),
                                     min(tex2D(_MainTex, i.uv + float2(0, t.y)).a, tex2D(_MainTex, i.uv - float2(0, t.y)).a));
                    if (edge < .5) rgb = lerp(_Light.rgb, fixed3(1, 1, 1), .2);
                }
                return fixed4(rgb, c.a) * i.color;
            }
            ENDCG
        }
    }
}
