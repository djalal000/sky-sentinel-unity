// Sky Sentinel: one cheap vertex-lit shader for the whole world.
// Vertex color = albedo, vertex alpha = 1 - heat (so meshes without colors are cold).
// Globals (set from Game.cs): _SS_SunDir, _SS_SunCol, _SS_Amb, _SS_Thermal (0/1), _SS_ThermTint.
Shader "SkySentinel/VertexLit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Heat ("Heat", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _SS_SunDir;
            float4 _SS_SunCol;
            float4 _SS_Amb;
            float  _SS_Thermal;
            float4 _SS_ThermTint;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float, _Heat)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color  : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 col : COLOR;
                UNITY_FOG_COORDS(1)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 n = normalize(UnityObjectToWorldNormal(v.normal));
                float4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float heat = max(1.0 - v.color.a, UNITY_ACCESS_INSTANCED_PROP(Props, _Heat));
                float3 albedo = v.color.rgb * tint.rgb;
                float ndl = saturate(dot(n, normalize(_SS_SunDir.xyz)));
                float sky = n.y * 0.5 + 0.5;
                float3 lit = albedo * (_SS_Amb.rgb * (0.55 + 0.45 * sky) + _SS_SunCol.rgb * ndl);
                float lum = dot(lit, float3(0.3, 0.59, 0.11));
                float t = saturate(lum * 0.42 + heat * 0.95 + 0.03);
                float3 th = t * _SS_ThermTint.rgb;
                o.col = float4(lerp(lit, th, _SS_Thermal), 1);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = i.col;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
