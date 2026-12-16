Shader "ClubHub/Wear"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 pos = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(pos);
                half3 normal = TransformObjectToWorldNormal(input.normalOS);
                half facing = saturate(dot(normal, GetWorldSpaceNormalizeViewDir(pos)));
                half rim = 1 - facing;
                half light = .81h + .22h * normal.y + .16h * facing + .10h * normal.x;
                half3 color = input.color.rgb * light + half3(.07h,.12h,.17h) * rim * rim;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color = SRGBToLinear(saturate(color));
                #endif
                output.color = color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color, 1);
            }
            ENDHLSL
        }
    }
}
