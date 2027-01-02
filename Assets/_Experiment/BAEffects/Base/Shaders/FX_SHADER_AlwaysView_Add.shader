Shader "DSFX/FX_SHADER_AlwaysView_Add" {
	Properties {
		_FX_TEX_FocusLine ("FX_TEX_FocusLine", 2D) = "white" {}
		_TextureSample0 ("Texture Sample 0", 2D) = "white" {}
		[HDR] _Color ("Color", Vector) = (1,1,1,1)
		[HideInInspector] _texcoord ("", 2D) = "white" {}
	}
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            ZTest Always
            Cull Back
            Offset 0, 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _FX_TEX_FocusLine; float4 _FX_TEX_FocusLine_ST;
float4 _Color;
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
half4 tex = tex2D(_FX_TEX_FocusLine, TRANSFORM_TEX(uv, _FX_TEX_FocusLine) + _Time.y * float2(0, 0));
tex *= _Color;
tex *= IN.color;
tex.rgb *= 1.0;
return tex;
            }
            ENDHLSL
        }
    }
}
