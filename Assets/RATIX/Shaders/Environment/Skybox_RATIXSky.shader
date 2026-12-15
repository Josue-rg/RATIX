Shader "Skybox/RATIXSky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.1, 0.14, 0.3, 1)
        _HorizonColor ("Horizon", Color) = (0.95, 0.45, 0.22, 1)
        _GroundColor ("Ground", Color) = (0.1, 0.09, 0.12, 1)

        _SunColor ("Sun", Color) = (1, 0.62, 0.28, 1)
        _SunDir ("Sun Direction", Vector) = (0, 0.2, -1, 0)
        _SunGlow ("Sun Glow", Float) = 1.6
        _SunDisk ("Sun Disk", Float) = 6
        _HorizonGlow ("Horizon Glow", Float) = 0.6

        _MoonColor ("Moon", Color) = (0.72, 0.80, 1, 1)
        _MoonDir ("Moon Direction", Vector) = (0, 0.5, 1, 0)
        _MoonGlow ("Moon Glow", Float) = 0
        _MoonDisk ("Moon Disk", Float) = 0
        _MoonSize ("Moon Size", Float) = 0.042
        _MoonPhase ("Moon Phase (0 full, 1 new)", Range(0, 1)) = 0

        _StarColor ("Star", Color) = (0.85, 0.90, 1, 1)
        _StarIntensity ("Star Intensity", Float) = 0

        _CloudColor ("Cloud Color", Color) = (1, 0.55, 0.35, 1)
        _CloudShadow ("Cloud Shadow", Color) = (0.32, 0.22, 0.32, 1)
        _CloudTex ("Cloud Texture", 2D) = "white" {}
        _CloudScale ("Cloud Scale", Float) = 1
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.45
        _CloudOpacity ("Cloud Opacity", Range(0, 1)) = 0.72
        _CloudSpeed ("Cloud Speed", Float) = 0.002
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            TEXTURE2D(_CloudTex);
            SAMPLER(sampler_CloudTex);

            float4 _TopColor;
            float4 _HorizonColor;
            float4 _GroundColor;
            float4 _SunColor;
            float4 _SunDir;
            float4 _MoonColor;
            float4 _MoonDir;
            float4 _StarColor;
            float4 _CloudColor;
            float4 _CloudShadow;
            float _SunGlow;
            float _SunDisk;
            float _HorizonGlow;
            float _MoonGlow;
            float _MoonDisk;
            float _MoonSize;
            float _MoonPhase;
            float _StarIntensity;
            float _CloudScale;
            float _CloudCoverage;
            float _CloudOpacity;
            float _CloudSpeed;

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float3 Stars(float3 dir)
            {
                if (_StarIntensity <= 0.001) return 0;

                float2 uv = float2(atan2(dir.z, dir.x) * 0.15915494 + 0.5, dir.y * 0.5 + 0.5);
                float2 grid = uv * float2(320.0, 160.0);
                float2 cell = floor(grid);
                float2 f = frac(grid) - 0.5;

                float h = Hash21(cell);
                float star = step(0.978, h);
                float2 offset = (float2(Hash21(cell + 13.1), Hash21(cell + 7.7)) - 0.5) * 0.62;
                float d = length(f - offset);
                star *= smoothstep(0.13, 0.0, d);
                star *= 0.45 + 0.55 * Hash21(cell + 3.3);

                float twinkle = 0.72 + 0.28 * sin(_Time.y * 1.7 + h * 52.0);
                float mask = saturate(dir.y * 4.0);
                return _StarColor.rgb * (star * twinkle * mask * _StarIntensity * 1.8);
            }

            float3 Moon(float3 dir, float3 moonDir)
            {
                if (_MoonDisk <= 0.001 && _MoonGlow <= 0.001) return 0;

                float moonDot = saturate(dot(dir, moonDir));

                float3 up = float3(0.0, 1.0, 0.0);
                float3 right = normalize(cross(up, moonDir) + float3(1e-4, 0.0, 0.0));
                float3 moonUp = cross(moonDir, right);

                float3 rel = dir - moonDir;
                float2 muv = float2(dot(rel, right), dot(rel, moonUp));
                float radius = max(_MoonSize, 0.001);
                float r = length(muv) / radius;

                float disc = smoothstep(1.02, 0.90, r) * _MoonDisk;

                // Esfera aproximada para fase y cráteres.
                float z = sqrt(saturate(1.0 - r * r));
                float3 normal = float3(muv / radius, z);
                float theta = _MoonPhase * 3.14159265;
                float3 lightDir = normalize(float3(sin(theta), 0.12, cos(theta)));
                float lit = saturate(dot(normal, lightDir));
                lit = smoothstep(-0.06, 0.20, lit);

                float crater = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, muv / radius * 0.28 + 0.5).r;
                float surface = lerp(0.74, 1.06, crater);

                float3 col = _MoonColor.rgb * (0.14 + lit * 1.15) * surface * disc;
                col += _MoonColor.rgb * pow(moonDot, 140.0) * _MoonGlow;

                return col;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float y = dir.y;

                float3 sky = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(y), 0.55));
                sky = lerp(_GroundColor.rgb, sky, saturate(y * 6.0 + 0.5));

                float3 sunDir = normalize(_SunDir.xyz);
                float3 moonDir = normalize(_MoonDir.xyz);

                float sunDot = saturate(dot(dir, sunDir));
                float glow = pow(sunDot, 7.0) * _SunGlow;
                float disk = pow(sunDot, 900.0) * _SunDisk;
                sky += _SunColor.rgb * (glow + disk);

                sky += Moon(dir, moonDir);
                sky += Stars(dir);

                float horizon = pow(saturate(1.0 - abs(y)), 8.0) * _HorizonGlow;
                sky += _HorizonColor.rgb * horizon * 0.25;

                // Proyección planar sobre un plano de nubes: evita el abanico del
                // mapeado esférico en el cenit.
                float denom = max(y, 0.0) * 0.9 + 0.35;
                float2 uv = dir.xz / denom * 0.25 * _CloudScale;
                uv.x += _Time.y * _CloudSpeed;
                uv += 0.5;
                float cloud = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, uv).r;
                cloud = smoothstep(1.0 - _CloudCoverage, 1.0, cloud);

                float moonLight = pow(saturate(dot(dir, moonDir)), 3.0) * saturate(_MoonDisk);
                float mask = saturate(y * 4.0);
                float3 cloudCol = lerp(_CloudShadow.rgb, _CloudColor.rgb, saturate(sunDot * 1.3));
                cloudCol += _MoonColor.rgb * moonLight * 0.10;
                sky = lerp(sky, cloudCol, cloud * mask * _CloudOpacity);

                return float4(sky, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
