using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
/// close pictures of a foot: every distance version, with and without shadows
public static class MeshLook
{
    public static void Feet()
    {
        try
        {
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); string d = "../renders/feet"; Directory.CreateDirectory(d); foreach (var f in Directory.GetFiles(d)) File.Delete(f);
            var su = new GameObject("Sun").AddComponent<Light>(); su.type = LightType.Directional; su.transform.rotation = Quaternion.Euler(48, 35, 0); su.intensity = .8f; su.shadows = LightShadows.Soft; su.shadowBias = .05f; su.shadowNormalBias = .4f; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.45f, .48f, .55f); QualitySettings.shadowDistance = 120; QualitySettings.shadowResolution = ShadowResolution.High; QualitySettings.shadowCascades = 4;
            var fi = new GameObject("Fill").AddComponent<Light>(); fi.type = LightType.Directional; fi.transform.rotation = Quaternion.Euler(20, 215, 0); fi.intensity = .9f; fi.shadows = LightShadows.None; var gr = GameObject.CreatePrimitive(PrimitiveType.Cube); gr.transform.localScale = new Vector3(80, 1, 80); gr.transform.position = Vector3.down * .5f;
            var g = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tripod/Art/WarTripod.fbx")); g.transform.rotation = Quaternion.Euler(0, 180, 0); foreach (var l in g.GetComponentsInChildren<LODGroup>(true)) Object.DestroyImmediate(l); var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Tripod/Art/Mat/Top.mat"); if (mat == null) mat = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Tripod/Art/Mat" }).Select(q => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(q))).First(q => q.shader.name.StartsWith("Standard")); Debug.Log("[Tripod] material " + mat.name + " " + mat.shader.name);
            var foot = g.GetComponentsInChildren<Transform>(true).First(t => t.name == "foot_R").position; var rs = g.GetComponentsInChildren<SkinnedMeshRenderer>(true); foreach (var r in rs) r.sharedMaterials = r.sharedMaterials.Select(_ => mat).ToArray();
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.nearClipPlane = .075f; cam.farClipPlane = 2000; cam.fieldOfView = 45; var rt = new RenderTexture(600, 600, 24) { antiAliasing = 1 }; cam.targetTexture = rt; cam.backgroundColor = new Color(.7f, .6f, .45f); cam.clearFlags = CameraClearFlags.SolidColor; Vector3 o = new Vector3(Mathf.Sign(foot.x), 0, Mathf.Sign(foot.z));
            foreach (var k in new[] { 0, 1, 2 }) foreach (var (n, p, at, sh) in new[] { ("top", foot + new Vector3(-3 * o.x, 5.5f, -4.5f), foot + Vector3.down * 1.5f, true), ("topns", foot + new Vector3(-3 * o.x, 5.5f, -4.5f), foot + Vector3.down * 1.5f, false), ("side", foot + new Vector3(-5 * o.x, 1, -9), foot + Vector3.down * 1, true), ("leg", new Vector3(24, 30, -48), new Vector3(0, 20, 0), true) })
            { foreach (var r in rs) r.gameObject.SetActive(r.name.EndsWith(k.ToString())); su.shadows = sh ? LightShadows.Soft : LightShadows.None; cam.transform.position = p; cam.transform.LookAt(at); cam.Render(); RenderTexture.active = rt; var t = new Texture2D(600, 600, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 600, 600), 0, 0); t.Apply(); File.WriteAllBytes($"{d}/{k}_{n}.jpg", t.EncodeToJPG(92)); }
            Debug.Log("[Tripod] FEET done " + foot); EditorApplication.Exit(0);
        }
        catch (System.Exception e) { Debug.LogError("[Tripod] " + e); EditorApplication.Exit(1); }
    }
}
