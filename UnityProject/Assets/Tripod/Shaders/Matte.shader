// Fully matte opaque surface for the Pave Hawk and its M134 (user 2026-10-27: "the MODEL IS TOO SHINY - both the helicopter and m134").
// Unity's Standard shader still adds a Fresnel / ambient specular sheen at smoothness 0 with highlights and reflections off; this is plain
// Lambert diffuse lighting (no specular term at all) on the albedo texture, with shadows from the VertexLit fallback.
Shader "Tripod/Matte"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200
        // 2026-10-27 (user, 61203 gunner seat: a floating sliver outside the window): the hull is a one-sided shell, so from inside the
        // cabin its walls vanished and lone frame pieces floated (the same let the cabin see through the roof). Draw both sides.
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;

        struct Input { float2 uv_MainTex; };

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Legacy Shaders/VertexLit"
}
