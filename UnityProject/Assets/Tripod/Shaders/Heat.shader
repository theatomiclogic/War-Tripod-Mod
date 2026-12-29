// Heat haze behind the rockets and vents: bends the picture behind it.
Shader "Tripod/Heat"
{
    Properties { _Power ("Strength", Float) = .012 }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" } GrabPass { "_ChernoGrab" } Cull Off ZWrite Off Lighting Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _ChernoGrab; half _Power;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 g : TEXCOORD1; float3 w : TEXCOORD2; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = v.uv; o.g = ComputeGrabScreenPos(o.pos); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            half4 frag(v2f i) : SV_Target
            {
                float2 c = i.uv * 2 - 1; half a = saturate(1 - dot(c, c)); a *= a * i.color.a; float t = _Time.y; float3 p = i.w;
                float2 n = float2(sin(p.y * 2.1 + t * 11) + sin(p.x * 3.7 - p.z * 1.9 + t * 17), cos(p.x * 2.6 + p.z * 2.3 - t * 13) + sin(p.y * 4.3 + t * 19)); i.g.xy += n * _Power * a * i.g.w * saturate(60 / max(i.g.w, 1)); return half4(tex2Dproj(_ChernoGrab, i.g).rgb, saturate(a * 3));
            }
            ENDCG
        }
    }
    Fallback Off
}
