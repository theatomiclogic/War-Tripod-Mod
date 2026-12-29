// Smoke, dust and rock: alpha blended, tinted by the particle colour and lit by the sun, the ambient light and nearby point lights, so smoke is dark at night and catches the fire's glow.
Shader "Tripod/ParticleLit"
{
    Properties { _MainTex ("Particle", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ VERTEXLIGHT_ON
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"
            sampler2D _MainTex; float4 _MainTex_ST;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) half3 light : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                half3 l = ShadeSH9(half4(0, 1, 0, 1)) * .6 + ShadeSH9(half4(0, -1, 0, 1)) * .4 + _LightColor0.rgb * (.35 + .4 * saturate(_WorldSpaceLightPos0.y));
                #ifdef VERTEXLIGHT_ON
                float3 w = mul(unity_ObjectToWorld, v.vertex).xyz; float4 dx = unity_4LightPosX0 - w.x, dy = unity_4LightPosY0 - w.y, dz = unity_4LightPosZ0 - w.z; float4 at = 1 / (1 + (dx * dx + dy * dy + dz * dz) * unity_4LightAtten0);
                l += (unity_LightColor[0].rgb * at.x + unity_LightColor[1].rgb * at.y + unity_LightColor[2].rgb * at.z + unity_LightColor[3].rgb * at.w) * .6;
                #endif
                o.light = min(l, 1.6); UNITY_TRANSFER_FOG(o, o.pos); return o;
            }
            fixed4 frag(v2f i) : SV_Target { fixed4 c = tex2D(_MainTex, i.uv) * i.color; c.rgb *= i.light; UNITY_APPLY_FOG(i.fogCoord, c); return c; }
            ENDCG
        }
    }
    Fallback Off
}
