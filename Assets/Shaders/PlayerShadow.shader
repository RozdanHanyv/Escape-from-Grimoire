// A soft dark ellipse for the shadow under the player, drawn on a quad without a texture.
// The alpha is highest at the centre and fades to nothing at the edge, so the shadow reads as a blob of soft ink on the paper.
// PlayerShadow sets _Alpha each frame, lower when the player is high above the ground.
// It is drawn just before the transparent sprites, so the sprites of the player stand over it, and it is tested against the depth of the world
// so a block in front of the shadow hides it.
Shader "EscapeFromGrimoire/PlayerShadow"
{
    Properties
    {
        _Color ("Color", Color) = (0.12, 0.1, 0.18, 1)
        _Alpha ("Alpha", Range(0, 1)) = 0.5
        _Softness ("Softness (0 hard edge, 1 soft)", Range(0.05, 1)) = 0.7
    }

    SubShader
    {
        Tags { "Queue" = "Transparent-1" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Cull Off
        Lighting Off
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
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            fixed4 _Color;
            float _Alpha;
            float _Softness;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // 0 at the centre of the quad and 1 at the middle of each edge, so the ellipse fills the quad.
                float d = length((i.uv - 0.5) * 2.0);
                float edge = saturate((1.0 - d) / max(_Softness, 0.05));
                fixed4 color = _Color;
                color.a = _Alpha * edge * edge * (3.0 - 2.0 * edge);
                return color;
            }
            ENDCG
        }
    }
}
