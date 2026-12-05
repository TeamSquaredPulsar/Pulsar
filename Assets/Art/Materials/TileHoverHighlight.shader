// Solid outline around the hovered player ship tile.
// Used by ShipTileHoverHighlight.cs, which sets _HalfSize from the sprite's bounds.
Shader "Pulsar/TileHoverOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        _OutlineWidth ("Outline Width", Range(0.01, 0.5)) = 0.08
        // Set per renderer from C# (sprite.bounds.extents)
        [HideInInspector] _HalfSize ("Half Size", Vector) = (0.5, 0.5, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "CanUseSpriteAtlas" = "True"
        }

        // Normal transparency: solid outline, see-through middle
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define HALF_SIZE_EPSILON 1e-4

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 localPos : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _OutlineColor;
                half _OutlineWidth;
                float4 _HalfSize;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = TRANSFORM_TEX(input.uv, _MainTex);
                o.color = input.color;
                o.localPos = input.positionOS.xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);

                // 0 at the tile centre, 1 at its edge
                float2 n = abs(i.localPos / max(_HalfSize.xy, HALF_SIZE_EPSILON));
                float distToEdge = 1.0 - max(n.x, n.y);

                // 1 inside the outline band, 0 everywhere else
                half isOutline = step(distToEdge, _OutlineWidth);

                half alpha = isOutline * tex.a * i.color.a * _OutlineColor.a;
                return half4(_OutlineColor.rgb, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
