Shader "LastSignal/ObjectiveBeamUnlit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,0.8,0.05,0.9)
        _EmissionColor ("Emission", Color) = (0.35,0.28,0.02,1)
        _FadeStart ("Top Fade Start", Range(0,1)) = 0.72
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            // Deliberately omit fog variants and UNITY_APPLY_FOG so the beam stays visible through fog.
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            fixed4 _EmissionColor;
            float _FadeStart;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 position : SV_POSITION; float height01 : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                // Unity's cylinder primitive is 2 units tall, so this is 0 at the base and 1 at the top.
                o.height01 = saturate(v.vertex.y * 0.5 + 0.5);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 result = _Color;
                result.rgb += _EmissionColor.rgb;
                float fade = 1.0 - smoothstep(_FadeStart, 1.0, i.height01);
                result.a *= fade;
                return result;
            }
            ENDCG
        }
    }
}
