Shader "DSFX/FX_SHADER_Explosion_Smoke_Blur_1a" {
	Properties {
		[HDR] _RColor ("[R]Color", Vector) = (1,1,1,1)
		_Mutiply ("Mutiply", Float) = 1
		_Tex_Main ("Tex_Main", 2D) = "white" {}
		_Main_Speed_X ("Main_Speed_X", Float) = 0
		_Main_Speed_Y ("Main_Speed_Y", Float) = 0
		[HDR] _GColor ("[G]Color", Vector) = (1,1,1,1)
		_GColor_Glow_Value ("[G]Color_Glow_Value", Float) = 20
		_GStep_Value ("[G]Step_Value", Range(0, 1)) = 0
		_GColor_Power ("[G]Color_Power", Range(-1, 1)) = 0
		_GColor_Offset_X ("[G]Color_Offset_X", Float) = 0
		_GColor_Offset_Y ("[G]Color_Offset_Y", Float) = 0
		_BStep_Glow_Value ("[B]Step_Glow_Value", Float) = 20
		_BStep_Value ("[B]Step_Value", Range(0, 1)) = 0
		_Shadow_Color_Multiply ("Shadow_Color_Multiply", Range(0, 1)) = 1
		_Shadow_Power ("Shadow_Power", Range(-1, 1)) = 0
		_Shadow_Offset_X ("Shadow_Offset_X", Float) = 0
		_Shadow_Offset_Y ("Shadow_Offset_Y", Float) = 0
		_Shadow_Glow_Value ("Shadow_Glow_Value", Float) = 20
		_Tex_Distort ("Tex_Distort", 2D) = "white" {}
		_Dis_Speed_X ("Dis_Speed_X", Float) = 0
		_Dis_Speed_Y ("Dis_Speed_Y", Float) = 0
		_Distortion_Power_X ("Distortion_Power_X", Float) = 0
		_Distortion_Power_Y ("Distortion_Power_Y", Float) = 0
		[KeywordEnum(Off,On)] _Vertex_Alpha_Color ("Vertex_Alpha_Color", Float) = 0
		[KeywordEnum(Off,On)] _Vertex_Alpha_Use ("Vertex_Alpha_Use", Float) = 0
		[ASEEnd] _Alphaclip_Value ("Alphaclip_Value", Float) = 0
		[HideInInspector] _CustomData_MainTiling_CD1XYXY ("CustomData_MainTiling_CD1[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_MainTiling_CD2XYXY ("CustomData_MainTiling_CD2[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_MainOffset_CD1XYXY ("CustomData_MainOffset_CD1[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_MainOffset_CD2XYXY ("CustomData_MainOffset_CD2[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_StepValue_CD1XYXY ("CustomData_StepValue_CD1[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_DistortTiling_CD1XYXY ("CustomData_DistortTiling_CD1[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_DistortTiling_CD2XYXY ("CustomData_DistortTiling_CD2[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_DistortOffset_CD1XYXY ("CustomData_DistortOffset_CD1[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_DistortOffset_CD2XYXY ("CustomData_DistortOffset_CD2[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_DistortPower_CD2XYXY ("CustomData_DistortPower_CD2[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_ShadingPower_CD1_GColorShadowXYXY ("CustomData_ShadingPower_CD1_[G]Color/Shadow[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_ShadingOffset_CD2_GColorOffsetXYXY ("CustomData_ShadingOffset_CD2_[G]ColorOffset[X,Y][X,Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_ShadingOffset_CD2_ShadowOffsetXYXY ("CustomData_ShadingOffset_CD2_ShadowOffset[X,Y][X,Y]", Vector) = (0,0,0,0)
		[Enum(UnityEngine.Rendering.BlendMode)] [HideInInspector] _SrcBlend ("Src Blend", Float) = 5
		[Enum(UnityEngine.Rendering.BlendMode)] [HideInInspector] _DstBlend ("Dst Blend", Float) = 10
		[Enum(UnityEngine.Rendering.BlendMode)] [HideInInspector] _SrcBlendAlpha ("Src Blend Alpha", Float) = 1
		[Enum(UnityEngine.Rendering.BlendMode)] [HideInInspector] _DstBlendAlpha ("Dst Blend Alpha", Float) = 10
		[Toggle(_ALPHAPREMULTIPLY_ON)] [HideInInspector] _AlphaPremultiplyOn ("Alpha Premultiply On", Float) = 0
		[Enum(Off,0, On,1)] [HideInInspector] _ZWrite ("Z Write", Float) = 0
		[Enum(UnityEngine.Rendering.CompareFunction)] [HideInInspector] _ZTest ("Z Test", Float) = 4
		[Enum(UnityEngine.Rendering.CullMode)] [HideInInspector] _Cull ("Cull", Float) = 2
		[HideInInspector] _ZOffsetFactor ("Z Offset Factor", Range(-1, 1)) = 0
		[HideInInspector] _ZOffsetUnits ("Z Offset Units", Range(-1, 1)) = 0
	}
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Cull [_Cull]
            Offset [_ZOffsetFactor], [_ZOffsetUnits]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _Tex_Main; float4 _Tex_Main_ST;
sampler2D _Tex_Distort; float4 _Tex_Distort_ST;
float4 _RColor;
float _Mutiply;
float _Main_Speed_X;
float _Main_Speed_Y;
float4 _GColor;
float _GColor_Glow_Value;
float _GStep_Value;
float _GColor_Power;
float _GColor_Offset_X;
float _GColor_Offset_Y;
float _BStep_Glow_Value;
float _BStep_Value;
float _Shadow_Color_Multiply;
float _Shadow_Power;
float _Shadow_Offset_X;
float _Shadow_Offset_Y;
float _Shadow_Glow_Value;
float _Dis_Speed_X;
float _Dis_Speed_Y;
float _Distortion_Power_X;
float _Distortion_Power_Y;
float _Vertex_Alpha_Color;
float _Vertex_Alpha_Use;
float _Alphaclip_Value;
float4 _CustomData_MainTiling_CD1XYXY;
float4 _CustomData_MainTiling_CD2XYXY;
float4 _CustomData_MainOffset_CD1XYXY;
float4 _CustomData_MainOffset_CD2XYXY;
float4 _CustomData_StepValue_CD1XYXY;
float4 _CustomData_DistortTiling_CD1XYXY;
float4 _CustomData_DistortTiling_CD2XYXY;
float4 _CustomData_DistortOffset_CD1XYXY;
float4 _CustomData_DistortOffset_CD2XYXY;
float4 _CustomData_DistortPower_CD2XYXY;
float4 _CustomData_ShadingPower_CD1_GColorShadowXYXY;
float4 _CustomData_ShadingOffset_CD2_GColorOffsetXYXY;
float4 _CustomData_ShadingOffset_CD2_ShadowOffsetXYXY;
float _SrcBlend;
float _DstBlend;
float _SrcBlendAlpha;
float _DstBlendAlpha;
float _AlphaPremultiplyOn;
float _ZWrite;
float _ZTest;
float _Cull;
float _ZOffsetFactor;
float _ZOffsetUnits;
            struct Attributes
            {
                float4 vertex : POSITION;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv.xy;
uv += (tex2D(_Tex_Distort, TRANSFORM_TEX(IN.uv.xy, _Tex_Distort) + _Time.y * float2(_Dis_Speed_X, _Dis_Speed_Y)).rg - 0.5) * float2(_Distortion_Power_X, _Distortion_Power_Y);
half4 tex = tex2D(_Tex_Main, TRANSFORM_TEX(uv, _Tex_Main) + _Time.y * float2(_Main_Speed_X, _Main_Speed_Y));
tex *= IN.color;
tex.rgb *= _Mutiply;
return tex;
            }
            ENDHLSL
        }
    }
}
