Shader "UI/MapParchment"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _PaperTint ("Paper Tint", Color) = (0.82,0.73,0.56,1)
        _InkTint ("Ink Tint", Color) = (0.31,0.25,0.17,1)
        _WaterTint ("Water Tint", Color) = (0.50,0.64,0.66,1)
        _GridColor ("Grid Color", Color) = (0.27,0.22,0.15,0.16)
        _GridDensity ("Grid Density", Float) = 10
        _Vignette ("Vignette", Range(0,1)) = 0.20
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Parchment"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _PaperTint;
            fixed4 _InkTint;
            fixed4 _WaterTint;
            fixed4 _GridColor;
            float _GridDensity;
            float _Vignette;
            float4 _ClipRect;

            v2f vert(appdata_t input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.worldPosition = input.vertex;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                output.color = input.color * _Color;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                fixed4 source = tex2D(_MainTex, input.uv);
                float luminance = dot(source.rgb, float3(0.299, 0.587, 0.114));
                float paperValue = saturate(luminance * 1.8 + 0.16);
                float3 parchment = lerp(_InkTint.rgb, _PaperTint.rgb, paperValue);
                float waterMask = saturate((source.b - max(source.r, source.g) - 0.025) * 2.6);
                float3 color = lerp(parchment, _WaterTint.rgb * (0.78 + luminance * 0.25), waterMask * 0.78);

                float2 grid = abs(frac(input.uv * max(1.0, _GridDensity)) - 0.5);
                float gridLine = 1.0 - smoothstep(0.475, 0.5, max(grid.x, grid.y));
                color = lerp(color, _GridColor.rgb, gridLine * _GridColor.a);

                float2 centered = input.uv * 2.0 - 1.0;
                float vignette = 1.0 - _Vignette * smoothstep(0.50, 1.42, length(centered));
                color *= vignette;

                fixed4 result = fixed4(color, source.a) * input.color;
                #ifdef UNITY_UI_CLIP_RECT
                result.a *= UnityGet2DClipping(input.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a - 0.001);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
