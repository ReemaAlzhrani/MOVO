#if UNITY_EDITOR
using System.Linq;
using System.Reflection;
using System.Text;
using Movo.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Movo.EditorTools
{
    // Menu: MOVO > Apply v3 (clean hands + performance)
    //  1. No ray / arrow from the hands (far casting off, line and reticle visuals off)
    //  2. Precise grab: small near-grab radius, so the hand only takes the apple it touches
    //  3. Hand menu panel hidden (kept active, like the tutorial)
    //  4. Performance for Quest 3: no real-time shadows, no depth occlusion / plane / bounding-box / mesh
    //     scanning, no post-processing or HDR, model textures capped at 1024, dev probes removed
    //  5. Wider spacing between apples, basket moved a bit to the right
    // Safe to run again.
    public static class MovoCleanupV3
    {
        private const float NearGrabRadius = 0.03f;   // metres
        private const float AppleSpacing = 0.15f;
        private const float BasketX = 0.28f;
        private const string ModelsFolder = "Assets/MOVO/Art/Models";

        [MenuItem("MOVO/Apply v3 (clean hands + performance)")]
        public static void Apply()
        {
            var log = new StringBuilder();

            // ---------- 1 + 2. Hands: no ray, precise near grab ----------
            int hands = 0, lines = 0, radii = 0;
            foreach (var nf in Object.FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                hands++;
                SetProp(nf, "enableFarCasting", false);

                foreach (var mb in nf.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    string type = mb.GetType().Name;
                    if (type.Contains("SphereInteractionCaster") && SetProp(mb, "castRadius", NearGrabRadius)) radii++;
                    if (type.Contains("CurveVisual") || type.Contains("LineVisual") || type.Contains("Reticle"))
                    { mb.enabled = false; EditorUtility.SetDirty(mb); lines++; }
                }
                foreach (var lr in nf.GetComponentsInChildren<LineRenderer>(true))
                { lr.enabled = false; EditorUtility.SetDirty(lr); lines++; }
                EditorUtility.SetDirty(nf);
            }
            log.AppendLine($"Hands: {hands} interactors, far ray off, {lines} ray visuals off, grab radius {NearGrabRadius * 100:0} cm on {radii}");

            // ---------- 3. Hand menu ----------
            var menu = FindDeepStartsWith("Hand Menu Setup");
            if (menu != null)
            {
                var hider = menu.GetComponent<HideCoachingVisuals>();
                if (hider == null) hider = menu.AddComponent<HideCoachingVisuals>();
                SetRef(hider, "coachingRoot", menu);
                log.AppendLine($"Hand menu: hidden ({menu.name} kept active)");
            }
            else log.AppendLine("Hand menu: not found");

            // ---------- 4. Performance ----------
            int lights = 0;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            { if (l.shadows != LightShadows.None) { l.shadows = LightShadows.None; EditorUtility.SetDirty(l); lights++; } }

            int managers = 0;
            string[] heavy = { "AROcclusionManager", "ARPlaneManager", "ARBoundingBoxManager", "ARMeshManager" };
            int probes = 0;
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string type = mb.GetType().Name;
                if (heavy.Contains(type) && mb.enabled) { mb.enabled = false; EditorUtility.SetDirty(mb); managers++; }
                if (type == "FingerCurlProbe") { Object.DestroyImmediate(mb); probes++; }
            }

            int cams = 0;
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                cam.allowHDR = false;
                foreach (var mb in cam.GetComponents<MonoBehaviour>())
                    if (mb.GetType().Name == "UniversalAdditionalCameraData") SetProp(mb, "renderPostProcessing", false);
                EditorUtility.SetDirty(cam);
                cams++;
            }

            int shadowRenderers = 0;
            foreach (var name in new[] { "Basket" })
            {
                var go = FindDeep(name);
                if (go == null) continue;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; shadowRenderers++; }
            }
            shadowRenderers += NoShadowsInPrefab("Assets/Prefabs/Apple.prefab");

            int textures = 0;
            if (AssetDatabase.IsValidFolder(ModelsFolder))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ModelsFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(path) is TextureImporter ti && ti.maxTextureSize > 1024)
                    {
                        ti.maxTextureSize = 1024;
                        ti.textureCompression = TextureImporterCompression.Compressed;
                        ti.SaveAndReimport();
                        textures++;
                    }
                }
            }
            log.AppendLine($"Performance: shadows off ({lights} lights, {shadowRenderers} renderers), " +
                           $"{managers} AR scanning managers off, HDR/post off on {cams} cameras, " +
                           $"{textures} textures capped at 1024, {probes} dev probes removed");

            // ---------- 5. Layout ----------
            var task = Object.FindFirstObjectByType<BringToTargetTask>();
            if (task != null) SetFloatField(task, "objectSpacing", AppleSpacing);
            var basket = FindDeep("Basket");
            if (basket != null)
            {
                var p = basket.transform.position;
                basket.transform.position = new Vector3(BasketX, p.y, p.z);
            }
            log.AppendLine($"Layout: apples {AppleSpacing * 100:0} cm apart, basket at x={BasketX}");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[MOVO] Apply v3\n" + log);
            EditorUtility.DisplayDialog("MOVO – v3", log + "\nSave the scene (Cmd+S).", "OK");
        }

        // ---------------- Helpers ----------------
        private static int NoShadowsInPrefab(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return 0;
            var root = PrefabUtility.LoadPrefabContents(path);
            int n = 0;
            try
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; n++; }
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            return n;
        }

        // Sets a public property by name (used where the API name may differ between XRI / URP versions)
        private static bool SetProp(Object target, string name, object value)
        {
            var prop = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (prop == null || !prop.CanWrite)
            {
                Debug.LogWarning($"[MOVO] {target.GetType().Name} has no property '{name}'");
                return false;
            }
            prop.SetValue(target, value);
            EditorUtility.SetDirty(target);
            return true;
        }

        private static void SetRef(Object component, string property, Object value)
        {
            var so = new SerializedObject(component);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogError($"[MOVO] '{property}' not found on {component.GetType().Name}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloatField(Object component, string property, float value)
        {
            var so = new SerializedObject(component);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogError($"[MOVO] '{property}' not found on {component.GetType().Name}"); return; }
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject FindDeep(string name)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t.gameObject;
            return null;
        }

        private static GameObject FindDeepStartsWith(string prefix)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith(prefix)) return t.gameObject;
            return null;
        }
    }
}
#endif
