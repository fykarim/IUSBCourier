// Editor script that builds the project content: URP settings, materials, robot
// animations, prefabs, the MainMenu and Campus scenes and the build settings.
// It runs once when the project is first opened (menu: IUSB Courier > Rebuild Scenes and Prefabs).

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class IUSBCourierSetup
{
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const string CampusScenePath = "Assets/Scenes/Campus.unity";
    const string PrefabDir = "Assets/Prefabs";
    const string MaterialDir = "Assets/Materials";
    const string AnimationDir = "Assets/Animations";
    const string SettingsDir = "Assets/Settings";
    const string AudioDir = "Assets/Audio";
    const string TitleFontPath = "Assets/Fonts/TitanOne-Regular.ttf";
    const string BodyFontPath = "Assets/Fonts/Fredoka-SemiBold.ttf";
    const string AnimatorPath = "Assets/Animations/RobotAnimator.controller";
    const string UrpParticleMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";
    const string FirstTryKey = "IUSBCourierSetup.FirstTry";
    const string LogPrefix = "[IUSB Courier] ";

    // height of the robot's "Body" object; the animation clips move it around this value
    const float BodyBaseY = 0.45f;

    static Font titleFont;
    static Font bodyFont;
    static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

    // UI colors
    static readonly Color PanelColor = new Color(0.06f, 0.09f, 0.16f, 0.82f);
    static readonly Color PanelSolid = new Color(0.08f, 0.11f, 0.19f, 0.96f);
    static readonly Color TextMain = new Color(0.96f, 0.97f, 1f);
    static readonly Color TextDim = new Color(0.72f, 0.78f, 0.88f);
    static readonly Color Orange = new Color(1f, 0.58f, 0.15f);
    static readonly Color ButtonGreen = new Color(0.20f, 0.68f, 0.38f);
    static readonly Color ButtonGray = new Color(0.32f, 0.36f, 0.45f);

    static IUSBCourierSetup()
    {
        EditorApplication.delayCall += AutoRun;
    }

    // Runs once, when the project is opened and the scenes are missing.
    static void AutoRun()
    {
        if (File.Exists(MenuScenePath) && File.Exists(CampusScenePath))
            return;
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoRun;     // try again when importing is done
            return;
        }
        if (!AssetsReady())
        {
            // fonts or sounds are not imported yet: wait (at most 5 minutes)
            float now = (float)EditorApplication.timeSinceStartup;
            float first = SessionState.GetFloat(FirstTryKey, -1f);
            if (first < 0f)
            {
                first = now;
                SessionState.SetFloat(FirstTryKey, first);
            }
            if (now - first < 300f)
                EditorApplication.delayCall += AutoRun;
            else
                Debug.LogError(LogPrefix + "Fonts or sounds were not imported. Use the menu IUSB Courier > Rebuild Scenes and Prefabs.");
            return;
        }
        Debug.Log(LogPrefix + "First start: building scenes, prefabs and settings...");
        BuildAll();
    }

    static bool AssetsReady()
    {
        return AssetDatabase.LoadAssetAtPath<Font>(BodyFontPath) != null &&
               AssetDatabase.LoadAssetAtPath<Font>(TitleFontPath) != null &&
               AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/deliver.wav") != null;
    }

    [MenuItem("IUSB Courier/Rebuild Scenes and Prefabs")]
    static void RebuildFromMenu()
    {
        if (!EditorUtility.DisplayDialog("IUSB Courier",
                "This rebuilds the MainMenu and Campus scenes, the prefabs and the materials.\n" +
                "Changes you made to these by hand will be lost.", "Rebuild", "Cancel"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        BuildAll();
    }

    [MenuItem("IUSB Courier/Check Scenes for Missing References")]
    static void CheckFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        int problems = CheckScenes();
        EditorUtility.DisplayDialog("IUSB Courier",
            problems == 0 ? "No problems found." : problems + " problem(s) found. See the Console.", "OK");
    }

    // For command-line checks:
    // Unity -batchmode -projectPath <path> -executeMethod IUSBCourierSetup.BatchBuildAndCheck -logFile <file>
    public static void BatchBuildAndCheck()
    {
        int problems;
        try
        {
            bool built = BuildAll();
            problems = built ? CheckScenes() : 1;
            AssetDatabase.SaveAssets();
        }
        catch (Exception e)
        {
            Debug.LogError(LogPrefix + "Batch check failed: " + e);
            problems = 1;
        }
        Debug.Log(LogPrefix + "Batch check finished with " + problems + " problem(s).");
        EditorApplication.Exit(problems == 0 ? 0 : 1);
    }

    public static bool BuildAll()
    {
        try
        {
            materials.Clear();
            EnsureFolders();
            ConfigurePlayerSettings();
            EnsureRenderPipeline();

            titleFont = AssetDatabase.LoadAssetAtPath<Font>(TitleFontPath);
            bodyFont = AssetDatabase.LoadAssetAtPath<Font>(BodyFontPath);
            if (bodyFont == null || titleFont == null)
                throw new Exception("Fonts not found in Assets/Fonts.");

            AnimatorController robotAnimator = MakeRobotAnimator();
            PhysicsMaterial noFriction = MakeNoFrictionMaterial();

            // prefabs are built in an empty scene
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Prefabs prefabs = MakePrefabs(robotAnimator, noFriction);

            BuildCampusScene(prefabs, robotAnimator, noFriction);
            BuildMenuScene(robotAnimator);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(CampusScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(MenuScenePath);
            Debug.Log(LogPrefix + "Setup finished. Open the MainMenu scene and press Play.");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError(LogPrefix + "Setup failed: " + e);
            return false;
        }
    }

    // ----- Project settings -----

    static void EnsureFolders()
    {
        foreach (string folder in new[] { "Assets/Scenes", PrefabDir, MaterialDir, AnimationDir, SettingsDir })
        {
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets", folder.Substring("Assets/".Length));
        }
    }

    static void ConfigurePlayerSettings()
    {
        PlayerSettings.companyName = "FA26 3D Games Programming";
        PlayerSettings.productName = "IUSB Courier";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        if (PlayerSettings.colorSpace != ColorSpace.Linear)
            PlayerSettings.colorSpace = ColorSpace.Linear;

        // The scripts use the Input System package ("Input System Package (New)")
        Object playerSettings = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
        if (playerSettings != null)
        {
            SerializedObject so = new SerializedObject(playerSettings);
            SerializedProperty handler = so.FindProperty("activeInputHandler");
            if (handler != null && handler.intValue == 0)
            {
                handler.intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.LogWarning(LogPrefix + "Active Input Handling was set to 'Input System Package (New)'. " +
                                 "Restart Unity if it asks you to.");
            }
        }
    }

    // Creates and assigns a URP asset if the project has none.
    static void EnsureRenderPipeline()
    {
        if (GraphicsSettings.defaultRenderPipeline != null)
            return;
        try
        {
            UniversalRendererData rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            rendererData.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            // Forward+ has no per-object light limit, so all lamp posts can light the ground
            rendererData.renderingMode = UnityEngine.Rendering.Universal.RenderingMode.ForwardPlus;
            AssetDatabase.CreateAsset(rendererData, SettingsDir + "/IUSBCourier_URP_Renderer.asset");

            UniversalRenderPipelineAsset urp = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(urp, SettingsDir + "/IUSBCourier_URP.asset");
            AssetDatabase.SaveAssets();

            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);
            Debug.Log(LogPrefix + "Created and assigned the URP asset (" + SettingsDir + "/IUSBCourier_URP.asset).");
        }
        catch (Exception e)
        {
            Debug.LogWarning(LogPrefix + "Could not create a URP asset, the built-in render pipeline is used: " + e.Message);
        }
    }

    // ----- Materials -----

    static bool UsingURP()
    {
        return GraphicsSettings.defaultRenderPipeline != null;
    }

    static Shader FindShader(bool unlit)
    {
        Shader shader = null;
        if (UsingURP())
            shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find(unlit ? "Unlit/Color" : "Standard");
        return shader;
    }

    // Returns the material with this name, creating it the first time.
    static Material Mat(string name, Color color, float smoothness = 0.2f, bool unlit = false)
    {
        Material mat;
        if (materials.TryGetValue(name, out mat))
            return mat;

        string path = MaterialDir + "/" + name + ".mat";
        Shader shader = FindShader(unlit);
        mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }
        mat.color = color;
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(mat);
        materials[name] = mat;
        return mat;
    }

    static Material Emissive(string name, Color color, Color emission)
    {
        Material mat = Mat(name, color, 0.5f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    // URP: switch the surface type to Transparent (alpha blend) and let URP set the keywords
    static Material Transparent(string name, Color color, bool unlit)
    {
        Material mat = Mat(name, color, 0.6f, unlit);
        if (!UsingURP() || !mat.HasProperty("_Surface"))
            return mat;
        try
        {
            mat.SetFloat("_Surface", 1f);   // Transparent
            mat.SetFloat("_Blend", 0f);     // Alpha
            BaseShaderGUI.SetMaterialKeywords(mat);
            EditorUtility.SetDirty(mat);
        }
        catch (Exception e)
        {
            Debug.LogWarning(LogPrefix + "Could not make " + name + " transparent: " + e.Message);
        }
        return mat;
    }

    static Material ParticleMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(UrpParticleMaterialPath);
        if (mat != null)
            return mat;
        // fallback: make our own particle material
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null)
            return Mat("ParticleFallback", Color.white, 0f, true);
        string path = MaterialDir + "/ParticleFallback.mat";
        mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    static PhysicsMaterial MakeNoFrictionMaterial()
    {
        string path = MaterialDir + "/NoFriction.asset";
        PhysicsMaterial pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if (pm == null)
        {
            pm = new PhysicsMaterial("NoFriction");
            AssetDatabase.CreateAsset(pm, path);
        }
        pm.dynamicFriction = 0f;
        pm.staticFriction = 0f;
        pm.bounciness = 0f;
        pm.frictionCombine = PhysicsMaterialCombine.Minimum;
        pm.bounceCombine = PhysicsMaterialCombine.Minimum;
        EditorUtility.SetDirty(pm);
        return pm;
    }

    // ----- Robot animation: Idle, Drive and Celebrate clips + animator controller -----

    static AnimatorController MakeRobotAnimator()
    {
        float b = BodyBaseY;

        // Idle: the body bobs up and down slowly
        AnimationClip idle = MakeClip("Robot_Idle", true,
            Curve(0f, b, 1f, b + 0.03f, 2f, b), Flat(2f, 0f), Flat(2f, 0f));

        // Drive: faster bob and the body leans forward a little
        AnimationClip drive = MakeClip("Robot_Drive", true,
            Curve(0f, b, 0.25f, b + 0.035f, 0.5f, b), Flat(0.5f, 5f), Flat(0.5f, 0f));

        // Celebrate: a hop with a full turn after each delivery
        AnimationClip celebrate = MakeClip("Robot_Celebrate", false,
            Curve(0f, b, 0.3f, b + 0.45f, 0.7f, b), Flat(0.7f, 0f), AnimationCurve.Linear(0f, 0f, 0.7f, 360f));

        AssetDatabase.DeleteAsset(AnimatorPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);
        controller.AddParameter("isDriving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("celebrate", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle", new Vector3(300f, 0f, 0f));
        idleState.motion = idle;
        AnimatorState driveState = sm.AddState("Drive", new Vector3(300f, 120f, 0f));
        driveState.motion = drive;
        AnimatorState celebrateState = sm.AddState("Celebrate", new Vector3(560f, 60f, 0f));
        celebrateState.motion = celebrate;
        sm.defaultState = idleState;

        AnimatorStateTransition toDrive = idleState.AddTransition(driveState);
        toDrive.AddCondition(AnimatorConditionMode.If, 0f, "isDriving");
        toDrive.hasExitTime = false;
        toDrive.duration = 0.15f;

        AnimatorStateTransition toIdle = driveState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isDriving");
        toIdle.hasExitTime = false;
        toIdle.duration = 0.15f;

        AnimatorStateTransition toCelebrate = sm.AddAnyStateTransition(celebrateState);
        toCelebrate.AddCondition(AnimatorConditionMode.If, 0f, "celebrate");
        toCelebrate.hasExitTime = false;
        toCelebrate.duration = 0.05f;
        toCelebrate.canTransitionToSelf = false;

        AnimatorStateTransition backToIdle = celebrateState.AddTransition(idleState);
        backToIdle.hasExitTime = true;
        backToIdle.exitTime = 1f;
        backToIdle.duration = 0.1f;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    // A clip that moves and rotates the "Body" child of the robot.
    static AnimationClip MakeClip(string name, bool loop, AnimationCurve bodyY, AnimationCurve leanX, AnimationCurve turnY)
    {
        string path = AnimationDir + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(path);

        AnimationClip clip = new AnimationClip();
        clip.name = name;
        clip.frameRate = 30f;
        float length = bodyY.keys[bodyY.length - 1].time;
        SetBodyCurve(clip, "m_LocalPosition.x", Flat(length, 0f));
        SetBodyCurve(clip, "m_LocalPosition.y", bodyY);
        SetBodyCurve(clip, "m_LocalPosition.z", Flat(length, 0f));
        SetBodyCurve(clip, "localEulerAnglesRaw.x", leanX);
        SetBodyCurve(clip, "localEulerAnglesRaw.y", turnY);
        SetBodyCurve(clip, "localEulerAnglesRaw.z", Flat(length, 0f));

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static void SetBodyCurve(AnimationClip clip, string property, AnimationCurve curve)
    {
        EditorCurveBinding binding = EditorCurveBinding.FloatCurve("Body", typeof(Transform), property);
        AnimationUtility.SetEditorCurve(clip, binding, curve);
    }

    static AnimationCurve Curve(float t0, float v0, float t1, float v1, float t2, float v2)
    {
        return new AnimationCurve(new Keyframe(t0, v0), new Keyframe(t1, v1), new Keyframe(t2, v2));
    }

    static AnimationCurve Flat(float length, float value)
    {
        return new AnimationCurve(new Keyframe(0f, value), new Keyframe(length, value));
    }

    // ----- Small helpers for building objects out of primitives -----

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
                           Vector3 localScale, Material material, bool keepCollider = false, float yRot = 0f,
                           Vector3? localEuler = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localEulerAngles = localEuler ?? new Vector3(0f, yRot, 0f);
        go.transform.localScale = localScale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider)
            Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Transform Empty(string name, Transform parent, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go.transform;
    }

    static void NoShadows(GameObject go)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
            SetLayer(child.gameObject, layer);
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        string path = PrefabDir + "/" + name + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject Spawn(GameObject prefab, Transform parent, Vector3 position, float yRot = 0f)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        Record(go.transform);
        return go;
    }

    // changes made by script to a prefab instance must be recorded, or they are lost
    static void Record(Object obj)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(obj))
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        EditorUtility.SetDirty(obj);
    }

    static AudioClip Sound(string fileName)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/" + fileName);
        if (clip == null)
            Debug.LogWarning(LogPrefix + "Sound not found: " + fileName);
        return clip;
    }

    // ----- Prefabs -----

    class Prefabs
    {
        public GameObject robot, standardPackage, fragilePackage, pad, cart, sprinkler;
        public GameObject coffee, clock, tree, bench, lamp;
    }

    static Prefabs MakePrefabs(AnimatorController animator, PhysicsMaterial noFriction)
    {
        Prefabs p = new Prefabs();
        p.robot = SavePrefab(BuildRobot(animator, noFriction, true), "Robot");
        p.standardPackage = SavePrefab(BuildPackage("Package_Standard", false), "Package_Standard");
        p.fragilePackage = SavePrefab(BuildPackage("Package_Fragile", true), "Package_Fragile");
        p.pad = SavePrefab(BuildPad(), "DeliveryPad");
        p.cart = SavePrefab(BuildCart(), "MaintenanceCart");
        p.sprinkler = SavePrefab(BuildSprinkler(), "Sprinkler");
        p.coffee = SavePrefab(BuildCoffee(), "PowerUp_Coffee");
        p.clock = SavePrefab(BuildClock(), "PowerUp_Clock");
        p.tree = SavePrefab(BuildTree(), "Tree");
        p.bench = SavePrefab(BuildBench(), "Bench");
        p.lamp = SavePrefab(BuildLamp(), "LampPost");
        return p;
    }

    // The robot model. With physics = false it is only the model (main menu).
    static GameObject BuildRobot(AnimatorController animator, PhysicsMaterial noFriction, bool withPhysics)
    {
        Material white = Mat("RobotWhite", new Color(0.93f, 0.94f, 0.96f), 0.5f);
        Material orange = Mat("RobotOrange", Orange, 0.4f);
        Material dark = Mat("RobotDark", new Color(0.13f, 0.14f, 0.17f), 0.3f);
        Material eye = Emissive("RobotEye", new Color(0.3f, 0.9f, 1f), new Color(0.2f, 0.8f, 1f) * 1.5f);

        GameObject root = new GameObject("Robot");
        Transform chassis = Empty("Chassis", root.transform, Vector3.zero);
        Part(PrimitiveType.Cube, "BasePlate", chassis, new Vector3(0f, 0.3f, 0f), new Vector3(0.85f, 0.12f, 1.15f), dark);

        List<Transform> wheels = new List<Transform>();
        float[] wheelZ = { 0.42f, 0f, -0.42f };
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (float z in wheelZ)
            {
                // the wheel pivot turns around its X axis; the tire is a cylinder lying on its side
                Transform pivot = Empty("Wheel", chassis, new Vector3(0.5f * side, 0.22f, z));
                Part(PrimitiveType.Cylinder, "Tire", pivot, Vector3.zero, new Vector3(0.44f, 0.07f, 0.44f), dark,
                     false, 0f, new Vector3(0f, 0f, 90f));
                Part(PrimitiveType.Cube, "Hubcap", pivot, new Vector3(0.075f * side, 0f, 0f),
                     new Vector3(0.01f, 0.34f, 0.08f), orange);
                wheels.Add(pivot);
            }
        }

        Transform body = Empty("Body", root.transform, new Vector3(0f, BodyBaseY, 0f));
        Part(PrimitiveType.Cube, "Shell", body, new Vector3(0f, 0.2f, 0f), new Vector3(0.9f, 0.45f, 1.2f), white);
        Part(PrimitiveType.Cube, "Stripe", body, new Vector3(0f, 0.05f, 0f), new Vector3(0.92f, 0.08f, 1.22f), orange);
        Part(PrimitiveType.Cube, "Lid", body, new Vector3(0f, 0.44f, -0.05f), new Vector3(0.8f, 0.05f, 1f), orange);
        Part(PrimitiveType.Cube, "Face", body, new Vector3(0f, 0.24f, 0.6f), new Vector3(0.62f, 0.26f, 0.04f), dark);
        Part(PrimitiveType.Sphere, "EyeLeft", body, new Vector3(-0.14f, 0.25f, 0.62f), new Vector3(0.11f, 0.11f, 0.05f), eye);
        Part(PrimitiveType.Sphere, "EyeRight", body, new Vector3(0.14f, 0.25f, 0.62f), new Vector3(0.11f, 0.11f, 0.05f), eye);
        Part(PrimitiveType.Cylinder, "Antenna", body, new Vector3(0.3f, 0.75f, -0.45f), new Vector3(0.035f, 0.3f, 0.035f), dark);
        Part(PrimitiveType.Cube, "Flag", body, new Vector3(0.3f, 0.95f, -0.33f), new Vector3(0.02f, 0.16f, 0.22f), orange);
        Transform carryPoint = Empty("CarryPoint", body, new Vector3(0f, 0.47f, -0.05f));

        Animator anim = root.AddComponent<Animator>();
        anim.runtimeAnimatorController = animator;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (!withPhysics)
            return root;

        root.tag = "Player";
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.linearDamping = 0f;
        rb.angularDamping = 0.05f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.47f, 0f);
        box.size = new Vector3(1.1f, 0.94f, 1.3f);
        box.sharedMaterial = noFriction;

        RobotController controller = root.AddComponent<RobotController>();
        controller.carryPoint = carryPoint;
        controller.wheels = wheels.ToArray();
        controller.flashRenderers = body.GetComponentsInChildren<Renderer>();
        controller.crashSound = Sound("crash.wav");
        controller.bumpSound = Sound("bump.wav");

        // the camera's wall check ignores this layer
        SetLayer(root, 2);  // "Ignore Raycast"
        return root;
    }

    static GameObject BuildPackage(string name, bool fragile)
    {
        Material cardboard = Mat("Cardboard", new Color(0.74f, 0.55f, 0.34f), 0.1f);
        Material tape = fragile ? Mat("FragileTape", new Color(0.88f, 0.16f, 0.14f), 0.3f)
                                : Mat("PackingTape", new Color(0.88f, 0.78f, 0.58f), 0.3f);

        GameObject root = new GameObject(name);
        Part(PrimitiveType.Cube, "Box", root.transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.4f, 0.5f), cardboard);
        Part(PrimitiveType.Cube, "TapeA", root.transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.51f, 0.41f, 0.1f), tape);
        Part(PrimitiveType.Cube, "TapeB", root.transform, new Vector3(0f, 0.2f, 0f), new Vector3(0.1f, 0.41f, 0.51f), tape);

        Package package = root.AddComponent<Package>();
        package.type = fragile ? Package.PackageType.Fragile : Package.PackageType.Standard;
        package.points = fragile ? 25 : 10;
        return root;
    }

    static GameObject BuildPad()
    {
        Material baseMat = Mat("PadBase", new Color(0.25f, 0.27f, 0.32f), 0.3f);
        Material ringMat = Mat("PadRing", DeliveryPad.IdleColor, 0f, true);
        Material beamMat = Transparent("PadBeam", new Color(1f, 1f, 1f, 0.35f), true);

        GameObject root = new GameObject("DeliveryPad");
        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1f, 0f);
        trigger.size = new Vector3(3.2f, 2f, 3.2f);

        Part(PrimitiveType.Cylinder, "Base", root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(3.2f, 0.02f, 3.2f), baseMat);
        GameObject ring = Part(PrimitiveType.Cylinder, "Ring", root.transform, new Vector3(0f, 0.045f, 0f),
                               new Vector3(2.6f, 0.005f, 2.6f), ringMat);
        GameObject beam = Part(PrimitiveType.Cylinder, "Beam", root.transform, new Vector3(0f, 6f, 0f),
                               new Vector3(0.6f, 6f, 0.6f), beamMat);
        NoShadows(ring);
        NoShadows(beam);
        Transform spot = Empty("PackageSpot", root.transform, new Vector3(0f, 0.1f, 0f));

        DeliveryPad pad = root.AddComponent<DeliveryPad>();
        pad.ring = ring.GetComponent<Renderer>();
        pad.beam = beam;
        pad.packageSpot = spot;
        return root;
    }

    static GameObject BuildCart()
    {
        Material green = Mat("CartGreen", new Color(0.22f, 0.55f, 0.34f), 0.4f);
        Material white = Mat("CartWhite", new Color(0.9f, 0.9f, 0.88f), 0.3f);
        Material dark = Mat("RobotDark", new Color(0.13f, 0.14f, 0.17f), 0.3f);
        Material crate = Mat("Crate", new Color(0.62f, 0.45f, 0.26f), 0.1f);
        Material lightMat = Mat("WarningLight", new Color(1f, 0.55f, 0.05f), 0f, true);

        GameObject root = new GameObject("MaintenanceCart");
        Part(PrimitiveType.Cube, "Body", root.transform, new Vector3(0f, 0.6f, 0.1f), new Vector3(1.4f, 0.6f, 2.2f), green);
        Part(PrimitiveType.Cube, "Seat", root.transform, new Vector3(0f, 1.0f, 0.3f), new Vector3(1.2f, 0.2f, 0.6f), dark);
        Part(PrimitiveType.Cube, "Bumper", root.transform, new Vector3(0f, 0.45f, 1.22f), new Vector3(1.45f, 0.2f, 0.1f), dark);
        Part(PrimitiveType.Cube, "Roof", root.transform, new Vector3(0f, 1.75f, 0.2f), new Vector3(1.5f, 0.08f, 1.4f), white);
        foreach (Vector3 post in new[] { new Vector3(-0.65f, 1.35f, 0.8f), new Vector3(0.65f, 1.35f, 0.8f),
                                         new Vector3(-0.65f, 1.35f, -0.4f), new Vector3(0.65f, 1.35f, -0.4f) })
            Part(PrimitiveType.Cube, "Post", root.transform, post, new Vector3(0.06f, 0.8f, 0.06f), white);
        Part(PrimitiveType.Cube, "CrateA", root.transform, new Vector3(-0.3f, 1.1f, -0.65f), new Vector3(0.45f, 0.4f, 0.45f), crate);
        Part(PrimitiveType.Cube, "CrateB", root.transform, new Vector3(0.3f, 1.05f, -0.7f), new Vector3(0.4f, 0.3f, 0.4f), crate);
        GameObject warning = Part(PrimitiveType.Sphere, "WarningLight", root.transform, new Vector3(0f, 1.9f, 0.2f),
                                  new Vector3(0.22f, 0.22f, 0.22f), lightMat);

        List<Transform> wheels = new List<Transform>();
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (float z in new[] { 0.75f, -0.6f })
            {
                Transform pivot = Empty("Wheel", root.transform, new Vector3(0.72f * side, 0.25f, z));
                Part(PrimitiveType.Cylinder, "Tire", pivot, Vector3.zero, new Vector3(0.5f, 0.08f, 0.5f), dark,
                     false, 0f, new Vector3(0f, 0f, 90f));
                Part(PrimitiveType.Cube, "Hubcap", pivot, new Vector3(0.085f * side, 0f, 0f),
                     new Vector3(0.01f, 0.38f, 0.08f), white);
                wheels.Add(pivot);
            }
        }

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.95f, 0.1f);
        box.size = new Vector3(1.6f, 1.8f, 2.4f);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        PatrolCart cart = root.AddComponent<PatrolCart>();
        cart.wheels = wheels.ToArray();
        cart.warningLight = warning.GetComponent<Renderer>();
        return root;
    }

    static GameObject BuildSprinkler()
    {
        Material metal = Mat("Metal", new Color(0.55f, 0.58f, 0.62f), 0.6f);
        Material wet = Transparent("WetZone", new Color(0.35f, 0.6f, 1f, 0.3f), false);

        GameObject root = new GameObject("Sprinkler");
        SphereCollider zone = root.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.center = new Vector3(0f, 0.5f, 0f);
        zone.radius = 3.2f;

        Part(PrimitiveType.Cylinder, "Base", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.35f, 0.1f, 0.35f), metal);
        Transform head = Empty("Head", root.transform, new Vector3(0f, 0.3f, 0f));
        Part(PrimitiveType.Cylinder, "Pipe", head, Vector3.zero, new Vector3(0.08f, 0.1f, 0.08f), metal);
        Part(PrimitiveType.Cube, "Nozzle", head, new Vector3(0.12f, 0.08f, 0f), new Vector3(0.25f, 0.06f, 0.06f), metal);
        GameObject wetZone = Part(PrimitiveType.Cylinder, "WetZone", root.transform, new Vector3(0f, 0.035f, 0f),
                                  new Vector3(6.4f, 0.0075f, 6.4f), wet);
        NoShadows(wetZone);

        // water spray: a cone of particles pointing up, pulled down by gravity
        GameObject waterObject = new GameObject("Water");
        waterObject.transform.SetParent(head, false);
        waterObject.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        waterObject.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
        ParticleSystem water = waterObject.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = water.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = 1.1f;
        main.startSpeed = 5.5f;
        main.startSize = 0.14f;
        main.gravityModifier = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 500;
        main.startColor = new Color(0.6f, 0.85f, 1f, 0.85f);
        ParticleSystem.EmissionModule emission = water.emission;
        emission.rateOverTime = 120f;
        ParticleSystem.ShapeModule shape = water.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 40f;
        shape.radius = 0.05f;
        waterObject.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMaterial();

        Sprinkler sprinkler = root.AddComponent<Sprinkler>();
        sprinkler.water = water;
        sprinkler.wetZone = wetZone;
        sprinkler.head = head;
        return root;
    }

    static GameObject BuildCoffee()
    {
        Material white = Mat("CupWhite", new Color(0.96f, 0.95f, 0.92f), 0.4f);
        Material sleeve = Mat("RobotOrange", Orange, 0.4f);
        Material lid = Mat("CoffeeBrown", new Color(0.35f, 0.2f, 0.1f), 0.5f);

        GameObject root = new GameObject("PowerUp_Coffee");
        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.9f, 0f);
        trigger.radius = 0.9f;

        Transform visual = Empty("Visual", root.transform, new Vector3(0f, 0.9f, 0f));
        Part(PrimitiveType.Cylinder, "Cup", visual, Vector3.zero, new Vector3(0.45f, 0.3f, 0.45f), white);
        Part(PrimitiveType.Cylinder, "Sleeve", visual, Vector3.zero, new Vector3(0.47f, 0.12f, 0.47f), sleeve);
        Part(PrimitiveType.Cylinder, "Lid", visual, new Vector3(0f, 0.32f, 0f), new Vector3(0.5f, 0.04f, 0.5f), lid);

        PowerUp powerUp = root.AddComponent<PowerUp>();
        powerUp.type = PowerUp.PowerUpType.Coffee;
        powerUp.visual = visual.gameObject;
        powerUp.pickupSound = Sound("powerup.wav");
        return root;
    }

    static GameObject BuildClock()
    {
        Material red = Mat("ClockRed", new Color(0.85f, 0.18f, 0.16f), 0.5f);
        Material face = Mat("CupWhite", new Color(0.96f, 0.95f, 0.92f), 0.4f);
        Material black = Mat("RobotDark", new Color(0.13f, 0.14f, 0.17f), 0.3f);

        GameObject root = new GameObject("PowerUp_Clock");
        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.9f, 0f);
        trigger.radius = 0.9f;

        Transform visual = Empty("Visual", root.transform, new Vector3(0f, 0.9f, 0f));
        Vector3 upright = new Vector3(90f, 0f, 0f);
        Part(PrimitiveType.Cylinder, "Rim", visual, Vector3.zero, new Vector3(0.8f, 0.06f, 0.8f), red, false, 0f, upright);
        Part(PrimitiveType.Cylinder, "Face", visual, Vector3.zero, new Vector3(0.7f, 0.08f, 0.7f), face, false, 0f, upright);
        foreach (float z in new[] { -0.085f, 0.085f })     // hands on both sides
        {
            Part(PrimitiveType.Cube, "HourHand", visual, new Vector3(0f, 0.08f, z), new Vector3(0.05f, 0.18f, 0.02f), black);
            Part(PrimitiveType.Cube, "MinuteHand", visual, new Vector3(0.11f, 0f, z), new Vector3(0.24f, 0.04f, 0.02f), black);
        }
        Part(PrimitiveType.Sphere, "Bell", visual, new Vector3(0f, 0.46f, 0f), new Vector3(0.16f, 0.16f, 0.16f), red);

        PowerUp powerUp = root.AddComponent<PowerUp>();
        powerUp.type = PowerUp.PowerUpType.Clock;
        powerUp.visual = visual.gameObject;
        powerUp.pickupSound = Sound("powerup.wav");
        return root;
    }

    static GameObject BuildTree()
    {
        Material trunk = Mat("TreeTrunk", new Color(0.42f, 0.29f, 0.18f), 0.1f);
        Material leaves = Mat("TreeLeaves", new Color(0.2f, 0.5f, 0.24f), 0.1f);
        Material leavesLight = Mat("TreeLeavesLight", new Color(0.32f, 0.6f, 0.26f), 0.1f);

        GameObject root = new GameObject("Tree");
        Part(PrimitiveType.Cylinder, "Trunk", root.transform, new Vector3(0f, 1f, 0f), new Vector3(0.45f, 1f, 0.45f), trunk, true);
        Part(PrimitiveType.Sphere, "Leaves", root.transform, new Vector3(0f, 2.6f, 0f), new Vector3(2.3f, 2.1f, 2.3f), leaves);
        Part(PrimitiveType.Sphere, "LeavesTop", root.transform, new Vector3(0.3f, 3.4f, 0.2f), new Vector3(1.5f, 1.4f, 1.5f), leavesLight);
        return root;
    }

    static GameObject BuildBench()
    {
        Material wood = Mat("BenchWood", new Color(0.55f, 0.38f, 0.22f), 0.2f);
        Material metal = Mat("RobotDark", new Color(0.13f, 0.14f, 0.17f), 0.3f);

        GameObject root = new GameObject("Bench");
        Part(PrimitiveType.Cube, "Seat", root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(2f, 0.1f, 0.6f), wood);
        Part(PrimitiveType.Cube, "Back", root.transform, new Vector3(0f, 0.8f, -0.27f), new Vector3(2f, 0.4f, 0.08f), wood);
        Part(PrimitiveType.Cube, "LegLeft", root.transform, new Vector3(-0.85f, 0.22f, 0f), new Vector3(0.1f, 0.45f, 0.5f), metal);
        Part(PrimitiveType.Cube, "LegRight", root.transform, new Vector3(0.85f, 0.22f, 0f), new Vector3(0.1f, 0.45f, 0.5f), metal);
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.5f, -0.05f);
        box.size = new Vector3(2f, 1f, 0.7f);
        return root;
    }

    static GameObject BuildLamp()
    {
        Material pole = Mat("RobotDark", new Color(0.13f, 0.14f, 0.17f), 0.3f);
        Material bulb = Emissive("LampBulb", new Color(1f, 0.93f, 0.75f), new Color(1f, 0.85f, 0.55f));

        GameObject root = new GameObject("LampPost");
        Part(PrimitiveType.Cylinder, "Pole", root.transform, new Vector3(0f, 2f, 0f), new Vector3(0.15f, 2f, 0.15f), pole, true);
        Part(PrimitiveType.Sphere, "Bulb", root.transform, new Vector3(0f, 4.15f, 0f), new Vector3(0.45f, 0.45f, 0.45f), bulb);

        GameObject lightObject = new GameObject("LampLight");
        lightObject.transform.SetParent(root.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, 3.9f, 0f);
        Light lamp = lightObject.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.range = 12f;
        lamp.intensity = 8f;
        lamp.color = new Color(1f, 0.82f, 0.55f);
        lamp.shadows = LightShadows.None;
        lamp.enabled = false;   // the GameManager turns the lamps on in the evening
        return root;
    }

    // ----- Campus scene -----

    static void BuildCampusScene(Prefabs prefabs, AnimatorController animator, PhysicsMaterial noFriction)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // light and camera from the default scene
        Light sun = null;
        Camera cam = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (sun == null) sun = go.GetComponent<Light>();
            if (cam == null) cam = go.GetComponent<Camera>();
        }
        sun.name = "Sun";
        sun.shadows = LightShadows.Soft;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.7f);

        cam.farClipPlane = 300f;
        cam.fieldOfView = 60f;

        // environment
        Transform environment = new GameObject("Environment").transform;
        BuildGroundAndPaths(environment);

        Transform buildings = new GameObject("Buildings").transform;
        Transform padsParent = new GameObject("DeliveryPads").transform;
        List<DeliveryPad> pads = new List<DeliveryPad>();

        DeliveryPad mailroom = MakeBuilding(buildings, padsParent, prefabs.pad, pads, "Mailroom", new Vector3(0f, 0f, 3.5f), 180f,
            new Vector3(8f, 4f, 5f), Mat("WallMailroom", new Color(0.95f, 0.62f, 0.3f)), Mat("RoofDark", new Color(0.25f, 0.27f, 0.32f)));
        MakeBuilding(buildings, padsParent, prefabs.pad, pads, "Library", new Vector3(0f, 0f, 33f), 180f,
            new Vector3(16f, 9f, 8f), Mat("WallSandstone", new Color(0.85f, 0.76f, 0.6f)), Mat("RoofRed", new Color(0.62f, 0.2f, 0.16f)));
        MakeBuilding(buildings, padsParent, prefabs.pad, pads, "Gym", new Vector3(0f, 0f, -33f), 0f,
            new Vector3(16f, 8f, 8f), Mat("WallGray", new Color(0.7f, 0.74f, 0.72f)), Mat("RoofBlue", new Color(0.2f, 0.32f, 0.55f)));
        MakeBuilding(buildings, padsParent, prefabs.pad, pads, "Northside Hall", new Vector3(33f, 0f, 0f), -90f,
            new Vector3(16f, 9f, 8f), Mat("WallBlueGray", new Color(0.68f, 0.74f, 0.82f)), Mat("RoofDark", new Color(0.25f, 0.27f, 0.32f)));
        MakeBuilding(buildings, padsParent, prefabs.pad, pads, "Dorm", new Vector3(-33f, 0f, 0f), 90f,
            new Vector3(16f, 8f, 8f), Mat("WallBrick", new Color(0.76f, 0.45f, 0.36f)), Mat("RoofRed", new Color(0.62f, 0.2f, 0.16f)));
        MakeBuilding(buildings, padsParent, prefabs.pad, pads, "Cafe", new Vector3(-31f, 0f, 31f), 135f,
            new Vector3(11f, 5f, 8f), Mat("WallCream", new Color(0.97f, 0.9f, 0.7f)), Mat("RoofGreen", new Color(0.22f, 0.45f, 0.3f)));
        MakeBuilding(buildings, padsParent, prefabs.pad, pads, "Admin Office", new Vector3(31f, 0f, -31f), -45f,
            new Vector3(11f, 6f, 8f), Mat("WallWhite", new Color(0.9f, 0.9f, 0.87f)), Mat("RoofBlue", new Color(0.2f, 0.32f, 0.55f)));

        Transform decoration = new GameObject("Decoration").transform;
        PlaceTrees(decoration, prefabs.tree);
        foreach (Vector4 b in new[] { new Vector4(3.4f, 0f, 13f, -90f), new Vector4(-3.4f, 0f, -13f, 90f),
                                      new Vector4(13f, 0f, -3.4f, 0f), new Vector4(-13f, 0f, 3.4f, 180f) })
            Spawn(prefabs.bench, decoration, new Vector3(b.x, b.y, b.z), b.w);

        List<Light> lampLights = new List<Light>();
        foreach (Vector3 pos in new[] { new Vector3(9.5f, 0f, 9.5f), new Vector3(-9.5f, 0f, 9.5f),
                                        new Vector3(9.5f, 0f, -9.5f), new Vector3(-9.5f, 0f, -9.5f),
                                        new Vector3(23.5f, 0f, 23.5f), new Vector3(-22f, 0f, 26f),
                                        new Vector3(26f, 0f, -22f), new Vector3(-23.5f, 0f, -23.5f) })
        {
            GameObject lamp = Spawn(prefabs.lamp, decoration, pos);
            lampLights.Add(lamp.GetComponentInChildren<Light>(true));
        }

        // robot
        GameObject robotObject = Spawn(prefabs.robot, null, new Vector3(0f, 0.02f, -7f), 0f);
        robotObject.name = "Robot";
        Record(robotObject);
        RobotController robot = robotObject.GetComponent<RobotController>();

        // hazards
        Transform hazards = new GameObject("Hazards").transform;
        List<PatrolCart> carts = new List<PatrolCart>();
        carts.Add(MakeCart(hazards, prefabs.cart, "Cart_RingA", new[] { new Vector3(20f, 0f, 20f), new Vector3(20f, 0f, -20f), new Vector3(-20f, 0f, -20f), new Vector3(-20f, 0f, 20f) }));
        carts.Add(MakeCart(hazards, prefabs.cart, "Cart_RingB", new[] { new Vector3(-20f, 0f, -20f), new Vector3(-20f, 0f, 20f), new Vector3(20f, 0f, 20f), new Vector3(20f, 0f, -20f) }));
        carts.Add(MakeCart(hazards, prefabs.cart, "Cart_North", new[] { new Vector3(0f, 0f, 10.5f), new Vector3(0f, 0f, 17f) }));
        carts.Add(MakeCart(hazards, prefabs.cart, "Cart_East", new[] { new Vector3(10.5f, 0f, 0f), new Vector3(17f, 0f, 0f) }));
        carts.Add(MakeCart(hazards, prefabs.cart, "Cart_South", new[] { new Vector3(0f, 0f, -11f), new Vector3(0f, 0f, -17f) }));
        carts.Add(MakeCart(hazards, prefabs.cart, "Cart_West", new[] { new Vector3(-10.5f, 0f, 0f), new Vector3(-17f, 0f, 0f) }));

        List<Sprinkler> sprinklers = new List<Sprinkler>();
        Vector4[] sprinklerData = { new Vector4(13f, 0f, 6f, 0f), new Vector4(-6f, 0f, 13f, 1.5f),
                                    new Vector4(-13f, 0f, -6f, 0.7f), new Vector4(6f, 0f, -13f, 2.2f) };
        foreach (Vector4 s in sprinklerData)
        {
            GameObject go = Spawn(prefabs.sprinkler, hazards, new Vector3(s.x, s.y, s.z));
            Sprinkler sprinkler = go.GetComponent<Sprinkler>();
            sprinkler.startDelay = s.w;
            Record(sprinkler);
            sprinklers.Add(sprinkler);
        }

        // power-ups
        Transform powerUps = new GameObject("PowerUps").transform;
        foreach (Vector3 pos in new[] { new Vector3(-10f, 0f, 20f), new Vector3(10f, 0f, -20f), new Vector3(30f, 0f, 14f) })
            Spawn(prefabs.coffee, powerUps, pos);
        foreach (Vector3 pos in new[] { new Vector3(20f, 0f, 10f), new Vector3(-20f, 0f, -10f), new Vector3(-30f, 0f, -14f) })
            Spawn(prefabs.clock, powerUps, pos);

        // target arrow
        GameObject arrowObject = BuildArrow();
        TargetArrow arrow = arrowObject.GetComponent<TargetArrow>();
        arrow.follow = robotObject.transform;

        // delivery effect (one particle burst, moved to the pad on each delivery)
        ParticleSystem deliveryEffect = BuildDeliveryEffect();

        // camera
        CameraFollow follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.target = robotObject.transform;
        cam.transform.position = new Vector3(0f, 3.5f, -14f);
        cam.transform.LookAt(robotObject.transform.position + Vector3.up);

        // interface
        HUDController hud = BuildHud();
        hud.robot = robot;
        MakeEventSystem();

        // managers
        GameObject managers = new GameObject("Managers");
        DeliveryManager deliveries = managers.AddComponent<DeliveryManager>();
        deliveries.pads = pads.ToArray();
        deliveries.firstPickupPad = mailroom;
        deliveries.robot = robot;
        deliveries.standardPackagePrefab = prefabs.standardPackage.GetComponent<Package>();
        deliveries.fragilePackagePrefab = prefabs.fragilePackage.GetComponent<Package>();
        deliveries.arrow = arrow;
        deliveries.hud = hud;
        deliveries.deliveryEffect = deliveryEffect;
        deliveries.newJobSound = Sound("new_job.wav");
        deliveries.pickupSound = Sound("pickup.wav");
        deliveries.deliverSound = Sound("deliver.wav");
        deliveries.breakSound = Sound("package_break.wav");
        foreach (DeliveryPad pad in pads)
        {
            pad.manager = deliveries;
            Record(pad);
        }

        GameManager game = managers.AddComponent<GameManager>();
        AudioSource audio = managers.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        game.levels = MakeLevels();
        game.robot = robot;
        game.deliveryManager = deliveries;
        game.hud = hud;
        game.sun = sun;
        game.carts = carts.ToArray();
        game.sprinklers = sprinklers.ToArray();
        game.lampLights = lampLights.ToArray();
        game.countdownSound = Sound("countdown.wav");
        game.goSound = Sound("go.wav");
        game.tickSound = Sound("timer_tick.wav");
        game.levelCompleteSound = Sound("level_complete.wav");
        game.gameOverSound = Sound("game_over.wav");
        game.winSound = Sound("win.wav");
        game.clickSound = Sound("click.wav");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, CampusScenePath);
    }

    static GameManager.LevelSettings[] MakeLevels()
    {
        GameManager.LevelSettings morning = new GameManager.LevelSettings();
        morning.shiftName = "Morning";
        morning.deliveriesNeeded = 4;
        morning.timeLimit = 120f;
        morning.activeCarts = 2;
        morning.cartSpeed = 3.5f;
        morning.activeSprinklers = 2;
        morning.fragileChance = 0.15f;
        morning.sunColor = new Color(1f, 0.95f, 0.85f);
        morning.sunIntensity = 1.1f;
        morning.sunAngles = new Vector3(35f, -40f, 0f);
        morning.ambientColor = new Color(0.55f, 0.6f, 0.7f);
        morning.lampsOn = false;

        GameManager.LevelSettings afternoon = new GameManager.LevelSettings();
        afternoon.shiftName = "Afternoon";
        afternoon.deliveriesNeeded = 6;
        afternoon.timeLimit = 150f;
        afternoon.activeCarts = 4;
        afternoon.cartSpeed = 4.5f;
        afternoon.activeSprinklers = 3;
        afternoon.fragileChance = 0.3f;
        afternoon.sunColor = new Color(1f, 1f, 0.96f);
        afternoon.sunIntensity = 1.3f;
        afternoon.sunAngles = new Vector3(60f, 30f, 0f);
        afternoon.ambientColor = new Color(0.6f, 0.62f, 0.66f);
        afternoon.lampsOn = false;

        GameManager.LevelSettings evening = new GameManager.LevelSettings();
        evening.shiftName = "Evening";
        evening.deliveriesNeeded = 8;
        evening.timeLimit = 180f;
        evening.activeCarts = 6;
        evening.cartSpeed = 5.5f;
        evening.activeSprinklers = 4;
        evening.fragileChance = 0.4f;
        evening.sunColor = new Color(1f, 0.6f, 0.35f);
        evening.sunIntensity = 0.7f;
        evening.sunAngles = new Vector3(12f, 120f, 0f);
        evening.ambientColor = new Color(0.32f, 0.3f, 0.42f);
        evening.lampsOn = true;

        return new[] { morning, afternoon, evening };
    }

    static void BuildGroundAndPaths(Transform parent)
    {
        Material grass = Mat("Grass", new Color(0.36f, 0.6f, 0.3f), 0.05f);
        Material path = Mat("Path", new Color(0.74f, 0.73f, 0.7f), 0.1f);
        Material plaza = Mat("Plaza", new Color(0.82f, 0.78f, 0.7f), 0.1f);
        Material hedge = Mat("Hedge", new Color(0.18f, 0.42f, 0.2f), 0.05f);

        // ground: top at y = 0
        Part(PrimitiveType.Cube, "Ground", parent, new Vector3(0f, -0.5f, 0f), new Vector3(84f, 1f, 84f), grass, true);

        // hedges around the campus
        Part(PrimitiveType.Cube, "HedgeNorth", parent, new Vector3(0f, 0.6f, 40.5f), new Vector3(82f, 1.2f, 1f), hedge, true);
        Part(PrimitiveType.Cube, "HedgeSouth", parent, new Vector3(0f, 0.6f, -40.5f), new Vector3(82f, 1.2f, 1f), hedge, true);
        Part(PrimitiveType.Cube, "HedgeEast", parent, new Vector3(40.5f, 0.6f, 0f), new Vector3(1f, 1.2f, 82f), hedge, true);
        Part(PrimitiveType.Cube, "HedgeWest", parent, new Vector3(-40.5f, 0.6f, 0f), new Vector3(1f, 1.2f, 82f), hedge, true);

        // paths are only visual (no colliders). Different heights avoid flickering where they overlap.
        // Each path gets a trigger zone so the robot knows it is not on the grass.
        // ring road (top at 0.01)
        RoadZone(Part(PrimitiveType.Cube, "RingNorth", parent, new Vector3(0f, 0.005f, 20f), new Vector3(44f, 0.01f, 4f), path));
        RoadZone(Part(PrimitiveType.Cube, "RingSouth", parent, new Vector3(0f, 0.005f, -20f), new Vector3(44f, 0.01f, 4f), path));
        RoadZone(Part(PrimitiveType.Cube, "RingEast", parent, new Vector3(20f, 0.005f, 0f), new Vector3(4f, 0.01f, 36f), path));
        RoadZone(Part(PrimitiveType.Cube, "RingWest", parent, new Vector3(-20f, 0.005f, 0f), new Vector3(4f, 0.01f, 36f), path));
        // paths from the plaza to the buildings (top at 0.02)
        RoadZone(Part(PrimitiveType.Cube, "PathNorth", parent, new Vector3(0f, 0.01f, 19f), new Vector3(4f, 0.02f, 20f), path));
        RoadZone(Part(PrimitiveType.Cube, "PathSouth", parent, new Vector3(0f, 0.01f, -19f), new Vector3(4f, 0.02f, 20f), path));
        RoadZone(Part(PrimitiveType.Cube, "PathEast", parent, new Vector3(19f, 0.01f, 0f), new Vector3(20f, 0.02f, 4f), path));
        RoadZone(Part(PrimitiveType.Cube, "PathWest", parent, new Vector3(-19f, 0.01f, 0f), new Vector3(20f, 0.02f, 4f), path));
        RoadZone(Part(PrimitiveType.Cube, "PathCafe", parent, new Vector3(-24.5f, 0.01f, 24.5f), new Vector3(4f, 0.02f, 7f), path, false, -45f));
        RoadZone(Part(PrimitiveType.Cube, "PathAdmin", parent, new Vector3(24.5f, 0.01f, -24.5f), new Vector3(4f, 0.02f, 7f), path, false, -45f));
        // central plaza (top at 0.03)
        RoadZone(Part(PrimitiveType.Cube, "Plaza", parent, new Vector3(0f, 0.015f, 0f), new Vector3(18f, 0.03f, 18f), plaza));
    }

    // An invisible trigger box over a path or the plaza. The robot drives slower outside these.
    static void RoadZone(GameObject surface)
    {
        Transform t = surface.transform;
        GameObject zone = new GameObject(surface.name + "Zone");
        zone.transform.SetParent(t.parent, false);
        zone.transform.localPosition = new Vector3(t.localPosition.x, 0f, t.localPosition.z);
        zone.transform.localRotation = t.localRotation;
        BoxCollider box = zone.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 0.8f, 0f);
        box.size = new Vector3(t.localScale.x, 2f, t.localScale.z);
        zone.AddComponent<RoadSurface>();
    }

    // A building is a box with a roof, a door, windows and a name sign.
    // Its front is the local +Z side. A delivery pad is placed in front of the door.
    static DeliveryPad MakeBuilding(Transform parent, Transform padParent, GameObject padPrefab, List<DeliveryPad> pads,
                                    string name, Vector3 position, float yRot, Vector3 size, Material wall, Material roof)
    {
        Material door = Mat("Door", new Color(0.35f, 0.22f, 0.14f), 0.3f);
        Material window = Mat("Window", new Color(0.25f, 0.38f, 0.55f), 0.85f);
        Material sign = Mat("SignBoard", new Color(0.1f, 0.14f, 0.24f), 0.3f);

        float w = size.x, h = size.y, d = size.z;
        Transform root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.position = position;
        root.rotation = Quaternion.Euler(0f, yRot, 0f);

        Part(PrimitiveType.Cube, "Walls", root, new Vector3(0f, h / 2f, 0f), new Vector3(w, h, d), wall, true);
        Part(PrimitiveType.Cube, "Roof", root, new Vector3(0f, h + 0.2f, 0f), new Vector3(w + 0.6f, 0.4f, d + 0.6f), roof);
        Part(PrimitiveType.Cube, "Door", root, new Vector3(0f, 1.3f, d / 2f + 0.03f), new Vector3(2.2f, 2.6f, 0.1f), door);

        // windows on the front, in rows of 3 m
        int columns = Mathf.Max(1, Mathf.FloorToInt(w / 3f));
        int rows = Mathf.Max(1, Mathf.FloorToInt((h - 1f) / 3f));
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                float x = (c - (columns - 1) / 2f) * 3f;
                float y = 2.2f + r * 3f;
                if (r == 0 && Mathf.Abs(x) < 1.8f)
                    continue;   // no window over the door
                Part(PrimitiveType.Cube, "Window", root, new Vector3(x, y, d / 2f + 0.03f), new Vector3(1.2f, 1.2f, 0.08f), window);
            }
        }

        // name sign above the door
        float signY = h <= 4f ? 3.3f : 3.5f;
        float signWidth = Mathf.Min(w - 1f, 1.2f + name.Length * 0.42f);
        Part(PrimitiveType.Cube, "SignBoard", root, new Vector3(0f, signY, d / 2f + 0.08f), new Vector3(signWidth, 0.9f, 0.12f), sign);
        MakeSignText(root, name, new Vector3(0f, signY, d / 2f + 0.15f), signWidth);

        Vector3 padPosition = root.TransformPoint(new Vector3(0f, 0f, d / 2f + 2.8f));
        GameObject padObject = Spawn(padPrefab, padParent, padPosition, yRot);
        padObject.name = "Pad_" + name.Replace(" ", "");
        Record(padObject);
        DeliveryPad pad = padObject.GetComponent<DeliveryPad>();
        pad.locationName = name;
        Record(pad);
        pads.Add(pad);
        return pad;
    }

    // world-space canvas with the building name (turned to face the front of the building)
    static void MakeSignText(Transform building, string text, Vector3 localPosition, float width)
    {
        GameObject canvasObject = new GameObject("SignText", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(building, false);
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        RectTransform rt = canvasObject.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width * 100f, 90f);
        rt.localPosition = localPosition;
        rt.localRotation = Quaternion.Euler(0f, 180f, 0f);
        rt.localScale = Vector3.one * 0.01f;

        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(canvasObject.transform, false);
        Text label = textObject.AddComponent<Text>();
        label.font = titleFont;
        label.fontSize = 52;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = TextMain;
        label.text = text.ToUpper();
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        Stretch(label.rectTransform);
    }

    static void PlaceTrees(Transform parent, GameObject treePrefab)
    {
        Vector3[] positions =
        {
            // inside the ring road
            new Vector3(12f, 0f, 14f), new Vector3(15f, 0f, 10f), new Vector3(-13f, 0f, 12f), new Vector3(-10f, 0f, 16f),
            new Vector3(11f, 0f, -13f), new Vector3(16f, 0f, -15f), new Vector3(-14f, 0f, -11f), new Vector3(-11f, 0f, -15f),
            // between the ring road and the buildings
            new Vector3(12f, 0f, 26f), new Vector3(-12f, 0f, 26f), new Vector3(12f, 0f, -26f), new Vector3(-12f, 0f, -26f),
            new Vector3(26f, 0f, 12f), new Vector3(26f, 0f, -12f), new Vector3(-26f, 0f, 12f), new Vector3(-26f, 0f, -12f),
            // the two empty corners
            new Vector3(30f, 0f, 30f), new Vector3(34f, 0f, 25f), new Vector3(25f, 0f, 34f),
            new Vector3(-30f, 0f, -30f), new Vector3(-34f, 0f, -25f), new Vector3(-25f, 0f, -34f)
        };
        float[] scales = { 1f, 1.15f, 0.9f, 1.2f, 1.05f };
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject tree = Spawn(treePrefab, parent, positions[i], i * 47f);
            tree.transform.localScale = Vector3.one * scales[i % scales.Length];
            Record(tree.transform);
        }
    }

    static PatrolCart MakeCart(Transform parent, GameObject cartPrefab, string name, Vector3[] points)
    {
        Transform route = new GameObject(name + "_Route").transform;
        route.SetParent(parent, false);
        Transform[] waypoints = new Transform[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            waypoints[i] = new GameObject("Waypoint" + i).transform;
            waypoints[i].SetParent(route, false);
            waypoints[i].position = points[i];
        }

        Vector3 toNext = points[1] - points[0];
        float yRot = Mathf.Atan2(toNext.x, toNext.z) * Mathf.Rad2Deg;
        GameObject cartObject = Spawn(cartPrefab, parent, points[0], yRot);
        cartObject.name = name;
        Record(cartObject);
        PatrolCart cart = cartObject.GetComponent<PatrolCart>();
        cart.waypoints = waypoints;
        Record(cart);
        return cart;
    }

    // A chevron-shaped arrow (a shaft and two angled bars) that points along +Z.
    static GameObject BuildArrow()
    {
        Material arrowMat = Mat("Arrow", DeliveryPad.PickupColor, 0f, true);
        GameObject root = new GameObject("TargetArrow");
        GameObject shaft = Part(PrimitiveType.Cube, "Shaft", root.transform, new Vector3(0f, 0f, -0.05f), new Vector3(0.12f, 0.08f, 0.8f), arrowMat);
        GameObject left = Part(PrimitiveType.Cube, "HeadLeft", root.transform, new Vector3(-0.145f, 0f, 0.278f), new Vector3(0.12f, 0.08f, 0.45f), arrowMat, false, 40f);
        GameObject right = Part(PrimitiveType.Cube, "HeadRight", root.transform, new Vector3(0.145f, 0f, 0.278f), new Vector3(0.12f, 0.08f, 0.45f), arrowMat, false, -40f);
        root.transform.localScale = Vector3.one * 1.6f;
        NoShadows(root);
        SetLayer(root, 2);

        TargetArrow arrow = root.AddComponent<TargetArrow>();
        arrow.arrowRenderers = new[] { shaft.GetComponent<Renderer>(), left.GetComponent<Renderer>(), right.GetComponent<Renderer>() };
        return root;
    }

    static ParticleSystem BuildDeliveryEffect()
    {
        GameObject go = new GameObject("DeliveryEffect");
        go.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = 1f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.25f);
        main.gravityModifier = 0.8f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.2f), new Color(0.3f, 1f, 0.5f));
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 45f;
        shape.radius = 0.4f;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMaterial();
        return ps;
    }

    // ----- In-game interface (HUD) -----

    static HUDController BuildHud()
    {
        GameObject canvasObject = MakeCanvas("HUD");
        Transform c = canvasObject.transform;
        HUDController hud = canvasObject.AddComponent<HUDController>();

        // top left: shift and deliveries
        Image left = Panel(c, "ShiftPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(440f, 110f), PanelColor);
        hud.levelText = Label(left.transform, "ShiftText", "SHIFT 1/3  MORNING", titleFont, 30, Orange, TextAnchor.UpperLeft,
                              new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(410f, 44f));
        hud.deliveriesText = Label(left.transform, "DeliveriesText", "Deliveries: 0 / 4", bodyFont, 30, TextMain, TextAnchor.UpperLeft,
                                   new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -58f), new Vector2(410f, 44f));

        // top center: timer
        Image middle = Panel(c, "TimerPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(240f, 110f), PanelColor);
        hud.timerText = Label(middle.transform, "TimerText", "2:00", titleFont, 64, TextMain, TextAnchor.MiddleCenter,
                              new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 100f));

        // top right: score
        Image right = Panel(c, "ScorePanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(320f, 110f), PanelColor);
        hud.scoreText = Label(right.transform, "ScoreText", "Score: 0", titleFont, 40, TextMain, TextAnchor.MiddleCenter,
                              new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 100f));

        // bottom center: current job
        Image job = Panel(c, "JobPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1100f, 120f), PanelColor);
        // the HUD boxes only show text; clicks go through them (mouse driving)
        left.raycastTarget = false;
        middle.raycastTarget = false;
        right.raycastTarget = false;
        job.raycastTarget = false;
        hud.jobText = Label(job.transform, "JobText", "", bodyFont, 32, TextMain, TextAnchor.MiddleCenter,
                            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060f, 110f));
        hud.statusText = Label(c, "StatusText", "", bodyFont, 32, TextMain, TextAnchor.MiddleCenter,
                               new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 156f), new Vector2(1000f, 50f));

        Label(c, "ControlsHint", "W/S drive   A/D turn   Hold mouse: drive to pointer\n" +
              "C camera   Z/X or scroll: zoom   P pause   R restart", bodyFont, 22, TextDim,
              TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 150f), new Vector2(660f, 64f));

        // center: pop-up message and countdown
        hud.messageText = Label(c, "MessageText", "", titleFont, 44, TextMain, TextAnchor.MiddleCenter,
                                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1400f, 80f));
        hud.messageText.gameObject.SetActive(false);
        hud.countdownText = Label(c, "CountdownText", "3", titleFont, 160, Orange, TextAnchor.MiddleCenter,
                                  new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(600f, 220f));
        hud.countdownText.gameObject.SetActive(false);

        // pause / end-of-shift panel
        GameObject panel = UIObject("Panel", c);
        Image dim = panel.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.55f);
        Stretch(dim.rectTransform);
        Image box = Panel(panel.transform, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 520f), PanelSolid);
        hud.panelTitle = Label(box.transform, "Title", "Paused", titleFont, 60, Orange, TextAnchor.MiddleCenter,
                               new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(760f, 80f));
        hud.panelBody = Label(box.transform, "Body", "", bodyFont, 30, TextMain, TextAnchor.MiddleCenter,
                              new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(740f, 260f));
        hud.primaryButton = MakeButton(box.transform, "PrimaryButton", "Resume", new Vector2(0.5f, 0f), new Vector2(-160f, 40f),
                                       new Vector2(280f, 76f), ButtonGreen, out hud.primaryLabel);
        hud.secondaryButton = MakeButton(box.transform, "SecondaryButton", "Main Menu", new Vector2(0.5f, 0f), new Vector2(160f, 40f),
                                         new Vector2(280f, 76f), ButtonGray, out hud.secondaryLabel);
        UnityEventTools.AddPersistentListener(hud.primaryButton.onClick, hud.OnPrimaryButton);
        UnityEventTools.AddPersistentListener(hud.secondaryButton.onClick, hud.OnSecondaryButton);
        hud.panel = panel;
        panel.SetActive(false);

        return hud;
    }

    // ----- Main menu scene -----

    static void BuildMenuScene(AnimatorController animator)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Light sun = null;
        Camera cam = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (sun == null) sun = go.GetComponent<Light>();
            if (cam == null) cam = go.GetComponent<Camera>();
        }
        sun.name = "Sun";
        sun.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
        sun.shadows = LightShadows.Soft;
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.7f);

        // a small grass island with the robot, a package and some trees
        Transform display = new GameObject("MenuDisplay").transform;
        Part(PrimitiveType.Cylinder, "Island", display, new Vector3(1.9f, -0.05f, 0.4f), new Vector3(7f, 0.05f, 7f), Mat("Grass", new Color(0.36f, 0.6f, 0.3f), 0.05f));
        GameObject robot = BuildRobot(animator, null, false);
        robot.transform.SetParent(display, false);
        robot.transform.position = new Vector3(1.9f, 0f, 0.4f);
        robot.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
        GameObject package = BuildPackage("Package", false);
        Object.DestroyImmediate(package.GetComponent<Package>());
        package.transform.SetParent(robot.transform.Find("Body/CarryPoint"), false);
        GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Tree.prefab");
        foreach (Vector3 pos in new[] { new Vector3(-1.5f, 0f, 7f), new Vector3(4.5f, 0f, 8f), new Vector3(8f, 0f, 5f) })
            Spawn(treePrefab, display, pos);

        cam.transform.position = new Vector3(0f, 1.5f, -4.6f);
        cam.transform.LookAt(new Vector3(0.9f, 0.7f, 0f));

        GameObject canvasObject = MakeCanvas("MenuCanvas");
        Transform c = canvasObject.transform;
        MainMenu menu = canvasObject.AddComponent<MainMenu>();
        menu.displayRobot = robot.transform;

        Label(c, "Title", "IUSB COURIER", titleFont, 110, Orange, TextAnchor.UpperLeft,
              new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -50f), new Vector2(1100f, 140f));

        Image info = Panel(c, "InfoPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -270f), new Vector2(860f, 600f), PanelColor);
        Label(info.transform, "StoryTitle", "THE STORY", titleFont, 34, Orange, TextAnchor.UpperLeft,
              new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(800f, 44f));
        Label(info.transform, "Story",
              "It is finals week and the IUSB campus mail system is down. You are Titan, the last working " +
              "delivery robot. Get exam papers, lab samples and coffee to the right buildings before each shift ends.",
              bodyFont, 26, TextMain, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -72f), new Vector2(800f, 120f));
        Label(info.transform, "RulesTitle", "HOW TO PLAY", titleFont, 34, Orange, TextAnchor.UpperLeft,
              new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -200f), new Vector2(800f, 44f));
        Label(info.transform, "Rules",
              "- Drive onto the YELLOW pad to pick up a package.\n" +
              "- Follow the arrow to the GREEN pad to deliver it.\n" +
              "- Deliver enough packages before the timer runs out (3 shifts).\n" +
              "- Carts cost you 5 seconds. Fragile packages (red tape) break if a cart hits you.\n" +
              "- Grass slows you a little. Sprinkler water slows you a lot.\n" +
              "- Coffee = speed boost, Clock = +10 seconds.",
              bodyFont, 24, TextMain, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -248f), new Vector2(810f, 200f));
        Label(info.transform, "Controls",
              "W/S or Up/Down: drive     A/D or Left/Right: turn     C: switch camera\n" +
              "Z/X or two-finger scroll: zoom     P or Esc: pause     R: restart shift\n" +
              "Mouse or touchpad: hold the button to drive toward the pointer",
              bodyFont, 22, TextDim, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -480f), new Vector2(810f, 90f));

        Text playLabel;
        Text quitLabel;
        Button play = MakeButton(c, "PlayButton", "PLAY  (Enter)", new Vector2(0f, 0f), new Vector2(80f + 160f, 90f),
                                 new Vector2(320f, 86f), ButtonGreen, out playLabel);
        Button quit = MakeButton(c, "QuitButton", "QUIT", new Vector2(0f, 0f), new Vector2(80f + 320f + 30f + 110f, 90f),
                                 new Vector2(220f, 86f), ButtonGray, out quitLabel);
        UnityEventTools.AddPersistentListener(play.onClick, menu.PlayGame);
        UnityEventTools.AddPersistentListener(quit.onClick, menu.QuitGame);

        menu.bestScoreText = Label(c, "BestScore", "Best score: -", titleFont, 36, TextMain, TextAnchor.LowerRight,
                                   new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-80f, 70f), new Vector2(600f, 60f));

        MakeEventSystem();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, MenuScenePath);
    }

    // ----- UI helpers -----

    static GameObject MakeCanvas(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return go;
    }

    static void MakeEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    static GameObject UIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color color)
    {
        GameObject go = UIObject(name, parent);
        Image image = go.AddComponent<Image>();
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.color = color;
        Place(image.rectTransform, anchor, pivot, position, size);
        return image;
    }

    static Text Label(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor alignment,
                      Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 boxSize)
    {
        GameObject go = UIObject(name, parent);
        Text label = go.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.text = text;
        label.supportRichText = true;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        shadow.effectDistance = new Vector2(2f, -2f);
        Place(label.rectTransform, anchor, pivot, position, boxSize);
        return label;
    }

    static Button MakeButton(Transform parent, string name, string text, Vector2 anchor, Vector2 position, Vector2 size,
                             Color color, out Text labelText)
    {
        Image image = Panel(parent, name, anchor, new Vector2(0.5f, 0f), position, size, color);
        Button button = image.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        button.colors = colors;
        labelText = Label(image.transform, "Label", text, titleFont, 34, Color.white, TextAnchor.MiddleCenter,
                          new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return button;
    }

    // ----- Check for missing scripts and empty fields in the two scenes -----

    public static int CheckScenes()
    {
        int problems = 0;
        foreach (string path in new[] { MenuScenePath, CampusScenePath })
        {
            if (!File.Exists(path))
            {
                Debug.LogError(LogPrefix + "Missing scene: " + path);
                problems++;
                continue;
            }
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    if (missing > 0)
                    {
                        Debug.LogError(LogPrefix + path + ": missing script on " + t.name);
                        problems += missing;
                    }
                }
                foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || mb.GetType().Assembly != typeof(GameManager).Assembly)
                        continue;   // only our own scripts
                    problems += CheckFields(path, mb);
                }
            }
        }
        if (problems == 0)
            Debug.Log(LogPrefix + "Check passed: no missing scripts or empty references.");
        return problems;
    }

    static int CheckFields(string scenePath, MonoBehaviour mb)
    {
        int problems = 0;
        SerializedObject so = new SerializedObject(mb);
        SerializedProperty prop = so.GetIterator();
        bool enterChildren = true;
        while (prop.NextVisible(enterChildren))
        {
            enterChildren = true;
            if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.name != "m_Script" &&
                prop.objectReferenceValue == null)
            {
                Debug.LogError(LogPrefix + scenePath + ": " + mb.gameObject.name + "/" + mb.GetType().Name +
                               "." + prop.propertyPath + " is empty.");
                problems++;
            }
        }
        return problems;
    }
}
