Shader "Tapasya/Devotion Orb"
{
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "DisableBatching" = "True"
        }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 centerVS = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                float scale = length(GetObjectToWorldMatrix()._m00_m10_m20);
                centerVS.xy += input.positionOS.xy * scale;
                output.positionCS = TransformWViewToHClip(centerVS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half radius = length(input.uv * 2 - 1);
                half core = 1 - smoothstep(.27, .34, radius);
                half center = 1 - smoothstep(0, .34, radius);
                half halo = exp2(-6 * radius * radius) * (1 - smoothstep(.65, 1, radius));
                half3 coreColor = lerp(half3(.45, .04, 1), half3(1.25, .68, 1.5), center);
                half3 glow = half3(.48, .05, 1) * halo * .65;
                return half4(coreColor * core + glow, core);
            }
            ENDHLSL
        }
    }
}
