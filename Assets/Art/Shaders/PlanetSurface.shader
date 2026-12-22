// Draws a planet whose picture is smaller than the screen area it covers. The picture is read with a
// cubic filter, the edge between ground and space is made crisp again from the alpha channel, and
// a tiling detail texture in world scale adds the fine marks the picture has no pixels for.
// The planet's glow (alpha below 0.44) stays a soft glow. The collider is not affected.
Shader "CosmicRumble/PlanetSurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _DetailTex ("Detail (grey = no change)", 2D) = "gray" {}
        _DetailStrength ("Detail strength", Range(0, 2)) = 0.7
        _DetailTiling ("Detail tiles over the picture", Float) = 6.4
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "CanUseSpriteAtlas" = "False" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4    _MainTex_TexelSize;
            sampler2D _DetailTex;
            fixed4    _Color;
            half      _DetailStrength;
            float     _DetailTiling;

            struct Input  { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varying { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            Varying Vert(Input v)
            {
                Varying o;
                o.pos   = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv    = v.uv;
                return o;
            }

            // Cubic B-spline from four bilinear reads.
            half4 Cubic(float2 uv)
            {
                float2 p  = uv * _MainTex_TexelSize.zw - 0.5;
                float2 f  = frac(p);
                float2 i  = p - f;
                float2 f2 = f * f, f3 = f2 * f;
                float2 w0 = (1 - f) * (1 - f) * (1 - f) / 6;
                float2 w1 = (4 - 6 * f2 + 3 * f3) / 6;
                float2 w3 = f3 / 6;
                float2 w2 = 1 - w0 - w1 - w3;
                float2 g0 = w0 + w1, g1 = w2 + w3;
                float2 a  = (i - 0.5 + w1 / g0) * _MainTex_TexelSize.xy;
                float2 b  = (i + 1.5 + w3 / g1) * _MainTex_TexelSize.xy;
                return (tex2Dlod(_MainTex, float4(a.x, a.y, 0, 0)) * g0.x + tex2Dlod(_MainTex, float4(b.x, a.y, 0, 0)) * g1.x) * g0.y
                     + (tex2Dlod(_MainTex, float4(a.x, b.y, 0, 0)) * g0.x + tex2Dlod(_MainTex, float4(b.x, b.y, 0, 0)) * g1.x) * g1.y;
            }

            half4 Frag(Varying i) : SV_Target
            {
                half4 c     = Cubic(i.uv);
                half  width = max(0.09, fwidth(c.a) * 0.7);
                half  body  = smoothstep(0.5 - width, 0.5 + width, c.a);
                half  alpha = body + min(c.a, 0.44) * (1 - body);
                half  mark  = tex2D(_DetailTex, i.uv * _DetailTiling).r * 2 - 1;
                c.rgb *= max(0, 1 + mark * _DetailStrength * body);
                alpha *= i.color.a;
                return half4(c.rgb * i.color.rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
