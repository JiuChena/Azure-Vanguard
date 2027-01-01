Shader "DSFX/FX_SHADER_Step_Distort_1a" {
	Properties {
		[HDR] _Color ("Color", Vector) = (1,1,1,1)
		_Multiply ("Multiply", Float) = 1
		_Tex_Main ("Tex_Main", 2D) = "white" {}
		[KeywordEnum(RGB,RGBA)] _RGBRGBA ("RGB>RGBA", Float) = 0
		_Main_Speed_X ("Main_Speed_X", Float) = 0
		_Main_Speed_Y ("Main_Speed_Y", Float) = 0
		[KeywordEnum(Off,Use)] _Main_Distort_Use ("Main_Distort_Use", Float) = 0
		_Tex_Mask ("Tex_Mask", 2D) = "white" {}
		_Mask_Speed_X ("Mask_Speed_X", Float) = 0
		_Mask_Speed_Y ("Mask_Speed_Y", Float) = 0
		[KeywordEnum(Off,Use)] _Mask_Distort_Use ("Mask_Distort_Use", Float) = 0
		_Tex_Distort ("Tex_Distort", 2D) = "white" {}
		_Dis_Speed_X ("Dis_Speed_X", Float) = 0
		_Dis_Speed_Y ("Dis_Speed_Y", Float) = 0
		_Distortion_Power_X ("Distortion_Power_X", Float) = 0
		_Distortion_Power_Y ("Distortion_Power_Y", Float) = 0
		_Step_Power ("Step_Power", Range(0, 1)) = 0
		[KeywordEnum(Step_CustomData,Vertex_Color)] _Step_Vertex_Color_Use ("Step_Vertex_Color_Use", Float) = 0
		[Toggle] _Step_Vertex_Alpha_Use ("Step_Vertex_Alpha_Use", Float) = 0
		[Toggle] _UV_Add_Use ("UV_Add_Use", Float) = 1
		_UV_Add_TilingOffset ("UV_Add_Tiling/Offset", Vector) = (0,0,0,0)
		[ASEEnd] _Alphaclip_Value ("Alphaclip_Value", Float) = 0
		[HideInInspector] _CustomData_MainTiling_CD1XYXY ("CustomData_MainTiling_CD1[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_MainTiling_CD2XYXY ("CustomData_MainTiling_CD2[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_MainOffset_CD1XYXY ("CustomData_MainOffset_CD1[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_MainOffset_CD2XYXY ("CustomData_MainOffset_CD2[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_MaskTiling_CD1XYXY ("CustomData_MaskTiling_CD1[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_MaskTiling_CD2XYXY ("CustomData_MaskTiling_CD2[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_MaskOffset_CD1XYXY ("CustomData_MaskOffset_CD1[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_MaskOffset_CD2XYXY ("CustomData_MaskOffset_CD2[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_DistortTiling_CD1XYXY ("CustomData_DistortTiling_CD1[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_DistortTiling_CD2XYXY ("CustomData_DistortTiling_CD2[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_DistortOffset_CD1XYXY ("CustomData_DistortOffset_CD1[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_DistortOffset_CD2XYXY ("CustomData_DistortOffset_CD2[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_DistortPower_CD2XYXY ("CustomData_DistortPower_CD2[X.Y][X.Y]", Vector) = (0,0,0,0)
		[HideInInspector] _CustomData_StepValue_CD1XYXY ("CustomData_StepValue_CD1[X.Y][X.Y]", Vector) = (0,0,0,0)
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
sampler2D _Tex_Mask; float4 _Tex_Mask_ST;
sampler2D _Tex_Distort; float4 _Tex_Distort_ST;
float4 _Color;
float _Multiply;
float _RGBRGBA;
float _Main_Speed_X;
float _Main_Speed_Y;
float _Main_Distort_Use;
float _Mask_Speed_X;
float _Mask_Speed_Y;
float _Mask_Distort_Use;
float _Dis_Speed_X;
float _Dis_Speed_Y;
float _Distortion_Power_X;
float _Distortion_Power_Y;
float _Step_Power;
float _Step_Vertex_Color_Use;
float _Step_Vertex_Alpha_Use;
float _UV_Add_Use;
float4 _UV_Add_TilingOffset;
float _Alphaclip_Value;
float4 _CustomData_MainTiling_CD1XYXY;
float4 _CustomData_MainTiling_CD2XYXY;
float4 _CustomData_MainOffset_CD1XYXY;
float4 _CustomData_MainOffset_CD2XYXY;
float4 _CustomData_MaskTiling_CD1XYXY;
float4 _CustomData_MaskTiling_CD2XYXY;
float4 _CustomData_MaskOffset_CD1XYXY;
float4 _CustomData_MaskOffset_CD2XYXY;
float4 _CustomData_DistortTiling_CD1XYXY;
float4 _CustomData_DistortTiling_CD2XYXY;
float4 _CustomData_DistortOffset_CD1XYXY;
float4 _CustomData_DistortOffset_CD2XYXY;
float4 _CustomData_DistortPower_CD2XYXY;
float4 _CustomData_StepValue_CD1XYXY;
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
half4 mask = tex2D(_Tex_Mask, TRANSFORM_TEX(IN.uv.xy, _Tex_Mask) + _Time.y * float2(_Mask_Speed_X, _Mask_Speed_Y));
tex.a *= mask.r;
tex.a *= lerp(1.0, max(tex.r, max(tex.g, tex.b)), saturate(_RGBRGBA));
                half coverage = tex.a;
                half threshold = saturate(_Step_Power);
                tex.a = coverage * saturate((coverage - threshold) * 4.0 + 0.5);
tex *= _Color;
tex *= IN.color;
tex.rgb *= _Multiply;
return tex;
            }
            ENDHLSL
        }
    }
}
