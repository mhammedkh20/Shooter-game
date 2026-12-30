// Pass 0 marks every visible character pixel in the stencil. Pass 1 paints the parts hidden behind a prop with one flat soft colour.
Shader "BoneClan/Silhouette"
{
    Properties { _Color ("Colour", Color) = (0.8,0.9,1,0.45) _Gap ("Minimum depth behind the prop (m)", Float) = 0.30 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Color; float _Gap;
        CBUFFER_END
        struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
        V Vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); return o; }
        ENDHLSL
        Pass
        {
            Name "Mark" Tags { "LightMode"="UniversalForward" } ColorMask 0 ZWrite Off ZTest LEqual Stencil { Ref 8 WriteMask 8 Pass Replace }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment F
            half4 F(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Hidden" Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Greater Stencil { Ref 8 ReadMask 8 WriteMask 8 Comp NotEqual Pass Replace }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment F
            half4 F(V i) : SV_Target
            {
                float scene = LinearEyeDepth(LoadSceneDepth(uint2(i.p.xy)), _ZBufferParams); clip(i.p.w - scene - _Gap); return _Color;
            }
            ENDHLSL
        }
    }
}
