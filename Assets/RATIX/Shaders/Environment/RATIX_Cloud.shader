Shader "RATIX/Cloud"
{
    Properties
    {
        _TopColor ("Top", Color) = (1, 0.62, 0.4, 1)
        _BottomColor ("Bottom", Color) = (0.42, 0.28, 0.42, 1)
        _SunColor ("Sun", Color) = (1, 0.7, 0.35, 1)
        _SunDir ("Sun Direction", Vector) = (0, 0.2, -1, 0)
        _NoiseTex ("Noise", 2D) = "white" {}
        _NoiseScale ("Noise Scale", Float) = 0.08
        _Wrap ("Wrap", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            float4 _TopColor;
            float4 _BottomColor;
            float4 _SunColor;
            float4 _SunDir;
            float _NoiseScale;
            float _Wrap;

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs position = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(v.normalOS);
                o.positionCS = position.positionCS;
                o.positionWS = position.positionWS;
                o.normalWS = normal.normalWS;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float t = saturate(n.y * 0.5 + 0.5);
                float3 col = lerp(_BottomColor.rgb, _TopColor.rgb, t);

                float3 sunDir = normalize(_SunDir.xyz);
                float sun = saturate((dot(n, sunDir) + _Wrap) / (1.0 + _Wrap));
                col += _SunColor.rgb * pow(sun, 2.0) * 0.18;

                float3 p = i.positionWS * _NoiseScale;
                float nx = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p.yz).r;
                float ny = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p.xz).r;
                float nz = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, p.xy).r;
                float3 w = abs(n);
                w /= (w.x + w.y + w.z + 1e-4);
                float noise = nx * w.x + ny * w.y + nz * w.z;
                col *= lerp(0.74, 1.20, noise);

                return float4(col, 1);
            }
            ENDHLSL
        }
    }
}


