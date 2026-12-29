// Heat-ray and shield shell: additive, own look. _Shell 1 = shimmering cells at grazing angles, 0 = beam with running pulses
Shader "Tripod/Ray"
{
    Properties { _Color ("Colour", Color) = (.6,.85,1,1) _Gain ("Brightness", Float) = 1 _Shell ("Shell", Float) = 0 [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" } Blend One One Cull [_Cull] ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color; half _Gain, _Shell;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; float3 o : TEXCOORD3; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.o = v.vertex.xyz; return o; }
            half4 frag(v2f i) : SV_Target
            {
                half facing = abs(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.w)));
                half pulse = .75 + .25 * sin(i.uv.y * 60 - _Time.y * 70);
                half core = pow(facing, 1.5) * pulse;
                float3 q = floor(i.o * 1.4); half cell = frac(sin(dot(q, float3(12.99, 78.23, 37.72))) * 43758.5); half twinkle = saturate(sin(_Time.y * 2.2 + cell * 40) * 4 - 3);
                half wave = saturate(sin(i.o.y * .5 - _Time.y * 1.1) * 6 - 5); half shell = pow(1 - facing, 5) * .05 + twinkle * wave * .22;
                half k = lerp(core, shell, _Shell); half3 c = lerp(_Color.rgb, half3(1, 1, 1), saturate(core * core * .8) * (1 - _Shell));
                return half4(c * k * _Gain, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
