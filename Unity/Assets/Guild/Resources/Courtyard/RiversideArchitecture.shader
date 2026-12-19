Shader "Guild/RiversideArchitecture"
{
    Properties
    {
        _Low("Shadow pigment",Vector)=(0,0,0,1)
        _High("Light pigment",Vector)=(1,1,1,1)
        _Grain("Grain frequency",Vector)=(1,1,1,1)
        _Glow("Emission",Float)=0
        _Metal("Metallic",Float)=0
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
            CBUFFER_START(UnityPerMaterial)
                float4 _Low, _High, _Grain;
                half _Glow, _Metal;
            CBUFFER_END
            struct Varyings
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 local:TEXCOORD1;
                half3 normal:TEXCOORD2;
                half visibility:TEXCOORD3;
            };
            Varyings Vert(float3 position:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0)
            {
                Varyings p;
                p.world=TransformObjectToWorld(position);
                p.pos=TransformWorldToHClip(p.world);
                p.local=position;
                p.normal=TransformObjectToWorldNormal(normal);
                p.visibility=uv.x;
                return p;
            }

            float4 Lattice(float4 p)
            {
                p=frac(p*.1031);
                p*=p+33.33;
                return frac((p+p)*p);
            }
            float Noise(float3 p)
            {
                float4 cell=dot(floor(p),float3(1,157,113))+float4(0,1,157,158);
                float3 f=frac(p);
                f=f*f*(3-2*f);
                float4 n=lerp(Lattice(cell),Lattice(cell+113),f.z);
                float2 row=lerp(n.xz,n.yw,f.x);
                return lerp(row.x,row.y,f.y);
            }
            half4 Frag(Varyings p):SV_Target
            {
                float3 grainPos=p.local*_Grain.xyz;
                float footprint=length(fwidth(grainPos));
                float density=(Noise(grainPos)-.5)*.61*saturate(1-footprint*.47)
                    +(Noise(grainPos*2.07)-.5)*.26*saturate(1-footprint)
                    +(Noise(grainPos*4.19)-.5)*.13*saturate(1-footprint*2);
                half3 albedo=lerp(_Low.rgb,_High.rgb,saturate(.51+1.49*density));
                half3 n=normalize(p.normal);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p.world));
                half3 h=SafeNormalize(sun.direction+GetWorldSpaceNormalizeViewDir(p.world));
                half glint=pow(saturate(dot(h,n)),32)*_Metal;
                half3 direct=sun.color*sun.shadowAttenuation*saturate(dot(n,sun.direction));
                half3 ambient=max(.025,SampleSH(n))*lerp(.29,1.13,p.visibility);
                half3 color=albedo*(ambient+.47*direct+_Glow)+glint*direct*.64;
                float haze=.18*smoothstep(8,24,distance(_WorldSpaceCameraPos,p.world))*(1-unity_OrthoParams.w);
                color=lerp(color,half3(.19,.24,.29),haze);
                return half4(color,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
