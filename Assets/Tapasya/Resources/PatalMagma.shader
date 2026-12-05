Shader "Tapasya/Patal Magma"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float across = input.uv.x;
                float downriver = input.uv.y - _Time.y * .36;
                float bend = sin(downriver * 2.1) * .14 + sin(downriver * 4.7) * .055;
                float streams = abs(sin((across + bend) * 18 + sin(downriver * 2.8) * 1.1));
                float crust = sin(across * 23 + downriver * 3.1) * cos(downriver * 4.8 - across * 8);
                float heat = saturate(smoothstep(.53, .99, streams) * .72 + crust * .32);
                float bank = smoothstep(0, .14, min(across, 1 - across));
                half3 lava = lerp(half3(.53, .035, .005), half3(3.6, 1.1, .13), heat);
                return half4(lerp(half3(.12, .025, .01), lava, bank), 1);
            }
            ENDHLSL
        }
    }
}
