// STYLIZED WATER (Lecture 03 + 04)
//  - ANIMATED UV: two normal maps scroll in different directions over time.
//  - TRANSPARENT: alpha blending, more see-through when you look straight down.
//  - FRESNEL: more reflection at grazing angles (pow(1 - N·V, power)).
//  - Small vertex waves (vertex displacement on the GPU).
Shader "ForestCamp/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Colour", Color) = (0.25, 0.55, 0.55, 1)
        _DeepColor ("Deep Colour", Color) = (0.05, 0.2, 0.28, 1)
        [Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        _NoiseMap ("Colour Noise", 2D) = "gray" {}
        _Tiling ("Tiling", Float) = 0.15
        _ScrollA ("Scroll Speed A", Vector) = (0.03, 0.02, 0, 0)
        _ScrollB ("Scroll Speed B", Vector) = (-0.02, 0.035, 0, 0)
        _WaveHeight ("Wave Height", Float) = 0.05
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 4
        _Shininess ("Shininess", Range(8, 512)) = 128
        _Alpha ("Transparency", Range(0, 1)) = 0.7
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_NoiseMap);  SAMPLER(sampler_NoiseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _Tiling;
                float4 _ScrollA;
                float4 _ScrollB;
                float _WaveHeight;
                half _FresnelPower;
                half _Shininess;
                half _Alpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float  fogFactor  : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                // gentle waves: two sine waves along x and z
                positionWS.y += (sin(positionWS.x * 0.8 + _Time.y * 1.5) + sin(positionWS.z * 0.6 + _Time.y * 1.1)) * _WaveHeight;
                OUT.positionWS = positionWS;
                OUT.positionCS = TransformWorldToHClip(positionWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Animated UVs: world position as UV, moved over time.
                float2 uv = IN.positionWS.xz * _Tiling;
                float2 uvA = uv + _Time.y * _ScrollA.xy;
                float2 uvB = uv * 1.7 + _Time.y * _ScrollB.xy;

                half3 nA = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvA));
                half3 nB = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvB));
                half3 normalTS = normalize(half3(nA.xy + nB.xy, nA.z * nB.z));
                // The water is a flat horizontal plane: tangent space (x, y, z) -> world (x, z, y).
                float3 N = normalize(float3(normalTS.x, normalTS.z, normalTS.y));

                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));

                // Base colour: mix shallow and deep colour with a scrolling noise texture.
                half noise = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, uvB * 0.5).r;
                half3 waterColor = lerp(_ShallowColor.rgb, _DeepColor.rgb, noise);
                half3 lit = waterColor * (SampleSH(N) + sun.color * saturate(dot(N, sun.direction)) * sun.shadowAttenuation);

                // Fresnel: reflect the sky (reflection probe / skybox) at grazing angles.
                half fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                half3 reflection = GlossyEnvironmentReflection(reflect(-V, N), 0.1, 1.0);
                half3 color = lerp(lit, reflection, fresnel);

                // Blinn-Phong highlight of the sun on the waves.
                float3 H = normalize(sun.direction + V);
                color += sun.color * pow(saturate(dot(N, H)), _Shininess) * sun.shadowAttenuation;

                color = MixFog(color, IN.fogFactor);
                half alpha = lerp(_Alpha, 1.0, fresnel);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
