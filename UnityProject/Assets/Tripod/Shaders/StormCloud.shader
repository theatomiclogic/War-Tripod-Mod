// The turning storm cloud: _K gathers it: thin streaks run in from the rim, thicken, darken and close over the middle, lit from inside by _Flash.
Shader "Tripod/StormCloud"
{
    Properties { _MainTex ("Noise", 2D) = "gray" {} _K ("Gathered", Range(0, 1)) = 0 _Flash ("Flash", Float) = 0 _Dark ("Dark", Color) = (.15, .17, .2, 1) _Light ("Light", Color) = (.36, .39, .43, 1) }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" } Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex; half _K, _Flash; half4 _Dark, _Light;
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(v); o.p = uv; return o; }
            float2 turn(float2 p, float a) { float s, c; sincos(a, s, c); return float2(p.x * c - p.y * s, p.x * s + p.y * c); }
            half4 frag(v2f i) : SV_Target
            {
                float r = length(i.p); float curl = 1.7 * exp(-r * 2.2);
                half a = tex2D(_MainTex, turn(i.p, curl + _Time.y * .06) * 1.15).r, b = tex2D(_MainTex, turn(i.p, curl * 1.4 + _Time.y * .1) * 2.7 + .37).r, c = tex2D(_MainTex, turn(i.p, curl * .7 - _Time.y * .03) * 6.1 + .71).r;
                half n = a * .5 + b * .33 + c * .17;
                float ang = atan2(i.p.y, i.p.x) / 6.28318, lr = log(r + .05), t = _Time.y;
                half s1 = tex2Dlod(_MainTex, float4(ang * 3 + lr * .42, lr * .55 + t * .055, 0, 1)).r, s2 = tex2Dlod(_MainTex, float4(ang * 7 + lr * .7 + .3, lr * 1.1 + t * .11, 0, 1)).r;
                half full = smoothstep(.5, 1, _K); n = lerp(s1 * .62 + s2 * .38, n, full);
                half edge = saturate((r - 1 + _K * 1.35) * 2.4) * saturate((1 - r) * 2.6); half al = saturate((n - 1 + edge * 1.25) * lerp(2.2, 3.2, full)) * saturate(_K * 5) * lerp(.72, 1, full);
                half3 col = lerp(_Dark.rgb, _Light.rgb, saturate((n - .3) * 1.5)) * lerp(.7, 1.15, saturate(r * 1.3)) * lerp(1.45, 1, full);
                float2 h = frac(sin(floor(_Time.y * 2.5) * float2(12.99, 78.23)) * 4375.85) - .5; half lit = exp(-dot(i.p - h * .5, i.p - h * .5) * 14) + .55 * exp(-r * r * 22);
                col += half3(.62, .78, 1) * (_Flash * lit * (.35 + n * 1.5));
                return half4(col, al);
            }
            ENDCG
        }
    }
    Fallback Off
}
