// Lamp flares: quads that turn to the camera. Vertex = lamp centre, uv = corner, uv2.x = radius, normal = where the lamp points.
Shader "Tripod/Halo"
{
    Properties { _MainTex ("Flare", 2D) = "white" {} _Gain ("Brightness", Float) = 1.2 }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" } Blend One One Cull Off ZWrite Off Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; half _Gain;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o; float3 p = UnityObjectToViewPos(v.vertex.xyz); float d = max(length(p), .01); float3 n = normalize(mul((float3x3)UNITY_MATRIX_MV, v.normal)); float f = saturate(dot(n, -p / d));
                p *= 1 - min(1.2 / d, .5); p.xy += (v.uv * 2 - 1) * max(v.uv2.x * (.6 + .6 * f), d * .0035); o.pos = mul(UNITY_MATRIX_P, float4(p, 1));
                o.uv = v.uv; o.color = v.color * (.12 + .88 * f * f) * _Gain * saturate((d - 22) / 14); return o;
            }
            half4 frag(v2f i) : SV_Target { half4 t = tex2D(_MainTex, i.uv); return half4(t.rgb * t.a * i.color.rgb, 1); }
            ENDCG
        }
    }
    Fallback Off
}
