// Soft light shafts and hot metal: additive, brightest where the surface faces the eye (_Rim 0) or everywhere (_Rim 1). uv.y runs along the length.
Shader "Tripod/Beam"
{
    Properties { _Color ("Colour", Color) = (1,1,1,1) _Gain ("Brightness", Float) = .3 _Fall ("Falloff along length", Float) = 2 _Edge ("Edge softness", Float) = 2 _Shaft ("Light shaft (1) or hot metal (0)", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "IgnoreProjector"="True" } Blend One One Cull Off ZWrite Off Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color; half _Gain, _Fall, _Edge, _Shaft;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            half4 frag(v2f i) : SV_Target { float3 e = _WorldSpaceCameraPos - i.w; float d = length(e); half f = pow(abs(dot(normalize(i.n), e / d)), _Edge) * pow(saturate(1 - i.uv.y), _Fall) * lerp(saturate((d - 2) / 14), smoothstep(0, .06, i.uv.y) * saturate((d - 20) / 50), _Shaft); /* no hard ring at the lamp, and nothing right in front of the pilot */ return half4(i.color.rgb * (i.color.a * _Gain * f), 1); }
            ENDCG
        }
    }
    Fallback Off
}
