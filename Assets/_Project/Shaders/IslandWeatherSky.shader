Shader "LastSignal/Island Weather Sky"
{
	Properties
	{
		_CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.28
		_CloudDensity ("Cloud Density", Range(0, 1)) = 0.62
		_CloudSoftness ("Cloud Softness", Range(0.01, 1)) = 0.38
		_CloudSpeed ("Cloud Speed", Range(0, 0.1)) = 0.006
		_CloudColor ("Cloud Colour", Color) = (0.72, 0.78, 0.84, 1)
		[HideInInspector] _WindDirection ("Wind Direction", Vector) = (1, 0, 0, 0)
		[HideInInspector] _WindStrength ("Wind Strength", Float) = 0
		[HideInInspector] _SunDirection ("Sun Direction", Vector) = (0, 1, 0, 0)
		[HideInInspector] _MoonDirection ("Moon Direction", Vector) = (0, -1, 0, 0)
		[HideInInspector] _SunColor ("Sun Colour", Color) = (1, 1, 1, 1)
		[HideInInspector] _Daylight ("Daylight", Float) = 1
		[HideInInspector] _DuskFactor ("Dusk Factor", Float) = 0
		[HideInInspector] _NightFactor ("Night Factor", Float) = 0
		[HideInInspector] _StormFactor ("Storm Factor", Float) = 0
		[HideInInspector] _LightningFlash ("Lightning Flash", Float) = 0
	}

	SubShader
	{
		Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" }
		Pass
		{
			Name "WeatherSky"
			Cull Front
			ZWrite Off
			ZTest Always
			Blend One Zero

			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
				float _CloudCoverage;
				float _CloudDensity;
				float _CloudSoftness;
				float _CloudSpeed;
				float4 _CloudColor;
				float4 _WindDirection;
				float _WindStrength;
				float4 _SunDirection;
				float4 _MoonDirection;
				float4 _SunColor;
				float _Daylight;
				float _DuskFactor;
				float _NightFactor;
				float _StormFactor;
				float _LightningFlash;
			CBUFFER_END

			struct Attributes
			{
				float4 positionOS : POSITION;
			};

			struct Varyings
			{
				float4 positionCS : SV_POSITION;
				float3 direction : TEXCOORD0;
			};

			Varyings Vert(Attributes input)
			{
				Varyings output;
				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				output.positionCS.z = output.positionCS.w * UNITY_RAW_FAR_CLIP_VALUE;
				output.direction = normalize(input.positionOS.xyz);
				return output;
			}

			float Hash21(float2 p)
			{
				p = frac(p * float2(123.34, 456.21));
				p += dot(p, p + 45.32);
				return frac(p.x * p.y);
			}

			float ValueNoise(float2 p)
			{
				float2 cell = floor(p);
				float2 local = frac(p);
				local = local * local * (3.0 - 2.0 * local);
				float a = Hash21(cell);
				float b = Hash21(cell + float2(1.0, 0.0));
				float c = Hash21(cell + float2(0.0, 1.0));
				float d = Hash21(cell + float2(1.0, 1.0));
				return lerp(lerp(a, b, local.x), lerp(c, d, local.x), local.y);
			}

			float CloudNoise(float2 p)
			{
				float value = 0.0;
				float amplitude = 0.55;
				[unroll]
				for (int octave = 0; octave < 3; octave++)
				{
					value += ValueNoise(p) * amplitude;
					p = p * 2.03 + 17.17;
					amplitude *= 0.5;
				}
				return value / 0.9625;
			}

			float4 Frag(Varyings input) : SV_Target
			{
				float3 direction = normalize(input.direction);
				float horizonBlend = smoothstep(-0.08, 0.78, direction.y);
				float3 dayZenith = float3(0.10, 0.34, 0.70);
				float3 dayHorizon = float3(0.62, 0.75, 0.83);
				float3 nightZenith = float3(0.003, 0.006, 0.020);
				float3 nightHorizon = float3(0.018, 0.027, 0.052);
				float3 stormSky = float3(0.12, 0.15, 0.20);

				float3 sky = lerp(dayHorizon, dayZenith, horizonBlend);
				sky = lerp(sky, lerp(nightHorizon, nightZenith, horizonBlend), _NightFactor);
				float duskBand = _DuskFactor * (1.0 - smoothstep(0.02, 0.7, direction.y));
				sky = lerp(sky, float3(0.88, 0.34, 0.16), duskBand);
				sky = lerp(sky, stormSky, _StormFactor * 0.68);

				float longitude = atan2(direction.x, direction.z) * 0.15915494 + 0.5;
				float latitude = asin(clamp(direction.y, -1.0, 1.0)) * 0.31830988 + 0.5;
				float2 uv = float2(longitude, latitude);
				float2 wind = normalize(_WindDirection.xy + 0.0001) * (_Time.y * _CloudSpeed * (0.3 + _WindStrength));
				float noise = CloudNoise(uv * float2(20.0, 10.0) + wind);
				float threshold = 1.0 - _CloudCoverage;
				float cloud = smoothstep(threshold - _CloudSoftness * 0.55,
										 threshold + _CloudSoftness * 0.55, noise);
				cloud *= _CloudDensity * smoothstep(-0.08, 0.20, direction.y);
				float cloudEdge = saturate(smoothstep(threshold - _CloudSoftness, threshold, noise) - cloud);
				float3 darkCloud = lerp(_CloudColor.rgb, float3(0.008, 0.012, 0.020), _NightFactor);
				darkCloud = lerp(darkCloud, float3(0.12, 0.14, 0.17), _StormFactor * 0.6);
				float3 edgeColor = lerp(_SunColor.rgb, float3(1.0, 0.42, 0.19), _DuskFactor);
				edgeColor = lerp(edgeColor, float3(0.12, 0.14, 0.17), _StormFactor * 0.7);
				float3 cloudColor = lerp(darkCloud * 0.58, edgeColor, cloudEdge * (0.38 + 0.62 * _Daylight));
				sky = lerp(sky, cloudColor, cloud);

				float sunDisk = smoothstep(0.99945, 0.99978, dot(direction, normalize(_SunDirection.xyz)));
				float moonDisk = smoothstep(0.99955, 0.99982, dot(direction, normalize(_MoonDirection.xyz)));
				sky += sunDisk * _SunColor.rgb * (0.8 + 0.4 * _Daylight);
				sky += moonDisk * float3(0.48, 0.62, 0.88) * _NightFactor * (1.0 - cloud);

				float2 starCell = floor(uv * float2(720.0, 360.0));
				float starHash = Hash21(starCell);
				float2 starLocal = frac(uv * float2(720.0, 360.0)) - 0.5;
				float starDot = step(0.9986, starHash) * (1.0 - smoothstep(0.015, 0.055, length(starLocal)));
				float stars = starDot * _NightFactor * smoothstep(-0.02, 0.18, direction.y) * (1.0 - cloud);
				sky += stars * (0.55 + 0.45 * sin(_Time.y * 1.7 + starHash * 12.0));
				sky += _LightningFlash * float3(1.5, 1.55, 1.65);
				return float4(sky, 1.0);
			}
			ENDHLSL
		}
	}
	FallBack Off
}
