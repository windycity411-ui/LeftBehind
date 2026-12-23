Shader "LeftBehind/URP/Watercolor Low-Poly"
{
    Properties
    {
        [Header(Base Surface)]
        _BaseColor ("Base Color", Color) = (0.78, 0.78, 0.75, 1.0)
        _BaseMap ("Base Map (Albedo)", 2D) = "white" {}
        _MatteTint ("Warm Paper Tint", Color) = (1.0, 0.985, 0.96, 1.0)

        [Header(Watercolor Toon Lighting)]
        _ShadowTint ("Shadow Tint (Cool Wash)", Color) = (0.56, 0.54, 0.60, 1.0)
        _RampCenter ("Light Ramp Center", Range(-0.5, 0.8)) = 0.08
        _RampSoftness ("Light Ramp Softness", Range(0.02, 0.8)) = 0.28
        _AmbientStrength ("Ambient Fill Strength", Range(0.0, 1.5)) = 0.55

        [Header(Soft Rim and Edge Wash)]
        _RimColor ("Rim Tint", Color) = (0.98, 0.93, 0.85, 1.0)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.2
        _RimStrength ("Rim Strength", Range(0.0, 0.5)) = 0.12
        _EdgeDarken ("Pigment Edge Darken", Range(0.0, 0.45)) = 0.10

        [Header(Cold Press Paper Grain)]
        _PaperTex ("Paper Grain Texture", 2D) = "gray" {}
        _PaperScale ("Paper Scale", Range(0.5, 12.0)) = 3.5
        _PaperStrength ("Paper Grain Strength", Range(0.0, 0.4)) = 0.12
        [Toggle(_PAPER_SCREENSPACE)] _PaperScreenSpace ("Screen Space Paper", Float) = 1

        [Header(Bottom Dust Gradient)]
        [Toggle(_USE_WORLD_DUST)] _UseWorldDust ("Use World Y (Off = Local Y)", Float) = 0
        _DustColor ("Dust / Grime Color", Color) = (0.43, 0.37, 0.31, 1.0)
        _DustStartY ("Dust Start Height (Bottom)", Float) = 0.0
        _DustEndY ("Dust End Height (Top Fade)", Float) = 0.55
        _DustStrength ("Dust Strength", Range(0.0, 0.8)) = 0.28

        [Header(Graphite Outline)]
        _OutlineColor ("Outline Color (Graphite)", Color) = (0.23, 0.20, 0.18, 1.0)
        _OutlineWidth ("Outline Width (0 = Off)", Range(0.0, 0.02)) = 0.0035
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _BaseMap_ST;
            half4 _MatteTint;
            half4 _ShadowTint;
            half _RampCenter;
            half _RampSoftness;
            half _AmbientStrength;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
            half _EdgeDarken;
            float4 _PaperTex_ST;
            half _PaperScale;
            half _PaperStrength;
            half4 _DustColor;
            float _DustStartY;
            float _DustEndY;
            half _DustStrength;
            half4 _OutlineColor;
            float _OutlineWidth;
        CBUFFER_END
        ENDHLSL

        // ------------------------------------------------------------------
        // Pass 1: Main Forward Pass (Soft Watercolor Toon + Paper + Dust)
        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma shader_feature_local _PAPER_SCREENSPACE
            #pragma shader_feature_local _USE_WORLD_DUST

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_PaperTex);
            SAMPLER(sampler_PaperTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
                float localY : TEXCOORD4;
                half fogFactor : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.screenPos = ComputeScreenPos(posInputs.positionCS);
                output.localY = input.positionOS.y;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 normalWS = normalize(input.normalWS);
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                // 1) Base Albedo * Warm Matte Paper Tint
                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = baseSample.rgb * _BaseColor.rgb * _MatteTint.rgb;

                // 2) Vertical Dust / Weathering Gradient (bottom cuffs, boots, building base)
                #if defined(_USE_WORLD_DUST)
                    float heightVal = input.positionWS.y;
                #else
                    float heightVal = input.localY;
                #endif
                float heightRange = max(0.0001, _DustEndY - _DustStartY);
                half dustMask = saturate(1.0 - (heightVal - _DustStartY) / heightRange);
                dustMask = dustMask * dustMask * _DustStrength;
                albedo = lerp(albedo, _DustColor.rgb, dustMask);

                // 3) Main Directional Light with Soft Watercolor Ramp
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = dot(normalWS, mainLight.direction);
                half rawLight = ndl * mainLight.shadowAttenuation;
                half ramp = smoothstep(_RampCenter - _RampSoftness, _RampCenter + _RampSoftness, rawLight);

                half3 ambient = SampleSH(normalWS) * _AmbientStrength;
                half3 litTerm = lerp(_ShadowTint.rgb, mainLight.color, ramp);
                half3 color = albedo * (litTerm + ambient * (1.0 - ramp * 0.45));

                // 4) Additional Local Lights (soft wash)
                #ifdef _ADDITIONAL_LIGHTS
                    uint pixelLightCount = GetAdditionalLightsCount();
                    for (uint li = 0u; li < pixelLightCount; ++li)
                    {
                        Light light = GetAdditionalLight(li, input.positionWS);
                        half addNdl = saturate(dot(normalWS, light.direction));
                        half addRamp = smoothstep(0.0, 0.55, addNdl) * light.distanceAttenuation * light.shadowAttenuation;
                        color += albedo * light.color * addRamp * 0.65;
                    }
                #endif

                // 5) Subtle Fresnel Pigment Edge Darkening + Soft Matte Rim
                half ndv = saturate(dot(normalWS, viewDirWS));
                half fresnel = 1.0 - ndv;
                half edgeWash = smoothstep(0.45, 0.95, fresnel) * _EdgeDarken;
                color *= (1.0 - edgeWash);

                half rim = pow(fresnel, _RimPower) * _RimStrength * saturate(ramp + 0.25);
                color += _RimColor.rgb * rim;

                // 6) Cold-Press Watercolor Paper Grain (Screen Space or Object UV)
                #if defined(_PAPER_SCREENSPACE)
                    float2 screenUV = input.screenPos.xy / max(0.0001, input.screenPos.w);
                    float aspect = _ScreenParams.x / max(1.0, _ScreenParams.y);
                    float2 paperUV = float2(screenUV.x * aspect, screenUV.y) * _PaperScale;
                #else
                    float2 paperUV = input.uv * _PaperScale;
                #endif
                half grain = SAMPLE_TEXTURE2D(_PaperTex, sampler_PaperTex, paperUV).r;
                // Center grain around 0 so it gently modulates value like real cold-press paper
                half grainFactor = 1.0 + (grain - 0.5) * 2.0 * _PaperStrength;
                color *= grainFactor;

                // 7) Fog
                color = MixFog(color, input.fogFactor);

                return half4(color, 1.0);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Pass 2: Thin Graphite / Soft-Brown Outline (Inverted Hull)
        // Rendered automatically by URP via SRPDefaultUnlit LightMode.
        // ------------------------------------------------------------------
        Pass
        {
            Name "GraphiteOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex VertOutline
            #pragma fragment FragOutline
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fogFactor : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings VertOutline(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 extrudedOS = input.positionOS.xyz + normalize(input.normalOS) * _OutlineWidth;
                output.positionCS = TransformObjectToHClip(extrudedOS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 FragOutline(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                clip(_OutlineWidth - 0.00001);
                half3 col = MixFog(_OutlineColor.rgb, input.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Pass 3: ShadowCaster
        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Pass 4: DepthOnly
        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Pass 5: DepthNormals (Required for URP SSAO & edge detection)
        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DepthNormalsFragment(Varyings input) : SV_Target
            {
                return half4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
