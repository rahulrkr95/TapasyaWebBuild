Shader "Tapasya/Valley Water"
{
    Properties { _BaseColor("River tint", Color) = (0.035,0.3,0.34,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; half fog:TEXCOORD2; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.world=TransformObjectToWorld(v.positionOS.xyz);o.uv=v.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o; }
            half4 frag(Varyings i):SV_Target
            {
                float t=_Time.y;
                float2 q=i.world.xz;
                float ripple=sin(q.x*2.8+q.y*1.9+t*1.8+sin(q.y*3.7-q.x*1.4+t))*0.5+0.5;
                float small=sin(q.x*8.1+q.y*4.3+t*3)*sin(q.y*6.4-q.x*2.3+t*2);
                float streak=pow(saturate(ripple*.75+small*.3),12);
                float edge=smoothstep(.40,.50,abs(i.uv.x-.5));
                half3 color=lerp(_BaseColor.rgb*.8,_BaseColor.rgb*1.45,ripple*.5);
                color=lerp(color,half3(.66,.84,.81),saturate(streak*.35+edge*ripple*.3));
                Light sun=GetMainLight();color*=.65+sun.color*.45;
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
    }
}
