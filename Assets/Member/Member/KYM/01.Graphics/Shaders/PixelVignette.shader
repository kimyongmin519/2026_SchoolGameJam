Shader "KYM/Screen Feedback/Pixel Vignette"
{
    Properties
    {
        [HideInInspector] _MainTex ("Texture", 2D) = "white" {}
        _VignetteColor ("Color", Color) = (1, 0.03, 0.03, 1)
        _Intensity ("Intensity", Range(0, 1)) = 0
        _VerticalPixels ("Vertical Pixels", Float) = 48
        _InnerRadius ("Inner Radius", Range(0, 1)) = 0.45
        _Softness ("Softness", Range(0.01, 1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Attributes { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            float4 _VignetteColor;
            float _Intensity, _VerticalPixels, _InnerRadius, _Softness;

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Quantize the mask, keeping square cells at every screen aspect ratio.
                float2 grid = max(float2(1, 1), float2(_ScreenParams.x / _ScreenParams.y, 1) * _VerticalPixels);
                float2 uv = (floor(input.uv * grid) + 0.5) / grid;
                // Straight sides and clipped corners form visible pixel stairs.
                float2 edgeDistance = abs((uv - 0.5) * 2);
                float radius = max(max(edgeDistance.x, edgeDistance.y), (edgeDistance.x + edgeDistance.y) * 0.70710678);
                float mask = smoothstep(_InnerRadius, _InnerRadius + max(0.01, _Softness), radius);
                // Discrete opacity bands keep the edge crisp instead of airbrushed.
                mask = floor(mask * 5.0 + 0.5) / 5.0;
                return half4(_VignetteColor.rgb, saturate(mask * _Intensity * _VignetteColor.a));
            }
            ENDHLSL
        }
    }
}
