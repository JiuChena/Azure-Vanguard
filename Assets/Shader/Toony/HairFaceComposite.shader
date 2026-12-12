Shader "Hidden/Toony/Hair Face Composite"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZTest Always
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        float4 Vert(uint vertexID : SV_VertexID) : SV_POSITION
        {
            return GetFullScreenTriangleVertexPosition(vertexID);
        }
        ENDHLSL

        Pass
        {
            Name "Clear Hair Stencil"
            ColorMask 0
            Stencil { Ref 0 WriteMask 1 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "Composite Hair Face"
            Blend One OneMinusSrcAlpha
            Stencil { Ref 1 ReadMask 1 WriteMask 1 Comp Equal Pass Zero }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            TEXTURE2D(_HairFaceOverlay);

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return LOAD_TEXTURE2D(_HairFaceOverlay, int2(positionCS.xy));
            }
            ENDHLSL
        }
    }
}
