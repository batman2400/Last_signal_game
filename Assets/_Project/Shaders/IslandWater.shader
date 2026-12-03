// Project-owned URP water surface for Last Signal.
//
// One shader drives ocean, river, lagoon and swamp materials through material
// parameters only:
//   * two scrolling normal layers driven by _Time and UV-space flow direction
//   * shallow/deep colour blended by water depth
//   * depth-based shoreline foam plus UV-edge bank foam for the river
//   * translucent surfaces with optional scene-colour refraction on URP quality
//     levels that enable the Depth and Opaque textures
//
// The river mesh stores distance along the flow in UV.y and cross-width in UV.x,
// so _FlowDirection (0,1) makes ripples travel downstream. UV1.x carries the local
// water depth in metres; it is used when the depth texture is unavailable.

Shader "LastSignal/Island Water"
{
    Properties
    {
        _ShallowColor("Shallow Colour", Color) = (0.22, 0.80, 0.72, 1)
        _DeepColor("Deep Colour", Color) = (0.02, 0.18, 0.14, 1)
        _DepthDistance("Depth Distance", Float) = 2.0
        _FlowSpeed("Flow Speed", Float) = 0.4
        _FlowDirection("Flow Direction (UV)", Vector) = (0, 1, 0, 0)
        _RippleScale("Ripple Scale", Float) = 4.0
        _NormalStrength("Normal Strength", Range(0, 2)) = 0.7
        _WaveHeight("Wave Height", Float) = 0.04
        _FoamAmount("Foam Amount", Range(0, 1)) = 0.7
        _FoamColor("Foam Colour", Color) = (0.85, 0.95, 0.90, 1)
        _ShoreDistance("Shore Foam Distance", Float) = 0.6
        _BankFoam("Bank Foam", Range(0, 1)) = 0.0
        _Transparency("Transparency", Range(0, 1)) = 0.72
        _NormalTiling("Normal Tiling", Float) = 1.5
        _NormalMap("Normal Map A", 2D) = "bump" {}
        _NormalMap2("Normal Map B", 2D) = "bump" {}
        _RefractionStrength("Refraction", Range(0, 1)) = 0.2
        _SpecularPower("Specular Power", Float) = 120
        _SpecularStrength("Specular Strength", Float) = 0.6
        _ReflectionStrength("Environment Reflection", Range(0, 1)) = 0.65
        _ReflectionRoughness("Reflection Roughness", Range(0, 1)) = 0.18
        _FallbackDepth("Fallback Depth", Float) = 2.0
        [Toggle(_ISLAND_SCENE_TEXTURES)] _UseSceneDepth("Use Scene Depth", Float) = 1
        [Toggle(_ISLAND_REFRACTION)] _UseRefraction("Use Refraction", Float) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        LOD 300

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _ISLAND_SCENE_TEXTURES
            #pragma shader_feature_local_fragment _ISLAND_REFRACTION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #if defined(_ISLAND_SCENE_TEXTURES)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #endif

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float4 _FlowDirection;
                float _DepthDistance;
                float _FlowSpeed;
                float _RippleScale;
                float _NormalStrength;
                float _WaveHeight;
                float _FoamAmount;
                float _ShoreDistance;
                float _BankFoam;
                float _Transparency;
                float _NormalTiling;
                float _RefractionStrength;
                float _SpecularPower;
                float _SpecularStrength;
                float _ReflectionStrength;
                float _ReflectionRoughness;
                float _FallbackDepth;
                float _UseSceneDepth;
                float _UseRefraction;
            CBUFFER_END

            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURE2D(_NormalMap2);
            SAMPLER(sampler_NormalMap2);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float2 uv1 : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);

                float2 flow = normalize(_FlowDirection.xy + float2(0.0001, 0.0));
                float2 crossDir = float2(flow.y, -flow.x);
                float phase = dot(input.uv, flow) * _RippleScale * 6.2831853
                            + _Time.y * _FlowSpeed * 6.2831853;
                float crossPhase = dot(input.uv, crossDir) * _RippleScale * 3.5
                                 - _Time.y * _FlowSpeed * 2.4;
                positionWS.y += (sin(phase) * 0.65 + sin(crossPhase) * 0.35) * _WaveHeight;

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = input.uv;
                output.uv1 = input.uv1;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float SampleWaterDepth(Varyings input, float2 screenUV)
            {
            #if defined(_ISLAND_SCENE_TEXTURES)
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                float surfaceEye = input.positionCS.w;
                return max(0.0, sceneEye - surfaceEye);
            #else
                return input.uv1.x > 0.01 ? input.uv1.x : _FallbackDepth;
            #endif
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 flow = normalize(_FlowDirection.xy + float2(0.0001, 0.0));
                float time = _Time.y;

                // Two normal layers, different speeds and scales, scrolling along UV.Y.
                float2 uvA = input.uv * _NormalTiling + flow * (time * _FlowSpeed);
                float2 uvB = input.uv * (_NormalTiling * 1.73)
                           - flow * (time * _FlowSpeed * 0.55)
                           + float2(0.37, 0.21);
                float3 normalA = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvA), _NormalStrength);
                float3 normalB = UnpackNormalScale(
                    SAMPLE_TEXTURE2D(_NormalMap2, sampler_NormalMap2, uvB), _NormalStrength);
                float3 mapNormal = normalize(float3(normalA.xy + normalB.xy, 1.0));

                // Water surfaces are effectively horizontal, so a world-up frame is
                // stable and cheaper than carrying mesh tangents.
                float3 normalWS = normalize(float3(mapNormal.x, 1.0, mapNormal.y));

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleWaterDepth(input, screenUV);
                float depthT = saturate(depth / max(_DepthDistance, 0.001));
                float depthSmooth = smoothstep(0.0, 1.0, depthT);

                float3 shallow = _ShallowColor.rgb;
                float3 deep = _DeepColor.rgb;
                float3 waterColor = lerp(shallow, deep, depthSmooth);
                float alpha = lerp(_Transparency * 0.78, _Transparency, depthSmooth);

                // Optional refraction of the opaque scene. The offset is tiny and fades
                // out in deep water so it never distorts the shoreline.
            #if defined(_ISLAND_SCENE_TEXTURES) && defined(_ISLAND_REFRACTION)
                float2 refrOffset = normalWS.xz * (_RefractionStrength * 0.02);
                float3 sceneColor = SampleSceneColor(screenUV + refrOffset);
                waterColor = lerp(waterColor, sceneColor, _RefractionStrength * (1.0 - depthSmooth) * 0.55);
            #endif

                // Sun specular and Fresnel rim.
                Light mainLight = GetMainLight();
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - input.positionWS);
                float3 halfDir = normalize(mainLight.direction + viewDir);
                float specular = pow(saturate(dot(normalWS, halfDir)), max(_SpecularPower, 1.0));
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDir)), 4.0);
                waterColor += mainLight.color * specular * _SpecularStrength * (0.45 + fresnel);
                float3 reflectedDirection = reflect(-viewDir, normalWS);
                half3 environmentReflection = GlossyEnvironmentReflection(
                    reflectedDirection, _ReflectionRoughness, 1.0h);
                waterColor = lerp(waterColor, environmentReflection,
                    saturate(_ReflectionStrength * fresnel));

                // Shore foam from water depth, plus UV-edge foam on the river.
                float shore = 1.0 - saturate(depth / max(_ShoreDistance, 0.001));
                float bankEdge = 1.0 - saturate(min(input.uv.x, 1.0 - input.uv.x) * 2.0);
                float rippleFoam = saturate((normalA.x + normalB.y) * 0.75 + 0.55);
                float crest = smoothstep(0.55, 1.10, length(normalA.xy) + length(normalB.xy));
                float foam = saturate(shore * _FoamAmount
                                    + bankEdge * _BankFoam * _FoamAmount * 0.9
                                    + crest * _FoamAmount * 0.35);
                foam *= saturate(0.45 + rippleFoam);
                foam = smoothstep(0.30, 0.85, foam);
                waterColor = lerp(waterColor, _FoamColor.rgb, foam);
                alpha = saturate(max(alpha, foam));

                waterColor = MixFog(waterColor, input.fogFactor);
                return half4(waterColor, alpha * _ShallowColor.a);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
