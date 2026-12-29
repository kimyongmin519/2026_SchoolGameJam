Shader "KYM/Sprite Pixel Outline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
        [IntRange] _OutlineWidth ("Outline Width (Source Pixels)", Range(0,8)) = 1
        [HideInInspector] _UVRect ("UV Rect", Vector) = (0,0,1,1)
        [HideInInspector] _Opacity ("Opacity", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex);
        // Source-pixel steps must stay crisp even when the sprite uses bilinear filtering.
        float4 _MainTex_TexelSize;
        CBUFFER_START(UnityPerMaterial)
            half4 _OutlineColor;
            float4 _UVRect;
            float _OutlineWidth;
            half _Opacity;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float2 uv : TEXCOORD0;
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
        };
        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS);
            output.uv = input.uv;
            return output;
        }
        half SpriteAlpha(float2 uv)
        {
            // Treat everything beyond this sprite as transparent, including adjacent atlas frames.
            if (any(uv < _UVRect.xy) || any(uv >= _UVRect.zw))
                return 0;
            return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_PointClamp, uv, 0).a;
        }
        half4 Frag(Varyings input) : SV_Target
        {
            int width = (int)clamp(round(_OutlineWidth), 0, 8);
            if (width == 0)
                return 0;
            half center = SpriteAlpha(input.uv);
            half expanded = center;
            // Square dilation fills every pixel of thick outlines, including diagonal corners.
            [loop] for (int y = -width; y <= width; ++y)
            {
                [loop] for (int x = -width; x <= width; ++x)
                {
                    expanded = max(expanded, SpriteAlpha(input.uv + float2(x, y) * _MainTex_TexelSize.xy));
                }
            }
            return half4(_OutlineColor.rgb, saturate(expanded - center) * _OutlineColor.a * _Opacity);
        }
        ENDHLSL

        Pass
        {
            Name "SpriteOutline2D"
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
        Pass
        {
            Name "SpriteOutlineForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
