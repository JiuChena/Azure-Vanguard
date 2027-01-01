Shader "DSFX/FX_SHADER_Explosion_Smoke_0" {
	Properties {
		[HDR] _MainColor ("MainColor", Vector) = (1,1,1,1)
		_Multiply ("Multiply", Float) = 1
		_Main_TexRGBA ("Main_Tex (RGBA)", 2D) = "white" {}
		[Toggle] _Custom_Data_MainMask_Offset_Use ("Custom_Data_Main/Mask_Offset_Use", Float) = 0
		_Main_Speed_X ("Main_Speed_X", Float) = 0
		_Main_Speed_Y ("Main_Speed_Y", Float) = 0
		[HDR] _GColor ("[G]Color", Vector) = (1,0.2989459,0,0)
		[Toggle] _Color_Custom_Data_Use ("Color_Custom_Data_Use", Float) = 1
		[Toggle] _GCustom_Data_Use ("[G]Custom_Data_Use", Float) = 1
		_GColor_Sharpness ("[G]Color_Sharpness", Float) = 20
		_GDisappear_Offset ("[G]Disappear_Offset", Range(0, 1)) = 0
		[Toggle] _BCustom_Data_Use ("[B]Custom_Data_Use", Float) = 1
		_BDisappear_Offset ("[B]Disappear_Offset", Range(0, 1)) = 0
		_Shadow_Color_Multiply ("Shadow_Color_Multiply", Float) = 1
		_Shadow_Value ("Shadow_Value", Float) = 0.95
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
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_ZWrite_Mode]
            ZTest [_ZTest_Mode]
            Cull [_Cull_Mode]
            Offset [_ZOffsetFactor], [_ZOffsetUnits]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _Main_TexRGBA; float4 _Main_TexRGBA_ST;
float4 _MainColor;
float _Multiply;
float _Custom_Data_MainMask_Offset_Use;
float _Main_Speed_X;
float _Main_Speed_Y;
float4 _GColor;
float _Color_Custom_Data_Use;
float _GCustom_Data_Use;
float _GColor_Sharpness;
float _GDisappear_Offset;
float _BCustom_Data_Use;
float _BDisappear_Offset;
float _Shadow_Color_Multiply;
float _Shadow_Value;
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
                float2 offset = _Custom_Data_MainMask_Offset_Use != 0
                    ? IN.stream1.xy : _Time.y * float2(_Main_Speed_X, _Main_Speed_Y);
                half4 channels = tex2D(_Main_TexRGBA, TRANSFORM_TEX(IN.uv.xy, _Main_TexRGBA) + offset);
                half dissolve = _BCustom_Data_Use != 0 ? IN.stream1.w : _BDisappear_Offset;
                half coverage = (channels.b > dissolve) * channels.a;
                half shade = channels.b + _Shadow_Value >= dissolve ? channels.r : _Shadow_Color_Multiply;
                half3 baseColor = _MainColor.rgb * IN.color.rgb * shade;
                half3 highlight = _Color_Custom_Data_Use != 0 ? IN.stream2.rgb : _GColor.rgb;
                half threshold = _GCustom_Data_Use != 0 ? IN.stream1.z : _GDisappear_Offset;
                half glow = saturate((channels.g - threshold) * _GColor_Sharpness);
                return half4(lerp(baseColor, highlight, glow) * _Multiply,
                    coverage * IN.color.a * _MainColor.a * _Multiply);
            }
            ENDHLSL
        }
    }
}
