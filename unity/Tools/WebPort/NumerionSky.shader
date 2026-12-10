Shader "Lumen/Numerion Sky"
{
    Properties { _SkyPhase("Cloud phase", Float) = 0 }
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
            #include "NumerionSkyPalette.cginc"
            float _SkyPhase;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = UnityObjectToClipPos(input.positionOS);
                output.direction = input.positionOS.xyz;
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
