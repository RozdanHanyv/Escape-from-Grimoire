// Draws only a ring around the shapes of a silhouette texture, like the white border of a paper cut out or a sticker.
// PlayerOutline renders the player alone into the texture and draws this shader on a quad in the world that faces the camera
// at the depth of the player. The quad reads the texture at its own position on the screen, so the ring lands around the player,
// and its depth test hides the ring behind any block, grass or plant in front of the player, the way the sprites of the player are hidden.
// Inside the silhouette it draws nothing, because the level camera already draws the player there.
// The ring has a main color and, when _EdgeWidth is above zero, a thin second color around it.
Shader "EscapeFromGrimoire/PlayerOutline"
{
    Properties
    {
        _MainTex ("Silhouette", 2D) = "black" {}
        _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        _Thickness ("Thickness (pixels at 1080p)", Range(0, 32)) = 8
        _EdgeColor ("Edge Color", Color) = (0.15, 0.15, 0.15, 1)
        _EdgeWidth ("Edge Width (pixels at 1080p)", Range(0, 16)) = 0
        _AlphaCutoff ("Alpha Cutoff", Range(0.01, 1)) = 0.1
        _PixelScale ("Pixel Scale", Float) = 1
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Cull Off
        Lighting Off
        // Tested against the depth of the world but not written, so what stands in front hides the ring and the ring hides nothing.
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _OutlineColor;
            fixed4 _EdgeColor;
            float _Thickness;
            float _EdgeWidth;
            float _AlphaCutoff;
            float _PixelScale;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                // The texture covers the whole screen, so the place of this pixel on the screen is its place in the texture.
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            // 1 where the silhouette covers the pixel. The cutoff skips the soft fringe of the sprites, which would leave a gap.
            float Solid(float2 uv)
            {
                return step(_AlphaCutoff, tex2D(_MainTex, uv).a);
            }

            // 1 when the silhouette is within this many pixels. It looks in 16 directions at a third, two thirds and the whole
            // of the radius, so a thin part or a sharp corner is not missed between two directions.
            float Near(float2 uv, float radius)
            {
                float hit = 0;
                [unroll] for (int i = 0; i < 16; i++)
                {
                    float angle = i * 0.39269908; // 2 pi / 16
                    float2 reach = float2(cos(angle), sin(angle)) * _MainTex_TexelSize.xy * radius;
                    [unroll] for (int k = 1; k <= 3; k++)
                        hit = max(hit, Solid(uv + reach * (k / 3.0)));
                }
                return hit;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.screen.xy / i.screen.w;
                float inside = Solid(uv);
                float thickness = _Thickness * _PixelScale;
                float edgeWidth = _EdgeWidth * _PixelScale;
                float main = thickness > 0 ? Near(uv, thickness) : 0;
                float outer = edgeWidth > 0 ? Near(uv, thickness + edgeWidth) : main;
                fixed4 color = lerp(_EdgeColor, _OutlineColor, main);
                color.a *= outer * (1 - inside);
                return color;
            }
            ENDCG
        }
    }
}
