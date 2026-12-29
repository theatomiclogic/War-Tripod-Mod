// Force field, drawn only for the moment something hits it. Life runs down in the particle's alpha. _Shell 0 = ripples on a round patch at the point of the hit, 1 = a shiver over the whole bubble.
Shader "Tripod/Shield"
{
    Properties { _Color ("Colour", Color) = (.45, .75, 1, 1) _Gain ("Brightness", Float) = 1 _Shell ("Whole bubble", Float) = 0 _Cells ("Cells", Float) = 26 }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" } Blend One One Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            half4 _Color; half _Gain, _Shell; float _Cells;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half k : TEXCOORD1; float3 n : TEXCOORD2; float3 w : TEXCOORD3; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.k = 1 - v.color.a; o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(12.99, 78.23))) * 43758.5); }
            half4 frag(v2f i) : SV_Target
            {
                half k = i.k, left = 1 - k; float2 cells = _Shell > .5 ? float2(_Cells * 2, _Cells * 1.6) : _Cells.xx; float2 id = floor(i.uv * cells), c = (id + .5) / cells; half h = hash(id); half v;
                if (_Shell > .5)
                {
                    half rim = pow(1 - abs(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.w))), 3);
                    half band = exp(-pow((c.y - k * 1.5 + .2) * 6, 2)); half spark = saturate(h * 6 - 5 + band) * band;
                    v = rim * left * .5 + band * .16 + spark * .55 * left + saturate(sin(c.y * 70 - k * 40) * 3 - 2) * band * .2;
                }
                else
                {
                    float2 p = c * 2 - 1; float r = length(p); float e = sqrt(k); half ring = exp(-pow((r - e * .95) * 9, 2)) + .6 * exp(-pow((r - e * .62) * 11, 2)) + .35 * exp(-pow((r - e * .33) * 12, 2));
                    half fade = saturate((1 - length(i.uv * 2 - 1)) * 3); half spark = step(.8, h) * saturate(1 - abs(r - e * .8) * 3) * (.5 + .5 * sin(k * 60 + h * 40)); half core = exp(-r * r * 26) * saturate(1 - k * 4) * 2.2;
                    v = (ring * left * .8 + spark * left * .9 + core + .06 * left) * fade;
                }
                half3 col = lerp(_Color.rgb, half3(1, 1, 1), saturate(v * .55)); return half4(col * (v * _Gain * left), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
