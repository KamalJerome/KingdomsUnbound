Shader "Kingdoms/Selection Silhouette"
{
    Properties
    {
        _Color ("Tint", Color) = (1, .88, .37, .8)
        _PixelOffset ("Pixel offset", Vector) = (0, 0, 0, 0)
        [HideInInspector] _StencilCompare ("Stencil compare", Float) = 8
        [HideInInspector] _WriteColor ("Color channels", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            ColorMask [_WriteColor]
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil
            {
                Ref 2
                ReadMask 2
                WriteMask 2
                Comp [_StencilCompare]
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _PixelOffset;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float height : TEXCOORD0; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(world);
                output.positionCS.xy += 2.0 * _PixelOffset.xy * output.positionCS.w / _ScaledScreenParams.xy;
                output.height = world.y;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // Building foundations sit at meadow height. Tint the structure and
                // its raised props, leaving the grass slab out of the stencil.
                clip(input.height - .009);
                return _Color;
            }
            ENDHLSL
        }
    }
}
