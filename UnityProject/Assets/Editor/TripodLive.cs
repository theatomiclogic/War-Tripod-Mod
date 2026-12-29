// What the AI tripod does once it stands: shield, ray damage, stomps, tentacles that carry players up into a cell under the hull, patrol. Also the shield and the falling wreck shared with the piloted one.
// All of it hangs on "Live", which is off while the machine is underground and after its death. No plugin.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.Animations; using UnityEditor.Events; using UnityEngine; using UnityEngine.Events; using SDG.Unturned; using Object = UnityEngine.Object;
public static partial class BuildTripod
{
    // ---------------- shield: one bubble round the whole machine, legs included. Nothing is drawn until it is hit
    public static readonly Vector3 BubC = new Vector3(0, 21, 0), BubR = new Vector3(17, 29, 22);
    static PhysicMaterial ShieldPm() => Put(new PhysicMaterial("Tripod_Shield"), R + "/Art/Tripod_Shield.physicMaterial");   // the name leads to our own bullet mark: ShieldMaterial.asset in the mod
    static Material ShieldMat(bool shell) => Mat(shell ? "ShieldShell" : "ShieldHit", "Tripod/Shield", null, m => { m.SetFloat("_Shell", shell ? 1 : 0); m.SetColor("_Color", C(.42f, .72f, 1)); m.SetFloat("_Gain", shell ? .8f : 1.25f); });
    static Mesh BubbleShell() { const int seg = 40, rows = 24; var m = Object.Instantiate(Ellipsoid("ShieldShell", BubR, seg, rows)); var u = new List<Vector2>(); for (int y = 0; y <= rows; y++) for (int i = 0; i <= seg; i++) u.Add(new Vector2(i / (float)seg, 1 - y / (float)rows)); m.SetUVs(0, u); return Asset(m, "ShieldShell"); }
    static Mesh Patch(float r, float bend) { const int seg = 20, rows = 5; var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); for (int y = 0; y <= rows; y++) for (int i = 0; i <= seg; i++) { float a = i * Mathf.PI * 2 / seg, k = y / (float)rows; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * k; v.Add(new Vector3(d.x * r, d.y * r, .12f - k * k * r * r / (2 * bend))); n.Add(new Vector3(d.x * r / bend, d.y * r / bend, 1).normalized); u.Add(d * .5f + Vector2.one * .5f); if (y < rows && i < seg) { int q = y * (seg + 1) + i; t.AddRange(new[] { q, q + 1, q + seg + 1, q + 1, q + seg + 2, q + seg + 1 }); } } var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); return Asset(m, "ShieldPatch"); }
    /// one mesh particle whose alpha runs from 1 to 0: that is the clock of the shader. A particle starts again every time the object is switched on
    static Fx Ripple(Transform p, string n, bool shell, float life, float delay = 0) { var f = new Fx(p, n, ShieldMat(shell), V(life, life), V(0, 0), V(1, 1), W1, W1).Burst(1).Solid(shell ? BubbleShell() : Patch(6.5f, 24)).Tint((0, W1), (1, C(1, 1, 1, 0))).Local().Delay(delay); var m = f.s.main; m.startRotation3D = true; m.startRotationX = m.startRotationY = m.startRotationZ = 0; return f; }
    static Transform Flash(Transform p, string n, float life, int count = 1) { var t = Child(p, n, Vector3.zero); t.SetPositionAndRotation(BubC, Quaternion.identity); for (int i = 0; i < count; i++) Ripple(t, "Wave" + i, true, life, i * life * .45f); t.gameObject.SetActive(false); return t; }
    static void AiShield(Transform live)
    {
        var pm = ShieldPm(); var body = Ellipsoid("ShieldBubble", BubR, 14, 9); var n = Node("Shield", live, BubC, Vector3.forward); n.gameObject.layer = LEnt;
        var b = n.gameObject.AddComponent<MeshCollider>(); b.sharedMesh = body; b.convex = true; b.isTrigger = true; b.sharedMaterial = pm;            // bullets stop here
        var r = Child(n, "Rockets", Vector3.zero, LFx).gameObject.AddComponent<MeshCollider>(); r.sharedMesh = body; r.convex = true; r.sharedMaterial = pm; r.excludeLayers = ~(1 << LTrap);   // rockets need a solid collider; this layer meets no players, animals or cars
        var s = Node("Soft", live, HullC + new Vector3(0, .6f, 0), Vector3.forward); s.gameObject.layer = LAgent; s.gameObject.tag = "Animal"; var x = s.gameObject.AddComponent<BoxCollider>(); x.size = new Vector3(9, 5, 16); x.excludeLayers = ~(1 << LTrap);   // the hull for rockets and explosions, only there while the shield is open
    }

    // ---------------- harm
    static ExplosionSpawner Harm(Transform p, string n, Vector3 pos, float radius, float player, float zombie, float vehicle, float build, EDeathCause why) { var e = Child(p, n, Vector3.zero).gameObject.AddComponent<ExplosionSpawner>(); e.transform.position = pos; e.DamageRadius = radius; e.Cause = why; e.DamageType = EExplosionDamageType.ZOMBIE_ELECTRIC; /* the only kinds that also hurt players on PvE servers are the zombie ones */ e.PlayImpactEffects = false; e.PenetrateBuildables = false; e.PlayerDamage = player; e.ZombieDamage = zombie; e.VehicleDamage = vehicle; e.BarricadeDamage = e.StructureDamage = build; e.ObjectDamage = e.ResourceDamage = build; e.AlertRadiusOverride = 0; return e; }
    static ActivationEventHook Wake(GameObject g) { var h = g.AddComponent<ActivationEventHook>(); Init(h); return h; }
    /// the rays hurt where they burn, every tenth of a second, and only as long as they are drawn
    static void RayHarm(Transform rays) { var g = Child(rays, "Harm", Vector3.zero).gameObject; var t = Timer(g, .1f); t.DefaultLooping = true; Call(Wake(g).OnEnabled, t.SetDefaultTimer); foreach (var s in new[] { "R", "L" }) { var b = rays.Find("Burn_" + s); Call(t.OnTimerTriggered, Harm(b, "Heat", b.position + Vector3.up * 1.5f, 4.5f, 35, 300, 200, 60, EDeathCause.BURNING).Explode); } }

    // ---------------- tentacles
    static readonly Vector3 CellC = new Vector3(0, 29.3f, 0);   // floor of the cell, right on the axis: the machine stands still over whoever it holds
    static readonly Vector3[] Reach = { new Vector3(6.2f, 0, 6.2f), new Vector3(-6.2f, 0, 6.2f), new Vector3(6.2f, 0, -6.2f), new Vector3(-6.2f, 0, -6.2f) };
    static AnimatorController whips;
    static AnimatorController Whips()
    {
        if (whips != null) return whips;   // once per build: all AI prefabs share it
        var hips = Bn["hips"]; string p = R + (Plug ? "/Art/WhipsPlugin.controller" : "/Art/Whips.controller"); AssetDatabase.DeleteAsset(p); var ct = AnimatorController.CreateAnimatorControllerAtPath(p); string At(Transform t) => AnimationUtility.CalculateTransformPath(t, hips);
        // hanging: the tentacle part of the idle clip
        var src = Src("Idle"); var hang = new AnimationClip { frameRate = 30 }; int used = 0; foreach (var b in AnimationUtility.GetCurveBindings(src)) { var n = b.path.Split('/').Last(); if (!n.StartsWith("ten") || !b.propertyName.StartsWith("m_LocalRotation")) continue; AnimationUtility.SetEditorCurve(hang, EditorCurveBinding.FloatCurve(At(Bn[n]), typeof(Transform), b.propertyName), AnimationUtility.GetEditorCurve(src, b)); used++; } if (used < 100) throw new Exception("tentacle curves " + used);
        for (int i = 0; i < 4; i++) for (int k = 0; k < 9; k++) { var t = Bn[$"ten{i}_{k}"]; for (int a = 0; a < 3; a++) AnimationUtility.SetEditorCurve(hang, EditorCurveBinding.FloatCurve(At(t), typeof(Transform), "m_LocalPosition." + "xyz"[a]), AnimationCurve.Constant(0, src.length, t.localPosition[a])); }
        AnimationClip Keep(AnimationClip d, string n, bool loop) { var st = AnimationUtility.GetAnimationClipSettings(d); st.loopTime = loop; st.stopTime = d.length; AnimationUtility.SetAnimationClipSettings(d, st); return Put(d, Cl + "/" + n + ".anim"); }
        var h0 = ct.layers[0].stateMachine.AddState("Hang"); h0.motion = Keep(hang, "Hang", true); h0.writeDefaultValues = false;
        for (int i = 0; i < 4; i++)
        {
            ct.AddParameter("G" + i, AnimatorControllerParameterType.Trigger); ct.AddLayer(new AnimatorControllerLayer { name = "Whip" + i, defaultWeight = 1, blendingMode = AnimatorLayerBlendingMode.Override, stateMachine = new AnimatorStateMachine { name = "Whip" + i, hideFlags = HideFlags.HideInHierarchy } }); var sm = ct.layers[i + 1].stateMachine; AssetDatabase.AddObjectToAsset(sm, ct); var none = sm.AddState("None"); none.writeDefaultValues = false; sm.defaultState = none; var w = sm.AddState("Whip"); w.writeDefaultValues = false; w.motion = Keep(WhipClip(i, At), "Whip" + i, false);
            var a = none.AddTransition(w); a.hasExitTime = false; a.hasFixedDuration = true; a.duration = .08f; a.AddCondition(AnimatorConditionMode.If, 0, "G" + i); var b = w.AddTransition(none); b.hasExitTime = true; b.exitTime = .93f; b.hasFixedDuration = true; b.duration = .2f;
        }
        EditorUtility.SetDirty(ct); return whips = ct;
    }
    const float WhipLen = 2.9f;
    /// stretches out like a telescope, strikes the ground, swings up to the cell under the hull and hangs down again
    static AnimationClip WhipClip(int id, Func<Transform, string> at)
    {
        var chain = Enumerable.Range(0, 9).Select(i => Bn[$"ten{id}_{i}"]).ToArray(); var saved = chain.Select(t => (t.localPosition, t.localRotation, t.rotation, t.position)).ToArray(); var basep = saved[0].position; float link = Vector3.Distance(saved[7].position, saved[8].position), all = link * 9; var tgt = Reach[id];
        Vector3[] Curve(Vector3 m, Vector3 e) => Enumerable.Range(0, 10).Select(i => { float ln = Vector3.Distance(basep, m) + Vector3.Distance(m, e), u = i == 9 ? 1 : i / 8f * (1 - link / ln * 1.04f); return Vector3.Lerp(Vector3.Lerp(basep, m, u), Vector3.Lerp(m, e, u), u); }).ToArray();
        var hang = Curve(basep + Vector3.down * all * .5f, basep + Vector3.down * all); var hit = Curve(new Vector3(tgt.x * 1.25f, 21, tgt.z * 1.25f), tgt + Vector3.up * .5f); var lift = Curve(new Vector3(tgt.x * 1.7f, 18, tgt.z * 1.7f), (Plug ? PlugCell(id) + Vector3.up * .6f : CellC + new Vector3(Mathf.Sign(tgt.x) * .8f, .6f, Mathf.Sign(tgt.z) * .8f))); float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3 - 2 * u); }
        var d = new AnimationClip { frameRate = 30 }; var pc = Curves(27); var rc = Curves(36); var last = new Quaternion[9]; int N = Mathf.RoundToInt(WhipLen * 30);
        for (int f = 0; f <= N; f++)
        {
            float t = f / 30f, a = S(t, .06f, StrikeT), c = S(t, 1.8f, WhipLen - .25f); var pt = Enumerable.Range(0, 10).Select(i => { float lag = i / 9f * .12f; return Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(hang[i], hit[i], a), lift[i], S(t, HoldT + lag, 1.45f + lag)), hang[i], c) + new Vector3(Mathf.Sin(t * 5 - i * .6f + id), 0, Mathf.Cos(t * 4 - i * .5f + id)) * i * .05f * (1 - a + c); }).ToArray();
            for (int i = 0; i < 9; i++) { chain[i].position = pt[i]; chain[i].rotation = Quaternion.FromToRotation(Vector3.down, pt[i + 1] - pt[i]) * saved[i].rotation; var q = chain[i].localRotation; if (f > 0 && Quaternion.Dot(q, last[i]) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); last[i] = q; for (int k = 0; k < 3; k++) pc[i * 3 + k].AddKey(t, chain[i].localPosition[k]); for (int k = 0; k < 4; k++) rc[i * 4 + k].AddKey(t, q[k]); }
        }
        for (int i = 0; i < 9; i++) { chain[i].localPosition = saved[i].localPosition; chain[i].localRotation = saved[i].localRotation; }
        for (int i = 0; i < 9; i++) { for (int k = 0; k < 3; k++) AnimationUtility.SetEditorCurve(d, EditorCurveBinding.FloatCurve(at(chain[i]), typeof(Transform), "m_LocalPosition." + "xyz"[k]), pc[i * 3 + k]); for (int k = 0; k < 4; k++) AnimationUtility.SetEditorCurve(d, EditorCurveBinding.FloatCurve(at(chain[i]), typeof(Transform), "m_LocalRotation." + "xyzw"[k]), rc[i * 4 + k]); } return d;
    }
    const float Harvest = 45, Rest = 4;
    static void Tentacles(Transform root0, Transform live, ActivationEventHook alive, bool look)
    {
        Transform hips = Bn["hips"], cell = Child(hips, "Cell", Vector3.zero, 21); cell.SetPositionAndRotation(CellC, Quaternion.identity); { var rb = cell.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; } /* walls without a body slide through a player when the machine walks */ void Wall(string n, Vector3 c, Vector3 z, Quaternion q = default) { var t = Child(cell, n, c, 21); if (q != default) t.localRotation = q; t.gameObject.AddComponent<BoxCollider>().size = z; }
        const float half = .85f, th = 2.2f; Wall("Floor", new Vector3(0, -.6f, 0), new Vector3(5.5f, 1.2f, 5.5f)); Wall("Roof", new Vector3(0, 3.3f, 0), new Vector3(5.5f, 1.7f, 5.5f)); foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { var q = Quaternion.FromToRotation(-d, (-d + Vector3.down * .1f).normalized); Wall("Side", d * half + q * (d * th / 2 + Vector3.up * 1.4f), new Vector3(d.x != 0 ? th : 5.5f, 3.4f, d.z != 0 ? th : 5.5f), q); } /* they lean in a little, so a push from a wall goes down and not up */
        var hold = Child(cell, "Hold", new Vector3(0, .12f, 0)); hold.localScale = new Vector3(.3f, .06f, .3f); var net = Catcher(cell, "Net", CellC + Vector3.down * 21, new Vector3(12, 18.5f, 12), hold).gameObject;
        var an = look ? hips.gameObject.AddComponent<Animator>() : null; if (look) { an.runtimeAnimatorController = Whips(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
        for (int i = 0; i < 4; i++)
        {
            // someone steps under it: strike, take whoever stands there, rest a moment
            var s = Child(live, "Sense_" + i, new Vector3(Mathf.Sign(Reach[i].x) * 6.5f, 2.5f, Mathf.Sign(Reach[i].z) * 6.5f), LTrap); s.rotation = Quaternion.identity; s.position = new Vector3(Mathf.Sign(Reach[i].x) * 6.5f, 2.5f, Mathf.Sign(Reach[i].z) * 6.5f); var b = s.gameObject.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(13, 7, 13); var h = s.gameObject.AddComponent<CollisionEventHook>(); Init(h);
            var take = Catcher(live, "Take_" + i, new Vector3(s.position.x, -1, s.position.z), new Vector3(14, 8, 14), hold).gameObject; var run = Child(live, "Run_" + i, Vector3.zero); var t1 = Timer(Child(run, "Strike", Vector3.zero).gameObject, StrikeT); var t2 = Timer(Child(run, "Lift", Vector3.zero).gameObject, HoldT); var t3 = Timer(Child(run, "Rest", Vector3.zero).gameObject, Rest);
            var fx = Child(live, "Dust_" + i, Vector3.zero).gameObject.AddComponent<EffectSpawner>(); fx.transform.SetPositionAndRotation(new Vector3(Reach[i].x, .3f, Reach[i].z), Quaternion.LookRotation(Vector3.up, Vector3.forward)); fx.DefaultEffectAssetGuid = G("Tripod_Grab"); fx.AuthorityOnly = true; fx.OverrideRelevantDistance = 300;
            if (look) { On(h.OnPlayerEnter, an, "G" + i); } foreach (var t in new[] { t1, t2, t3 }) Call(h.OnPlayerEnter, t.SetDefaultTimer); On(h.OnPlayerEnter, s.gameObject, false); On(t1.OnTimerTriggered, take, true); Call(t1.OnTimerTriggered, fx.SpawnDefaultEffect); On(t2.OnTimerTriggered, take, false); On(t3.OnTimerTriggered, s.gameObject, true);
            var fresh = Wake(run.gameObject); On(fresh.OnEnabled, take, false); On(fresh.OnEnabled, s.gameObject, true);
        }
        // whoever is in the cell stays there until it is harvested, unless the machine falls first
        var hr = Child(live, "HarvestRun", Vector3.zero).gameObject; var hv = Timer(Child(hr.transform, "Harvest", Vector3.zero).gameObject, Harvest); Call(Wake(hr).OnEnabled, hv.SetDefaultTimer); hr.SetActive(false); /* only switching it on starts the clock, so bumping about in the cell does not restart it */ var eat = Harm(cell, "Maw", CellC + Vector3.up, 2.5f, 600, 0, 0, 0, EDeathCause.ANIMAL); eat.PenetrateBuildables = true; var c0 = Child(cell, "Caught", new Vector3(0, 1.2f, 0), LTrap); var cb = c0.gameObject.AddComponent<BoxCollider>(); cb.isTrigger = true; cb.size = new Vector3(4, 2.6f, 4); var got = c0.gameObject.AddComponent<CollisionEventHook>(); Init(got); On(got.OnPlayerEnter, hr, true); On(alive.OnEnabled, hr, false); var top = Catcher(cell, "NetTop", CellC + Vector3.up * 5.2f, new Vector3(7, 3.4f, 7), hold).gameObject; foreach (var q in new[] { net, top }) { On(got.OnPlayerEnter, q, true); On(hv.OnTimerTriggered, q, false); On(alive.OnEnabled, q, false); } Call(hv.OnTimerTriggered, eat.Explode); On(hv.OnTimerTriggered, hr, false);
        Rescue(root0, alive.OnDisabled, CellC + new Vector3(0, -2, 0), new Vector3(8, 7, 8), new Vector3(0, .6f, -7));
    }
    /// brings captives down when the machine that held them is destroyed
    static GameObject Rescue(Transform p, UnityEvent when, Vector3 from, Vector3 size, Vector3 to, float after = 0)
    {
        var d = Child(p, "RescueSpot", to); d.localScale = new Vector3(4, .05f, 4); var r = Catcher(p, "Rescue", from, size, d).gameObject; var off = Timer(Child(p, "RescueEnd", Vector3.zero).gameObject, 1.5f); On(off.OnTimerTriggered, r, false); On(when, r, true); Call(when, off.SetDefaultTimer); return r;
    }

    // ---------------- patrol: a point ahead of it that wanders; the game's own "something made a noise there" sends the animal after it. The point keeps bearing right, so it walks big loops round its home
    static void Patrol(Transform live, bool look)
    {
        var pv = Child(live, "Patrol", Vector3.zero); pv.rotation = Quaternion.identity; var pt = Child(pv, "Point", new Vector3(0, 1, 24), LAgent); var c = pt.gameObject.AddComponent<SphereCollider>(); c.isTrigger = true; c.radius = .3f; var e = Harm(pt, "Noise", Vector3.zero, 1, 0, 0, 0, 0, EDeathCause.ANIMAL); e.transform.localPosition = Vector3.zero; e.AnimalDamage = .6f; e.AlertRadiusOverride = 27;
        var t = Timer(pt.gameObject, 3.5f); t.DefaultLooping = true; Call(t.OnTimerTriggered, e.Explode); Call(Wake(pt.gameObject).OnEnabled, t.SetDefaultTimer);
        const float loop = 96; float[] turn = { 0, 10, 12, 38, 22, -12, 32, 26, 48, 52, 56, 18, 68, 34, 80, -14, loop, 10 }, far = { 0, 24, 40, 24, 41, .3f, 52, .3f, 53, 24, 86, 24, 87, .3f, 95, .3f, loop, 24 }; var tc = Line(turn); var q = Curves(4); for (int i = 0; i <= loop; i += 2) { var r = Quaternion.Euler(0, tc.Evaluate(i), 0); for (int k = 0; k < 4; k++) q[k].AddKey(i, r[k]); }
        var a = new AnimationClip { name = "Patrol", legacy = true, wrapMode = WrapMode.Loop }; for (int k = 0; k < 4; k++) a.SetCurve("", typeof(Transform), "localRotation." + "xyzw"[k], q[k]); a.SetCurve("Point", typeof(Transform), "localPosition.x", AnimationCurve.Constant(0, loop, 0)); a.SetCurve("Point", typeof(Transform), "localPosition.y", AnimationCurve.Constant(0, loop, 1)); a.SetCurve("Point", typeof(Transform), "localPosition.z", Line(far)); Legacy(pv, a, "Patrol");
    }
    static void Legacy(Transform t, AnimationClip a, string n) { Directory.CreateDirectory(Cl); a = Put(a, Cl + "/" + n + ".anim"); var an = t.gameObject.AddComponent<Animation>(); an.AddClip(a, n); an.clip = a; an.playAutomatically = true; an.cullingType = AnimationCullingType.AlwaysAnimate; }
    /// the search light swings from side to side as it walks
    static Transform Searcher(Transform head) { var t = Child(head, "Searcher", Vector3.zero); t.SetPositionAndRotation(new Vector3(0, 36.4f, 4.4f), Quaternion.identity); var a = new AnimationClip { name = "Search", legacy = true, wrapMode = WrapMode.Loop }; var rest = t.localRotation; var q = Curves(4); Quaternion last = rest; for (int i = 0; i <= 36; i++) { float f = i / 36f * Mathf.PI * 2; var r = rest * Quaternion.Euler(9 * Mathf.Sin(2 * f + 1), 34 * Mathf.Sin(f), 0); if (Quaternion.Dot(r, last) < 0) r = new Quaternion(-r.x, -r.y, -r.z, -r.w); last = r; for (int k = 0; k < 4; k++) q[k].AddKey(i / 36f * 15, r[k]); } for (int k = 0; k < 4; k++) a.SetCurve("", typeof(Transform), "localRotation." + "xyzw"[k], q[k]); Legacy(t, a, "Search"); return t; }

    // ---------------- the fall. Times and places belong to dead() in tools/rig.py
    const float Impact = 5.2f; static readonly Vector3 FallAt = new Vector3(2.2f, .5f, 34);
    static GameObject Wreck(Transform parent, bool sound)
    {
        var g = Model(parent, "Character", LFx, 0, 1); var keepB = Bn; var keepC = Ch; Bn = Bones(g); Ch = g.transform; var c = Object.Instantiate(Src("Dead")); c.legacy = true; c.wrapMode = WrapMode.ClampForever; var up = Quaternion.LookRotation(Vector3.up, Vector3.forward);
        var h = Child(Bn["hips"], "Burning", Vector3.zero); h.rotation = up; new Fx(h, "Fire", Glo("Flame", 1.35f, .3f), V(.6f, 1.2f), V(3, 8), V(3, 6), Hot, Org).Rate(16).Dome(3.5f).G(-.1f).Frames().Grow(Pop).Spin(40); new Fx(h, "Smoke", Lit("Puff"), V(3, 6), V(4, 9), V(5, 9), Soot, SootB).Rate(12).Dome(4).G(-.06f).Frames().Grow(Bloom).Spin(15); new Fx(h, "Arcs", Glo("Arc", 1.7f, .85f), V(.08f, .2f), V(0, 0), V(5, 10), RayC, RayW).Rate(8, 6.5f, false).Dome(5).AnyFrame();
        foreach (var (n, at, t) in new[] { ("StepL", new Vector3(-6, .3f, 12), 1.35f), ("StepR", new Vector3(5, .3f, 12), 2.15f) }) { var d = Child(g.transform, n, Vector3.zero); d.SetPositionAndRotation(at, up); new Fx(d, "Dust", Lit("Puff"), V(1.4f, 2.6f), V(6, 15), V(3, 5.5f), DustA, DustB).Burst(16, t).Around(1.6f).Drag(2, .1f).Frames().Grow(Bloom).Spin(25); }
        var e = Child(g.transform, "Crash", Vector3.zero); e.SetPositionAndRotation(FallAt, up); new Fx(e, "Dust", Lit("Puff"), V(2.5f, 5.5f), V(10, 28), V(6, 12), DustA, DustB).Burst(34, Impact).Around(8).Drag(3, .08f).Frames().Grow(Bloom).Spin(20); new Fx(e, "Column", Lit("Puff"), V(2, 4), V(8, 22), V(5, 9), Earth, DustB).Burst(12, Impact).Cone(30, 6).Drag(4, .07f).Frames().Grow(Bloom).Spin(30); new Fx(e, "Rocks", Lit("Rock"), V(2, 3.4f), V(10, 25), V(.5f, 1.8f), Earth, Stone).Burst(26, Impact).Cone(48, 7).G(1.5f).AnyFrame().Spin(260).Fade(.85f).Bounce(); new Fx(e, "Sparks", Glo("Streak", 1.9f, .7f), V(.4f, 1.1f), V(14, 40), V(.25f, .6f), RayC, RayW).Burst(26, Impact).Cone(65, 3).G(1.6f).Drag(12, .06f).Stretch(1.5f, .035f).Fade(.6f); new Fx(e, "Slide", Lit("Puff"), V(1.5f, 3), V(3, 9), V(3, 6), DustA, DustB).Rate(26, 1.4f, false).Delay(Impact).Around(7).Drag(3, .08f).Frames().Grow(Bloom).Spin(20);
        // the lamp flickers and goes out
        var lamp = Child(Bn["head"], "Lamp", Vector3.zero); lamp.SetPositionAndRotation(new Vector3(0, 36.4f, 4.4f), Quaternion.LookRotation(new Vector3(0, -.75f, 1))); var l = lamp.gameObject.AddComponent<Light>(); l.type = LightType.Spot; l.range = 110; l.spotAngle = 42; l.intensity = 2.4f; l.color = C(.86f, .93f, 1); c.SetCurve(AnimationUtility.CalculateTransformPath(lamp, g.transform), typeof(Light), "m_Intensity", Line(0, 2.4f, .1f, .2f, .25f, 2.4f, .4f, .1f, .8f, 2, 1.7f, 2, 1.8f, .1f, 2.1f, 1.8f, 3.4f, 1.4f, 3.5f, .1f, 3.9f, 1.2f, 5.1f, 1, 5.2f, .1f, 5.5f, 1.2f, 5.6f, 0, 6.4f, .7f, 6.5f, 0, 8, 0));
        if (sound) Snd(Child(g.transform, "Sound", Vector3.up * 10), "Collapse", 1000); Bn = keepB; Ch = keepC; c.name = "Dead"; Legacy(g.transform, c, "Dead"); foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = LFx; return g;
    }
    static void Ragdoll()
    {
        // the game lays every animal's remains turned by 90 degrees, so the body is turned back here
        var go = new GameObject("Ragdoll") { layer = LFx, tag = "Debris" }; var turn = Child(go.transform, "Turn", Vector3.zero); Wreck(turn, true); turn.localRotation = Quaternion.Euler(0, -90, 0); Save(go);
    }
}
