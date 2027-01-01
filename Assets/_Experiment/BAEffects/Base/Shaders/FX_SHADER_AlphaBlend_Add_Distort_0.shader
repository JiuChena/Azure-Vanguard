Shader "DSFX/FX_SHADER_AlphaBlend_Add_Distort_0" {
	Properties {
        [PerRendererData] [HideInInspector] _PreviewEdgeFade ("Preview Edge Fade", Float) = 0
		[HDR] _Color ("Color", Vector) = (1,1,1,1)
		_Multiply ("Multiply", Float) = 1
		_Tex_Main ("Tex_Main", 2D) = "white" {}
		[Toggle] _RGBRGBA ("RGB>RGBA", Float) = 0
		[Toggle] _Main_Distortion_Use ("Main_Distortion_Use", Float) = 0
		_Main_Speed_X ("Main_Speed_X", Float) = 0
		_Main_Speed_Y ("Main_Speed_Y", Float) = 0
		[Toggle] _Custom_Data_MainMask_Offset_Use ("Custom_Data_Main/Mask_Offset_Use", Float) = 0
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest_Mode ("ZTest_Mode", Float) = 4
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
		[Toggle] _ZWrite_Mode ("ZWrite_Mode", Float) = 0
		[Enum(UnityEngine.Rendering.CullMode)] _Cull_Mode ("Cull_Mode", Float) = 2
		_ZOffsetFactor ("ZOffsetFactor", Float) = 0
		_ZOffsetUnits ("ZOffsetUnits", Float) = 0
	}
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite_Mode]
            ZTest [_ZTest_Mode]
            Cull [_Cull_Mode]
            Offset [_ZOffsetFactor], [_ZOffsetUnits]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _Tex_Main; float4 _Tex_Main_ST;
sampler2D _Tex_Mask; float4 _Tex_Mask_ST;
sampler2D _Tex_Distort; float4 _Tex_Distort_ST;
float4 _Color;
float _Multiply;
float _PreviewEdgeFade;
float _RGBRGBA;
float _Main_Distortion_Use;
float _Main_Speed_X;
float _Main_Speed_Y;
float _Custom_Data_MainMask_Offset_Use;
float _ZTest_Mode;
float _Mask_Distortion_Use;
float _Mask_Speed_X;
float _Mask_Speed_Y;
float _Dis_Speed_X;
float _Dis_Speed_Y;
float _Distortion_Power_X;
float _Distortion_Power_Y;
float _Custom_Data_Distort_Power_Use;
float _ZWrite_Mode;
float _Cull_Mode;
float _ZOffsetFactor;
float _ZOffsetUnits;
            struct Attributes
            {
                float4 vertex : POSITION;
                float4 uv : TEXCOORD0;
                float4 stream1 : TEXCOORD1;
                float4 stream2 : TEXCOORD2;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 uv : TEXCOORD0;
                float4 stream1 : TEXCOORD1;
                float4 stream2 : TEXCOORD2;
                half4 color : COLOR;
            };
            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.stream1 = input.stream1;
                output.stream2 = input.stream2;
                output.color = input.color;
                return output;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv.xy;
                float2 noiseUV = TRANSFORM_TEX(uv, _Tex_Distort) + _Time.y * float2(_Dis_Speed_X, _Dis_Speed_Y);
                float2 power = float2(_Distortion_Power_X, _Distortion_Power_Y);
                power += _Custom_Data_Distort_Power_Use != 0 ? IN.stream2.xy : 0;
                float2 distortion = tex2D(_Tex_Distort, noiseUV).rg * power;
                float4 offsets = _Custom_Data_MainMask_Offset_Use != 0 ? IN.stream1 : 0;
                float2 mainUV = TRANSFORM_TEX(uv, _Tex_Main) + offsets.xy + _Time.y * float2(_Main_Speed_X, _Main_Speed_Y);
                float2 maskUV = TRANSFORM_TEX(uv, _Tex_Mask) + offsets.zw + _Time.y * float2(_Mask_Speed_X, _Mask_Speed_Y);
                mainUV += _Main_Distortion_Use != 0 ? distortion : 0;
                maskUV += _Mask_Distortion_Use != 0 ? distortion : 0;
                half4 tex = tex2D(_Tex_Main, mainUV);
                half strength = tex2D(_Tex_Mask, maskUV).r * _Multiply;
                if (_PreviewEdgeFade > 0)
                {
                    float2 edge = min(uv, 1 - uv);
                    strength *= smoothstep(0, _PreviewEdgeFade, min(edge.x, edge.y));
                }
                half coverage = _RGBRGBA != 0 ? tex.a : tex.r;
                return half4(tex.rgb * _Color.rgb * IN.color.rgb * (strength * tex.a),
                    saturate(coverage * _Color.a * IN.color.a * IN.color.a * strength));
            }
            ENDHLSL
        }
    }
}
