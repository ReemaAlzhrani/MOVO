#if UNITY_EDITOR
using System.Linq;
using System.Text;
using Movo.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Movo.EditorTools
{
    // Menu: MOVO > Apply Apple Picking v2
    //  1. Hides the MR template tutorial without turning off passthrough
    //  2. Palmar grasp can grab the apple (not only pinch)
    //  3. Realistic apple and wicker basket (Poly Haven: food_apple_01, wicker_basket_01)
    //  4. Three apples resting on the table in a row, basket to the right, no overlap
    // Safe to run again.
    public static class MovoApplePickingV2
    {
        private const string ApplePrefabPath = "Assets/Prefabs/Apple.prefab";
        private const string AppleModel = "food_apple_01";
        private const string BasketModel = "wicker_basket_01";

        private const float AppleDiameter = 0.08f;
        private const float BasketWidth = 0.30f;
        private const float RowCenterX = -0.12f;
        private const float BasketX = 0.24f;
        private const float RowZ = 0.35f;
        private const float Spacing = 0.12f;

        [MenuItem("MOVO/Apply Apple Picking v2")]
        public static void Apply()
        {
            var log = new StringBuilder();

            // ---------- 1. Tutorial ----------
            var coaching = FindDeep("Coaching UI");
            if (coaching != null)
            {
                coaching.SetActive(true);   // must stay active, or passthrough turns off
                var hider = coaching.GetComponent<HideCoachingVisuals>();
                if (hider == null) hider = coaching.AddComponent<HideCoachingVisuals>();
                Set(hider, "coachingRoot", coaching);
                log.AppendLine("Tutorial: hidden (Coaching UI kept active)");
            }
            else log.AppendLine("Tutorial: 'Coaching UI' not found");

            // ---------- 2. Palmar grasp grabs ----------
            var handEvents = Object.FindObjectsByType<XRHandTrackingEvents>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                   .FirstOrDefault(e => e.handedness == Handedness.Right);
            var rightHand = Object.FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                  .FirstOrDefault(i => i.handedness == InteractorHandedness.Right
                                                    && PathOf(i.transform).Contains("Hand")
                                                    && !PathOf(i.transform).Contains("Controller"));
            if (handEvents != null && rightHand != null)
            {
                var grab = handEvents.GetComponent<PalmarGraspSelectInput>();
                if (grab == null) grab = handEvents.gameObject.AddComponent<PalmarGraspSelectInput>();
                Set(grab, "handTrackingEvents", handEvents);
                Set(grab, "interactor", rightHand);
                log.AppendLine($"Palmar grab: on {handEvents.name} -> {PathOf(rightHand.transform)}");
            }
            else log.AppendLine($"Palmar grab: NOT set (hand events: {handEvents != null}, right hand interactor: {rightHand != null})");

            // ---------- Table ----------
            float tableTop = 0.72f;
            var table = FindDeep("TableSurface");
            if (table != null)
            {
                tableTop = table.transform.position.y + table.transform.lossyScale.y / 2f;
                if (table.TryGetComponent(out MeshRenderer tr)) tr.enabled = false;   // real table is visible in MR
                log.AppendLine($"Table: top at {tableTop:0.00} m, virtual surface hidden");
            }

            // ---------- 3a. Apple ----------
            log.AppendLine(SetupApple());

            // ---------- 4. Layout ----------
            var spawn = FindDeep("SpawnPoint");
            if (spawn != null)
            {
                spawn.transform.SetPositionAndRotation(
                    new Vector3(RowCenterX, tableTop + AppleDiameter / 2f + 0.002f, RowZ), Quaternion.identity);
            }
            var task = Object.FindFirstObjectByType<BringToTargetTask>();
            if (task != null) SetFloat(task, "objectSpacing", Spacing);

            // ---------- 3b. Basket ----------
            var basket = FindDeep("Basket");
            if (basket != null)
            {
                basket.transform.SetPositionAndRotation(new Vector3(BasketX, tableTop, RowZ), Quaternion.identity);
                log.AppendLine(SetupBasket(basket));
            }
            else log.AppendLine("Basket: not found");

            log.AppendLine($"Layout: 3 apples centred at x={RowCenterX}, {Spacing * 100:0} cm apart; basket at x={BasketX}");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[MOVO] Apple Picking v2\n" + log);
            EditorUtility.DisplayDialog("MOVO – Apple Picking v2", log + "\nSave the scene (Cmd+S).", "OK");
        }

        // ---------------- Apple ----------------
        private static string SetupApple()
        {
            var model = FindModel(AppleModel);
            if (model == null) return $"Apple: model '{AppleModel}' not found in Assets (kept current look)";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ApplePrefabPath) == null) return "Apple: prefab not found";

            var mat = TexturedMaterial("Apple_Real", AppleModel, 0.55f);
            var root = PrefabUtility.LoadPrefabContents(ApplePrefabPath);
            try
            {
                RemoveChild(root.transform, "Visual");
                if (root.TryGetComponent(out MeshRenderer rr)) rr.enabled = false;   // keep SphereCollider for grabbing

                var visual = Object.Instantiate(model, root.transform);
                visual.name = "Visual";
                PrepareVisual(visual, mat);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;

                FitInto(visual.transform, AppleDiameter, root.transform.position, centreY: true);
                PrefabUtility.SaveAsPrefabAsset(root, ApplePrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return "Apple: realistic model applied (collider unchanged)";
        }

        // ---------------- Basket ----------------
        private static string SetupBasket(GameObject basket)
        {
            var model = FindModel(BasketModel);
            if (model == null) return $"Basket: model '{BasketModel}' not found in Assets (kept current look)";

            // Keep a rotation set by hand on the old Visual (some FBX files import lying on their side)
            Quaternion keepRotation = Quaternion.identity;
            var oldVisual = basket.transform.Find("Visual");
            if (oldVisual != null) keepRotation = oldVisual.localRotation;

            RemoveChild(basket.transform, "Visual");
            foreach (var r in basket.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;   // old cubes / slats

            var mat = TexturedMaterial("Basket_Real", BasketModel, 0.15f);
            var visual = Object.Instantiate(model, basket.transform);
            visual.name = "Visual";
            PrepareVisual(visual, mat);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = keepRotation;
            visual.transform.localScale = Vector3.one;

            // Width = BasketWidth, bottom on the table
            Bounds b = WorldBounds(visual);
            float width = Mathf.Max(b.size.x, b.size.z);
            if (width > 1e-5f) visual.transform.localScale *= BasketWidth / width;
            b = WorldBounds(visual);
            Vector3 p = basket.transform.position;
            visual.transform.position += new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
            b = WorldBounds(visual);

            // Fit the invisible physics walls and the TargetZone to the model
            float w = b.size.x * 0.85f, d = b.size.z * 0.85f;
            float h = Mathf.Clamp(b.size.y * 0.8f, 0.06f, 0.12f);
            const float t = 0.01f;
            Box(basket, "Floor",     new Vector3(0f, t / 2f, 0f),  new Vector3(w, t, d));
            Box(basket, "WallLeft",  new Vector3(-w / 2f, h / 2f, 0f), new Vector3(t, h, d));
            Box(basket, "WallRight", new Vector3( w / 2f, h / 2f, 0f), new Vector3(t, h, d));
            Box(basket, "WallFront", new Vector3(0f, h / 2f, -d / 2f), new Vector3(w, h, t));
            Box(basket, "WallBack",  new Vector3(0f, h / 2f,  d / 2f), new Vector3(w, h, t));

            var zone = basket.transform.Find("TargetZone");
            if (zone != null && zone.TryGetComponent(out BoxCollider bc))
            {
                zone.localPosition = new Vector3(0f, h / 2f, 0f);
                zone.localScale = Vector3.one;
                bc.center = Vector3.zero;
                bc.size = new Vector3(w - 0.02f, h - 0.01f, d - 0.02f);
            }
            return $"Basket: realistic model applied ({b.size.x * 100:0} x {b.size.z * 100:0} cm, {b.size.y * 100:0} cm high), walls and TargetZone fitted";
        }

        // ---------------- Helpers ----------------
        private static void PrepareVisual(GameObject visual, Material mat)
        {
            foreach (var c in visual.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        private static void FitInto(Transform visual, float size, Vector3 centre, bool centreY)
        {
            Bounds b = WorldBounds(visual.gameObject);
            float max = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (max > 1e-5f) visual.localScale *= size / max;
            b = WorldBounds(visual.gameObject);
            Vector3 offset = centre - b.center;
            if (!centreY) offset.y = 0f;
            visual.position += offset;
        }

        private static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static void Box(GameObject parent, string name, Vector3 localPos, Vector3 scale)
        {
            var t = parent.transform.Find(name);
            GameObject go;
            if (t == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(parent.transform, false);
            }
            else go = t.gameObject;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;
            if (go.TryGetComponent(out MeshRenderer r)) r.enabled = false;   // physics only
        }

        private static GameObject FindModel(string key)
        {
            var paths = AssetDatabase.FindAssets(key + " t:Model").Select(AssetDatabase.GUIDToAssetPath).ToList();
            string path = paths.FirstOrDefault(p => p.ToLower().EndsWith(".fbx")) ?? paths.FirstOrDefault();
            return path == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static Texture2D FindTexture(string key)
        {
            string guid = AssetDatabase.FindAssets(key + " t:Texture2D").FirstOrDefault();
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
        }

        private static Material TexturedMaterial(string name, string key, float smoothness)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
            string path = $"Assets/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }

            var diff = FindTexture(key + "_diff");
            if (diff != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", diff);
                m.mainTexture = diff;
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);

            var nor = FindTexture(key + "_nor_gl");
            if (nor != null)
            {
                string np = AssetDatabase.GetAssetPath(nor);
                if (AssetImporter.GetAtPath(np) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.SaveAndReimport();
                }
                if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject FindDeep(string name)
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t.gameObject;
            return null;
        }

        private static string PathOf(Transform t)
        {
            string p = t.name;
            while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }

        private static void RemoveChild(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        private static void Set(Object component, string property, Object value)
        {
            var so = new SerializedObject(component);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogError($"[MOVO] '{property}' not found on {component.GetType().Name}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object component, string property, float value)
        {
            var so = new SerializedObject(component);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogError($"[MOVO] '{property}' not found on {component.GetType().Name}"); return; }
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
