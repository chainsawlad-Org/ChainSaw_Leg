Shader "ChainSawLeg/VRshow/PixelateSprite"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [MaterialToggle] _ZWrite("ZWrite", Float) = 0

        // Legacy properties used by Unity sprite materials.
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0

        _PixelationAmount ("Pixelation Amount", Range(0, 1)) = 0
        _PixelSize ("Pixel Size", Vector) = (0.03, 0.03, 0, 0)
        _PixelOffset ("Pixel Offset", Vector) = (0, 0, 0, 0)
        _FlashAmount ("Flash Amount", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex UnlitVertex
            #pragma fragment UnlitFragment

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _MainTex_TexelSize;
                float4 _PixelSize;
                float4 _PixelOffset;
                float _PixelationAmount;
                float _FlashAmount;
            CBUFFER_END

            Varyings UnlitVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 UnlitFragment(Varyings input) : SV_Target
            {
                float amount = saturate(_PixelationAmount);
                float2 finalBlockSize = max(_PixelSize.xy, float2(0.000001, 0.000001));
                float2 texelSize = _MainTex_TexelSize.xy;
                if (texelSize.x <= 0.0 || texelSize.y <= 0.0 || texelSize.x >= 1.0 || texelSize.y >= 1.0)
                {
                    // Some cloned sprite materials leave this built-in uniform
                    // at (1, 1). Never let that collapse the start to one block.
                    texelSize = finalBlockSize * 0.05;
                }
                texelSize = max(texelSize, float2(0.000001, 0.000001));

                // Grow from one source texel to the requested block size. At
                // every stage, sample the center of the block like the reference
                // shader instead of interpolating UVs or quantizing the palette.
                float2 blockSize = lerp(texelSize, finalBlockSize, amount);
                float2 blockOrigin = lerp(float2(0.0, 0.0), _PixelOffset.xy, amount);
                float2 blockCoord = floor((input.uv - blockOrigin) / blockSize);
                float2 centerOfBlock = (blockCoord + 0.5) * blockSize + blockOrigin;
                centerOfBlock = clamp(centerOfBlock, float2(0.0, 0.0), float2(1.0, 1.0));

                half4 mainTex = input.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, centerOfBlock);

                // Keep the lethal hit flash while the sprite becomes pixels.
                mainTex.rgb = lerp(mainTex.rgb, half3(1, 1, 1), saturate(_FlashAmount));
                return mainTex;
            }
            ENDHLSL
        }
    }

    Fallback "Sprites/Default"
}
