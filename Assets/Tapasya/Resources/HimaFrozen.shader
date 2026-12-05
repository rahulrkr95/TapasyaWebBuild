Shader "Tapasya/Hima Frozen"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "Frozen Surface"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fog : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.positionOS = input.positionOS.xyz;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 p = input.positionOS;
                float fold = sin(dot(p, float3(11, 17, 7)) + sin(p.y * 24) * .7);
                float fault = sin(dot(p, float3(-19, 9, 14)) + fold * 1.4);
                float seam = min(abs(fold), abs(fault));
                float seamAA = max(fwidth(seam), .025);
                half fractures = 1 - smoothstep(.022, .022 + seamAA, seam);
                half crystal = saturate(.45 + .25 * fold + .22 * fault);

                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light light = GetMainLight();
                half diffuse = saturate(dot(normal, light.direction));
                half rim = pow(1 - saturate(dot(normal, view)), 3);
                half specular = pow(saturate(dot(normal, SafeNormalize(light.direction + view))), 56);
                half3 ice = lerp(half3(.035, .20, .37), half3(.32, .69, .87), crystal);
                half3 color = ice * (.60 + diffuse * light.color * .65);
                color += half3(.30, .65, .80) * (rim * .70 + fractures * .19);
                color += half3(.76, .92, 1) * specular;
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
