Shader "Guild/Weathering"
{
    Properties
    {
        _BaseColor("Pigment",Color)=(1,1,1,1)
        _Weather("Surface grain",2D)="gray"{}
        _Cull("Cull",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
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
            TEXTURE2D(_Weather); SAMPLER(sampler_Weather);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Pixel { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; };
            Pixel Vert(float3 position:POSITION,float3 normal:NORMAL)
            {
                Pixel p;
                p.world=TransformObjectToWorld(position);
                p.pos=TransformWorldToHClip(p.world);
                p.normal=TransformObjectToWorldNormal(normal);
                return p;
            }
            half4 Frag(Pixel p):SV_Target
            {
                float2 uv=p.world.xz+float2(.53,.87)*p.world.y;
                half detail=SAMPLE_TEXTURE2D(_Weather,sampler_Weather,uv*.29).r;
                half patina=SAMPLE_TEXTURE2D(_Weather,sampler_Weather,uv.yx*.118).g;
                half grey=dot(_BaseColor.rgb,half3(.30,.58,.12));
                half3 color=lerp(_BaseColor.rgb,grey,.30)*clamp(.45+1.95*detail+1.32*patina,.5,1.34);
                half3 n=normalize(p.normal);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p.world));
                half3 light=max(.055,SampleSH(n))+.42*sun.color*sun.shadowAttenuation*saturate(dot(n,sun.direction));
                return half4(color*light*lerp(.58,1,smoothstep(0,.9,p.world.y)),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
