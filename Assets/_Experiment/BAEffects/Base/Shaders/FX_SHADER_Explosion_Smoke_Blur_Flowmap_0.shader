Shader "DSFX/FX_SHADER_Explosion_Smoke_Blur_Flowmap_0"
{
    // 按原 GLES 程序采样流图、烟雾通道和粒子自定义数据。
    Properties
    {
        _RColor ("_RColor", Color) = (1.0,1.0,1.0,1.0)
        _Mutiply ("_Mutiply", Float) = 1.0
        _MainTexRGBA ("_MainTexRGBA", 2D) = "white" {}
        _GColor ("_GColor", Color) = (1.0,0.29894590377807617,0.0,0.0)
        _Color_Custom_Data_Use ("_Color_Custom_Data_Use", Float) = 1.0
        _GCustom_Data_Use ("_GCustom_Data_Use", Float) = 1.0
        _GColor_Sharpness ("_GColor_Sharpness", Float) = 20.0
        _GDisappear_Offset ("_GDisappear_Offset", Range(0.0, 1.0)) = 0.0
        _BCustom_Data_Use ("_BCustom_Data_Use", Float) = 1.0
        _BStep_Glow_Value ("_BStep_Glow_Value", Float) = 20.0
        _BDisappear_Offset ("_BDisappear_Offset", Range(0.0, 1.0)) = 0.0
        _Shadow_Color_Multiply ("_Shadow_Color_Multiply", Range(0.0, 1.0)) = 0.5
        _Shadow_Value_Data_Use ("_Shadow_Value_Data_Use", Float) = 0.0
        _Shadow_Value ("_Shadow_Value", Range(-0.30000001192092896, 0.0)) = 0.0
        _Shadow_Glow_Value ("_Shadow_Glow_Value", Float) = 20.0
        _FlowTexRGB ("_FlowTexRGB", 2D) = "white" {}
        _Flowspeed_Data_Use ("_Flowspeed_Data_Use", Float) = 0.0
        _FlowSpeed ("_FlowSpeed", Float) = 1.0
        _ZWrite_Mode ("_ZWrite_Mode", Float) = 0.0
        _ZTest_Mode ("_ZTest_Mode", Float) = 4.0
        _Cull_Mode ("_Cull_Mode", Float) = 2.0
        _texcoord ("_texcoord", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha, SrcAlpha OneMinusSrcAlpha
            ZWrite [_ZWrite_Mode]
            ZTest [_ZTest_Mode]
            Cull [_Cull_Mode]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTexRGBA;
            sampler2D _FlowTexRGB;
            float4 _FlowTexRGB_ST;
            half4 _RColor, _GColor;
            float _FlowSpeed, _Flowspeed_Data_Use;
            float _BDisappear_Offset, _BCustom_Data_Use, _BStep_Glow_Value;
            float _GDisappear_Offset, _GCustom_Data_Use, _GColor_Sharpness;
            float _Shadow_Value, _Shadow_Value_Data_Use, _Shadow_Color_Multiply, _Shadow_Glow_Value;
            float _Color_Custom_Data_Use;
            float _Mutiply;

            struct Attributes
            {
                float4 position : POSITION;
                float4 uv : TEXCOORD0;
                float4 custom : TEXCOORD1;
                float4 customColor : TEXCOORD2;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 uv : TEXCOORD0;
                float4 custom : TEXCOORD1;
                float4 customColor : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.custom = input.custom;
                output.customColor = input.customColor;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv.xy;
                float2 flow = tex2D(_FlowTexRGB, TRANSFORM_TEX(uv, _FlowTexRGB)).rg * 2 - 1;
                flow *= _Flowspeed_Data_Use != 0 ? input.custom.y : _FlowSpeed;
                float phase = frac(_Time.y * 0.5);
                float secondPhase = frac(_Time.y * 0.5 + 0.5);
                half4 first = tex2D(_MainTexRGBA, uv - flow * phase);
                half4 second = tex2D(_MainTexRGBA, uv - flow * secondPhase);
                half4 channels = lerp(second, first, abs(1 - 2 * secondPhase));

                half dissolve = _BCustom_Data_Use != 0 ? input.custom.w : _BDisappear_Offset;
                half shadowOffset = _Shadow_Value_Data_Use != 0 ? input.custom.x : _Shadow_Value;
                half shadow = saturate((dissolve - channels.b - shadowOffset) * _Shadow_Glow_Value);
                half shade = lerp(channels.r, _Shadow_Color_Multiply, shadow);
                half3 baseColor = shade * input.color.rgb * _RColor.rgb;
                half3 glowColor = _Color_Custom_Data_Use != 0 ? input.customColor.rgb : _GColor.rgb;
                half greenThreshold = _GCustom_Data_Use != 0 ? input.custom.z : _GDisappear_Offset;
                half glow = saturate((channels.g - greenThreshold) * _GColor_Sharpness);
                half opacity = saturate((channels.b - dissolve) * _BStep_Glow_Value)
                    * channels.a * input.color.a * _RColor.a;
                return half4(lerp(baseColor, glowColor, glow), opacity) * _Mutiply;
            }
            ENDHLSL
        }
    }
}
