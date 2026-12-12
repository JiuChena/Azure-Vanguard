Shader "AzureVanguard/Effect/RadialDissolve"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [Normal][NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 1
        _Smoothness ("Smoothness", Range(0, 1)) = 0
        [ToggleOff] _SpecularHighlights ("Specular Highlights", Float) = 1
        _UvAspect ("Surface UV Width / Height", Float) = 1

        [Header(Protected Center)]
        _InnerWidth ("Inner Width (U)", Range(0, 1)) = 0.55
        _InnerLength ("Inner Length (V)", Range(0, 1)) = 0.55

        [Header(Outer Dissolve)]
        _FalloffDistance ("Falloff Distance", Range(0.01, 2)) = 0.6
        _DistanceGain ("Distance Gain", Range(0.25, 4)) = 1
        _DissolveStrength ("Outer Strength", Range(0, 1)) = 0.8
        _NoiseScale ("Noise Scale", Range(1, 32)) = 5.5
        _FlowSpeed ("Flow Speed", Range(0, 3)) = 0.45
        [HDR] _GlowColor ("Glow Color", Color) = (0.4, 0.8, 1, 1)
        _GlowWidth ("Glow Width", Range(0.005, 0.2)) = 0.055
        _GlowStrength ("Glow Strength", Range(0, 1)) = 0.22
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap);
        SAMPLER(sampler_BumpMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BumpScale;
            half _Smoothness;
            float _UvAspect;
            float _InnerWidth;
            float _InnerLength;
            float _FalloffDistance;
            float _DistanceGain;
            float _DissolveStrength;
            float _NoiseScale;
            float _FlowSpeed;
            half4 _GlowColor;
            half _GlowWidth;
            half _GlowStrength;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
            float2 uv : TEXCOORD0;
            float2 lightmapUV : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct MaskVaryings
        {
            float4 positionCS : SV_POSITION;
            float4 uv : TEXCOORD0;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        float4 GetSurfaceUV(float2 uv)
        {
            // Use the original mesh UV for the mask so it covers the full surface once.
            return float4(TRANSFORM_TEX(uv, _BaseMap), uv * 2.0 - 1.0);
        }

        float HashCell(float2 cell)
        {
            float3 hash = frac(cell.xyx * 0.1031);
            hash += dot(hash, hash.yzx + 33.33);
            return frac((hash.x + hash.y) * hash.z);
        }

        float ValueNoise(float2 position)
        {
            float2 cell = floor(position);
            float2 fraction = frac(position);
            float2 blend = fraction * fraction * (3.0 - 2.0 * fraction);
            float lower = lerp(HashCell(cell), HashCell(cell + float2(1, 0)), blend.x);
            float upper = lerp(HashCell(cell + float2(0, 1)), HashCell(cell + float2(1, 1)), blend.x);
            return lerp(lower, upper, blend.y);
        }

        float GetDissolveDistance(float2 position, out float threshold)
        {
            float aspect = max(_UvAspect, 0.001);
            float2 aspectScale = max(float2(1, 1), float2(aspect, rcp(aspect)));
            // In centered UV space, a full-size fraction is also the half extent.
            float2 halfExtents = saturate(float2(_InnerWidth, _InnerLength));
            float2 outside = (abs(position) - halfExtents) * aspectScale;
            float distanceFromBox = max(outside.x, outside.y);
            float falloff = smoothstep(0.0, max(_FalloffDistance, 0.001), distanceFromBox);

            // Raise or lower the curve between the protected edge and maximum dissolve.
            float gain = clamp(_DistanceGain, 0.25, 4.0);
            float dissolve = (falloff * gain) / lerp(1.0, gain, falloff);
            threshold = dissolve * saturate(_DissolveStrength);
            if (threshold <= 0.0)
                return 1.0;

            // Two noise layers move independently so holes drift and change shape over time.
            float2 noisePosition = position * aspectScale * _NoiseScale;
            float time = _Time.y * _FlowSpeed;
            float coarse = ValueNoise(noisePosition + time * float2(0.8, -0.5));
            float detail = ValueNoise(noisePosition * 2.13 - time * float2(0.3, 0.7) + float2(17.2, 31.8));
            float noise = lerp(0.04, 0.96, saturate((lerp(coarse, detail, 0.27) - 0.5) * 1.28 + 0.5));
            return noise - threshold;
        }

        half4 SampleBase(float2 uv)
        {
            half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;
            clip(color.a - 0.001);
            return color;
        }

        half3 GetSurfaceNormal(float2 uv, half3 normalWS, half4 tangentWS)
        {
            half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
            half3 bitangentWS = tangentWS.w * cross(normalWS, tangentWS.xyz);
            return NormalizeNormalPerPixel(TransformTangentToWorld(normalTS, half3x3(tangentWS.xyz, bitangentWS, normalWS)));
        }

        MaskVaryings DepthVertex(Attributes input)
        {
            MaskVaryings output = (MaskVaryings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.uv = GetSurfaceUV(input.uv);
            return output;
        }

        half DepthFragment(MaskVaryings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float threshold;
            clip(GetDissolveDistance(input.uv.zw, threshold));
            SampleBase(input.uv.xy);
            return input.positionCS.z;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ForwardVertex
            #pragma fragment ForwardFragment
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            struct ForwardVaryings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                half4 fogAndVertexLight : TEXCOORD4;
                DECLARE_LIGHTMAP_OR_SH(lightmapUV, vertexSH, 5);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD6;
                #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            ForwardVaryings ForwardVertex(Attributes input)
            {
                ForwardVaryings output = (ForwardVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                output.tangentWS = half4(normal.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = GetSurfaceUV(input.uv);
                output.fogAndVertexLight = half4(ComputeFogFactor(position.positionCS.z), VertexLighting(position.positionWS, normal.normalWS));
                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, output.lightmapUV);
                OUTPUT_SH(normal.normalWS, output.vertexSH);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(position);
                #endif
                return output;
            }

            half4 ForwardFragment(ForwardVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float threshold;
                float distance = GetDissolveDistance(input.uv.zw, threshold);
                clip(distance);
                half4 baseColor = SampleBase(input.uv.xy);

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = GetSurfaceNormal(input.uv.xy, input.normalWS, input.tangentWS);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                lighting.shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.vertexLighting = input.fogAndVertexLight.yzw;
                lighting.bakedGI = SAMPLE_GI(input.lightmapUV, input.vertexSH, lighting.normalWS);
                lighting.shadowMask = SAMPLE_SHADOWMASK(input.lightmapUV);

                // Keep emission on the surviving side of the dissolve contour.
                half edge = (1.0 - smoothstep(0.0, _GlowWidth, distance)) * smoothstep(0.0, 0.08, threshold);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = baseColor.rgb;
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.emission = _GlowColor.rgb * (_GlowColor.a * _GlowStrength * edge);
                half4 color = UniversalFragmentPBR(lighting, surface);
                color.rgb = MixFog(color.rgb, input.fogAndVertexLight.x);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct NormalVaryings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            NormalVaryings DepthNormalsVertex(Attributes input)
            {
                NormalVaryings output = (NormalVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = GetSurfaceUV(input.uv);
                output.normalWS = normal.normalWS;
                output.tangentWS = half4(normal.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                return output;
            }

            half4 DepthNormalsFragment(NormalVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float threshold;
                clip(GetDissolveDistance(input.uv.zw, threshold));
                SampleBase(input.uv.xy);
                half3 normal = GetSurfaceNormal(input.uv.xy, input.normalWS, input.tangentWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                float2 octNormal = PackNormalOctQuadEncode(normal);
                return half4(PackFloat2To888(saturate(octNormal * 0.5 + 0.5)), 0);
                #else
                return half4(normal, 0);
                #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            MaskVaryings ShadowVertex(Attributes input)
            {
                MaskVaryings output = (MaskVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDirection = normalize(_LightPosition - positionWS);
                #else
                float3 lightDirection = _LightDirection;
                #endif
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
                #if UNITY_REVERSED_Z
                output.positionCS.z = min(output.positionCS.z, UNITY_NEAR_CLIP_VALUE * output.positionCS.w);
                #else
                output.positionCS.z = max(output.positionCS.z, UNITY_NEAR_CLIP_VALUE * output.positionCS.w);
                #endif
                output.uv = GetSurfaceUV(input.uv);
                return output;
            }
            ENDHLSL
        }
    }
}
