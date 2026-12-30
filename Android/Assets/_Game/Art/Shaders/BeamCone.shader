// Very soft flashlight cone. Mesh: apex at z = 0 (the lens), opens along +Z. uv.y = distance along the beam 0..1
Shader "BoneClan/BeamCone"
{
    Properties { [HDR] _Color ("Color", Color) = (1,0.95,0.85,1) _Intensity ("Intensity", Range(0,1)) = 0.16 _Falloff ("Falloff", Range(0.5,6)) = 2 _Cut ("Stops at (0-1)", Range(0,2)) = 2 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One ZWrite Off Cull Front ZTest LEqual
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Color; half _Intensity, _Falloff, _Cut; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct B { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float2 uv : TEXCOORD2; float eye : TEXCOORD3; };
            B V(A i) { B o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.eye = -TransformWorldToView(o.ws).z; return o; }
            half4 F(B i) : SV_Target
            {
                half facing = abs(dot(normalize(i.n), GetWorldSpaceNormalizeViewDir(i.ws)));
                half rim = smoothstep(0.0h, 0.75h, facing);                         // no hard outline
                half along = pow(saturate(1 - i.uv.y), _Falloff) * smoothstep(0, 0.02, i.uv.y + 0.012);
                float scene = LinearEyeDepth(SampleSceneDepth(i.cs.xy / _ScaledScreenParams.xy), _ZBufferParams);
                half soft = saturate((scene - i.eye) * 1.6 + 0.35);                  // melts into the floor
                half stop = saturate((_Cut - i.uv.y) * 14 + 0.5);                    // ends at the wall or cover in front of the rifle
                return half4(_Color.rgb * (_Intensity * rim * rim * along * soft * stop), 0);
            }
            ENDHLSL
        }
    }
}
