Shader "KYR/Map Shards"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)

        [Header(Color)]
        _BaseColor ("Base (Gap)", Color) = (0.02, 0.09, 0.13, 1)
        _ShardColorA ("Shard A", Color) = (0.03, 0.15, 0.20, 1)
        _ShardColorB ("Shard B", Color) = (0.02, 0.11, 0.17, 1)
        _ShardColorC ("Shard C", Color) = (0.05, 0.10, 0.19, 1)
        _ShardAlpha ("Shard Opacity", Range(0, 1)) = 0.7

        [Header(Shape)]
        _CellSize ("Shard Size (World Units)", Range(0.3, 10)) = 2.5
        _Squareness ("Triangle 0 - Square 1", Range(0, 1)) = 0.5
        _Coverage ("Coverage", Range(0, 1)) = 0.9

        [Header(Motion)]
        _Speed ("Change Speed", Range(0, 3)) = 0.25
        _Spin ("Spin", Range(0, 3)) = 0.5
        _Drift ("Drift", Range(0, 1)) = 0.5

        [Header(Pixel Style)]
        _PixelsPerUnit ("Pixels Per Unit (0 = Off)", Range(0, 64)) = 0
        _DitherWidth ("Edge Dither (Pixels)", Range(0, 16)) = 0
        _FrameRate ("Animation FPS (0 = Smooth)", Range(0, 30)) = 0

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

            #define LAYER_COUNT 3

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
                half4 _BaseColor;
                half4 _ShardColorA;
                half4 _ShardColorB;
                half4 _ShardColorC;
                half _ShardAlpha;
                float _CellSize;
                half _Squareness;
                half _Coverage;
                float _Speed;
                float _Spin;
                float _Drift;
                half _TextureMix;
                float _PixelsPerUnit;
                float _DitherWidth;
                float _FrameRate;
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

            float4 Hash4(float3 p)
            {
                float4 q = frac(p.xyzx * float4(0.1031, 0.1030, 0.0973, 0.1099));
                q += dot(q, q.wzxy + 33.33);
                return frac((q.xxyz + q.yzzw) * q.zywx);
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

            float2 Rotate(float2 p, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            float SquareDistance(float2 p, float radius)
            {
                float2 d = abs(p) - radius * 0.7071;
                return max(d.x, d.y);
            }

            float TriangleDistance(float2 p, float radius)
            {
                float side = abs(p.x) * 0.8660 + p.y * 0.5;
                return max(side, -p.y) - radius * 0.5;
            }

            half3 ApplyShard(half3 color, float2 gridPosition, float2 cell, float layer, float pixelSize, float time, float threshold)
            {
                float4 cellRandom = Hash4(float3(cell, layer * 17.0 + 3.0));
                float life = time * _Speed * lerp(0.6, 1.4, cellRandom.x) + cellRandom.y * 31.0;
                float generation = floor(life);
                float age = life - generation;

                float4 randomA = Hash4(float3(cell + 71.0, generation + layer * 53.0));
                float4 randomB = Hash4(float3(cell - 37.0, generation + layer * 91.0 + 11.0));

                float2 driftDirection = Rotate(float2(1.0, 0.0), randomA.x * 6.2832);
                float2 center = cell + lerp(0.2, 0.8, randomA.yz);
                center += driftDirection * (age - 0.5) * 0.4 * _Drift;

                float growth = smoothstep(0.0, 0.25, age) * (1.0 - smoothstep(0.75, 1.0, age));
                float radius = lerp(0.6, 1.0, randomA.w) * growth;
                float angle = randomB.x * 6.2832 + (age - 0.5) * (randomB.y - 0.5) * 4.0 * _Spin;

                float2 local = Rotate(gridPosition - center, angle);
                float distanceToShape = randomB.z < _Squareness
                    ? SquareDistance(local, radius)
                    : TriangleDistance(local, radius);

                half mask = saturate(0.5 - distanceToShape / pixelSize);
                mask = threshold < 0.0 ? mask : step(threshold, mask);
                mask *= step(cellRandom.z, _Coverage) * step(0.001, radius);

                half pick = randomB.w * 2.0;
                half3 shardColor = lerp(_ShardColorA.rgb, _ShardColorB.rgb, saturate(pick));
                shardColor = lerp(shardColor, _ShardColorC.rgb, saturate(pick - 1.0));

                return lerp(color, shardColor, mask * _ShardAlpha);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 color = _BaseColor.rgb;
                float2 positionWS = input.positionWS;
                float2 worldPixel = fwidth(positionWS);
                float edgeWidth = max(worldPixel.x, worldPixel.y);
                float threshold = -1.0;
                float time = _FrameRate > 0.5 ? floor(_Time.y * _FrameRate) / _FrameRate : _Time.y;

                if (_PixelsPerUnit > 0.5)
                {
                    float2 pixel = floor(positionWS * _PixelsPerUnit);
                    positionWS = (pixel + 0.5) / _PixelsPerUnit;
                    edgeWidth = max(_DitherWidth, 0.01) / _PixelsPerUnit;
                    threshold = Bayer4(pixel);
                }

                for (int layer = 0; layer < LAYER_COUNT; layer++)
                {
                    float cellSize = max(_CellSize, 0.01) * (1.0 - 0.22 * layer);
                    float2 gridPosition = positionWS / cellSize + layer * float2(5.37, 9.71);
                    float2 baseCell = floor(gridPosition);
                    float pixelSize = max(edgeWidth / cellSize, 0.00001);

                    for (int y = -1; y <= 1; y++)
                    {
                        for (int x = -1; x <= 1; x++)
                        {
                            color = ApplyShard(color, gridPosition, baseCell + float2(x, y), layer, pixelSize, time, threshold);
                        }
                    }
                }

                color *= lerp(half3(1.0, 1.0, 1.0), sprite.rgb, _TextureMix);
                return half4(color * input.color.rgb, sprite.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
