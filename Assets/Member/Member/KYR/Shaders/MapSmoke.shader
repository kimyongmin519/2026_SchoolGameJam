Shader "KYR/Map Smoke"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)

        [Header(Color)]
        _BaseColor ("Base (No Smoke)", Color) = (0.024, 0.125, 0.169, 1)
        _SmokeColorA ("Thin Smoke", Color) = (0.030, 0.165, 0.235, 1)
        _SmokeColorB ("Middle Smoke", Color) = (0.055, 0.215, 0.295, 1)
        _SmokeColorC ("Thick Smoke", Color) = (0.105, 0.310, 0.385, 1)
        _SmokeAlpha ("Smoke Opacity", Range(0, 1)) = 0.8

        [Header(Shape)]
        _SmokeSize ("Smoke Size (World Units)", Range(0.5, 20)) = 5
        _Coverage ("Coverage", Range(0, 1)) = 0.45
        _Softness ("Softness", Range(0.05, 1)) = 0.85
        _Swirl ("Swirl", Range(0, 3)) = 1.2
        _ColorSteps ("Color Steps (0 = Smooth)", Range(0, 12)) = 5

        [Header(Motion)]
        _Speed ("Change Speed", Range(0, 3)) = 0.15
        _WindX ("Wind X", Range(-3, 3)) = 0.25
        _WindY ("Wind Y", Range(-3, 3)) = 0.1

        [Header(Pixel Style)]
        _PixelsPerUnit ("Pixels Per Unit (0 = Off)", Range(0, 64)) = 0
        _Dither ("Dither", Range(0, 1)) = 0.6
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
                half4 _SmokeColorA;
                half4 _SmokeColorB;
                half4 _SmokeColorC;
                half _SmokeAlpha;
                float _SmokeSize;
                half _Coverage;
                half _Softness;
                half _Swirl;
                half _ColorSteps;
                float _Speed;
                float _WindX;
                float _WindY;
                half _TextureMix;
                float _PixelsPerUnit;
                half _Dither;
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

            float SmokeHash(float3 p)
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
                float4 lower = float4(SmokeHash(cell), SmokeHash(cell + e.yxx), SmokeHash(cell + e.xyx), SmokeHash(cell + e.yyx));
                float4 upper = float4(SmokeHash(cell + e.xxy), SmokeHash(cell + e.yxy), SmokeHash(cell + e.xyy), SmokeHash(cell + e.yyy));
                float4 depth = lerp(lower, upper, f.z);
                float2 row = lerp(depth.xz, depth.yw, f.x);
                return lerp(row.x, row.y, f.y);
            }

            float SmokeNoise(float2 p, float time, int octaves)
            {
                float total = 0.0;
                float weight = 0.0;
                float amplitude = 0.5;

                for (int i = 0; i < octaves; i++)
                {
                    total += ValueNoise3(float3(p, time)) * amplitude;
                    weight += amplitude;
                    amplitude *= 0.5;
                    p = float2(0.8 * p.x - 0.6 * p.y, 0.6 * p.x + 0.8 * p.y) * 2.03 + 17.3;
                    time = time * 1.4 + 5.1;
                }

                return total / weight;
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
                half3 color = _BaseColor.rgb;
                float2 positionWS = input.positionWS;
                float time = _FrameRate > 0.5 ? floor(_Time.y * _FrameRate) / _FrameRate : _Time.y;
                float threshold = 0.5;

                if (_PixelsPerUnit > 0.5)
                {
                    float2 pixel = floor(positionWS * _PixelsPerUnit);
                    positionWS = (pixel + 0.5) / _PixelsPerUnit;
                    threshold = lerp(0.5, Bayer4(pixel), _Dither);
                }

                float2 p = (positionWS - float2(_WindX, _WindY) * time) / max(_SmokeSize, 0.01) * 2.0;
                float change = time * _Speed;
                float2 warp = float2(SmokeNoise(p + 3.7, change, 2), SmokeNoise(p + 41.9, change + 9.2, 2)) - 0.5;
                float noise = SmokeNoise(p + warp * 2.0 * _Swirl, change + 23.4, 4);

                float start = lerp(0.8, 0.2, _Coverage);
                float density = smoothstep(start - _Softness * 0.35, start + _Softness * 0.35, noise);
                density *= step(0.001, _Coverage);

                float steps = floor(_ColorSteps + 0.5);
                if (steps > 0.5)
                    density = saturate(floor(density * steps + threshold) / steps);

                half3 smoke = lerp(_SmokeColorA.rgb, _SmokeColorB.rgb, saturate(density * 2.0));
                smoke = lerp(smoke, _SmokeColorC.rgb, saturate(density * 2.0 - 1.0));
                color = lerp(color, smoke, saturate(density * 3.0) * _SmokeAlpha);

                color *= lerp(half3(1.0, 1.0, 1.0), sprite.rgb, _TextureMix);
                return half4(color * input.color.rgb, sprite.a * input.color.a);
            }
            ENDHLSL
        }
    }
}
