Shader "Guild/RiverGrove"
{
    Properties
    {
        _Kind("Surface",Float)=3
        _Grain("Rock",2D)="gray"{}
        _Cull("Sides",Float)=0
        _BaseColor("Tint",Color)=(1,1,1,1)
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
            TEXTURE2D(_Grain); SAMPLER(sampler_Grain);
            float _Kind;
            struct Pixel {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half3 tint:COLOR;};
            Pixel Vert(float3 pos:POSITION,float3 normal:NORMAL,float4 tint:COLOR)
            {
                Pixel p;
                p.world=TransformObjectToWorld(pos);
                p.pos=TransformWorldToHClip(p.world);
                p.normal=TransformObjectToWorldNormal(normal);
                p.tint=tint.rgb*tint.rgb;
                return p;
            }
            half4 Frag(Pixel p):SV_Target
            {
                half3 n=normalize(p.normal);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p.world));
                half d=dot(n,sun.direction);
                half3 base=p.tint;
                if (_Kind<2.5)
                {
                    float2 uv=p.world.xz+p.world.y*float2(.84,.33);
                    half a=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*.73).r;
                    half b=SAMPLE_TEXTURE2D(_Grain,sampler_Grain,uv*2.6).r;
                    base*=clamp(.41+3.05*a+1.6*b,.45,1.8)*half3(1.0,1.11,1.25);
                    d=saturate(d);
                }
                else
                {
                    d=.16+.78*abs(d);
                    base*=half3(.86,1.04,1.10);
                    if (_Kind<3.5) base*=lerp(.24,1.29,smoothstep(.00,.23,p.world.y));
                }
                half3 light=max(.05,SampleSH(n))+.40*sun.color*sun.shadowAttenuation*d;
                half mist=.19*smoothstep(9,30,distance(_WorldSpaceCameraPos,p.world))*(1-unity_OrthoParams.w);
                return half4(lerp(base*light,half3(.19,.24,.29),mist),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
