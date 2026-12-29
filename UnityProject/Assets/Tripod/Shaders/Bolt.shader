// Lightning bolt: a jagged line that always faces the eye and never gets thinner than a few pixels. _K = brightness (animated).
Shader "Tripod/Bolt"
{
    Properties { _K ("Brightness", Float) = 0 _Color ("Glow", Color) = (.42, .62, 1, 1) }
    SubShader
    {
        Tags { "Queue"="Transparent+3" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" } Blend One One Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _K; half4 _Color;
            struct appdata { float4 vertex : POSITION; float3 along : NORMAL; float2 uv : TEXCOORD0; float2 w : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half g : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; float3 p = mul(unity_ObjectToWorld, v.vertex).xyz, t = normalize(mul((float3x3)unity_ObjectToWorld, v.along)), e = _WorldSpaceCameraPos - p; float d = length(e);
                float3 s = normalize(cross(t, e) + 1e-5); p += s * v.uv.x * max(v.w.x, d * .012 * v.w.y) * step(.004, _K); o.pos = mul(UNITY_MATRIX_VP, float4(p, 1)); o.uv = v.uv; o.g = v.w.y * _K * saturate((1 - v.uv.y) * 6); return o;
            }
            half4 frag(v2f i) : SV_Target { half d = abs(i.uv.x), g = 1 - d; half core = smoothstep(.2, .07, d); return half4((_Color.rgb * (g * g * g * .6 + core) + core * .9) * i.g, 1); }
            ENDCG
        }
    }
    Fallback Off
}
