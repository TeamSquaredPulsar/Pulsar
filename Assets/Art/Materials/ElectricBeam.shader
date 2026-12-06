Shader "Pulsar/ElectricBeam"
{
    // Additive electric beam for LineRenderers.
    // The beam colour comes from the LineRenderer's start/end colour (heat colour).
    // UV.x runs along the beam (0 = coil, 1 = target), UV.y runs across it.
    Properties
    {
        [Header(Shape)]
        _CoreWidth ("Core Width", Range(0.01, 1)) = 0.2
        _GlowFalloff ("Glow Falloff", Range(0.5, 8)) = 2

        [Header(Brightness)]
        _CoreBrightness ("Core Brightness", Range(0, 5)) = 1.5
        _GlowBrightness ("Glow Brightness", Range(0, 5)) = 1.5

        [Header(Flicker)]
        _FlickerScale ("Flicker Scale", Float) = 20
        _FlickerSpeed ("Flicker Speed", Float) = 30
        _FlickerStrength ("Flicker Strength", Range(0, 1)) = 0.7

        [Header(Pulses travelling from the coil)]
        _PulseCount ("Pulse Count", Float) = 3
        _PulseSpeed ("Pulse Speed", Float) = 4
        _PulseWidth ("Pulse Width", Range(0.01, 1)) = 0.15
        _PulseBrightness ("Pulse Brightness", Range(0, 5)) = 1.5
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        // Additive: light adds up, so it glows on dark backgrounds
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define BEAM_CENTER 0.5
            #define CENTER_TO_EDGE_SCALE 2.0
            #define HASH_SEED 43758.5453

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float _CoreWidth;
                float _GlowFalloff;
                float _CoreBrightness;
                float _GlowBrightness;
                float _FlickerScale;
                float _FlickerSpeed;
                float _FlickerStrength;
                float _PulseCount;
                float _PulseSpeed;
                float _PulseWidth;
                float _PulseBrightness;
            CBUFFER_END

            // Cheap random number for a whole number input
            float Hash(float n)
            {
                return frac(sin(n) * HASH_SEED);
            }

            // Smooth 1D random wave
            float Noise(float x)
            {
                float cell = floor(x);
                float t = smoothstep(0.0, 1.0, frac(x));
                return lerp(Hash(cell), Hash(cell + 1.0), t);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 0 in the middle of the beam, 1 at its edges
                float across = abs(input.uv.y - BEAM_CENTER) * CENTER_TO_EDGE_SCALE;

                float glow = pow(saturate(1.0 - across), _GlowFalloff);
                float core = 1.0 - smoothstep(0.0, _CoreWidth, across);

                // Brightness flickers along the beam and over time
                float wave = Noise(input.uv.x * _FlickerScale - _Time.y * _FlickerSpeed);
                float flicker = lerp(1.0, wave, _FlickerStrength);

                // Bright bands moving from the coil (uv.x = 0) toward the target
                float travel = frac(input.uv.x * _PulseCount - _Time.y * _PulseSpeed);
                float pulse = smoothstep(1.0 - _PulseWidth, 1.0, travel);

                float3 glowColour = input.color.rgb * glow *
                    (_GlowBrightness * flicker + pulse * _PulseBrightness);
                float3 coreColour = core * flicker * _CoreBrightness;

                return half4((glowColour + coreColour) * input.color.a, 1.0);
            }
            ENDHLSL
        }
    }
}
