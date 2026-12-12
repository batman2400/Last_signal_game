Shader "LastSignal/ObjectiveBeamUnlit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,0.78,0.12,0.38)
        _EmissionColor ("Emission", Color) = (1.8,1.4,0.2,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            fixed4 _EmissionColor;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 position : SV_POSITION; };
            v2f vert(appdata v) { v2f o; o.position = UnityObjectToClipPos(v.vertex); return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 result = _Color;
                result.rgb += _EmissionColor.rgb;
                return result;
            }
            ENDCG
        }
    }
}
