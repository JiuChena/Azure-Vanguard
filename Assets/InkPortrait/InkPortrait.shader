Shader "Ink Portrait/Character"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap("Color", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _Mask("Occlusion (G)", 2D) = "white" {}
        [NoScaleOffset] _SheenMap("Hair streaks (A)", 2D) = "white" {}
        [Enum(Cloth,0,Hair,1,Skin,2,Features,3,Halo,4)] _Part("Part", Float) = 0
        _Shadow("Shadow tint", Color) = (0.76, 0.71, 0.85, 1)
        _Threshold("Shadow cutoff", Range(-1, 1)) = 0.13
        _Ink("Line color", Color) = (0.21, 0.15, 0.25, 1)
        _LineWidth("Line width at 1080p", Range(0, 8)) = 2.6
        [HideInInspector] _Smooth("Continuous lighting", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_Mask);
        SAMPLER(sampler_Mask);
        TEXTURE2D(_SheenMap);
        SAMPLER(sampler_SheenMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _Shadow;
            half4 _Ink;
            float _LineWidth;
            half _Threshold;
            half _Part;
            half _Smooth;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
        };

        float3 ViewNormal(float3 normalOS)
        {
            return TransformWorldToViewDir(TransformObjectToWorldNormal(normalOS), true);
        }

        // 让相机取到真实表面深度，排除反向外壳。兼容 URP 的两种深度预通道。
        struct DepthVaryings
        {
            float4 positionCS : SV_POSITION;
            half3 normalWS : TEXCOORD0;
        };

        DepthVaryings DepthVertex(Attributes input)
        {
            DepthVaryings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            return output;
        }

        half4 DepthFragment(DepthVaryings input) : SV_Target
        {
            return half4(normalize(input.normalWS), 0);
        }
        ENDHLSL

        Pass
        {
            Name "Ink"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex InkVertex
            #pragma fragment InkFragment

            float4 InkVertex(Attributes input) : SV_POSITION
            {
                if (_Smooth > 0.5 || _LineWidth <= 0.0)
                    return float4(0, 0, 0, 1);

                float4 positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float2 direction = ViewNormal(input.normalOS).xy;
                direction *= rsqrt(max(dot(direction, direction), 0.025));
                // 保留模型顶点色中的发梢收笔，按画幅高度统一不同分辨率的线重。
                float pixels = _LineWidth * max(_ScaledScreenParams.y / 1080.0, 0.48);
                half weight = input.color.a;
                positionCS.xy += direction * weight * (2.0 * pixels * positionCS.w / _ScaledScreenParams.xy);
                return positionCS;
            }

            half4 InkFragment() : SV_Target
            {
                return half4(_Ink.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Paint"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex PaintVertex
            #pragma fragment PaintFragment

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalVS : TEXCOORD1;
            };

            Varyings PaintVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.normalVS = ViewNormal(input.normalOS);
                return output;
            }

            // 只在阈值两侧留约一个像素的过渡，避免动画时色块边缘爬动。
            half Band(half value, half threshold)
            {
                half edge = clamp(fwidth(value) * 0.65h, 0.004h, 0.08h);
                return smoothstep(threshold - edge, threshold + edge, value);
            }

            half4 PaintFragment(Varyings input) : SV_Target
            {
                half3 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                // 五官和光环直接使用原画颜色，避免细线被法线和高光割裂。
                if (_Part > 2.5h)
                    return half4(baseColor, 1);

                half3 normal = normalize(input.normalVS);
                const half3 key = half3(-0.48h, 0.56h, 0.675h);
                half light = dot(normal, key);
                if (_Smooth > 0.5h)
                {
                    half specular = pow(saturate(dot(normal, normalize(key + half3(0, 0, 1)))), 32.0h);
                    return half4(baseColor * (0.34h + 0.72h * saturate(light)) + 0.12h * specular, 1);
                }

                half occlusion = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, input.uv).g;
                half tone = light - (1.0h - occlusion) * 0.28h;
                if (_Part > 1.5h)
                {
                    // 大面积保留脸部固有色，只在脸侧和下颌落一层暖色。
                    tone = normal.z + 0.28h * normal.y - 0.16h * normal.x;
                }
                half lit = Band(tone, _Threshold);
                half3 color = baseColor * lerp(_Shadow.rgb, half3(1, 1, 1), lit);
                if (_Part > 0.5h && _Part < 1.5h)
                {
                    // 将发丝遮罩与弧形亮带相交，形成几簇断开的手绘高光。
                    half streaks = SAMPLE_TEXTURE2D(_SheenMap, sampler_SheenMap, input.uv).a;
                    half stripe = abs(normal.y + normal.x * 0.12h - 0.39h);
                    half sheen = (1.0h - Band(stripe, 0.088h)) * Band(streaks, 0.29h) * lit;
                    color = lerp(color, half3(1, 0.97h, 0.91h), 0.90h * sheen);
                }
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            ENDHLSL
        }
    }
}
