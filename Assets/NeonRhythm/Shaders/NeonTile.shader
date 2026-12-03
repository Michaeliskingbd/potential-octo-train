Shader "NeonRhythm/NeonTile"
{
    Properties
    {
        _FillAlpha ("Fill Alpha", Range(0, 1)) = 0.52
        _BorderWidth ("Border Width", Range(0.01, 0.25)) = 0.085
        _CornerRadius ("Corner Radius", Range(0.02, 0.4)) = 0.16
        _EmissionIntensity ("Emission Intensity", Range(0.5, 8.0)) = 2.8
        _IconType ("Icon Type (0=Diamond, 1=Swirl)", Float) = 0
        _HitGlow ("Hit Glow", Range(0, 2)) = 0
        _LocalTint ("Local Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "NeonTilePass"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                float _FillAlpha;
                float _BorderWidth;
                float _CornerRadius;
                float _EmissionIntensity;
                float _IconType;
                float _HitGlow;
                half4 _LocalTint;
            CBUFFER_END

            half4 _NeonPrimaryColor;
            half4 _NeonSecondaryColor;
            half4 _NeonFogColor;
            float _BeatPulse;

            float sdRoundedBox(float2 p, float2 b, float r)
            {
                float2 q = abs(p) - b + r;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 primary = _NeonPrimaryColor.rgb * _LocalTint.rgb;
                half3 secondary = _NeonSecondaryColor.rgb * _LocalTint.rgb;
                float hitBoost = 1.0 + _HitGlow * 1.45 + _BeatPulse * 0.15;

                // Distance fade into horizon fog
                float dist = max(0.0, IN.positionWS.z - _WorldSpaceCameraPos.z);
                float fogFactor = saturate((dist - 55.0) / 45.0);

                // Side faces vs top face
                float isTop = step(0.45, abs(IN.normalWS.y));
                if (isTop < 0.5)
                {
                    half3 sideCol = lerp(primary * 0.35, primary * 1.1, saturate(IN.uv.y)) * hitBoost;
                    sideCol = lerp(sideCol, _NeonFogColor.rgb, fogFactor);
                    return half4(sideCol, saturate(_FillAlpha * 0.85));
                }

                // Top face SDF
                float2 p = IN.uv * 2.0 - 1.0; // -1..1
                float dBox = sdRoundedBox(p, float2(0.88, 0.88), _CornerRadius);

                // Outer crisp neon border
                float borderMask = 1.0 - smoothstep(0.0, _BorderWidth, abs(dBox));
                // Inner soft edge glow
                float innerGlow = exp(-max(0.0, -dBox) * 5.5) * step(dBox, 0.02);
                // Body fill
                float bodyMask = 1.0 - smoothstep(-0.02, 0.02, dBox);

                // Center icon (Diamond vs Swirl)
                float iconMask = 0.0;
                if (_IconType < 0.5)
                {
                    // Sharp center diamond
                    float diamondDist = (abs(p.x) + abs(p.y)) - 0.30;
                    iconMask = 1.0 - smoothstep(-0.025, 0.025, diamondDist);
                }
                else
                {
                    // Concentric spiral / swirl rings for WidePhaseSwitch & BoostSwirl
                    float r = length(p * float2(1.0, 1.0));
                    float angle = atan2(p.y, p.x);
                    float spiral = sin(r * 22.0 - angle * 2.0 - _Time.y * 5.0);
                    float ringMask = smoothstep(0.0, 0.6, spiral) * (1.0 - smoothstep(0.35, 0.58, r)) * smoothstep(0.06, 0.12, r);
                    float centerDot = 1.0 - smoothstep(0.08, 0.12, r);
                    iconMask = saturate(ringMask + centerDot);
                }

                half3 baseFill = lerp(primary * 0.28, secondary * 0.42, 0.35);
                half3 borderCol = lerp(primary, half3(1.0, 1.0, 1.0), 0.48) * (_EmissionIntensity * hitBoost);
                half3 iconCol = lerp(secondary, half3(1.0, 1.0, 1.0), 0.62) * (_EmissionIntensity * 0.72 * hitBoost);

                half3 color = baseFill * bodyMask;
                color += primary * (innerGlow * 0.75 * hitBoost);
                color = lerp(color, iconCol, iconMask * 0.88);
                color += borderCol * borderMask;
                color += half3(1.0, 1.0, 1.0) * (_HitGlow * 0.55 * bodyMask);

                float alpha = saturate(bodyMask * _FillAlpha + borderMask * 0.98 + innerGlow * 0.35 + iconMask * 0.45);
                color = lerp(color, _NeonFogColor.rgb, fogFactor);
                alpha *= (1.0 - fogFactor);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
