Shader "Ink Portrait/Unit Contour"
{
    Properties
    {
        _ContourWidth("外轮廓宽度 (1080p)", Range(0, 6)) = 2.5
        _ContourColor("描边颜色与不透明度", Color) = (0.19, 0.14, 0.22, 0.88)
        _InnerStrength("内部遮挡线强度", Range(0, 1)) = 0.26
        _DepthGap("内部遮挡深度阈值 (像素)", Range(2, 80)) = 22
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        // 战备页的透明 RT 由 RawImage 二次合成，单独保留目标 Alpha。
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ContourColor;
            float _ContourWidth;
            float _InnerStrength;
            float _DepthGap;
        CBUFFER_END

        TEXTURE2D(_UnitContourMask);
        SAMPLER(sampler_LinearClamp);
        float4 _GTSOutlineDisplaySize;

        float4 FullscreenVertex(uint vertexID : SV_VertexID) : SV_POSITION
        {
            return GetFullScreenTriangleVertexPosition(vertexID);
        }

        float2 UnitSample(float2 uv)
        {
            float2 unit = SAMPLE_TEXTURE2D_LOD(_UnitContourMask, sampler_LinearClamp, uv, 0).rg;
            return float2(unit.x, unit.y / max(unit.x, 0.0001));
        }

        half4 ContourFragment(float4 positionCS : SV_POSITION, out float rawDepth : SV_Depth) : SV_Target
        {
            float2 uv = GetNormalizedScreenSpaceUV(positionCS);
            float2 displaySize = _GTSOutlineDisplaySize.x > 0 ? _GTSOutlineDisplaySize.xy : _ScreenParams.xy;
            float radius = _ContourWidth * max(displaySize.y / 1080.0, 0.5);
            float2 stepUV = radius / displaySize;
            float2 center = UnitSample(uv);
            // 将深度差换算为当前距离下的屏幕像素，兼容透视和正交相机。
            float pixelDepth = 2 * lerp(center.y, 1, unity_OrthoParams.w) / (abs(UNITY_MATRIX_P._m11) * displaySize.y);
            float gap = max(pixelDepth * _DepthGap, 0.0001);
            const float2 ring[8] =
            {
                float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1),
                float2(0.707, 0.707), float2(-0.707, 0.707),
                float2(0.707, -0.707), float2(-0.707, -0.707)
            };
            float coverage = 0;
            float nearest = _ProjectionParams.z;
            [unroll] for (int k = 0; k < 8; k++)
            {
                float2 other = UnitSample(uv + stepUV * ring[k]);
                float outer = saturate(saturate(other.x) - saturate(center.x));
                // 权重大于 1 表示眉、眼或口。保留其遮挡范围，避免在五官周围再次勾线。
                float inner = max(center.x, other.x) > 1.001 ? 0 :
                    min(center.x, other.x) * smoothstep(gap, gap * 2, center.y - other.y);
                float ink = max(outer, inner * _InnerStrength);
                coverage = max(coverage, ink);
                if (ink > 0.001) nearest = min(nearest, other.y);
            }
            clip(coverage - 0.001);

            // 外圈扩展到相邻像素后再测一次深度，避免描到前方墙体或其他遮挡物上。
            float4 projected = mul(UNITY_MATRIX_P, float4(0, 0, -nearest, 1));
            rawDepth = projected.z / projected.w;
            #if !UNITY_REVERSED_Z
                rawDepth = (rawDepth - UNITY_NEAR_CLIP_VALUE) / (1 - UNITY_NEAR_CLIP_VALUE);
            #endif
            return half4(_ContourColor.rgb, coverage * _ContourColor.a);
        }
        ENDHLSL

        Pass
        {
            Name "World"
            HLSLPROGRAM
            #pragma editor_sync_compilation
            #pragma target 3.5
            #pragma vertex FullscreenVertex
            #pragma fragment ContourFragment
            ENDHLSL
        }

        Pass
        {
            Name "Overlay"
            ZWrite On
            HLSLPROGRAM
            #pragma editor_sync_compilation
            #pragma target 3.5
            #pragma vertex FullscreenVertex
            #pragma fragment ContourFragment
            ENDHLSL
        }
    }
}
