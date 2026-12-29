// The storm before the AI tripod climbs out: the sky darkens over the area, a cloud gathers and turns, bolts hammer one spot, the ground cracks, then the machine breaks through.
// Everything runs from the one "Rise" clip, so sky, bolts, light, sound and body stay together. No plugin.
using System; using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEditor.Events; using UnityEngine; using UnityEngine.Events; using Object = UnityEngine.Object;
public static partial class BuildTripod
{
    const float StormLen = 14, CloudY = 128, CloudR = 330;
    // the last strike opens the ground (the dirt burst is 1.3 s into the climb). Never closer than .4 s: whole-screen flashes stay under three a second. tools/mix.py has the same times
    static readonly float[] Strikes = { 7.6f, 8.9f, 9.9f, 10.7f, 11.35f, 11.95f, 12.5f, 13, 13.4f, 13.8f, 15.3f };
    static Mesh BoltMesh(int seed, float power)
    {
        var rnd = new System.Random(seed); float U(float a, float b) => a + (b - a) * (float)rnd.NextDouble(); var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var w = new List<Vector2>(); var t = new List<int>();
        List<Vector3> Path(Vector3 a, Vector3 b, int depth, float rough) { var q = new List<Vector3> { a, b }; float s = (b - a).magnitude * rough; for (int k = 0; k < depth; k++) { var z = new List<Vector3>(); for (int i = 0; i + 1 < q.Count; i++) { z.Add(q[i]); z.Add((q[i] + q[i + 1]) / 2 + new Vector3(U(-s, s), U(-s, s) * .35f, U(-s, s))); } z.Add(q[q.Count - 1]); q = z; s *= .56f; } return q; }
        void Line(List<Vector3> q, float wide, float gain, bool thin) { int k0 = v.Count; for (int i = 0; i < q.Count; i++) { var d = (q[Mathf.Min(i + 1, q.Count - 1)] - q[Mathf.Max(i - 1, 0)]).normalized; float f = i / (q.Count - 1f), k = thin ? 1 - f * .85f : 1; for (int s = -1; s < 2; s += 2) { v.Add(q[i]); n.Add(d); u.Add(new Vector2(s, q[i].y / CloudY)); w.Add(new Vector2(wide * k, gain * k)); } if (i > 0) { int j = k0 + i * 2; t.AddRange(new[] { j - 2, j - 1, j, j - 1, j + 1, j }); } } }
        float a0 = U(0, 6.28f), r0 = U(8, 34); var main = Path(new Vector3(Mathf.Cos(a0) * r0, CloudY, Mathf.Sin(a0) * r0), new Vector3(U(-1.5f, 1.5f), 0, U(-1.5f, 1.5f)), 6, .13f); Line(main, 2.6f * power, 1, false);
        for (int i = 0; i < 6; i++) { var a = main[rnd.Next(6, 44)]; float h = U(0, 6.28f), L = U(16, 42); var b = a + new Vector3(Mathf.Cos(h) * L * .8f, -L * U(.5f, 1), Mathf.Sin(h) * L * .8f); if (b.y < 6) b.y = 6; var p = Path(a, b, 4, .15f); Line(p, 1.3f * power, .6f, true); if (i % 2 == 0) { var c = p[7]; Line(Path(c, c + new Vector3(U(-12, 12), -U(5, 13), U(-12, 12)), 3, .16f), .8f, .4f, true); } }
        var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetUVs(1, w); m.SetTriangles(t, 0); m.RecalculateBounds(); var bo = m.bounds; bo.Expand(8); m.bounds = bo; return m;
    }
    static Mesh CloudMesh()
    {
        const int seg = 40, rows = 14; var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
        for (int y = 0; y <= rows; y++) for (int i = 0; i <= seg; i++) { float r = y / (float)rows, a = i * Mathf.PI * 2 / seg; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; v.Add(new Vector3(d.x * CloudR, CloudY + 34 * r * r - 16 * Mathf.Exp(-r * r * 40), d.y * CloudR)); u.Add(d); if (y < rows && i < seg) { int k = y * (seg + 1) + i; t.AddRange(new[] { k, k + 1, k + seg + 1, k + 1, k + seg + 2, k + seg + 1 }); } }
        var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
    }
    static Mesh Quad(float half, float bounds) { var m = new Mesh(); m.SetVertices(new List<Vector3> { new Vector3(-half, 0, -half), new Vector3(-half, 0, half), new Vector3(half, 0, half), new Vector3(half, 0, -half) }); m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }); m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * bounds); return m; }
    static MeshRenderer Draw(Transform p, string n, Mesh m, Material mat, Vector3 at) { var t = Child(p, n, at); t.gameObject.AddComponent<MeshFilter>().sharedMesh = m; var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return r; }
    static AnimationCurve Line(params float[] k) { var c = new AnimationCurve(); for (int i = 0; i < k.Length; i += 2) c.AddKey(new Keyframe(k[i], k[i + 1])); for (int i = 0; i < c.length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Linear); } return c; }

    // moves the climb StormLen later (body, dirt) and puts the storm in front of it
    static void Storm(GameObject g, AnimationClip clip)
    {
        var bind = AnimationUtility.GetCurveBindings(clip); AnimationUtility.SetEditorCurves(clip, bind, bind.Select(b => { var c = AnimationUtility.GetEditorCurve(clip, b); var k = c.keys; for (int i = 0; i < k.Length; i++) k[i].time += StormLen; return new AnimationCurve(k); }).ToArray());
        foreach (var p in g.GetComponentsInChildren<ParticleSystem>(true)) { var m = p.main; m.startDelay = m.startDelay.constant + StormLen; }
        var root = Child(g.transform, "Storm", Vector3.zero); root.rotation = Quaternion.identity; void Key(Component c, string prop, AnimationCurve q) => clip.SetCurve(AnimationUtility.CalculateTransformPath(c.transform, g.transform), c.GetType(), prop, q);
        const float End = RiseLen - .2f; float clear = StormLen + 7.5f;
        // one soft pulse per strike for the whole screen
        AnimationCurve Pulse(float rest, Func<int, float> peak, float fall, params float[] frame) { var k = new List<float>(); for (int i = 0; i < Strikes.Length; i++) k.AddRange(new[] { Strikes[i] - .04f, rest, Strikes[i], peak(i), Strikes[i] + fall, rest }); return Line(frame.Concat(k).ToArray()); }
        float Big(int i) => i == Strikes.Length - 1 ? 1 : .55f + .3f * i / Strikes.Length;
        var dark = Draw(root, "Dark", Asset(Quad(1, 860), "StormScreen"), Mat("Storm_Dark", "Tripod/StormDark", null, m => m.SetColor("_Tint", C(.4f, .45f, .53f))), Vector3.zero); Key(dark, "material._K", Pulse(1, i => 1 - .62f * Big(i), .3f, 0, 0, 1.4f, 0, 7.4f, 1, clear, 1, End - .4f, 0));
        var cloud = Draw(root, "Cloud", Asset(CloudMesh(), "StormCloud"), Mat("Storm_Cloud", "Tripod/StormCloud", "FX_Storm", m => { m.SetColor("_Dark", C(.15f, .17f, .2f)); m.SetColor("_Light", C(.36f, .39f, .43f)); }), Vector3.zero); Key(cloud, "material._K", Line(0, 0, 1, .12f, 9, 1, clear, 1, End, 0));
        Key(cloud, "material._Flash", Pulse(.03f, i => 1.5f * Big(i), .34f, 0, 0, 3.2f, .03f, 3.3f, .5f, 3.7f, .03f, 5.1f, .03f, 5.2f, .7f, 5.6f, .03f, 6.5f, .03f, 6.6f, .8f, 7, .03f, 17, .03f, 17.1f, .8f, 17.5f, .03f, 18.7f, .03f, 18.8f, .6f, 19.2f, .03f, End, 0));
        var lamp = Child(root, "Flash", new Vector3(0, 16, 0)); var l = lamp.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.range = 150; l.color = C(.7f, .83f, 1); l.shadows = LightShadows.None; l.intensity = 0; Key(l, "m_Intensity", Pulse(0, i => 3.6f * Big(i), .3f, 0, 0, End, 0));
        var bolt = Mat("Storm_Bolt", "Tripod/Bolt", null); var shapes = Enumerable.Range(0, 5).Select(i => Asset(BoltMesh(11 + i * 7, 1), "Bolt" + i)).Append(Asset(BoltMesh(90, 1.9f), "BoltBig")).ToArray();
        for (int i = 0; i < Strikes.Length; i++) { bool last = i == Strikes.Length - 1; float s = Strikes[i], b = .8f + .5f * Big(i); var r = Draw(root, "Bolt" + i, last ? shapes[5] : shapes[i % 5], bolt, Vector3.zero); r.transform.rotation = Quaternion.Euler(0, i * 137, 0); Key(r, "material._K", Line(0, 0, s - .03f, 0, s, b, s + .07f, b * .45f, s + .11f, b * .9f, s + (last ? .5f : .3f), 0, End, 0)); }
        var crack = Draw(root, "Cracks", Asset(Quad(15, 40), "StormCracks"), Mat("Storm_Crack", "Tripod/Crack", "FX_Crack"), new Vector3(0, .25f, 0)); Key(crack, "material._K", Line(0, 0, Strikes[0], 0, Strikes[0] + .2f, .2f, 10.7f, .45f, 13.8f, .85f, 15.3f, 1, 16, 1, 16.6f, 0)); Key(crack, "material._Glow", Pulse(.55f, i => 2.2f, .35f, 0, .55f, End, 0));
        // big slow puffs drift in from all sides and give the cloud a body
        var top = Child(root, "Billows", new Vector3(0, CloudY + 10, 0)); top.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward); var bil = new Fx(top, "Puffs", Lit("Puff"), V(13, 15.5f), V(-19, -12), V(62, 105), C(.27f, .29f, .32f, .7f), C(.4f, .43f, .47f, .55f)).Rate(6.5f, 9, false).Delay(.1f).Around(430).Tint((0, C(1, 1, 1, 0)), (.16f, W1), (.72f, W1), (1, C(1, 1, 1, 0))).Spin(4); { var sh = bil.s.shape; sh.radiusThickness = .3f; var ts = bil.s.textureSheetAnimation; ts.enabled = true; ts.numTilesX = ts.numTilesY = 4; ts.frameOverTime = new ParticleSystem.MinMaxCurve(.05f, .4f); var vo = bil.s.velocityOverLifetime; vo.enabled = true; vo.orbitalX = vo.orbitalY = 0; vo.orbitalZ = -.06f; }
        // at the ground: sparks and dirt from each strike, a flat flash, wind pulling dust into the middle
        var e = Child(root, "Hits", new Vector3(0, .5f, 0)); e.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
        new Fx(e, "Sparks", Glo("Streak", 1.9f, .7f), V(.5f, 1.1f), V(14, 38), V(.25f, .6f), RayC, RayW).Burst(18, Strikes).Cone(58, 1.5f).G(1.6f).Drag(12, .06f).Stretch(1.5f, .035f).Fade(.6f);
        new Fx(e, "Clods", Lit("Rock"), V(1.2f, 2.2f), V(8, 24), V(.3f, 1.1f), Earth, Stone).Burst(9, Strikes).Cone(36, 2).G(1.5f).AnyFrame().Spin(220).Fade(.85f).Bounce(); new Fx(e, "Smoke", Lit("Puff"), V(1.4f, 2.8f), V(4, 13), V(2.5f, 5), DustB, Earth).Burst(6, Strikes).Cone(40, 2).Drag(2, .1f).Frames().Grow(Bloom).Spin(25);
        new Fx(e, "Flat", Glo("Glow", 1.1f, 1), V(.22f, .3f), V(0, 0), V(24, 34), RayC, RayW).Burst(1, Strikes).Fade(.1f).Flat(); new Fx(e, "Arcs", Glo("Arc", 1.7f, .85f), V(.08f, .2f), V(0, 0), V(5, 11), RayC, RayW).Rate(7, 6.6f, false).Delay(7.6f).Dome(7).AnyFrame();
        void Pull(Fx f) { var q = f.s.velocityOverLifetime; q.enabled = true; q.orbitalX = q.orbitalY = 0; q.orbitalZ = .55f; }
        Pull(new Fx(e, "WindDust", Lit("Puff"), V(1.8f, 2.6f), V(-22, -13), V(2, 4.5f), C(.6f, .56f, .48f, .45f), C(.45f, .42f, .37f, .35f)).Rate(22, 11, false).Delay(2.5f).Around(48).Frames().Grow(Bloom).Spin(20)); Pull(new Fx(e, "WindBits", Lit("Rock"), V(1.6f, 2.3f), V(-24, -15), V(.15f, .45f), Earth, C(.3f, .34f, .2f)).Rate(14, 11, false).Delay(2.5f).Around(46).AnyFrame().Spin(300).Fade(.8f));
        clip.EnsureQuaternionContinuity(); EditorUtility.SetDirty(clip);
    }
    static UnityAction<bool> Set(Component c, string prop) => (UnityAction<bool>)Delegate.CreateDelegate(typeof(UnityAction<bool>), c, c.GetType().GetProperty(prop).GetSetMethod());
}
