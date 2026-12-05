// Outlines the hovered player ship tile along its real shape.
// A pixel is outline if it is solid and one of its 4 neighbours is see-through,
// so triangles and other non-square tiles get an outline on their actual edges.
Shader "Pulsar/TileHoverOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        _OutlineThickness ("Outline Thickness (pixels)", Range(0.5, 4)) = 1
        // Set from C#: this sprite's area in the texture (min xy, max zw)
        [HideInInspector] _UVRect ("UV Rect", Vector) = (0, 0, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define ALPHA_THRESHOLD 0.1

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize; // size of one pixel, filled in by Unity
                half4 _OutlineColor;
                half _OutlineThickness;
                float4 _UVRect;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            // Alpha at uv. Anything outside this sprite counts as see-through.
            half Alpha(float2 uv)
            {
                bool inside = all(uv >= _UVRect.xy) && all(uv <= _UVRect.zw);
                return inside ? SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a : 0;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 o = _MainTex_TexelSize.xy * _OutlineThickness;

                // Most see-through of the 4 neighbours (right, left, up, down)
                half neighbour = min(
                    min(Alpha(i.uv + float2(o.x, 0)), Alpha(i.uv - float2(o.x, 0))),
                    min(Alpha(i.uv + float2(0, o.y)), Alpha(i.uv - float2(0, o.y))));

                // Outline = solid pixel next to a see-through one
                half isOutline = step(ALPHA_THRESHOLD, Alpha(i.uv))
                                 * step(neighbour, ALPHA_THRESHOLD);

                return half4(_OutlineColor.rgb, _OutlineColor.a * isOutline);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
