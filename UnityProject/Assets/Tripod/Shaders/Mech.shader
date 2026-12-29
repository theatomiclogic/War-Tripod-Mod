// Painted armour: albedo with smoothness in alpha, plus a glow map (visor, lamps, reactor, coils). One material.
Shader "Tripod/Mech"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) _MainTex ("Albedo (RGB) smoothness (A)", 2D) = "white" {} _GlowTex ("Glow", 2D) = "black" {} _Glow ("Glow strength", Float) = 1.6 _Shine ("Shine", Range(0, 1)) = .3 _DetailTex ("Close-up metal: colour, slope, slope, smoothness", 2D) = "gray" {} _Detail ("Close-up strength", Range(0, 1)) = 1 _Eye ("Pilot eye in object space (w = radius hidden around it)", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" } LOD 200
        CGPROGRAM
        #pragma surface surf StandardSpecular fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _GlowTex, _DetailTex; half _Detail; fixed4 _Color; half _Glow, _Shine; float4 _Eye;
        struct Input { float2 uv_MainTex; float2 uv2_DetailTex; float3 worldPos; float4 color : COLOR; float3 worldNormal; INTERNAL_DATA };
        void surf(Input IN, inout SurfaceOutputStandardSpecular o) {
            // the camera is the pilot's eye: leave out the helmet around it, for the pilot only
            float3 d = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz - _Eye.xyz; // z is up here; the eye rides up and down with the stride
            float fw = d.y * sign(_Eye.y); // in the run she leans and the eye moves forward and down
            if (abs(d.x) < .6 && fw > -.8 && fw < 7 && d.z > -11 && d.z < 6) clip(distance(IN.worldPos, _WorldSpaceCameraPos) - (IN.color.r > .5 ? 2.5 : IN.color.g > .5 ? 6.5 : _Eye.w)); // vertex red = forearms, hands, weapons; green = the rest of the body: the pilot sees those, only the head and the collar around him are left out
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex); float2 uv = IN.uv2_DetailTex; float away = saturate(distance(IN.worldPos, _WorldSpaceCameraPos) / 70);
            fixed4 dt = tex2D(_DetailTex, uv), wd = tex2Dbias(_DetailTex, float4(float2(uv.y, -uv.x) * .23 + .37, 0, 4.5)); half k = _Detail * lerp(1, .3, away);
            o.Albedo = c.rgb * _Color.rgb * lerp(1, dt.r * 2, k) * lerp(1, wd.r * 2, _Detail * .5);
            /* bumps from the slopes, in world space: no second set of tangents needed */
            float3 T = normalize(WorldNormalVector(IN, float3(1, 0, 0))), B = normalize(WorldNormalVector(IN, float3(0, 1, 0))), n = normalize(WorldNormalVector(IN, float3(0, 0, 1)));
            float3 px = ddx(IN.worldPos), py = ddy(IN.worldPos); float2 g = (dt.gb * 2 - 1) * k * 8; float hx = dot(ddx(uv), g), hy = dot(ddy(uv), g); float3 r1 = cross(py, n), r2 = cross(n, px); float det = dot(px, r1);
            float3 bn = normalize(abs(det) * n - sign(det) * (hx * r1 + hy * r2) + n * 1e-9); o.Normal = normalize(float3(dot(T, bn), dot(B, bn), max(dot(n, bn), .05)));
            o.Smoothness = saturate(c.a * 1.15 * lerp(1, dt.a * 2, k) * lerp(1, wd.a * 2, _Detail * .6)); o.Specular = _Shine * (.25 + c.a) * lerp(fixed3(1, 1, 1), saturate(c.rgb * 5), .4); o.Emission = tex2D(_GlowTex, IN.uv_MainTex).rgb * _Glow; o.Alpha = 1; }
        ENDCG
    }
    Fallback "Legacy Shaders/VertexLit"
}
