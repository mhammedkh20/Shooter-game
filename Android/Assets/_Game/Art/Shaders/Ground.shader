// Worn navy concrete, mapped in world space. Two rotated tile layers + a 64 m macro mask hide every repetition.
Shader "BoneClan/Ground"
{
    Properties
    {
        _Data ("Tile: value, smoothness, occlusion, worn", 2D) = "gray" {}
        [Normal] _TileNormal ("Tile normal", 2D) = "bump" {}
        [Normal] _DetailNormal ("Detail normal (2 m)", 2D) = "bump" {}
        _Macro ("Macro 64 m: damp, dirt, brightness, paint", 2D) = "black" {}
        _Tyres ("Tyre marks 64 m", 2D) = "black" {}
        _ColorDark ("Base dark", Color) = (0.086,0.129,0.227,1)
        _ColorLight ("Base light", Color) = (0.106,0.153,0.259,1)
        _DirtColor ("Dirt", Color) = (0.17,0.165,0.17,1)
        _PaintColor ("Faded paint", Color) = (0.55,0.47,0.27,1)
        _GridColor ("Grid tint", Color) = (0.27,0.33,0.44,1)
        _GridStrength ("Grid strength", Range(0,1)) = 0.6
        _Contrast ("Tile contrast", Range(0,3)) = 2.0
        _NormalStrength ("Normal strength", Range(0,2)) = 1
        _DetailStrength ("Detail strength", Range(0,2)) = 0.6
        _DampSmoothness ("Damp smoothness", Range(0,1)) = 0.42
        _PaintAmount ("Paint amount", Range(0,1)) = 0.6
        _Grey ("Worn grey mix", Range(0,1)) = 0.9
        _Lift ("Brightness", Range(0.5,5)) = 2.8
        _TileSize ("Tile size (m)", Float) = 8
        _MacroSize ("Macro size (m)", Float) = 64
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "UniversalMaterialType"="Lit" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
        TEXTURE2D(_Data); SAMPLER(sampler_Data);
        TEXTURE2D(_TileNormal); SAMPLER(sampler_TileNormal);
        TEXTURE2D(_DetailNormal); SAMPLER(sampler_DetailNormal);
        TEXTURE2D(_Macro); SAMPLER(sampler_Macro);
        TEXTURE2D(_Tyres);
        CBUFFER_START(UnityPerMaterial)
            float4 _Data_ST; half4 _ColorDark, _ColorLight, _DirtColor, _PaintColor, _GridColor;
            half _GridStrength, _Contrast, _NormalStrength, _DetailStrength, _DampSmoothness, _PaintAmount, _Grey, _Lift; float _TileSize, _MacroSize;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fog : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes i)
        {
            Varyings o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
            o.fog = ComputeFogFactor(o.positionCS.z); return o;
        }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #define _SPECULAR_SETUP 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float2 uvA = p / _TileSize;
                float2 q = float2(p.x * 0.7986 - p.y * 0.6018, p.x * 0.6018 + p.y * 0.7986);   // 37 deg, different scale
                float2 uvB = q / (_TileSize * 1.37) + 0.37;
                half4 macro = SAMPLE_TEXTURE2D(_Macro, sampler_Macro, p / _MacroSize + 0.5);
                half tyre = SAMPLE_TEXTURE2D(_Tyres, sampler_Macro, p / _MacroSize + 0.5).r;
                half4 a = SAMPLE_TEXTURE2D(_Data, sampler_Data, uvA);
                half4 b = SAMPLE_TEXTURE2D(_Data, sampler_Data, uvB);

                // the slab joints come only from layer A; layer B just changes the surface wear
                half value = a.r + (b.r - 0.5h) * 0.55h * saturate(b.b * 2 - 0.9h);
                value += (macro.b - 0.5h) * 0.26h;
                half t = saturate((value - 0.5h) * _Contrast + 0.5h);
                half3 albedo = lerp(_ColorDark.rgb * 0.80h, _ColorLight.rgb * 1.32h, t);
                half l = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
                albedo = lerp(albedo, l * half3(0.98h, 1.04h, 1.06h) * 1.24h, saturate(_Grey * lerp(0.92h, 1.1h, t))) * _Lift;   // worn concrete: navy, not neon blue
                albedo *= lerp(0.58h, 1.0h, a.b);

                half dirt = saturate((macro.g - 0.55h) * 2.4h) * 0.42h;
                albedo = lerp(albedo, _DirtColor.rgb * lerp(0.55h, 1.05h, t), dirt * 0.55h);

                float2 g = abs(frac(p + 0.5) - 0.5); float2 w = fwidth(p) * 0.9 + 0.006;
                half grid = max(1 - smoothstep(0, w.x, g.x), 1 - smoothstep(0, w.y, g.y));
                albedo = lerp(albedo, _GridColor.rgb, grid * _GridStrength * saturate(0.35h + a.a) * a.b);

                half paint = saturate(macro.a * 2 - 1) * saturate(0.25h + t * 1.1h) * _PaintAmount * a.b;
                albedo = lerp(albedo, _PaintColor.rgb, paint);
                albedo *= 1 - tyre * 0.42h;

                half damp = smoothstep(0.22h, 0.80h, macro.r * (1.04h - value * 0.10h));
                albedo *= lerp(1, 0.66h, damp);
                half smoothness = lerp(saturate(a.g * 0.9h + b.g * 0.25h - dirt * 0.25h), _DampSmoothness, damp);

                half3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_TileNormal, sampler_TileNormal, uvA), _NormalStrength);
                half3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormal, sampler_DetailNormal, p * 0.5), _DetailStrength);
                half3 n = half3(n1.xy + n2.xy, n1.z * n2.z); n.xy *= lerp(1, 0.22h, damp); n = normalize(n);

                InputData d = (InputData)0;
                d.positionWS = i.positionWS; d.positionCS = i.positionCS;
                d.normalWS = normalize(half3(n.x, n.z, n.y));
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.fogCoord = InitializeInputDataFog(float4(i.positionWS, 1), i.fog);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.bakedGI = SampleSH(d.normalWS);
                d.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo; s.metallic = 0; s.specular = lerp(0.010h, 0.034h, damp * damp); s.smoothness = smoothness; s.occlusion = lerp(0.55h, 1, a.b); s.alpha = 1; s.normalTS = n;
                #ifdef _DBUFFER
                    ApplyDecalToSurfaceData(i.positionCS, s, d);
                #endif
                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = MixFog(c.rgb, d.fogCoord);
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment F
            half F(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment F
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            void F(Varyings i, out half4 outN : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outL : SV_Target1
            #endif
            )
            {
                outN = half4(0, 1, 0, 0);
                #ifdef _WRITE_RENDERING_LAYERS
                    outL = EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }
    }
}
