Shader "Tapasya/Blade Slash"
{
    Properties
    {
        [PerRendererData] _PressureRing ("Pressure Ring", Float) = 0
        [PerRendererData] _GoldenFlight ("Golden Flight", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _PressureRing;
                float _GoldenFlight;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv; output.color = input.color;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                if (_PressureRing > .5)
                {
                    half fromCenter = abs(input.uv.y - .5) * 2;
                    half core = exp2(-42 * fromCenter * fromCenter);
                    half halo = 1 - smoothstep(.1, 1, fromCenter);
                    half3 glow = input.color.rgb * halo * 2 + half3(1, .98, .98) * core * 3;
                    return half4(glow, input.color.a);
                }
                half edge = exp2(-90 * (input.uv.y - .82) * (input.uv.y - .82));
                half feather = smoothstep(0, .25, input.uv.y) * (1 - smoothstep(.88, 1, input.uv.y));
                if (_GoldenFlight > .5)
                {
                    half3 baked = saturate(SampleSH(half3(0, 1, 0)));
                    half3 gold = half3(1.8, .77, .13) * (.65 + baked * .55);
                    half3 core = half3(3.6, 2.65, 1.1);
                    return half4(lerp(gold, core, edge), input.color.a * feather * (.32 + edge * .68));
                }
                half3 tint = lerp(input.color.rgb, half3(2.4, 1.95, .55), edge);
                return half4(tint * (1 + edge * .45), input.color.a * feather * (.25 + edge * .75));
            }
            ENDHLSL
        }
    }
}
