// Every particle effect. Techniques studied from the reference mech mod (16-frame puffs, world-lit smoke, noise and drag, shrapnel with trails, light particles); textures, numbers and code are our own.
// Spawned effects point +Z up (the game orients them that way).
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static partial class BuildTripod
{
    static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);
    static readonly Color DustA = C(.62f, .55f, .45f, .95f), DustB = C(.47f, .42f, .35f, .85f), Soot = C(.17f, .16f, .16f, .95f), SootB = C(.33f, .31f, .3f, .85f), Steam = C(.93f, .96f, 1, .6f), SteamB = C(.78f, .83f, .9f, .4f), Earth = C(.36f, .3f, .23f), Stone = C(.6f, .58f, .55f), Steel = C(.24f, .33f, .47f);
    static readonly Color Org = C(1, .5f, .12f), Hot = C(1, .82f, .5f), Blu = C(.25f, .65f, 1), Wht = C(.86f, .96f, 1), W1 = Color.white;
    static Material Lit(string t) => Mat("M_" + t + "_Lit", "Tripod/ParticleLit", "FX_" + t); static Material Glo(string t, float gain, float add) => Mat("M_" + t + "_Glow", "Tripod/ParticleGlow", "FX_" + t, m => { m.SetFloat("_Gain", gain); m.SetFloat("_Add", add); });
    static Material Puff => Lit("Puff"); static Material Rock => Lit("Rock"); static Material Flame => Glo("Flame", 1.35f, .3f); static Material Plas => Glo("Plasma", 1.4f, .3f); static Material Star => Glo("Star", 1.5f, .6f); static Material Arc => Glo("Arc", 1.7f, .85f); static Material Halo => Glo("Glow", 1.1f, 1); static Material Orb => Glo("Orb", 1.4f, .35f); static Material RingG => Glo("Ring", 1.4f, .9f); static Material Spark => Glo("Streak", 1.9f, .7f); static Material TrailG => Glo("Trail", 1.4f, .85f); static Material Haze => Mat("FX_Heat", "Tripod/Heat", "FX_Glow"); static Material Turb => Glo("Turbine", 1.4f, 1);
    static Vector2 V(float a, float b) => new Vector2(a, b);
    static ParticleSystem.MinMaxCurve MM(Vector2 v) => new ParticleSystem.MinMaxCurve(v.x, v.y);

    class Fx
    {
        public ParticleSystem s; public ParticleSystemRenderer r; ParticleSystem.MainModule m; float burst, rate; Vector2 life = V(1, 1);
        public Fx(Transform p, string n, Material mat, Vector2 life, Vector2 speed, Vector2 size, Color a, Color b)
        {
            var t = Child(p, n, Vector3.zero, LFx); s = t.gameObject.AddComponent<ParticleSystem>(); s.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); r = t.GetComponent<ParticleSystemRenderer>(); m = s.main; this.life = life;
            m.duration = 1; m.loop = false; m.playOnAwake = true; m.startLifetime = MM(life); m.startSpeed = MM(speed); m.startSize = MM(size); m.startColor = new ParticleSystem.MinMaxGradient(a, b); m.startRotation = mat == Halo ? 0 : MM(V(0, 6.283f)); m.simulationSpace = ParticleSystemSimulationSpace.World; m.scalingMode = ParticleSystemScalingMode.Local; var e = s.emission; e.rateOverTime = 0; var sh = s.shape; sh.enabled = false;
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 6; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; Max();
        }
        void Max() => m.maxParticles = Mathf.Clamp(Mathf.CeilToInt((burst + rate * life.y) * 1.1f) + 1, 2, 220);
        public Fx Burst(int n, params float[] times) { if (times.Length == 0) times = new[] { 0f }; s.emission.SetBursts(times.Select(q => new ParticleSystem.Burst(q, (short)n)).ToArray()); burst = n * times.Length; m.duration = Mathf.Max(m.duration, times.Max() + .1f); Max(); return this; }
        public Fx Rate(float q, float dur = 1, bool loop = true) { var e = s.emission; e.rateOverTime = rate = q; m.duration = dur; m.loop = loop; Max(); return this; }
        public Fx Dist(float q, int max) { var e = s.emission; e.rateOverDistance = q; m.loop = true; m.maxParticles = max; return this; }
        public Fx Delay(float q) { m.startDelay = q; return this; }
        Fx Sh(ParticleSystemShapeType t, float rad, float ang = 25, float thick = 1) { var q = s.shape; q.enabled = true; q.shapeType = t; q.radius = Mathf.Max(rad, .01f); q.angle = ang; q.radiusThickness = thick; return this; }
        public Fx Ball(float rad) => Sh(ParticleSystemShapeType.Sphere, rad); public Fx Shell(float rad) => Sh(ParticleSystemShapeType.Sphere, rad, 25, 0); public Fx Dome(float rad) => Sh(ParticleSystemShapeType.Hemisphere, rad); public Fx Cone(float ang, float rad) => Sh(ParticleSystemShapeType.Cone, rad, ang); public Fx At(Vector3 p, Vector3 d) { s.transform.SetPositionAndRotation(p, Quaternion.LookRotation(d)); return this; } public Fx Around(float rad) => Sh(ParticleSystemShapeType.Circle, rad, 25, 0);
        public Fx Box(float x, float y, float z) { var q = s.shape; q.enabled = true; q.shapeType = ParticleSystemShapeType.Box; q.scale = new Vector3(x, y, z); q.randomDirectionAmount = 1; return this; }
        public Fx Local() { m.simulationSpace = ParticleSystemSimulationSpace.Local; return this; }
        public Fx G(float g) { m.gravityModifier = g; return this; }
        public Fx Drag(float limit, float damp) { var q = s.limitVelocityOverLifetime; q.enabled = true; q.limit = limit; q.dampen = damp; return this; }
        public Fx Grow(params float[] k) { var c = new AnimationCurve(); for (int i = 0; i < k.Length; i += 2) c.AddKey(k[i], k[i + 1]); for (int i = 0; i < c.length; i++) AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Auto); var q = s.sizeOverLifetime; q.enabled = true; q.size = new ParticleSystem.MinMaxCurve(1, c); return this; }
        public Fx Tint(params (float t, Color c)[] k) { var g = new Gradient(); g.SetKeys(k.Select(q => new GradientColorKey(q.c, q.t)).ToArray(), k.Select(q => new GradientAlphaKey(q.c.a, q.t)).ToArray()); var o = s.colorOverLifetime; o.enabled = true; o.color = g; return this; }
        public Fx Fade(float hold = .4f) => Tint((0, W1), (hold, W1), (1, C(1, 1, 1, 0)));
        public Fx Frames(int x = 4, int y = 4) { var q = s.textureSheetAnimation; q.enabled = true; q.numTilesX = x; q.numTilesY = y; q.frameOverTime = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0, 1, .999f)); return this; }
        public Fx AnyFrame(int x = 4, int y = 1) { var q = s.textureSheetAnimation; q.enabled = true; q.numTilesX = x; q.numTilesY = y; q.frameOverTime = new ParticleSystem.MinMaxCurve(0, .999f); return this; }
        public Fx Spin(float deg) { var q = s.rotationOverLifetime; q.enabled = true; q.z = new ParticleSystem.MinMaxCurve(-deg * Mathf.Deg2Rad, deg * Mathf.Deg2Rad); return this; }
        public Fx Wobble(float str, float freq = .06f) { var q = s.noise; q.enabled = true; q.strength = str; q.frequency = freq; q.scrollSpeed = .3f; q.quality = ParticleSystemNoiseQuality.Low; return this; }
        public Fx Stretch(float len, float vel) { r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = len; r.velocityScale = vel; m.startRotation = 0; return this; }
        public Fx Flat() { r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; return this; }
        public Fx Solid(Mesh q) { r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = q; r.alignment = ParticleSystemRenderSpace.Local; m.startRotation = 0; m.maxParticles = 1; return this; }
        public Fx Facing() { r.alignment = ParticleSystemRenderSpace.Local; return this; }
        public Fx Bounce() { var q = s.collision; q.enabled = true; q.type = ParticleSystemCollisionType.World; q.mode = ParticleSystemCollisionMode.Collision3D; q.quality = ParticleSystemCollisionQuality.Medium; q.collidesWith = 1 << 20 | 1 << 15 | 1 << 18; q.bounce = .25f; q.dampen = .45f; q.lifetimeLoss = .1f; q.radiusScale = .4f; q.maxCollisionShapes = 32; return this; }
        public Fx Tail(Material mat, float life, float width, Color a, Color b) { var q = s.trails; q.enabled = true; q.lifetime = life; q.minVertexDistance = 1.2f; q.widthOverTrail = new ParticleSystem.MinMaxCurve(width, new AnimationCurve(new Keyframe(0, .5f), new Keyframe(.35f, 1), new Keyframe(1, .2f))); q.sizeAffectsWidth = false; q.inheritParticleColor = false; q.dieWithParticles = false; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(a, 0), new GradientColorKey(b, .4f), new GradientColorKey(b, 1) }, new[] { new GradientAlphaKey(a.a, 0), new GradientAlphaKey(b.a, .4f), new GradientAlphaKey(0, 1) }); q.colorOverTrail = g; r.trailMaterial = mat; return this; }
        public Fx Glowing(Color c, float range, float power) { var t = Child(s.transform, "Lamp", Vector3.zero, LFx); var l = t.gameObject.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = power; l.shadows = LightShadows.None; l.enabled = false; var q = s.lights; q.enabled = true; q.light = l; q.ratio = 1; q.maxLights = 1; q.useParticleColor = false; q.sizeAffectsRange = false; q.alphaAffectsIntensity = true; q.range = 1; q.intensity = 1; return this; }
    }
    static readonly float[] Bloom = { 0, .35f, .25f, .85f, 1, 1.25f }, Shrink = { 0, 1, .6f, .8f, 1, .15f }, Pop = { 0, .5f, .3f, 1, 1, .7f }, Wave = { 0, .08f, .35f, .62f, 1, 1 };

    static Transform Begin(out GameObject g) { g = new GameObject("Effect"); return g.transform; }
    static void Rocks(Transform t, string n, int count, Vector2 speed, Vector2 size, Color a, Color b, float ang, float rad, float life = 3) => new Fx(t, n, Rock, V(life * .7f, life), speed, size, a, b).Burst(count).Cone(ang, rad).G(1.5f).AnyFrame().Spin(260).Fade(.85f).Bounce();
    static void Sparks(Transform t, int count, Vector2 speed, Vector2 life, Vector2 size, Color a, Color b, float rad = 1.5f) => new Fx(t, "Sparks", Spark, life, speed, size, a, b).Burst(count).Ball(rad).G(1.6f).Drag(speed.x * .5f, .06f).Stretch(1.5f, .035f).Fade(.6f);
    static void Embers(Transform t, int count, float rad, Vector2 speed, float life, Color a, Color b, float size = .7f) => new Fx(t, "Embers", Halo, V(life * .5f, life), speed, V(size, size * 2.2f), a, b).Burst(count).Dome(rad).G(-.03f).Drag(4, .08f).Wobble(3.5f, .09f).Tint((0, W1), (.5f, W1), (.62f, C(1, 1, 1, .35f)), (.74f, W1), (1, C(1, 1, 1, 0)));
    static void Lamp(Transform t, Color c, float range, float power, float life) => new Fx(t, "Flash_Light", Halo, V(life, life), V(0, 0), V(.01f, .01f), W1, W1).Burst(1).Fade(.15f).Glowing(c, range, power);

}
