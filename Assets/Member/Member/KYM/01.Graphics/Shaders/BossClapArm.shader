Shader "KYM/Boss Clap Arm"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
        [IntRange] _OutlineWidth ("Outline Width (Source Pixels)", Range(0,8)) = 1
        [HideInInspector] _UVRect ("UV Rect", Vector) = (0,0,1,1)
        [HideInInspector] _ClipXRange ("World X Range", Vector) = (-100000,100000,0,0)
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
        float4 _MainTex_TexelSize;
        CBUFFER_START(UnityPerMaterial)
            half4 _OutlineColor;
            float4 _UVRect;
            float4 _ClipXRange;
            float _OutlineWidth;
        CBUFFER_END
        struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float worldX : TEXCOORD1;
        };
        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS);
            output.worldX = TransformObjectToWorld(input.positionOS).x;
            output.uv = input.uv;
            return output;
        }
        half4 SpriteColor(float2 uv)
        {
            if (any(uv < _UVRect.xy) || any(uv >= _UVRect.zw))
                return 0;
            return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_PointClamp, uv, 0);
        }
        half4 Frag(Varyings input) : SV_Target
        {
            clip(input.worldX - _ClipXRange.x);
            clip(_ClipXRange.y - input.worldX);
            half4 center = SpriteColor(input.uv);
            half expanded = center.a;
            int width = (int)clamp(round(_OutlineWidth), 0, 8);
            [loop] for (int y = -width; y <= width; ++y)
            {
                [loop] for (int x = -width; x <= width; ++x)
                    expanded = max(expanded, SpriteColor(input.uv + float2(x,y) * _MainTex_TexelSize.xy).a);
            }
            half outline = saturate(expanded - center.a) * _OutlineColor.a;
            half alpha = center.a + outline * (1 - center.a);
            half3 rgb = (center.rgb * center.a + _OutlineColor.rgb * outline * (1 - center.a)) / max(alpha, 0.0001h);
            return half4(rgb, alpha);
        }
        ENDHLSL
        Pass
        {
            Name "ClapArm2D"
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
        Pass
        {
            Name "ClapArmForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
