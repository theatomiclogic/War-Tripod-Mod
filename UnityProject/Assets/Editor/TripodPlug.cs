// Parts that only the plugin version of the AI tripod has. The plugin sends attack animations; each one switches on a node here, so every player sees the same thing.
//   Attack_0 rays sweep the ground   Attack_1 arms fire, the plugin draws the beams   Attack_2..5 tentacle 0..3   Attack_6 shield fails   Attack_7 shield is back
using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEditor.Events; using UnityEngine; using SDG.Unturned; using Object = UnityEngine.Object;
public static partial class BuildTripod
{
    /// two baskets under the hull, two places in each. Tentacle i fills place i
    static Vector3 PlugCell(int i) => new Vector3(Mathf.Sign(Reach[i].x) * 2.3f, CellC.y, Mathf.Sign(Reach[i].z) * 2.3f);

    static void PlugShield(Transform live, bool look)
    {
        var pm = ShieldPm(); var body = Ellipsoid("ShieldBubble", BubR, 14, 9); var n = Child(live, "Shield", Vector3.zero, LEnt); n.SetPositionAndRotation(BubC, Quaternion.identity);
        var b = n.gameObject.AddComponent<MeshCollider>(); b.sharedMesh = body; b.convex = true; b.isTrigger = true; b.sharedMaterial = pm;   // bullets stop here
        // rockets need a solid collider, and the game asks this layer who is hit by an explosion. It touches nothing but rockets
        var r = Child(n, "Rockets", Vector3.zero, LAgent); r.gameObject.tag = "Animal"; var c = r.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = body; c.convex = true; c.sharedMaterial = pm; c.excludeLayers = ~(1 << LTrap);
        // the same for hull and legs, only there while the shield is down
        foreach (var h in Ch.GetComponentsInChildren<BoxCollider>(true).Where(q => q.name == "Hood" || q.name == "Hull" || q.name == "Leg").ToArray()) { var s = Child(h.transform, "Solid", Vector3.zero, LAgent); s.localRotation = Quaternion.identity; s.gameObject.tag = "Animal"; var x = s.gameObject.AddComponent<BoxCollider>(); x.size = h.size; x.excludeLayers = ~(1 << LTrap); s.gameObject.SetActive(false); }
        for (int i = 0; i < 4; i++) Node("Grab" + i, live, new Vector3(Reach[i].x, .3f, Reach[i].z), Vector3.up); Node("SigOff", Ch, HullC, Vector3.forward); Node("SigOn", Ch, HullC, Vector3.forward); var aim = Node("Aim", live, HullC, Vector3.forward); Snd(aim, "HeatRay", 700);
    }

    /// the first seconds of a clip as a clip of its own
    static AnimationClip Short(AnimationClip c, float len)
    {
        foreach (var b in AnimationUtility.GetCurveBindings(c)) { var o = AnimationUtility.GetEditorCurve(c, b); bool step = b.propertyName == "m_IsActive"; var q = new AnimationCurve(); int n = Mathf.CeilToInt(len * 12); if (step) foreach (var k in o.keys) { if (k.time <= len) q.AddKey(k); } else for (int i = 0; i <= n; i++) q.AddKey(new Keyframe(i * len / n, o.Evaluate(i * len / n))); if (!step) for (int i = 0; i < q.length; i++) q.SmoothTangents(i, 0); AnimationUtility.SetEditorCurve(c, b, q); }
        EditorUtility.SetDirty(c); return c;
    }
    static IEnumerable<AnimationClip> PlugClips(string[] leave)
    {
        (float, float) at(float a, float b) => (a, b); float idle = Src("Idle").length; if (idle < WhipLen) throw new System.Exception("idle clip too short " + idle);
        yield return Clip("Attack_1", "Fire", WrapMode.Once, new Dictionary<string, (float, float)[]> { ["MuzzleR"] = new[] { at(.12f, .84f) }, ["MuzzleL"] = new[] { at(.12f, .84f) }, ["Aim"] = new[] { at(S0, .95f) }, ["Stand"] = new[] { at(.02f, .97f) } }, leave);
        for (int i = 0; i < 4; i++) yield return Short(Clip("Attack_" + (2 + i), "Idle", WrapMode.Once, new Dictionary<string, (float, float)[]> { ["Grab" + i] = new[] { at(.02f / idle, (WhipLen - .1f) / idle) }, ["Stand"] = new[] { at(.02f / idle, (WhipLen - .1f) / idle) } }, leave), WhipLen);
        yield return Short(Clip("Attack_6", "Idle", WrapMode.Once, new Dictionary<string, (float, float)[]> { ["SigOff"] = new[] { at(.02f / idle, .4f / idle) } }, leave), .5f);
        yield return Short(Clip("Attack_7", "Idle", WrapMode.Once, new Dictionary<string, (float, float)[]> { ["SigOn"] = new[] { at(.02f / idle, .4f / idle) } }, leave), .5f);
        yield return Clip("Attack_8", "Horn", WrapMode.Once, new Dictionary<string, (float, float)[]> { ["Horn"] = new[] { at(.05f, 1) } });
    }

