Shader "Kingdoms/Rolling Fog"
{
    Properties
    {
        _Color ("Fog tint", Color) = (.67, .76, .73, .24)
        _Drift ("Wind direction and speed", Vector) = (.35, .21, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-85" "RenderType" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Drift;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 ground : TEXCOORD0; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(world);
                output.ground = world.xz;
                return output;
            }

            float Hash(float2 value)
            {
                return frac(sin(dot(value, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 value)
            {
                float2 corner = floor(value);
                float2 local = frac(value);
                float2 blend = local * local * (3 - 2 * local);
                return lerp(lerp(Hash(corner), Hash(corner + float2(1, 0)), blend.x),
                    lerp(Hash(corner + float2(0, 1)), Hash(corner + 1), blend.x), blend.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 fromKingdom = input.ground - float2(10, 10);
                float keepClear = smoothstep(20, 42, length(fromKingdom));
                float fadeNear = smoothstep(3, 13, length(input.ground - _WorldSpaceCameraPos.xz));
                float2 flow = (input.ground + _Time.y * _Drift.xy) * float2(.075, .13);
                float shape = .67 * Noise(flow) + .33 * Noise(flow * 2.3 + 23);
                half opacity = smoothstep(.26, .81, shape) * keepClear * fadeNear * _Color.a * .8;
                return half4(_Color.rgb, opacity);
            }
            ENDHLSL
        }
    }
}
