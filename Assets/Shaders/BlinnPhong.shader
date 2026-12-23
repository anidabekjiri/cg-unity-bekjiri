// CUSTOM LIGHTING MODEL (Lecture 04): Lambert diffuse + Blinn-Phong specular, written by hand.
// Also uses a NORMAL MAP: the normal from the texture (tangent space) is moved to world space
// with the TBN matrix (tangent, bitangent, normal) before it is used for lighting.
// Used for the tent (fabric texture + fabric normal map).
Shader "ForestCamp/BlinnPhong"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0, 2)) = 1
        _SpecularColor ("Specular Colour", Color) = (0.25, 0.25, 0.25, 1)
        _Shininess ("Shininess", Range(2, 256)) = 24
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);   SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _NormalStrength;
                half4 _SpecularColor;
                half _Shininess;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float4 tangentWS  : TEXCOORD3;   // w = sign of the bitangent
                float  fogFactor  : TEXCOORD4;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Model -> World -> View -> Clip (the MVP chain) is done by these helpers.
                VertexPositionInputs position = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);

                OUT.positionCS = position.positionCS;
                OUT.positionWS = position.positionWS;
                OUT.normalWS = normals.normalWS;
                OUT.tangentWS = float4(normals.tangentWS, IN.tangentOS.w * GetOddNegativeScale());
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(position.positionCS.z);
                return OUT;
            }

            // Lambert (diffuse) + Blinn-Phong (specular) for one light.
            half3 ShadeBlinnPhong(Light light, float3 N, float3 V, half3 albedo)
            {
                float3 L = light.direction;                       // direction TO the light
                half attenuation = light.distanceAttenuation * light.shadowAttenuation;

                half NdotL = saturate(dot(N, L));                 // Lambert: cos(angle)
                half3 diffuse = albedo * NdotL;

                float3 H = normalize(L + V);                      // half vector between light and view
                half NdotH = saturate(dot(N, H));
                half3 specular = _SpecularColor.rgb * pow(NdotH, _Shininess) * (NdotL > 0);

                return (diffuse + specular) * light.color * attenuation;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;

                // Normal map: tangent space -> world space with the TBN matrix.
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, IN.uv), _NormalStrength);
                float3 bitangentWS = IN.tangentWS.w * cross(IN.normalWS, IN.tangentWS.xyz);
                float3x3 TBN = float3x3(IN.tangentWS.xyz, bitangentWS, IN.normalWS);
                float3 N = normalize(mul(normalTS, TBN));

                float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);

                // Ambient light from the environment / light probes (spherical harmonics).
                half3 color = SampleSH(N) * albedo;

                // Main light (the sun) with shadows.
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                color += ShadeBlinnPhong(mainLight, N, V, albedo);

                // Point and spot lights (campfire, lanterns, flashlight).
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0; i < lightCount; i++)
                {
                    Light light = GetAdditionalLight(i, IN.positionWS);
                    color += ShadeBlinnPhong(light, N, V, albedo);
                }
                #endif

                color = MixFog(color, IN.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // Shadows and depth reuse URP's standard passes.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