    static void PlugParts(Transform live, ActivationEventHook alive, TimerEventHook risen, bool look)
    {
        // cells: walls lean in a little, so a push from a wall goes down and not up; one moving body carries all of them
        var hips = Bn["hips"]; var cage = Child(hips, "Cells", Vector3.zero, 21); cage.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var rb = cage.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; const float half = .85f, th = 2.2f;
        for (int i = 0; i < 4; i++)
        {
            var cell = Child(cage, "Cell_" + i, PlugCell(i), 21); void Wall(string n, Vector3 c, Vector3 z, Quaternion q = default) { var t = Child(cell, n, c, 21); if (q != default) t.localRotation = q; t.gameObject.AddComponent<BoxCollider>().size = z; }
            Wall("Floor", new Vector3(0, -.6f, 0), new Vector3(4.5f, 1.2f, 4.5f)); Wall("Roof", new Vector3(0, 3.3f, 0), new Vector3(4.5f, 1.7f, 4.5f)); foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { var q = Quaternion.FromToRotation(-d, (-d + Vector3.down * .1f).normalized); Wall("Side", d * half + q * (d * th / 2 + Vector3.up * 1.4f), new Vector3(d.x != 0 ? th : 4.5f, 3.4f, d.z != 0 ? th : 4.5f), q); }
        }
        Transform shield = live.Find("Shield"); var solid = Ch.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Solid").Select(t => t.gameObject).ToArray(); var off = Wake(Ch.Find(Paths["SigOff"]).gameObject); var on = Wake(Ch.Find(Paths["SigOn"]).gameObject);
        foreach (var (h, up) in new[] { (off, false), (on, true), (alive, true) }) { On(h.OnEnabled, shield.gameObject, up); foreach (var s in solid) On(h.OnEnabled, s, !up); }
        if (!look) return;
        var an = hips.gameObject.AddComponent<Animator>(); an.runtimeAnimatorController = Whips(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate; for (int i = 0; i < 4; i++) On(Wake(live.Find("FX_Grab" + i).gameObject).OnEnabled, an, "G" + i);
        // while the shield is down: arcs run over the hull and smoke trails behind it
        var down = Child(live, "Down", new Vector3(0, 35.5f, -1)); down.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward); new Fx(down, "Smoke", Lit("Puff"), V(3, 6), V(4, 9), V(4, 8), Soot, SootB).Rate(9).Dome(4).G(-.06f).Frames().Grow(Bloom).Spin(15); new Fx(down, "Arcs", Glo("Arc", 1.7f, .85f), V(.08f, .2f), V(0, 0), V(5, 11), RayC, RayW).Rate(7).Dome(6).AnyFrame(); down.gameObject.SetActive(false);
        On(off.OnEnabled, down.gameObject, true); On(on.OnEnabled, down.gameObject, false); On(alive.OnEnabled, down.gameObject, false);
    }

    static void PlugEffects()
    {
        // the whole force field lights up: explosions, the moment it fails, the moment it returns
        Effect("Tripod_ShieldFlash", t => { var c = Child(t, "Bubble", BubC); for (int i = 0; i < 3; i++) Ripple(c, "Wave" + i, true, .55f, i * .25f); Snd(c, "Shield", 700); });
        // one beam, one metre long: the plugin stretches it from the arm to the target
        Effect("Tripod_Beam", t =>
        {
            var b = Child(t, "Beam", Vector3.zero); var beam = Load<Mesh>(R + "/Art/Beam.asset"); Show(Child(b, "Core", Vector3.zero), beam, Load<Material>(R + "/Art/Mat/RayCore.mat")).transform.localScale = new Vector3(.22f, .22f, 1); Show(Child(b, "Glow", Vector3.zero), beam, Load<Material>(R + "/Art/Mat/RayGlow.mat")).transform.localScale = new Vector3(.75f, .75f, 1);
            var c = new AnimationClip { name = "Beam", legacy = true, wrapMode = WrapMode.ClampForever }; foreach (var a in "xy") c.SetCurve("", typeof(Transform), "localScale." + a, Line(0, .2f, .04f, 1.15f, .32f, 1, .5f, 0, .6f, 0)); c.SetCurve("", typeof(Transform), "localScale.z", AnimationCurve.Constant(0, .6f, 1)); Legacy(b, c, "Beam");
        });
    }
}
