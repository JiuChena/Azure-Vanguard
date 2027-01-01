Shader "DSFX/FX_SHADER_Water_Distortion_Blur_0" {
	Properties {
		[HDR] _MainColor ("MainColor", Vector) = (1,1,1,1)
		_Mutiply ("Mutiply", Float) = 1
		_Main_TexRGBA ("Main_Tex (RGBA)", 2D) = "white" {}
		[Toggle] _Custom_Data_MainRB_Offset_Use ("Custom_Data_Main[R,B]_Offset_Use", Float) = 0
		_Main_Speed_X ("Main_Speed_X", Float) = 0
		_Main_Speed_Y ("Main_Speed_Y", Float) = 0
		[HDR] _SubColor ("SubColor", Vector) = (2,2,2,1)
		_Sub_Tex ("Sub_Tex", 2D) = "white" {}
		_Sub_Speed_X ("Sub_Speed_X", Float) = 0
		_Sub_Speed_Y ("Sub_Speed_Y", Float) = 0
		[Toggle] _GCustom_Data_Use ("[G]Custom_Data_Use", Float) = 1
		_GColor_Sharpness ("[G]Color_Sharpness", Float) = 20
		_BColor_Sharpness ("[B]Color_Sharpness", Float) = 20
		_GDisappear_Offset ("[G]Disappear_Offset", Range(0, 1)) = 0
		[Toggle] _BCustom_Data_Use ("[B]Custom_Data_Use", Float) = 1
		_BDisappear_Offset ("[B]Disappear_Offset", Range(0, 1)) = 0
		[Toggle] _Custom_Data_Shadow_Value_Use ("Custom_Data_Shadow_Value_Use", Float) = 1
		_Shadow_Value ("Shadow_Value", Float) = -0.55
		_Shadow_Glow_Value ("Shadow_Glow_Value", Float) = 20
		_Tex_Distort ("Tex_Distort", 2D) = "white" {}
		_Dis_Speed_X ("Dis_Speed_X", Float) = 0
		_Dis_Speed_Y ("Dis_Speed_Y", Float) = 0
		_Distortion_Power_X ("Distortion_Power_X", Float) = 0
		_Distortion_Power_Y ("Distortion_Power_Y", Float) = 0
		[Toggle] _Custom_Data_Distort_Power_Offset_Use ("Custom_Data_Distort_Power_Offset_Use", Float) = 0
		[Toggle] _UV_Add_Use ("UV_Add_Use", Float) = 0
		_UV_Add_TilingOffset ("UV_Add_Tiling/Offset", Vector) = (0,0,0,0)
		_AlphaClip_Value ("AlphaClip_Value", Float) = 0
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
sampler2D _Sub_Tex; float4 _Sub_Tex_ST;
sampler2D _Tex_Distort; float4 _Tex_Distort_ST;
float4 _MainColor;
float _Mutiply;
float _Custom_Data_MainRB_Offset_Use;
float _Main_Speed_X;
float _Main_Speed_Y;
float4 _SubColor;
float _Sub_Speed_X;
float _Sub_Speed_Y;
float _GCustom_Data_Use;
float _GColor_Sharpness;
float _BColor_Sharpness;
float _GDisappear_Offset;
float _BCustom_Data_Use;
float _BDisappear_Offset;
float _Custom_Data_Shadow_Value_Use;
float _Shadow_Value;
float _Shadow_Glow_Value;
float _Dis_Speed_X;
float _Dis_Speed_Y;
float _Distortion_Power_X;
float _Distortion_Power_Y;
float _Custom_Data_Distort_Power_Offset_Use;
float _UV_Add_Use;
float4 _UV_Add_TilingOffset;
float _AlphaClip_Value;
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
                power += _Custom_Data_Distort_Power_Offset_Use != 0 ? IN.stream2.zw : 0;
                float2 distortion = tex2D(_Tex_Distort, noiseUV).rg * power;
                if (_UV_Add_Use != 0)
                {
                    float2 weight = uv * _UV_Add_TilingOffset.xy + _UV_Add_TilingOffset.zw;
                    distortion *= weight.x + weight.y;
                }

                float2 mainUV = TRANSFORM_TEX(uv, _Main_TexRGBA);
                mainUV.x *= IN.stream1.w;
                mainUV += _Custom_Data_MainRB_Offset_Use != 0 ? IN.stream2.xy
                    : _Time.y * float2(_Main_Speed_X, _Main_Speed_Y);
                half4 channels = tex2D(_Main_TexRGBA, mainUV + distortion);
                half dissolve = _BCustom_Data_Use != 0 ? IN.stream1.y : _BDisappear_Offset;
                half coverage = saturate((channels.b - dissolve) * _BColor_Sharpness);
                half opacity = saturate(coverage * channels.a * _Mutiply * IN.color.a * _MainColor.a);
                clip(opacity - _AlphaClip_Value);

                float2 subUV = TRANSFORM_TEX(uv, _Sub_Tex) + distortion
                    + _Time.y * float2(_Sub_Speed_X, _Sub_Speed_Y);
                half greenThreshold = _GCustom_Data_Use != 0 ? IN.stream1.x : _GDisappear_Offset;
                half highlight = saturate((saturate(channels.g + tex2D(_Sub_Tex, subUV).g)
                    - greenThreshold) * _GColor_Sharpness);
                half shadowOffset = _Custom_Data_Shadow_Value_Use != 0 ? IN.stream1.z : _Shadow_Value;
                half shadow = saturate((dissolve - channels.b - shadowOffset) * _Shadow_Glow_Value);
                half3 baseColor = _MainColor.rgb * IN.color.rgb * channels.r;
                return half4(lerp(baseColor, _SubColor.rgb, saturate(highlight + shadow))
                    * _Mutiply, opacity);
            }
            ENDHLSL
        }
    }
}
