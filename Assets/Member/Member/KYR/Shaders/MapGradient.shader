Shader "KYR/Map Gradient"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)

        [Header(Color)]
        _ColorA ("Color A", Color) = (0.6, 0.7, 0.24, 1)
        _ColorB ("Color B", Color) = (0.9, 0.62, 0.28, 1)
        _ColorC ("Color C", Color) = (0.84, 0.46, 0.72, 1)
        _ColorD ("Color D", Color) = (0.7, 0.78, 0.86, 1)
        _ColorE ("Color E", Color) = (0.27, 0.48, 0.45, 1)
        _Brightness ("Brightness", Range(0, 1)) = 0.75

        [Header(Shape)]
        _BlobSize ("Blob Size (World Units)", Range(1, 40)) = 9
        _Contrast ("Color Separation", Range(1, 20)) = 9
        _Warp ("Flow Warp", Range(0, 3)) = 0.8
        _ColorSteps ("Color Steps (0 = Smooth)", Range(0, 24)) = 0

        [Header(Motion)]
        _Speed ("Change Speed", Range(0, 3)) = 0.25
        _WindX ("Wind X", Range(-3, 3)) = 0.4
        _WindY ("Wind Y", Range(-3, 3)) = 0.2

        [Header(Pixel Style)]
        _PixelsPerUnit ("Pixels Per Unit (0 = Off)", Range(0, 64)) = 6
        _Dither ("Dither", Range(0, 1)) = 0.6
        _FrameRate ("Animation FPS (0 = Smooth)", Range(0, 30)) = 12

        [Header(Tile Art)]
        _TextureMix ("Use Sprite Texture Color", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 positionWS : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _ColorA;
                half4 _ColorB;
                half4 _ColorC;
                half4 _ColorD;
                half4 _ColorE;
                float _Brightness;
                float _BlobSize;
                float _Contrast;
                float _Warp;
                float _ColorSteps;
                float _Speed;
                float _WindX;
                float _WindY;
                float _PixelsPerUnit;
                float _Dither;
                float _FrameRate;
                half _TextureMix;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                float3 positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS.xy;
                output.uv = input.uv;
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise3(float3 p)
            {
                float3 cell = floor(p);
                float3 f = p - cell;
                f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);

                float2 e = float2(0.0, 1.0);
                float4 lower = float4(Hash13(cell), Hash13(cell + e.yxx), Hash13(cell + e.xyx), Hash13(cell + e.yyx));
                float4 upper = float4(Hash13(cell + e.xxy), Hash13(cell + e.yxy), Hash13(cell + e.xyy), Hash13(cell + e.yyy));
                float4 depth = lerp(lower, upper, f.z);
                float2 row = lerp(depth.xz, depth.yw, f.x);
                return lerp(row.x, row.y, f.y);
            }

            float Bayer4(float2 pixel)
            {
                float2 p = fmod(fmod(pixel, 4.0) + 4.0, 4.0);
                float2 low = fmod(p, 2.0);
                float2 high = floor(p * 0.5);
                float fine = 2.0 * low.x + 3.0 * low.y - 4.0 * low.x * low.y;
                float coarse = 2.0 * high.x + 3.0 * high.y - 4.0 * high.x * high.y;
                return (4.0 * fine + coarse + 0.5) / 16.0;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float2 positionWS = input.positionWS;
                float time = _FrameRate > 0.5 ? floor(_Time.y * _FrameRate) / _FrameRate : _Time.y;
                float threshold = 0.5;

                if (_PixelsPerUnit > 0.5)
                {
                    float2 pixel = floor(positionWS * _PixelsPerUnit);
                    positionWS = (pixel + 0.5) / _PixelsPerUnit;
                    threshold = lerp(0.5, Bayer4(pixel), _Dither);
                }

                float2 p = (positionWS - float2(_WindX, _WindY) * time) / max(_BlobSize, 0.01);
                float change = time * _Speed;
                float2 warp = float2(ValueNoise3(float3(p * 1.3 + 7.1, change)), ValueNoise3(float3(p * 1.3 + 53.7, change + 4.3))) - 0.5;
                p += warp * _Warp;

                float weightA = exp(_Contrast * ValueNoise3(float3(p + 11.3, change + 1.7)));
                float weightB = exp(_Contrast * ValueNoise3(float3(p + 37.9, change + 12.1)));
                float weightC = exp(_Contrast * ValueNoise3(float3(p + 71.2, change + 23.6)));
                float weightD = exp(_Contrast * ValueNoise3(float3(p + 97.4, change + 34.8)));
                float weightE = exp(_Contrast * ValueNoise3(float3(p + 131.6, change + 45.2))) * 0.6;

                half3 color = _ColorA.rgb * weightA + _ColorB.rgb * weightB + _ColorC.rgb * weightC + _ColorD.rgb * weightD + _ColorE.rgb * weightE;
                color /= weightA + weightB + weightC + weightD + weightE;

                float steps = floor(_ColorSteps + 0.5);
                if (steps > 0.5)
                    color = floor(color * steps + threshold) / steps;

                color *= _Brightness;

                color *= lerp(half3(1.0, 1.0, 1.0), sprite.rgb, _TextureMix);
                return half4(color * input.color.rgb, sprite.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
