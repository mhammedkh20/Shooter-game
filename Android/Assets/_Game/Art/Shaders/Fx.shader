// Unlit particle/decal shader: texture x vertex colour, optional soft edge against the scene, light fog.
Shader "BoneClan/Fx"
{
    Properties
    {
        _BaseMap ("Sprite", 2D) = "white" {}
        [HDR] _Color ("Tint", Color) = (1,1,1,1)
        _Soft ("Soft distance (m, 0 = off)", Float) = 0
        _Lit ("Darkened by the night (smoke, dust)", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination", Float) = 10
        _Offset ("Depth offset", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend [_Src] [_Dst] ZWrite Off ZTest [_ZTest] Cull Off Offset [_Offset], [_Offset]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Color; float _Soft, _Lit, _Src, _Dst, _Offset, _ZTest;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.c = i.c; o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 Frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _Color * i.c;
                if (_Soft > 0) { float s = LinearEyeDepth(LoadSceneDepth(uint2(i.p.xy)), _ZBufferParams); c.a *= saturate((s - i.p.w) / _Soft); }
                c.rgb *= lerp(1, half3(0.42h, 0.47h, 0.58h), _Lit); if (_Dst > 5) c.rgb = MixFog(c.rgb, i.fog); return c;
            }
            ENDHLSL
        }
    }
}
