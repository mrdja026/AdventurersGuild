Shader "Guild/ChurchyardGround"
{
    Properties
    {
        _Soil("Weathered earth", 2D) = "white" {}
        _Grass("Churchyard grass", 2D) = "white" {}
        _Baked("Cycles soil", Float) = 0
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
            TEXTURE2D(_Soil); SAMPLER(sampler_Soil);
            TEXTURE2D(_Grass); SAMPLER(sampler_Grass);
            float _Baked;
            struct Vertex { float4 pos : POSITION; float4 color : COLOR; };
            struct Pixel { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half4 color : COLOR; };
            Pixel Vert(Vertex v)
            {
                Pixel p;
                p.world=TransformObjectToWorld(v.pos.xyz);
                p.pos=TransformWorldToHClip(p.world);
                p.color=v.color;
                return p;
            }
            half4 Frag(Pixel p) : SV_Target
            {
                Light sun=GetMainLight(TransformWorldToShadowCoord(p.world));
                if (_Baked>.5)
                {
                    // Only the static lighting was baked. Sample in glade
                    // coordinates so fighters still cast moving shadows.
                    float2 uv=TransformWorldToObject(p.world).xz / float2(32,20) + .5;
                    half3 baked=SAMPLE_TEXTURE2D(_Soil,sampler_Soil,uv).rgb;
                    return half4(baked*lerp(half3(.15,.18,.25),half3(1,1,1),sun.shadowAttenuation),1);
                }
                half3 soil=SAMPLE_TEXTURE2D(_Soil,sampler_Soil,p.world.xz/4.5).rgb;
                half3 grass=SAMPLE_TEXTURE2D(_Grass,sampler_Grass,p.world.xz/8).rgb;
                // Worn earth through the middle, irregular sparse moss and
                // grass beyond, without a hard circle around the board.
                half fleck=SAMPLE_TEXTURE2D(_Grass,sampler_Grass,p.world.zx/3.2).g;
                half wear=smoothstep(.28,.72,p.color.g+fleck*.4-.07);
                half amount=saturate(.71-.58*p.color.r+.28*(wear-.5));
                half3 pigment=lerp(soil*half3(1,.91,.75),grass*half3(.64,.61,.46),amount)*(.60+.72*wear);
                half3 light=half3(.24,.26,.31)+sun.color*sun.shadowAttenuation*.56;
                return half4(pigment*light,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
