// Sky Sentinel particles / decals / tracers (Particle). Texture * vertex color.
// In thermal mode colors become white-hot gray (bright = hot).
Shader "SkySentinel/Particle"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float  _SS_Thermal;
            float4 _SS_ThermTint;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                float4 c = v.color;
                float lum = dot(c.rgb, float3(0.3, 0.59, 0.11));
                float3 th = saturate(lum * 1.4) * _SS_ThermTint.rgb;
                o.col = float4(lerp(c.rgb, th, _SS_Thermal), c.a);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv) * i.col;
            }
            ENDCG
        }
    }
    Fallback Off
}
