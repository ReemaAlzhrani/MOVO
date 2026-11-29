#if UNITY_EDITOR
using Movo.Gameplay;
using Movo.Tracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.Gestures;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Movo.EditorTools
{
    // Menu: MOVO > Build Apple Picking Scene
    // Builds the Sprint 1 APPLE_PICKING scene and wires every reference.
    // Safe to run again: it replaces TableSurface, Basket, SpawnPoint and MovoTask.
    public static class MovoSceneBuilder
    {
        private const float TableHeight = 0.72f;   // metres from the floor; adjust to the real table
        private const string HandShapePath = "Assets/MOVO/HandShapes/WholeHandGrasp.asset";

        [MenuItem("MOVO/Build Apple Picking Scene")]
        public static void Build()
        {
           // The scene has left and right hand events: pick the right hand explicitly
            XRHandTrackingEvents handEvents = null;
            foreach (var events in Object.FindObjectsByType<XRHandTrackingEvents>(FindObjectsSortMode.None))
            {
                if (events.handedness == Handedness.Right)
                {
                    handEvents = events;
                    break;
                }
            }
            if (handEvents == null)
            {
                EditorUtility.DisplayDialog("MOVO", "No XR Hand Tracking Events found in the scene (RightHandEvents).", "OK");
                return;
            }

            var shape = AssetDatabase.LoadAssetAtPath<XRHandShape>(HandShapePath);
            if (shape == null)
            {
                EditorUtility.DisplayDialog("MOVO", "Hand Shape not found at " + HandShapePath, "OK");
                return;
            }

            // --- Assets ---
            EnsureFolder("Assets", "Materials");
            EnsureFolder("Assets", "Prefabs");
            var red = GetOrCreateMaterial("Assets/Materials/AppleRed.mat", new Color(0.85f, 0.1f, 0.1f));
            var brown = GetOrCreateMaterial("Assets/Materials/Basket.mat", new Color(0.55f, 0.35f, 0.15f));
            var gray = GetOrCreateMaterial("Assets/Materials/TableGuide.mat", new Color(0.6f, 0.6f, 0.6f));
            var applePrefab = BuildApplePrefab(red);

            // --- Remove old copies ---
            foreach (var n in new[] { "TableSurface", "Basket", "SpawnPoint", "MovoTask" })
            {
                var old = GameObject.Find(n);
                if (old != null) Object.DestroyImmediate(old);
            }

            // --- Virtual table surface (collider so apples don't fall to the floor) ---
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "TableSurface";
            table.transform.position = new Vector3(0f, TableHeight - 0.01f, 0.4f);
            table.transform.localScale = new Vector3(0.9f, 0.02f, 0.5f);
            table.GetComponent<Renderer>().sharedMaterial = gray;

            // --- Spawn point: 35 cm in front ---
            var spawn = new GameObject("SpawnPoint");
            spawn.transform.position = new Vector3(0f, TableHeight + 0.06f, 0.35f);

            // --- Basket: 25 x 25 cm, walls 12 cm, 25 cm to the right ---
            var basket = new GameObject("Basket");
            basket.transform.position = new Vector3(0.25f, TableHeight, 0.35f);
            const float w = 0.25f, h = 0.12f, t = 0.01f;
            Cube("Floor", basket.transform, new Vector3(0f, t / 2f, 0f), new Vector3(w, t, w), brown);
            Cube("WallLeft", basket.transform, new Vector3(-w / 2f, h / 2f, 0f), new Vector3(t, h, w), brown);
            Cube("WallRight", basket.transform, new Vector3(w / 2f, h / 2f, 0f), new Vector3(t, h, w), brown);
            Cube("WallFront", basket.transform, new Vector3(0f, h / 2f, -w / 2f), new Vector3(w, h, t), brown);
            Cube("WallBack", basket.transform, new Vector3(0f, h / 2f, w / 2f), new Vector3(w, h, t), brown);

            var zone = new GameObject("TargetZone");
            zone.transform.SetParent(basket.transform, false);
            zone.transform.localPosition = new Vector3(0f, h / 2f, 0f);
            var trigger = zone.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(w - 0.02f, h - 0.02f, w - 0.02f);
            var target = zone.AddComponent<BasketTarget>();

            // --- MovoTask with all scripts wired ---
            var taskGo = new GameObject("MovoTask");
            var verifier = taskGo.AddComponent<WholeHandGraspVerifier>();
            var task = taskGo.AddComponent<BringToTargetTask>();
            var runner = taskGo.AddComponent<PrototypeSessionRunner>();

            Set(verifier, "handTrackingEvents", handEvents);
            Set(verifier, "wholeHandShape", shape);

            Set(task, "objectPrefab", applePrefab.GetComponent<XRGrabInteractable>());
            Set(task, "spawnPoint", spawn.transform);
            Set(task, "target", target);
            Set(task, "verifierBehaviour", verifier);
            Set(runner, "task", task);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = taskGo;

            EditorUtility.DisplayDialog("MOVO", "Apple Picking scene built. Save the scene (Cmd+S).", "OK");
        }

        private static GameObject BuildApplePrefab(Material red)
        {
            var apple = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            apple.name = "Apple";
            apple.transform.localScale = Vector3.one * 0.08f;
            apple.GetComponent<Renderer>().sharedMaterial = red;

            var rb = apple.AddComponent<Rigidbody>();
            rb.mass = 0.15f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            apple.AddComponent<XRGrabInteractable>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(apple, "Assets/Prefabs/Apple.prefab");
            Object.DestroyImmediate(apple);
            return prefab;
        }

        private static void Cube(string name, Transform parent, Vector3 localPos, Vector3 scale, Material m)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = localPos;
            c.transform.localScale = scale;
            c.GetComponent<Renderer>().sharedMaterial = m;
        }

        private static Material GetOrCreateMaterial(string path, Color color)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            else m.color = color;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static void Set(Object component, string property, Object value)
        {
            var so = new SerializedObject(component);
            var p = so.FindProperty(property);
            if (p == null)
            {
                Debug.LogError($"[MOVO] Property '{property}' not found on {component.GetType().Name}");
                return;
            }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
