Shader "NeonRhythm/NeonCrystalMountain"
{
    Properties
    {
        _BodyColor ("Crystal Body Color", Color) = (0.04, 0.05, 0.09, 1)
        _EdgeIntensity ("Edge Glow Intensity", Range(0.2, 5.0)) = 2.1
        _FresnelPower ("Fresnel Power", Range(0.5, 6.0)) = 2.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "NeonCrystalMountainPass"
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
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BodyColor;
                float _EdgeIntensity;
                float _FresnelPower;
            CBUFFER_END

            half4 _NeonPrimaryColor;
            half4 _NeonSecondaryColor;
            half4 _NeonFogColor;
            float _BeatPulse;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Compute crisp faceted low-poly normal
                float3 dpdx = ddx(IN.positionWS);
                float3 dpdy = ddy(IN.positionWS);
                float3 flatNormal = normalize(cross(dpdy, dpdx));
                if (dot(flatNormal, flatNormal) < 0.001)
                {
                    flatNormal = normalize(IN.normalWS);
                }

                float3 viewDir = normalize(_WorldSpaceCameraPos - IN.positionWS);
                float3 lightDir = normalize(float3(0.25, 0.75, 0.6));
                float ndotl = saturate(dot(flatNormal, lightDir));
                float fresnel = pow(1.0 - saturate(abs(dot(flatNormal, viewDir))), _FresnelPower);

                // Wireframe-like facet highlight using derivative change across triangle edges
                half3 neon = lerp(_NeonPrimaryColor.rgb, _NeonSecondaryColor.rgb, 0.35);
                half3 baseFacet = _BodyColor.rgb + neon * (ndotl * 0.32 + 0.06);
                half3 rimGlow = neon * (fresnel * (_EdgeIntensity + _BeatPulse * 0.8));

                half3 col = baseFacet + rimGlow;

                float dist = max(0.0, IN.positionWS.z - _WorldSpaceCameraPos.z);
                float fog = saturate((dist - 28.0) / 55.0);
                col = lerp(col, _NeonFogColor.rgb, fog);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
