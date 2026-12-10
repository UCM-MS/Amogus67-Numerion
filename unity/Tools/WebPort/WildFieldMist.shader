Shader "Lumen/Wild Field Mist"
{
    Properties { _Tint("Tint", Color) = (0.73, 0.89, 0.82, 0.20) _Drift("Drift", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            #include "WildFieldMistWeight.cginc"
            float4 _Tint;
            float _Drift;
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = UnityObjectToClipPos(input.positionOS);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                return half4(_Tint.rgb, _Tint.a * WildMistWeight(input.uv, _Drift));
            }
            ENDCG
        }
    }
}
