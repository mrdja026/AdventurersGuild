Shader "Guild/Meadow"
{
    Properties
    {
        _Grass("Moss", 2D) = "white" {}
        _Dirt("Path", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Grass); SAMPLER(sampler_Grass);
            TEXTURE2D(_Dirt); SAMPLER(sampler_Dirt);
            struct Vertex { float4 pos : POSITION; float4 color : COLOR; };
            struct Pixel { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half4 color : COLOR; };
            Pixel Vert(Vertex v)
            {
                Pixel p;
                p.world = TransformObjectToWorld(v.pos.xyz);
                p.pos = TransformWorldToHClip(p.world);
                p.color = v.color;
                return p;
            }
            half4 Frag(Pixel p) : SV_Target
            {
                float2 uv = p.world.xz;
                half3 moss = SAMPLE_TEXTURE2D(_Grass,sampler_Grass,uv/12).rgb;
                half3 path = SAMPLE_TEXTURE2D(_Dirt,sampler_Dirt,uv/4.5).rgb;
                half weight = smoothstep(.12,.83,p.color.r + (moss.g-.16)*1.6);
                half3 pigment = lerp(moss * half3(.56,1.19,.77),path * half3(1.15,.88,.64),weight);
                pigment *= .68 + .58 * p.color.g;
                if (p.color.b > .5)
                {
                    float2 wave = uv * float2(.105,.54);
                    half ripple = SAMPLE_TEXTURE2D(_Grass,sampler_Grass,wave - float2(_Time.y*.064,0)).r;
                    half foam = SAMPLE_TEXTURE2D(_Grass,sampler_Grass,wave*.53 + float2(0,_Time.y*.027)).g;
                    pigment = lerp(half3(.016,.105,.118),half3(.095,.39,.36),p.color.r);
                    pigment += .45*smoothstep(.56,.8,ripple+foam) + (ripple-.14)*.18;
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(p.world));
                half3 light = half3(.47,.52,.56) + sun.color * sun.shadowAttenuation * .42;
                return half4(pigment * light,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
