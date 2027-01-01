Shader "DSFX/FX_SHADER_AlphaBlend_Add_Distort_Sp_0" {
	Properties {
		[HDR] _Color ("Color", Vector) = (1,1,1,1)
		_Multiply ("Multiply", Float) = 1
		_Tex_Main ("Tex_Main", 2D) = "white" {}
		[Toggle] _RGBRGBA ("RGB>RGBA", Float) = 0
		[Toggle] _Main_Distortion_Use ("Main_Distortion_Use", Float) = 0
		_Main_Speed_X ("Main_Speed_X", Float) = 0
		_Main_Speed_Y ("Main_Speed_Y", Float) = 0
		[Toggle] _Custom_Data_MainMask_Offset_Use ("Custom_Data_Main/Mask_Offset_Use", Float) = 0
		_Tex_Mask ("Tex_Mask", 2D) = "white" {}
		[Toggle] _Mask_Distortion_Use ("Mask_Distortion_Use", Float) = 0
		_Mask_Speed_X ("Mask_Speed_X", Float) = 0
		_Mask_Speed_Y ("Mask_Speed_Y", Float) = 0
		_Tex_Distort ("Tex_Distort", 2D) = "white" {}
		_Dis_Speed_X ("Dis_Speed_X", Float) = 0
		_Dis_Speed_Y ("Dis_Speed_Y", Float) = 0
		_Distortion_Power_X ("Distortion_Power_X", Float) = 0
		_Distortion_Power_Y ("Distortion_Power_Y", Float) = 0
		[Toggle] _Custom_Data_Distort_Power_Use ("Custom_Data_Distort_Power_Use", Float) = 0
		_SoftParticlesN ("Soft Particles N", Range(0, 2)) = 0
		_SoftParticlesInvFN ("Soft Particles 1/(F-N)", Range(0.001, 10)) = 1
	}
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset 0, 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            sampler2D _Tex_Main; float4 _Tex_Main_ST;
sampler2D _Tex_Mask; float4 _Tex_Mask_ST;
sampler2D _Tex_Distort; float4 _Tex_Distort_ST;
float4 _Color;
float _Multiply;
float _RGBRGBA;
float _Main_Distortion_Use;
float _Main_Speed_X;
float _Main_Speed_Y;
float _Custom_Data_MainMask_Offset_Use;
float _Mask_Distortion_Use;
float _Mask_Speed_X;
float _Mask_Speed_Y;
float _Dis_Speed_X;
float _Dis_Speed_Y;
float _Distortion_Power_X;
float _Distortion_Power_Y;
float _Custom_Data_Distort_Power_Use;
float _SoftParticlesN;
float _SoftParticlesInvFN;
            struct Attributes
            {
                float4 vertex : POSITION;
                float4 uv : TEXCOORD0;
                float4 custom1 : TEXCOORD1;
                float4 custom2 : TEXCOORD2;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 uv : TEXCOORD0;
                float4 custom1 : TEXCOORD1;
                float2 custom2 : TEXCOORD2;
                float eyeDepth : TEXCOORD3;
                half4 color : COLOR;
            };
            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.vertex.xyz);
                output.position = positions.positionCS;
                output.eyeDepth = -positions.positionVS.z;
                output.uv = input.uv;
                output.custom1 = input.custom1;
                output.custom2 = input.custom2.xy;
                output.color = input.color;
                return output;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv.xy;
                float2 noiseUV = TRANSFORM_TEX(uv, _Tex_Distort)
                    + _Time.y * float2(_Dis_Speed_X, _Dis_Speed_Y);
                float2 power = float2(_Distortion_Power_X, _Distortion_Power_Y)
                    + _Custom_Data_Distort_Power_Use * IN.custom2;
                float2 distortion = tex2D(_Tex_Distort, noiseUV).rg * power;
                float4 offsets = IN.custom1 * _Custom_Data_MainMask_Offset_Use;
                float2 mainUV = TRANSFORM_TEX(uv, _Tex_Main) + offsets.xy
                    + _Time.y * float2(_Main_Speed_X, _Main_Speed_Y) + _Main_Distortion_Use * distortion;
                float2 maskUV = TRANSFORM_TEX(uv, _Tex_Mask) + offsets.zw
                    + _Time.y * float2(_Mask_Speed_X, _Mask_Speed_Y) + _Mask_Distortion_Use * distortion;
                half4 tex = tex2D(_Tex_Main, mainUV);
                half mask = tex2D(_Tex_Mask, maskUV).r;
                half coverage = lerp(tex.r, tex.a, _RGBRGBA) * mask;
                half strength = saturate(coverage * IN.color.a * IN.color.a * _Color.a * _Multiply);

                // 原包用场景深度淡出粒子与物体几何的交界处。
                if (_SoftParticlesN > 0 || _SoftParticlesInvFN > 0)
                {
                    float depth = SampleSceneDepth(GetNormalizedScreenSpaceUV(IN.position));
                    float sceneDepth = unity_OrthoParams.w == 0
                        ? LinearEyeDepth(depth, _ZBufferParams) : LinearDepthToEyeDepth(depth);
                    strength *= saturate((sceneDepth - IN.eyeDepth - _SoftParticlesN) * _SoftParticlesInvFN);
                }
                return strength.xxxx;
            }
            ENDHLSL
        }
    }
}
