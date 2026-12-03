Shader "NeonRhythm/NeonFloorGrid"
{
    Properties
    {
        _BaseDarkColor ("Base Dark Color", Color) = (0.02, 0.03, 0.05, 1)
        _GridScale ("Grid Cell Size", Float) = 2.0
        _LineThickness ("Grid Line Thickness", Range(0.01, 0.15)) = 0.045
        _GridEmission ("Grid Emission", Range(0.2, 5.0)) = 2.0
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
            Name "NeonFloorGridPass"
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
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseDarkColor;
                float _GridScale;
                float _LineThickness;
                float _GridEmission;
            CBUFFER_END

            half4 _NeonPrimaryColor;
            half4 _NeonSecondaryColor;
            half4 _NeonFogColor;
            float _NeonGridOpacity;
            float _BeatPulse;
            float _TrackScrollZ;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 coord = float2(IN.positionWS.x, IN.positionWS.z + _TrackScrollZ) / max(0.25, _GridScale);
                float2 grid = abs(frac(coord - 0.5) - 0.5) / max(fwidth(coord), float2(0.0001, 0.0001));
                float lineDist = min(grid.x, grid.y);
                float gridLine = 1.0 - saturate(lineDist / max(0.5, _LineThickness * 28.0));

                // Subtle center runway ambient reflection
                float centerGlow = exp(-abs(IN.positionWS.x) * 0.45) * (0.18 + _BeatPulse * 0.08);
                half3 floorBase = _BaseDarkColor.rgb + _NeonPrimaryColor.rgb * centerGlow * 0.45 + _NeonFogColor.rgb * 0.35;

                // Edge rail highlight near track boundary
                float edgeMask = smoothstep(3.1, 3.45, abs(IN.positionWS.x)) * (1.0 - smoothstep(3.45, 3.8, abs(IN.positionWS.x)));
                half3 gridColor = lerp(_NeonPrimaryColor.rgb, _NeonSecondaryColor.rgb, 0.25) * (_GridEmission + _BeatPulse * 0.5);

                half3 col = floorBase + gridColor * (gridLine * _NeonGridOpacity);
                col += _NeonPrimaryColor.rgb * (edgeMask * (1.5 + _BeatPulse * 0.4));

                // Distance horizon fog blend
                float dist = max(0.0, IN.positionWS.z - _WorldSpaceCameraPos.z);
                float fog = saturate((dist - 22.0) / 58.0);
                col = lerp(col, _NeonFogColor.rgb, fog);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
