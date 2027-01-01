Shader "DSFX/FX_SHADER_Step_Distort_0" {
	Properties {
		[HDR] _Color ("Color", Vector) = (1,1,1,1)
		_Multiply ("Multiply", Float) = 1
		_Tex_Main ("Tex_Main", 2D) = "white" {}
		[Toggle] _RGBRGBA ("RGB>RGBA", Float) = 0
		[Toggle] _Custom_Data_Main_Offset_Use ("Custom_Data_Main_Offset_Use", Float) = 0
		[Toggle] _Custom_Data_Mask_Offset_Usecustom78 ("Custom_Data_Mask_Offset_Use", Float) = 0
		_Main_Speed_X ("Main_Speed_X", Float) = 0
		_Main_Speed_Y ("Main_Speed_Y", Float) = 0
		_Tex_Mask ("Tex_Mask", 2D) = "white" {}
		_Mask_Speed_X ("Mask_Speed_X", Float) = 0
		_Mask_Speed_Y ("Mask_Speed_Y", Float) = 0
		_Tex_Distort ("Tex_Distort", 2D) = "white" {}
		_Dis_Speed_X ("Dis_Speed_X", Float) = 0
		_Dis_Speed_Y ("Dis_Speed_Y", Float) = 0
		_Distortion_Power_X ("Distortion_Power_X", Float) = 0
		_Distortion_Power_Y ("Distortion_Power_Y", Float) = 0
		[Toggle] _Custom_Data_Distort_Power_Use ("Custom_Data_Distort_Power_Use", Float) = 0
		[Toggle] _Step_Scroll_Use ("Step_Scroll_Use", Float) = 1
		_Step_Power ("Step_Power", Range(0, 1)) = 1
		[Toggle] _Step_Custom_DataVertex_color_Use ("Step_Custom_Data/Vertex_color_Use", Float) = 0
		[Toggle] _Vertex_Alpha_Use ("Vertex_Alpha_Use", Float) = 0
		[Toggle] _UV_Add_Use ("UV_Add_Use", Float) = 0
		_UV_Add_TilingOffset ("UV_Add_Tiling/Offset", Vector) = (0,0,0,0)
		[Toggle] _ZWrite_Mode ("ZWrite_Mode", Float) = 0
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest_Mode ("ZTest_Mode", Float) = 4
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
float _RGBRGBA;
float _Custom_Data_Main_Offset_Use;
float _Custom_Data_Mask_Offset_Usecustom78;
float _Main_Speed_X;
float _Main_Speed_Y;
float _Mask_Speed_X;
float _Mask_Speed_Y;
float _Dis_Speed_X;
float _Dis_Speed_Y;
float _Distortion_Power_X;
float _Distortion_Power_Y;
float _Custom_Data_Distort_Power_Use;
float _Step_Scroll_Use;
float _Step_Power;
float _Step_Custom_DataVertex_color_Use;
float _Vertex_Alpha_Use;
float _UV_Add_Use;
float4 _UV_Add_TilingOffset;
float _ZWrite_Mode;
float _ZTest_Mode;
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
                float2 noiseUV = TRANSFORM_TEX(uv, _Tex_Distort) + float2(0, 1)
                    + _Time.y * float2(_Dis_Speed_X, _Dis_Speed_Y);
                float2 power = float2(_Distortion_Power_X, _Distortion_Power_Y);
                power += _Custom_Data_Distort_Power_Use != 0 ? IN.stream2.xy : 0;
                float2 distortion = tex2D(_Tex_Distort, noiseUV).rg * power;
                if (_UV_Add_Use != 0)
                {
                    float2 weight = uv * _UV_Add_TilingOffset.xy + _UV_Add_TilingOffset.zw;
                    distortion *= weight.x + weight.y;
                }
                float2 mainUV = TRANSFORM_TEX(uv, _Tex_Main)
                    + _Time.y * float2(_Main_Speed_X, _Main_Speed_Y);
                mainUV += _Custom_Data_Main_Offset_Use != 0 ? IN.stream1.zw : 0;
                float2 maskUV = TRANSFORM_TEX(uv, _Tex_Mask)
                    + _Time.y * float2(_Mask_Speed_X, _Mask_Speed_Y);
                maskUV += _Custom_Data_Mask_Offset_Usecustom78 != 0 ? IN.stream2.zw : 0;
                half4 tex = tex2D(_Tex_Main, mainUV + distortion);
                half mask = tex2D(_Tex_Mask, maskUV + distortion).r;
                half threshold = _Step_Custom_DataVertex_color_Use != 0 ? 1 - IN.color.a : IN.stream1.x;
                threshold = _Step_Scroll_Use != 0 ? threshold : _Step_Power;
                half coverage = step(threshold, mask) * (_RGBRGBA != 0 ? tex.a : tex.r);
                half alpha = (_Vertex_Alpha_Use != 0 ? 1 : IN.color.a) * _Color.a;
                return half4(tex.rgb * IN.color.rgb * _Color.rgb * (coverage * _Multiply),
                    saturate(coverage * _Multiply * alpha));
            }
            ENDHLSL
        }
    }
}
