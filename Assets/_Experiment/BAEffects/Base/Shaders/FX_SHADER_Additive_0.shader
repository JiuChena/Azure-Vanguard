Shader "DSFX/FX_SHADER_Additive_0" {
	Properties {
		[HDR] _Color ("Color", Vector) = (1,1,1,1)
		_Texture ("Texture", 2D) = "white" {}
		[Toggle] _Custom_Data_Offset_Use ("Custom_Data_Offset_Use", Float) = 0
		[Toggle] _ZWrite_Mode ("ZWrite_Mode", Float) = 0
		[Enum(UnityEngine.Rendering.CullMode)] _Cull_Mode ("Cull_Mode", Float) = 2
		_ZOffsetFactor ("ZOffsetFactor", Float) = 0
		_ZOffsetUnits ("ZOffsetUnits", Float) = 0
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest_Mode ("ZTest_Mode", Float) = 4
	}
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite [_ZWrite_Mode]
            ZTest [_ZTest_Mode]
            Cull [_Cull_Mode]
            Offset [_ZOffsetFactor], [_ZOffsetUnits]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _Texture; float4 _Texture_ST;
float4 _Color;
float _Custom_Data_Offset_Use;
float _ZWrite_Mode;
float _Cull_Mode;
float _ZOffsetFactor;
float _ZOffsetUnits;
float _ZTest_Mode;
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
                float2 uv = TRANSFORM_TEX(IN.uv.xy, _Texture);
                uv += _Custom_Data_Offset_Use != 0 ? IN.stream1.xy : 0;
                half4 tex = tex2D(_Texture, uv);
                return half4(tex.rgb * IN.color.rgb * _Color.rgb * (IN.color.a * tex.a), 1);
            }
            ENDHLSL
        }
    }
}
