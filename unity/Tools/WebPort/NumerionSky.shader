Shader "Lumen/Numerion Sky"
{
    Properties { _SkyPhase("Cloud phase", Float) = 0
                 _Horizon("Archipelago mountain range", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _Horizon;
            float4 NumerionHorizon(float2 uv) { return tex2D(_Horizon, uv); }
            #include "NumerionSkyPalette.cginc"
            float _SkyPhase;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                // Center the background on the rendering eye, including at the outer circuits.
                output.direction = input.positionOS.xyz;
                float3 viewRay = mul((float3x3)UNITY_MATRIX_V, output.direction);
                output.positionCS = mul(UNITY_MATRIX_P, float4(viewRay, 1.0));
                #if defined(UNITY_REVERSED_Z)
                    output.positionCS.z = 0.0;
                #else
                    output.positionCS.z = output.positionCS.w;
                #endif
                return output;
            }
            float4 Frag(Varyings input) : SV_Target
            {
                return float4(NumerionSky(input.direction, _SkyPhase), 1.0);
            }
            ENDCG
        }
    }
}
