// Glowing cracks that spread from the strike point. Texture: r = crack line. _K = how far they have spread, _Glow = how hot.
Shader "Tripod/Crack"
{
    Properties { _MainTex ("Cracks", 2D) = "black" {} _K ("Spread", Range(0, 1)) = 0 _Glow ("Glow", Float) = 0 _Color ("Colour", Color) = (.5, .74, 1, 1) }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" } Blend One OneMinusSrcAlpha Cull Off ZWrite Off Offset -2, -2
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; half _K, _Glow; half4 _Color;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; return o; }
            half4 frag(v2f i) : SV_Target { half r = length(i.uv - .5) * 2, c = tex2D(_MainTex, i.uv).r * saturate((_K * 1.1 - r) * 7); half hot = c * c * _Glow * (1.15 - r); return half4(_Color.rgb * hot + hot * hot * .3, c * .85); }
            ENDCG
        }
    }
    Fallback Off
}
