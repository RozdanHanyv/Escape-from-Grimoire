// A sheet of graph paper drawn without a texture. The lines are placed in world units, one cell per block by default, so in the 2D view
// they run along the edges of the blocks, and in the 3D view the sheet sits behind the level and drifts a little as the camera moves.
// The lines keep the same width in pixels at any distance and any screen size, because their width comes from the screen
// derivative of the position. Low noise shades the sheet as if it had been crumpled and smoothed out, and fine noise adds the grain.
// It is unlit, so the paper keeps its color whatever the light of the level.
Shader "EscapeFromGrimoire/PaperBackdrop"
{
    Properties
    {
        _PaperColor ("Paper Color", Color) = (0.96, 0.95, 0.92, 1)
        _LineColor ("Line Color", Color) = (0.62, 0.68, 0.76, 1)
        _MajorLineColor ("Major Line Color", Color) = (0.48, 0.55, 0.66, 1)
        _CellSize ("Cell Size (world units)", Float) = 1
        _MajorEvery ("Major Line Every N Cells (0 for none)", Float) = 5
        _LineWidth ("Line Width (pixels)", Range(0.5, 4)) = 1.2
        _MajorLineWidth ("Major Line Width (pixels)", Range(0.5, 6)) = 2
        _Crumple ("Crumple", Range(0, 1)) = 0.35
        _CrumpleScale ("Crumple Scale (world units)", Float) = 6
        _Grain ("Grain", Range(0, 0.2)) = 0.035
    }

    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off
        Lighting Off
        ZWrite On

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
                float3 world : TEXCOORD0;
            };

            fixed4 _PaperColor;
            fixed4 _LineColor;
            fixed4 _MajorLineColor;
            float _CellSize;
            float _MajorEvery;
            float _LineWidth;
            float _MajorLineWidth;
            float _Crumple;
            float _CrumpleScale;
            float _Grain;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // Smooth value noise between 0 and 1.
            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3 - 2 * f);
                float a = Hash(cell), b = Hash(cell + float2(1, 0));
                float c = Hash(cell + float2(0, 1)), d = Hash(cell + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // How much of this pixel a grid line covers, 1 on a line and 0 between, with a soft edge one pixel wide.
            float GridLine(float2 p, float widthPixels)
            {
                float2 perPixel = max(fwidth(p), 1e-5);
                float2 distance = abs(frac(p - 0.5) - 0.5) / perPixel;
                float nearest = min(distance.x, distance.y);
                return 1 - saturate(nearest - widthPixels * 0.5 + 0.5);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.world.xy / _CellSize;
                fixed4 color = _PaperColor;

                // Creases: the ridges of two octaves of noise, light on one side of a fold and dark on the other.
                float2 q = i.world.xy / _CrumpleScale;
                float n = Noise(q) * 0.65 + Noise(q * 2.3 + 17) * 0.35;
                float ridge = 1 - abs(2 * Noise(q * 1.7 + 5) - 1);
                float shade = (n - 0.5) * 0.18 - pow(ridge, 6) * 0.08;
                color.rgb *= 1 + shade * _Crumple;
                color.rgb *= 1 + (Hash(floor(i.world.xy * 64)) - 0.5) * _Grain;

                color.rgb = lerp(color.rgb, _LineColor.rgb, GridLine(p, _LineWidth) * _LineColor.a);
                if (_MajorEvery > 0)
                    color.rgb = lerp(color.rgb, _MajorLineColor.rgb, GridLine(p / _MajorEvery, _MajorLineWidth) * _MajorLineColor.a);
                color.a = 1;
                return color;
            }
            ENDCG
        }
    }
}
