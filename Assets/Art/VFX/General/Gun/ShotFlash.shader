Shader "AzureVanguard/ShotFlash"
{
    Properties
    {
        _BaseMap("Flash", 2D) = "white" {}
        _DepthBias("Depth bias in metres", Range(0,0.6)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float _DepthBias;
            CBUFFER_END
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                float3 view = TransformWorldToView(TransformObjectToWorld(position));
                // 仅偏移深度，保持屏幕落点，避免胶囊内侧的命中星芒被模型表面吞掉。
                float4 clip = mul(UNITY_MATRIX_P, float4(view,1));
                view.z += min(_DepthBias,max(0,-view.z-_ProjectionParams.y));
                float4 biased = mul(UNITY_MATRIX_P, float4(view,1));
                clip.z = biased.z * clip.w / max(biased.w,0.00001);
                o.position = clip;
                o.uv = uv;
                o.color = color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a;
                return half4(i.color.rgb, alpha*i.color.a);
            }
            ENDHLSL
        }
    }
}
