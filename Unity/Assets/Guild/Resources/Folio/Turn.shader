Shader "Hidden/Guild/BoundPage"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZTest Always
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Ink
            #include "UnityCG.cginc"

            sampler2D _Outgoing, _Incoming;
            struct Page
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
                float surface : TEXCOORD1;
                half4 tint : COLOR;
            };
            Page Vertex(float4 position : POSITION, float2 uv : TEXCOORD0,
                        float2 surface : TEXCOORD1, half4 color : COLOR)
            {
                Page o;
                o.clip = UnityObjectToClipPos(position);
                // ScreenCapture copies the back buffer in native raster order.
                #if UNITY_UV_STARTS_AT_TOP
                    uv.y = 1 - uv.y;
                #endif
                o.uv = uv;
                o.surface = surface.x;
                o.tint = color;
                return o;
            }
            half4 Ink(Page p) : SV_Target
            {
                half3 ink = 1;
                if (p.surface < 1.5)
                    ink = p.surface < .5 ? tex2D(_Outgoing,p.uv).rgb : tex2D(_Incoming,p.uv).rgb;
                return half4(ink * p.tint.rgb, p.tint.a);
            }
            ENDHLSL
        }
    }
}
