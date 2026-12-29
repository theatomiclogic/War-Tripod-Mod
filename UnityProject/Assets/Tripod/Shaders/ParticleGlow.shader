// Fire, plasma, sparks and flashes: self lit. _Add 0 = solid (keeps its colour against a bright sky), 1 = purely additive.
Shader "Tripod/ParticleGlow"
{
    Properties { _MainTex ("Particle", 2D) = "white" {} _Gain ("Brightness", Float) = 1.3 _Add ("Additive", Range(0, 1)) = .5 }
    SubShader
    {
        Tags { "Queue" = "Transparent+2" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST; half _Gain, _Add;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) half near : TEXCOORD2; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.color = v.color; o.uv = TRANSFORM_TEX(v.uv, _MainTex); UNITY_TRANSFER_FOG(o, o.pos); o.near = saturate((o.pos.w - 4) / 18); return o; }
            half4 frag(v2f i) : SV_Target { half4 c = tex2D(_MainTex, i.uv) * i.color; c.a *= i.near; /* sparks that fly past the eye fade out */ c.rgb *= _Gain * c.a; c.a *= 1 - _Add; UNITY_APPLY_FOG_COLOR(i.fogCoord, c, unity_FogColor * c.a); return c; }
            ENDCG
        }
    }
    Fallback Off
}
