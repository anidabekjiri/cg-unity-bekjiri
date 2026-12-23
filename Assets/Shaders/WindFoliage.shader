// WIND FOLIAGE – bonus [B]: VERTEX DISPLACEMENT on the GPU.
// The vertex shader moves vertices sideways with sine waves; the higher a vertex is,
// the more it moves (the bottom of a grass blade / tree stays in the ground).
// The fragment shader adds a PROCEDURAL value-noise colour variation (computed in the
// shader, no texture) and simple wrapped Lambert lighting with shadows.
// Used for the pine needles and the grass tufts.
Shader "ForestCamp/WindFoliage"
{
    Properties
    {
        _BaseColor ("Base Colour", Color) = (0.12, 0.3, 0.12, 1)
        _TipColor ("Tip Colour", Color) = (0.35, 0.6, 0.25, 1)
        _WindStrength ("Wind Strength", Float) = 0.15
        _WindSpeed ("Wind Speed", Float) = 1.5
        _WindScale ("Wind Scale", Float) = 0.15
        _BendHeight ("Full bend at height (object space)", Float) = 4
        [Toggle] _UseUVHeight ("Use UV.y as height (grass)", Float) = 0
        _NoiseScale ("Colour Noise Scale", Float) = 0.3
        _NoiseStrength ("Colour Noise Strength", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                float _WindStrength;
                float _WindSpeed;
                float _WindScale;
                float _BendHeight;
                float _UseUVHeight;
                float _NoiseScale;
                half _NoiseStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  height     : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            // ---- procedural value noise (a "texture" computed from math) ----
            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                float a = Hash(cell);
                float b = Hash(cell + float2(1, 0));
                float c = Hash(cell + float2(0, 1));
                float d = Hash(cell + float2(1, 1));
                float2 s = f * f * (3.0 - 2.0 * f);              // smooth interpolation
                return lerp(lerp(a, b, s.x), lerp(c, d, s.x), s.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);

                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);

                // 0 at the bottom, 1 at the top
                float height = _UseUVHeight > 0.5 ? IN.uv.y : saturate(IN.positionOS.y / _BendHeight);

                // Wind = two sine waves that travel across the world.
                float wave = sin(_Time.y * _WindSpeed + positionWS.x * _WindScale + positionWS.z * _WindScale * 0.7)
                           + 0.5 * sin(_Time.y * _WindSpeed * 1.7 + positionWS.z * _WindScale * 1.3);
                positionWS.xz += float2(1.0, 0.4) * wave * _WindStrength * height * height;

                OUT.positionWS = positionWS;
                OUT.positionCS = TransformWorldToHClip(positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.height = height;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                if (!isFrontFace) N = -N;                    // two-sided leaves / blades

                // Colour: dark at the bottom, light at the tips, plus procedural noise patches.
                half3 albedo = lerp(_BaseColor.rgb, _TipColor.rgb, IN.height);
                float noise = ValueNoise(IN.positionWS.xz * _NoiseScale);
                albedo *= 1.0 + (noise - 0.5) * 2.0 * _NoiseStrength;

                Light sun = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half wrapped = saturate(dot(N, sun.direction) * 0.5 + 0.5);   // "half Lambert": softer for leaves
                half3 color = albedo * (SampleSH(N) + sun.color * wrapped * sun.shadowAttenuation);

                color = MixFog(color, IN.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
