// Darkens everything on screen for a player near the storm; fades with distance from the storm's centre. Drawn over the whole screen, so it never shows an edge.
Shader "Tripod/StormDark"
{
    Properties { _K ("Strength", Range(0, 1)) = 0 _Tint ("Darkest", Color) = (.4, .45, .53, 1) _Near ("Full inside", Float) = 170 _Far ("Gone beyond", Float) = 430 }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" } Blend DstColor Zero Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _K; half4 _Tint; float _Near, _Far;
            struct v2f { float4 pos : SV_POSITION; half k : TEXCOORD0; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o; o.pos = float4(uv * 2 - 1, UNITY_NEAR_CLIP_VALUE, 1);
                float d = distance(_WorldSpaceCameraPos, mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz); o.k = _K * (1 - smoothstep(_Near, _Far, d)); return o;
            }
            half4 frag(v2f i) : SV_Target { return half4(lerp(half3(1, 1, 1), _Tint.rgb, i.k), 1); }
            ENDCG
        }
    }
    Fallback Off
}
