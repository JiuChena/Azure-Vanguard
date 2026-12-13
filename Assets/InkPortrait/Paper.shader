Shader "Ink Portrait/Paper"
{
    Properties
    {
        _Paper("Paper", Color) = (1, 0.975, 0.935, 1)
        _Disc("Print", Color) = (0.49, 0.81, 0.82, 1)
        _Accent("Accent", Color) = (1, 0.53, 0.49, 1)
        _Ink("Contour", Color) = (0.21, 0.14, 0.23, 1)
        _Width("Contour at 1080p", Range(0, 6)) = 3.6
        [HideInInspector] _Separation("Comparison offset", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Paper;
            half4 _Disc;
            half4 _Accent;
            half4 _Ink;
            float _Width;
            float _Separation;
        CBUFFER_END

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 canvas : TEXCOORD0;
        };

        Varyings Vertex(float3 positionOS : POSITION)
        {
            Varyings output;
            float3 world = TransformObjectToWorld(positionOS);
            output.positionCS = TransformWorldToHClip(world);
            // 和角色共用原点，近景时背景图案随取景同步放大。
            output.canvas = mul((float3x3)UNITY_MATRIX_V, world).xy;
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Paper"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment PaperFragment

            float Shape(float distance)
            {
                float feather = max(fwidth(distance) * 0.6, 0.0001);
                return 1 - smoothstep(-feather, feather, distance);
            }

            float Sparkle(float2 p, float size)
            {
                p = abs(p) / size;
                return Shape(sqrt(p.x) + sqrt(p.y * 0.75) - 1);
            }

            half4 PaperFragment(Varyings input) : SV_Target
            {
                float2 p = input.canvas;
                p.x -= sign(p.x) * _Separation;
                float2 q = p - float2(0, 0.55);
                float radius = _Separation > 0 ? 0.333 : 0.437;
                float dist = length(q) - radius;

                // 纯程序绘制唱片、网点和接触影，不需要额外的背景贴图。
                half3 disc = lerp(_Disc.rgb, half3(0.7, 0.92, 0.88), saturate(0.4 - q.y));
                float2 grid = frac((q + float2(q.y, -q.x)) / 0.022) - 0.5;
                float dots = Shape(length(grid) - 0.15) * smoothstep(-0.18, 0.35, -q.y);
                disc = lerp(disc, _Paper.rgb, 0.52 * dots);
                float groove = max(Shape(abs(dist + 0.027) - 0.0015), Shape(abs(dist + 0.038) - 0.0008));
                disc = lerp(disc, _Paper.rgb, groove * 0.64);
                half3 color = lerp(_Paper.rgb, disc, Shape(dist));
                float glints = Sparkle(q - float2(-radius * 0.81, 0.14), 0.043)
                             + Sparkle(q - float2( radius * 0.82, -0.11), 0.030);
                color = lerp(color, 1, saturate(glints));
                if (_Separation == 0)
                {
                    float accent = Sparkle(q - float2(0.413, 0.256), 0.048)
                                 + Sparkle(q - float2(0.471, 0.204), 0.021)
                                 + Sparkle(q - float2(-0.438, -0.20), 0.031);
                    color = lerp(color, _Accent.rgb, saturate(accent));
                }
                float shadow = Shape(length((p - float2(0.014, 0.005)) / float2(0.217, 0.028)) - 1);
                return half4(lerp(color, half3(0.28, 0.22, 0.31), shadow * 0.29), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Contour"
            Tags { "LightMode" = "UniversalForward" }
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment ContourFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float EyeDepth(float2 uv)
            {
                return LinearDepthToEyeDepth(SampleSceneDepth(uv));
            }

            half4 ContourFragment(Varyings input) : SV_Target
            {
                if (_Width <= 0 || (_Separation > 0 && input.canvas.x < 0))
                    return 0;

                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float center = EyeDepth(uv);
                float width = max(1.0, _Width * _ScaledScreenParams.y / 1080.0);
                float2 stepUV = width / _ScaledScreenParams.xy;
                // 只在遮挡关系较远的一侧着墨，保留眼睛和衣服印花内部的细节。
                const float2 ring[8] =
                {
                    float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1),
                    float2(0.707, 0.707), float2(-0.707, 0.707),
                    float2(0.707, -0.707), float2(-0.707, -0.707)
                };
                float coverage = 0;
                [unroll] for (int k = 0; k < 8; k++)
                {
                    float gap = center - EyeDepth(uv + stepUV * ring[k]);
                    coverage += smoothstep(0.015, 0.04, gap);
                }
                bool outside = center > _ProjectionParams.z - 0.05;
                half alpha = saturate(coverage * 0.39) * (outside ? 1.0h : 0.65h);
                return half4(_Ink.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
