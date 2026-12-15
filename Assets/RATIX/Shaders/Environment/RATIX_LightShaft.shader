Shader "RATIX/LightShaft"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.78, 0.52, 1)
        _Intensity ("Intensity", Float) = 0.45
        _NoiseTex ("Noise", 2D) = "white" {}
        _NoiseScale ("Noise Scale", Float) = 1.4
        _NoiseSpeed ("Noise Speed", Float) = 0.08
        _EdgePower ("Edge Power", Float) = 1.6
        _FadePower ("Fade Power", Float) = 1.6
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            float4 _Color;
            float _Intensity;
            float _NoiseScale;
            float _NoiseSpeed;
            float _EdgePower;
            float _FadePower;

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs position = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(v.normalOS);
                o.positionCS = position.positionCS;
                o.positionWS = position.positionWS;
                o.normalWS = normal.normalWS;
                o.uv = v.uv;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 normal = normalize(i.normalWS);

                // Borde suave: la cara que mira a cámara brilla, el contorno se apaga.
                float edge = pow(saturate(abs(dot(normal, viewDir))), _EdgePower);

                // Se desvanece en la punta y en la base del haz.
                float along = smoothstep(0.0, 0.16, i.uv.y) * pow(saturate(1.0 - i.uv.y), _FadePower);

                // Volutas de polvo en movimiento.
                float2 nuv = float2(i.uv.x * 2.0, i.uv.y * 0.9 - _Time.y * _NoiseSpeed);
                float noiseA = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, nuv * _NoiseScale).r;
                float noiseB = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, nuv * _NoiseScale * 0.45 + 0.37).r;
                float wisps = lerp(0.55, 1.20, noiseA * 0.65 + noiseB * 0.35);

                float3 col = _Color.rgb * _Intensity * edge * along * wisps;
                return float4(col, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}


