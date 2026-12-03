Shader "NeonRhythm/NeonAdditive"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _EmissionIntensity ("Emission Intensity", Range(0.2, 8.0)) = 2.5
        _Mode ("Mode (0=OrbGlow, 1=Ring, 2=Beam, 3=Diamond)", Float) = 0
        _UseGlobalTheme ("Use Global Theme (0/1)", Float) = 1
        _Progress ("Progress", Range(0, 1)) = 0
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

        Pass
        {
            Name "NeonAdditivePass"
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _EmissionIntensity;
                float _Mode;
                float _UseGlobalTheme;
                float _Progress;
            CBUFFER_END

            half4 _NeonPrimaryColor;
            float _BeatPulse;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv * 2.0 - 1.0;
                half3 baseCol = lerp(_Color.rgb, _Color.rgb * _NeonPrimaryColor.rgb, saturate(_UseGlobalTheme));
                float alpha = 1.0;

                if (_Mode < 0.5)
                {
                    // Radial soft glow orb
                    float r = length(p);
                    float glow = exp(-r * r * 3.8) * (1.0 - smoothstep(0.75, 1.0, r));
                    alpha = glow * _Color.a;
                }
                else if (_Mode < 1.5)
                {
                    // Expanding concentric shockwave ring
                    float r = length(p);
                    float radius = lerp(0.28, 0.92, _Progress);
                    float ring = 1.0 - smoothstep(0.0, 0.085, abs(r - radius));
                    float fade = (1.0 - _Progress) * (1.0 - _Progress);
                    alpha = ring * fade * _Color.a;
                }
                else if (_Mode < 2.5)
                {
                    // Vertical horizon light beam
                    float horiz = exp(-p.x * p.x * 5.2) * (1.0 - smoothstep(0.7, 1.0, abs(p.x)));
                    float vert = smoothstep(-1.0, -0.45, p.y) * (1.0 - smoothstep(0.15, 1.0, p.y));
                    alpha = horiz * vert * _Color.a * (0.75 + _BeatPulse * 0.35);
                }
                else
                {
                    // Hollow glowing diamond frame for PERFECT rising hologram
                    float d = abs(p.x) + abs(p.y);
                    float frame = 1.0 - smoothstep(0.0, 0.09, abs(d - 0.72));
                    float fade = 1.0 - _Progress;
                    alpha = frame * fade * _Color.a;
                }

                half3 finalCol = baseCol * _EmissionIntensity;
                return half4(finalCol, saturate(alpha));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
