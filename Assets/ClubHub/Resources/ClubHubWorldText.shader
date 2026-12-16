Shader "ClubHub/World Text"
{
    Properties { _MainTex ("Font atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // MSAA only covers the quad edge. Filter the glyph within the pixel too.
                float2 dx = ddx(input.uv) * .25;
                float2 dy = ddy(input.uv) * .25;
                half coverage = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv-dx-dy).a
                              + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv+dx-dy).a
                              + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv-dx+dy).a
                              + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv+dx+dy).a;
                return half4(input.color.rgb, input.color.a * (.25h * coverage));
            }
            ENDHLSL
        }
    }
}
