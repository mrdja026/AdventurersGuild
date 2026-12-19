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
                float2 study=float2(1.55,-10.66)-uv;
                half3 moss = SAMPLE_TEXTURE2D(_Grass,sampler_Grass,study*.146).rgb;
                half3 path = SAMPLE_TEXTURE2D(_Dirt,sampler_Dirt,study*.31).rgb;
                half weight = smoothstep(.12,.83,p.color.r + (moss.g-.16)*1.6);
                half3 pigment = lerp(moss * half3(.69,.92,.76),path * half3(.89,.85,.85),weight);
                pigment *= .68 + .58 * p.color.g;
                if (p.color.b > .5 && p.color.g==0)
                {
                    float2 wave = uv * float2(.072,.31);
                    wave.y+=.054*sin(uv.x*2.2+_Time.y*.68)+.03*sin(uv.x*3.9+uv.y*2.2);
                    half swell = SAMPLE_TEXTURE2D(_Grass,sampler_Grass,wave - float2(_Time.y*.043,0)).g;
                    half ripple = SAMPLE_TEXTURE2D(_Dirt,sampler_Dirt,wave*.71+float2(.1,-_Time.y*.024)).r;
                    pigment = lerp(half3(.009,.041,.069),half3(.032,.134,.135),p.color.r);
                    pigment += half3(.06,.12,.21)*smoothstep(.19,.53,swell+ripple);
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(p.world));
                half3 light = half3(.29,.33,.39) + sun.color * sun.shadowAttenuation * .47;
                return half4(pigment * light,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
