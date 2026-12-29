Shader "KYR/Map Paint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)

        [Header(Color)]
        _BaseColorA ("Base A", Color) = (1, 0.28, 0.62, 1)
        _BaseColorB ("Base B", Color) = (1, 0.44, 0.58, 1)
        _PaintColorA ("Paint A", Color) = (1, 0.03, 0.57, 1)
        _PaintColorB ("Paint B", Color) = (0.85, 0.14, 0.25, 1)
        _PaintColorC ("Paint C", Color) = (0.93, 0.45, 0.2, 1)
        _PaintColorD ("Paint D", Color) = (1, 0.4, 0.72, 1)
        _Brightness ("Brightness", Range(0, 1)) = 0.6
        _PaintAlpha ("Paint Opacity", Range(0, 1)) = 0.65

        [Header(Shape)]
        _StrokeSize ("Stroke Size (World Units)", Range(1, 20)) = 7.5
        _StrokeWidth ("Stroke Width", Range(0.1, 0.7)) = 0.6
        _Coverage ("Coverage", Range(0, 1)) = 0.7
        _Dryness ("Dry Brush", Range(0, 1)) = 0.45
        _Bristles ("Bristle Count", Range(2, 40)) = 12
        _Curve ("Stroke Curve", Range(0, 0.5)) = 0.35

        [Header(Motion)]
        _Speed ("Change Speed", Range(0, 2)) = 0.12

        [Header(Pixel Style)]
        _PixelsPerUnit ("Pixels Per Unit (0 = Off)", Range(0, 64)) = 12
        _Dither ("Dither", Range(0, 1)) = 0.4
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
                half4 _BaseColorA;
                half4 _BaseColorB;
                half4 _PaintColorA;
                half4 _PaintColorB;
                half4 _PaintColorC;
                half4 _PaintColorD;
                float _Brightness;
                float _PaintAlpha;
                float _StrokeSize;
                float _StrokeWidth;
                float _Coverage;
                float _Dryness;
                float _Bristles;
                float _Curve;
                float _Speed;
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

            half3 ApplyStroke(half3 color, float2 gridPosition, float2 cell, float layer, float time, float threshold)
            {
                float life = time * _Speed * lerp(0.7, 1.3, Hash13(float3(cell, layer + 3.0))) + Hash13(float3(cell, layer + 29.0)) * 31.0;
                float generation = floor(life);
                float age = life - generation;
                float seed = generation * 7.0 + layer * 113.0;

                if (Hash13(float3(cell + 19.0, seed)) > _Coverage)
                    return color;

                float2 center = cell + 0.4 + 0.2 * float2(Hash13(float3(cell + 41.0, seed)), Hash13(float3(cell + 67.0, seed)));
                float angle = Hash13(float3(cell + 83.0, seed)) * 6.2832;
                float s = sin(angle);
                float c = cos(angle);
                float2 offset = gridPosition - center;
                float2 local = float2(c * offset.x + s * offset.y, c * offset.y - s * offset.x);
                local.y += (Hash13(float3(cell + 101.0, seed)) - 0.5) * _Curve * local.x * local.x;

                float along = local.x;
                float across = local.y / (_StrokeWidth * lerp(0.6, 1.0, Hash13(float3(cell + 127.0, seed))));
                if (abs(along) > 1.0 || abs(across) > 1.0)
                    return color;

                float strokeSeed = seed + cell.x * 3.7 + cell.y * 5.3;
                float bristle = ValueNoise3(float3(across * _Bristles, along * 1.5, strokeSeed)) * 0.55;
                bristle += ValueNoise3(float3(across * _Bristles * 2.7, along * 5.0, strokeSeed + 9.0)) * 0.3;
                bristle += ValueNoise3(float3(across * 9.0, along * 9.0, strokeSeed + 21.0)) * 0.15;

                float front = lerp(-1.2, 1.2, saturate(age / 0.2));
                float dry = _Dryness * lerp(0.25, 0.95, saturate(along * 0.5 + 0.5));
                dry += smoothstep(0.75, 1.0, abs(along)) * 0.8;
                dry += smoothstep(0.65, 1.0, abs(across)) * 1.2;
                dry += smoothstep(-0.2, 0.1, along - front);
                dry += smoothstep(0.65, 1.0, age);

                half mask = saturate((bristle - dry) * 6.0 + threshold);
                float choice = Hash13(float3(cell + 149.0, seed)) * 4.0;
                half3 paint = choice < 1.0 ? _PaintColorA.rgb : choice < 2.0 ? _PaintColorB.rgb : choice < 3.0 ? _PaintColorC.rgb : _PaintColorD.rgb;
                paint *= 0.85 + 0.3 * bristle;

                return lerp(color, paint, mask * _PaintAlpha);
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

                float baseNoise = ValueNoise3(float3(positionWS / max(_StrokeSize, 0.01) * 0.8, time * _Speed));
                half3 color = lerp(_BaseColorA.rgb, _BaseColorB.rgb, smoothstep(0.25, 0.75, baseNoise));

                for (int layer = 0; layer < 3; layer++)
                {
                    float index = float(layer);
                    float2 gridPosition = positionWS / (max(_StrokeSize, 0.01) * (1.0 - 0.2 * index)) + index * float2(5.37, 9.71);
                    float2 baseCell = floor(gridPosition);

                    for (int y = -1; y <= 1; y++)
                    {
                        for (int x = -1; x <= 1; x++)
                        {
                            color = ApplyStroke(color, gridPosition, baseCell + float2(float(x), float(y)), index, time, threshold);
                        }
                    }
                }

                color *= _Brightness;

                color *= lerp(half3(1.0, 1.0, 1.0), sprite.rgb, _TextureMix);
                return half4(color * input.color.rgb, sprite.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
