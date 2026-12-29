Shader "KYM/Word Charge"
{
    Properties
    {
        _MainTex ("Font Atlas", 2D) = "white" {}
        _ChargeColor ("Charge Color", Color) = (0.05, 0.2, 0.85, 1)
        _ChargeProgress ("Charge Progress", Range(0, 1)) = 0
        _TextMinX ("Text Left", Float) = 0
        _TextWidth ("Text Width", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _ChargeColor;
                float _ChargeProgress;
                float _TextMinX;
                float _TextWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float textX : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                // Font atlas UVs are per glyph; local X spans the entire string.
                output.textX = saturate((input.positionOS.x - _TextMinX) / max(_TextWidth, 0.0001));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float filled = _ChargeProgress <= 0 ? 0 :
                    (_ChargeProgress >= 1 ? 1 : step(input.textX, _ChargeProgress));
                half4 color = input.color;
                color.rgb = lerp(color.rgb, _ChargeColor.rgb, filled);
                color.a *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                return color;
            }
            ENDHLSL
        }
    }
}
