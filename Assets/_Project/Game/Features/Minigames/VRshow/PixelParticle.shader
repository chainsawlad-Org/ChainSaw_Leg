Shader "ChainSawLeg/VRshow/PixelParticle"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #pragma vertex PixelParticleVertex
            #pragma fragment PixelParticleFragment

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 texcoords : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float4 texcoords : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            Varyings PixelParticleVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInput.positionCS;
                output.color = input.color * _Color;
                output.texcoords = input.texcoords;
                return output;
            }

            half4 PixelParticleFragment(Varyings input) : SV_Target
            {
                // With UV and Custom1XYZW enabled, Unity packs the custom
                // source-pixel UV into TEXCOORD0.zw after the quad UV in .xy.
                half4 pixel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.texcoords.zw);
                return pixel * input.color;
            }
            ENDHLSL
        }
    }

    Fallback "Particles/Standard Unlit"
}
