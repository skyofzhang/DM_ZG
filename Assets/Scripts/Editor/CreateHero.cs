using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 快速创建主角 Hero 对象（无对话框阻塞）
/// </summary>
public class CreateHero
{
    [MenuItem("CapybaraDuel/Create Hero (Quick)")]
    public static void Execute()
    {
        // 检查是否已有 Hero
        var existing = GameObject.Find("Hero");
        if (existing != null)
        {
            Debug.Log($"[CreateHero] Hero already exists at: {GetPath(existing.transform)}");
            // 确保有 HeroController
            EnsureHeroComponents(existing);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("[CreateHero] ✅ Hero components verified");
            return;
        }

        // 找 [Scene] 父节点
        var sceneRoot = GameObject.Find("[Scene]");

        // 尝试用 KpblUnit prefab 实例化
        GameObject heroGo = null;
        var kpblGuid = AssetDatabase.FindAssets("t:Prefab KpblUnit");
        if (kpblGuid.Length > 0)
        {
            var path = AssetDatabase.GUIDToAssetPath(kpblGuid[0]);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                heroGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                Debug.Log($"[CreateHero] Instantiated {path} as Hero");
            }
        }

        if (heroGo == null)
        {
            heroGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Debug.Log("[CreateHero] Created Capsule as Hero fallback");
        }

        heroGo.name = "Hero";
        if (sceneRoot != null)
            heroGo.transform.SetParent(sceneRoot.transform);
        heroGo.transform.localPosition = new Vector3(0, 1f, 0);

        EnsureHeroComponents(heroGo);

        // Wire CameraFollow → Hero
        var mainCam = Camera.main;
        if (mainCam != null)
        {
            var camFollow = mainCam.GetComponent<CameraFollow>();
            if (camFollow == null)
                camFollow = mainCam.gameObject.AddComponent<CameraFollow>();

            var so = new SerializedObject(camFollow);
            var tProp = so.FindProperty("target");
            if (tProp != null)
            {
                tProp.objectReferenceValue = heroGo.transform;
                so.ApplyModifiedProperties();
                Debug.Log("[CreateHero] ✅ CameraFollow.target = Hero");
            }
        }

        // Wire ObstacleManager → Hero
        var om = Object.FindObjectOfType<ObstacleManager>();
        if (om != null)
        {
            var omSO = new SerializedObject(om);
            // ObstacleManager.Initialize is called at runtime from GameManager
            // Just mark as dirty so it can find hero at runtime
        }

        Undo.RegisterCreatedObjectUndo(heroGo, "Create Hero");
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        Debug.Log("[CreateHero] ✅ Hero created and scene setup complete");
    }

    static void EnsureHeroComponents(GameObject heroGo)
    {
        // Rigidbody
        var rb = heroGo.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = heroGo.AddComponent<Rigidbody>();
            rb.useGravity = true;
            rb.drag = 1f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            Debug.Log("[CreateHero] Added Rigidbody");
        }

        // CapsuleCollider
        if (heroGo.GetComponent<CapsuleCollider>() == null)
        {
            var cap = heroGo.AddComponent<CapsuleCollider>();
            cap.height = 1.0f;
            cap.radius = 0.3f;
            cap.center = new Vector3(0, 0.5f, 0);
            Debug.Log("[CreateHero] Added CapsuleCollider");
        }

        // HeroController
        if (heroGo.GetComponent<HeroController>() == null)
        {
            heroGo.AddComponent<HeroController>();
            Debug.Log("[CreateHero] Added HeroController");
        }

        // groundLayer
        var hero = heroGo.GetComponent<HeroController>();
        if (hero != null)
        {
            var heroSO = new SerializedObject(hero);
            var glProp = heroSO.FindProperty("groundLayer");
            if (glProp != null && glProp.intValue == 0)
            {
                glProp.intValue = (1 << 0) | (1 << 8); // Default + Track
                heroSO.ApplyModifiedProperties();
            }
        }
    }

    static string GetPath(Transform t)
    {
        if (t.parent == null) return t.name;
        return GetPath(t.parent) + "/" + t.name;
    }
}
