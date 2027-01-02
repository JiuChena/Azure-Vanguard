Shader "DSFX/FX_SHADER_Explosion_Smoke_Blur_0" {
	Properties {
		[HDR] _RColor ("[R]Color", Vector) = (1,1,1,1)
		_Mutiply ("Mutiply", Float) = 1
		_Tex_Main ("Tex_Main", 2D) = "white" {}
		_Main_Speed_X ("Main_Speed_X", Float) = 0
		_Main_Speed_Y ("Main_Speed_Y", Float) = 0
		[Toggle] _Custom_Data_Main_Offset_Use ("Custom_Data_Main_Offset_Use", Float) = 0
		[Toggle] _Color_Custom_Data_Use ("Color_Custom_Data_Use", Float) = 1
		[HDR] _GColor ("[G]Color", Vector) = (1,0.2989459,0,0)
		[Toggle] _GCustom_Data_Use ("[G]Custom_Data_Use", Float) = 1
		_GColor_Glow_Value ("[G]Color_Glow_Value", Float) = 20
		_GDisappear_Offset ("[G]Disappear_Offset", Range(0, 1)) = 0
		[Toggle] _BCustom_Data_Use ("[B]Custom_Data_Use", Float) = 1
		_BStep_Glow_Value ("[B]Step_Glow_Value", Float) = 20
		_BDisappear_Offset ("[B]Disappear_Offset", Range(0, 1)) = 0
		[Toggle] _Vertex_Alpha_Use ("Vertex_Alpha_Use", Float) = 0
		[Toggle] _Step_Custom_DataVertex_color_Use ("Step_Custom_Data/Vertex_color_Use", Float) = 0
		_Shadow_Color_Multiply ("Shadow_Color_Multiply", Range(0, 1)) = 0.5
		_Shadow_Value ("Shadow_Value", Range(-0.3, 0)) = 0
		_Shadow_Glow_Value ("Shadow_Glow_Value", Float) = 20
		[Toggle] _ZWrite_Mode ("ZWrite_Mode", Float) = 0
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest_Mode ("ZTest_Mode", Float) = 4
		[Enum(UnityEngine.Rendering.CullMode)] _Cull_Mode ("Cull_Mode", Float) = 2
	}
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_ZWrite_Mode]
            ZTest [_ZTest_Mode]
            Cull [_Cull_Mode]
            Offset 0, 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _Tex_Main; float4 _Tex_Main_ST;
float4 _RColor;
float _Mutiply;
float _Main_Speed_X;
float _Main_Speed_Y;
float _Custom_Data_Main_Offset_Use;
float _Color_Custom_Data_Use;
float4 _GColor;
float _GCustom_Data_Use;
float _GColor_Glow_Value;
float _GDisappear_Offset;
float _BCustom_Data_Use;
float _BStep_Glow_Value;
float _BDisappear_Offset;
float _Vertex_Alpha_Use;
float _Step_Custom_DataVertex_color_Use;
float _Shadow_Color_Multiply;
float _Shadow_Value;
float _Shadow_Glow_Value;
float _ZWrite_Mode;
float _ZTest_Mode;
float _Cull_Mode;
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
                float2 uv = TRANSFORM_TEX(IN.uv.xy, _Tex_Main) + _Time.y * float2(_Main_Speed_X, _Main_Speed_Y);
                uv += _Custom_Data_Main_Offset_Use != 0 ? IN.stream1.xy : 0;
                half4 channels = tex2D(_Tex_Main, uv);
                half dissolve = _Step_Custom_DataVertex_color_Use != 0 ? 1 - IN.color.a : IN.stream1.w;
                dissolve = _BCustom_Data_Use != 0 ? dissolve : _BDisappear_Offset;
                half coverage = saturate((channels.b - dissolve) * _BStep_Glow_Value) * channels.a;
                half shadow = saturate((dissolve - channels.b - _Shadow_Value) * _Shadow_Glow_Value);
                half3 baseColor = _RColor.rgb * IN.color.rgb * lerp(channels.r, _Shadow_Color_Multiply, shadow);
                half3 highlight = _Color_Custom_Data_Use != 0 ? IN.stream2.rgb : _GColor.rgb;
                half threshold = _GCustom_Data_Use != 0 ? IN.stream1.z : _GDisappear_Offset;
                half glow = saturate((channels.g - threshold) * _GColor_Glow_Value);
                half vertexAlpha = _Vertex_Alpha_Use != 0 ? 1 : IN.color.a;
                return half4(lerp(baseColor, highlight, glow) * _Mutiply,
                    coverage * _RColor.a * vertexAlpha * _Mutiply);
            }
            ENDHLSL
        }
    }
}
