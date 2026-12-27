using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class Stage01SkylineBuilder
{
    private const string ScenesFolder = "Assets/Aerogate/Scenes";
    private const string StageFolder = ScenesFolder + "/Stage01_Skyline";
    private const string ScenePath = StageFolder + "/Stage01_Skyline.unity";
    private const string MaterialFolder = StageFolder + "/Materials";
    private const string Pack = "Assets/ThirdParty/(HDRP) NYC-Like City Buildings Set (PBR)/Prefabs/";
    private const float FlightRadius = 3f;

    private enum Palette { Ice, Teal, Coral, Lilac, Amber, Skyline }

    private readonly struct Lot
    {
        public readonly string Name, Prefab;
        public readonly Vector3 Center, Size;
        public readonly float Yaw;
        public readonly Palette Color;

        public Lot(string name, string prefab, float x, float z, float width, float height,
            float depth, float yaw, Palette color)
        {
            Name = name;
            Prefab = "Buildings/building_" + prefab + " Variant.prefab";
            Center = new Vector3(x, 0.18f, z);
            Size = new Vector3(width, height, depth);
            Yaw = yaw;
            Color = color;
        }
    }

    private static readonly Lot[] City =
    {
        new("West_01_AmberWorks", "2_2", -42, -49, 25, 25, 24, 90, Palette.Amber),
        new("West_02_Glassworks", "5_3", -45, -18, 27, 43, 24, 180, Palette.Teal),
        new("West_03_CoralExchange", "1_2", -38, 14, 21, 28, 24, 270, Palette.Coral),
        new("West_04_LilacSpire", "9_4", -44, 47, 29, 52, 26, 90, Palette.Lilac),
        new("Central_01_Terminal", "3_2", 0, -44, 25, 39, 27, 0, Palette.Ice),
        new("Central_02_Atrium", "4_2", 0, 0, 23, 27, 28, 90, Palette.Teal),
        new("Central_03_AspenTower", "8_4", 1, 43, 26, 49, 27, 180, Palette.Coral),
        new("East_01_Observatory", "6_4", 44, -48, 26, 46, 26, 0, Palette.Lilac),
        new("East_02_SignalHouse", "2_3", 39, -17, 22, 33, 22, 90, Palette.Ice),
        new("East_03_AmberAnnex", "3_1", 45, 14, 29, 22, 24, 180, Palette.Amber),
        new("East_04_CanalTower", "9_3", 41, 46, 25, 41, 25, 270, Palette.Teal)
    };

    private static readonly Lot[] Backdrop =
    {
        new("West_Ridge_01", "8_3", -77, -37, 26, 51, 27, 90, Palette.Skyline),
        new("West_Ridge_02", "6_5", -78, 2, 26, 62, 30, 180, Palette.Skyline),
        new("West_Ridge_03", "5_3", -78, 42, 28, 44, 28, 90, Palette.Skyline),
        new("East_Ridge_01", "4_3", 79, -39, 25, 36, 29, 270, Palette.Skyline),
        new("East_Ridge_02", "9_5", 78, 1, 24, 58, 31, 180, Palette.Skyline),
        new("East_Ridge_03", "8_4", 79, 41, 24, 49, 28, 0, Palette.Skyline),
        new("North_Ridge_01", "5_2", -48, 83, 26, 37, 24, 90, Palette.Skyline),
        new("North_Ridge_02", "6_5", -5, 84, 27, 67, 23, 180, Palette.Skyline),
        new("North_Ridge_03", "8_3", 39, 82, 26, 48, 25, 270, Palette.Skyline)
    };

    [MenuItem("Aerogate/Skyline/Inspect Source Prefabs")]
    public static void InspectSourcePrefabs()
    {
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (var path in City.Concat(Backdrop).Select(lot => lot.Prefab)
                .Append("Buildings/roof_building_small.prefab").Distinct())
            {
                var instance = Instantiate(path, preview);
                var bounds = RenderBounds(instance);
                var materials = MeshRenderers(instance).SelectMany(r => r.sharedMaterials)
                    .Where(m => m).Select(m => m.name).Distinct().OrderBy(name => name);
                Debug.Log($"Skyline source {path}: size {bounds.size:F2}, " +
                    $"bounds center from pivot {bounds.center - instance.transform.position:F2}, " +
                    $"root scale {instance.transform.localScale:F2}, colliders " +
                    $"{instance.GetComponentsInChildren<Collider>(true).Length}, materials {string.Join(", ", materials)}");
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    [MenuItem("Aerogate/Skyline/Generate Stage01")]
    private static void GenerateFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) &&
            !EditorUtility.DisplayDialog("Regenerate Stage01 Skyline",
                "Regenerating replaces the stage scene, including manual scene edits. Stage material assets are reused.",
                "Regenerate", "Cancel"))
            return;

        Generate();
    }

    public static void Generate()
    {
        EnsureFolder(ScenesFolder, "Stage01_Skyline");
        EnsureFolder(StageFolder, "Materials");
        var materialShader = Shader.Find("Universal Render Pipeline/Lit");
        if (!materialShader || !materialShader.isSupported)
            throw new InvalidOperationException("Skyline needs the project's URP Lit shader.");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var materials = new StageMaterials(materialShader);
        var stage = Group("Stage01_Skyline", null);
        var environment = Group("01_Environment", stage);
        var blocks = Group("02_City_Blocks", stage);
        var skyline = Group("03_Background_Skyline", stage);
        var props = Group("04_Utility_Props", stage);
        var references = Group("05_Integration_References", stage);

        CreateEnvironment(environment, materials);
        var west = Group("West_District", blocks);
        var central = Group("Central_District", blocks);
        var east = Group("East_District", blocks);
        foreach (var lot in City)
        {
            var district = lot.Name.StartsWith("West_", StringComparison.Ordinal) ? west
                : lot.Name.StartsWith("East_", StringComparison.Ordinal) ? east : central;
            PlaceBuilding(lot, district, materials);
        }
        foreach (var lot in Backdrop)
            PlaceBuilding(lot, skyline, materials);

        PlaceObstacle("West_Utility_Enclosure", "Buildings/roof_building_small.prefab",
            props, new Vector3(-46, 0.18f, -65), new Vector3(6, 4, 4), 90, Palette.Amber, materials);
        PlaceObstacle("East_Utility_Enclosure", "Buildings/roof_building_small.prefab",
            props, new Vector3(44, 0.18f, 64), new Vector3(5, 4, 4), 180, Palette.Teal, materials);

        CreateReferencePoints(references);
        CreateFlightSetup(stage, materials);
        Validate(scene);
        SavePlayableScene(scene);
        if (SceneView.lastActiveSceneView)
            SceneView.lastActiveSceneView.LookAt(new Vector3(0, 15, 0),
                Quaternion.Euler(57, 26, 0), 125);

    }

    // Upgrades an existing generated scene without rebuilding its layout or relocating the drone.
    public static void InstallTerminalsAndMenuInSavedStage()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var stage = scene.GetRootGameObjects().Single(g => g.name == "Stage01_Skyline").transform;
        var materialShader = Shader.Find("Universal Render Pipeline/Lit");
        if (!materialShader || !materialShader.isSupported)
            throw new InvalidOperationException("Skyline needs the project's URP Lit shader.");
        var setup = stage.Find("06_Flight_Setup");
        var previousManager = setup.Find("Flight_Game_Manager");
        if (!previousManager || setup.Find("Flight_Menu"))
            throw new InvalidOperationException("Open a Skyline scene with the original flight setup to install its menu.");
        CreateTerminals(stage, setup, new StageMaterials(materialShader));
        SetFinishTriggerHeight(setup.Find("Finish_Trigger").GetComponent<BoxCollider>());
        CreateFlightMenu(setup);
        UnityEngine.Object.DestroyImmediate(previousManager.gameObject);
        Validate(scene);
        SavePlayableScene(scene);
    }

    private static void CreateFlightSetup(Transform stage, StageMaterials materials)
    {
        if (stage.Find("06_Flight_Setup"))
            throw new InvalidOperationException("Skyline already has a flight setup.");

        var scene = stage.gameObject.scene;
        var spawn = stage.Find("05_Integration_References/Main_Route/01_Start_DroneSpawn");
        var finish = stage.Find("05_Integration_References/Main_Route/06_Finish");
        var setup = Group("06_Flight_Setup", stage);

        CreateFlightPad("Spawn_Pad", setup, spawn.position, materials, "Flight_Spawn_Blue", 0x3987B0);
        CreateFlightPad("Finish_Pad", setup, finish.position, materials, "Flight_Finish_Amber", 0xD5A34D);
        var endpoint = Group("Finish_Trigger", setup);
        endpoint.position = finish.position;
        var trigger = endpoint.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        SetFinishTriggerHeight(trigger);
        trigger.size = new Vector3(7, 3, 7);
        endpoint.gameObject.AddComponent<FinishZone>();

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Aerogate/Prefabs/Drone/Player Drone.prefab");
        if (!prefab)
            throw new InvalidOperationException("The existing Player Drone prefab is missing.");
        var drone = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        drone.transform.SetParent(setup, false);
        var heading = Vector3.ProjectOnPlane(spawn.forward, Vector3.up);
        drone.transform.SetPositionAndRotation(spawn.position, Quaternion.LookRotation(heading));
        PrefabUtility.RecordPrefabInstancePropertyModifications(drone.transform);

        // Fit the original visual to the legacy controller's hull and point its nose forward.
        var visual = drone.transform.Find("VisualModel");
        var hull = drone.GetComponent<BoxCollider>();
        visual.localRotation = Quaternion.Euler(0, 90, 0) * visual.localRotation;
        var visualSize = RenderBounds(visual.gameObject).size;
        visual.localScale *= Mathf.Min(hull.size.x / visualSize.x, hull.size.z / visualSize.z);
        visual.position += drone.transform.position - RenderBounds(visual.gameObject).center;
        PrefabUtility.RecordPrefabInstancePropertyModifications(visual);

        // One imported drone mesh has an unassigned paint slot in this project.
        var fallbackPaint = AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/Drone/Art/material/grey.mat");
        foreach (var renderer in MeshRenderers(visual.gameObject))
        {
            var paint = renderer.sharedMaterials;
            if (paint.All(IsUrpLit))
                continue;
            renderer.sharedMaterials = paint.Select(material => IsUrpLit(material) ? material : fallbackPaint).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        if (!drone.GetComponent<DroneController>())
            drone.AddComponent<DroneController>();

        var body = drone.GetComponent<Rigidbody>();
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        PrefabUtility.RecordPrefabInstancePropertyModifications(body);

        var flightCamera = drone.GetComponentInChildren<Camera>();
        flightCamera.transform.localPosition = new Vector3(0, 1.55f, -2.55f);
        flightCamera.clearFlags = CameraClearFlags.SolidColor;
        flightCamera.backgroundColor = RenderSettings.fogColor;
        flightCamera.farClipPlane = 365;
        PrefabUtility.RecordPrefabInstancePropertyModifications(flightCamera);
        PrefabUtility.RecordPrefabInstancePropertyModifications(flightCamera.transform);
        stage.Find("01_Environment/Lighting/Overview_Camera").GetComponent<Camera>().enabled = false;

        CreateTerminals(stage, setup, materials);
        CreateFlightMenu(setup);
    }

    private static void SetFinishTriggerHeight(BoxCollider trigger)
    {
        // Keep the activation volume above the roof deck.
        trigger.center = Vector3.up * 1.1f;
    }

    private static void CreateTerminals(Transform stage, Transform setup, StageMaterials materials)
    {
        var terminals = Group("Terminal_Buildings", stage.Find("02_City_Blocks"));
        CreateTerminal("Launch_Terminal", "2_1", setup.Find("Spawn_Pad/Deck"), terminals, Palette.Ice, materials);
        CreateTerminal("Arrival_Terminal", "1_1", setup.Find("Finish_Pad/Deck"), terminals, Palette.Amber, materials);
    }

    private static void CreateTerminal(string name, string prefab, Transform deck, Transform parent,
        Palette palette, StageMaterials materials)
    {
        const float baseHeight = 0.02f;
        var underside = deck.position.y - deck.lossyScale.y * 0.5f;
        var position = new Vector3(deck.position.x, baseHeight, deck.position.z);
        var size = new Vector3(deck.lossyScale.x, underside - baseHeight, deck.lossyScale.z);
        PlaceObstacle(name, $"Buildings/building_{prefab} Variant.prefab", parent, position, size, 0, palette, materials);

        // The roof mount is inside the terminal's existing collision envelope.
        var mountHeight = Mathf.Min(3.6f, size.y * 0.28f);
        var paving = materials.Surface("District_Paving", 0x829CA6);
        CreateCube("Roof_Mount", deck.parent, new Vector3(0, -(deck.lossyScale.y + mountHeight) * 0.5f, 0),
            new Vector3(size.x * 0.68f, mountHeight, size.z * 0.68f), paving, false);
        CreateCube("Roof_Coping", deck.parent, new Vector3(0, -0.26f, 0),
            new Vector3(size.x, 0.27f, size.z), paving, false);
    }

    private static void CreateFlightMenu(Transform setup)
    {
        var stageScene = setup.gameObject.scene;
        var tutorial = EditorSceneManager.OpenScene(ScenesFolder + "/Mainlevel.unity", OpenSceneMode.Additive);
        try
        {
            var roots = tutorial.GetRootGameObjects();
            var manager = roots.Select(root => root.GetComponent<GameManager>()).Single(candidate => candidate);
            var ui = manager.uiManager;
            var canvas = ui.startPanel.GetComponentInParent<Canvas>(true);
            var eventSystem = roots.Single(root => root.GetComponent<EventSystem>());
            var menu = Group("Flight_Menu", setup);

            // Move the original UI and its button targets together so their serialized links survive.
            foreach (var root in new[] { manager.gameObject, canvas.gameObject, eventSystem })
            {
                SceneManager.MoveGameObjectToScene(root, stageScene);
                root.transform.SetParent(menu, false);
            }

            manager.courseTitle = "STAGE 01 SKYLINE";
            manager.totalRings = 0;
            manager.recordTutorialProgress = false;
            manager.retryStartsCourse = true;
            manager.tutorialRingsParent = null;
            manager.tutorialSteps = new[] { "FLY TO THE AMBER ROOFTOP" };

            foreach (var button in canvas.GetComponentsInChildren<Button>(true))
            {
                for (var i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                {
                    var action = button.onClick.GetPersistentMethodName(i);
                    if (action == nameof(GameManager.StartFreeFlight) || action == nameof(GameManager.SwitchModeFromPause))
                        button.gameObject.SetActive(false);
                    if (action == nameof(GameManager.StartGame))
                        button.GetComponentInChildren<TMPro.TMP_Text>(true).text = "FLY SKYLINE";
                }
            }
            ui.startFreeFlightButton = null;
            ui.pauseFreeFlightButton = null;
            ConfigureEndMainMenuButton(manager);
        }
        finally
        {
            EditorSceneManager.CloseScene(tutorial, true);
            SceneManager.SetActiveScene(stageScene);
        }
    }

    public static void InstallMainMenuButtonInSavedStage()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var stage = scene.GetRootGameObjects().Single(root => root.name == "Stage01_Skyline");
        ConfigureEndMainMenuButton(stage.GetComponentInChildren<GameManager>());
        Validate(scene);
        SavePlayableScene(scene);
    }

    private static void ConfigureEndMainMenuButton(GameManager manager)
    {
        var ui = manager.uiManager;
        var buttons = ui.endPanel.GetComponentsInChildren<Button>(true);
        var button = buttons.Single(candidate => candidate.name == "FreeFlightButton" || candidate.name == "MainMenuButton");
        // Reuse the original right-hand button and its layout alongside Retry.
        button.name = "MainMenuButton";
        button.GetComponentInChildren<TMPro.TMP_Text>(true).text = "MAIN MENU";
        for (var i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEditor.Events.UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, manager.RestartTutorial);
        ui.endFreeFlightButton = null;
        button.gameObject.SetActive(true);
    }

    private static void CreateFlightPad(string name, Transform parent, Vector3 waypoint,
        StageMaterials materials, string materialName, int color)
    {
        var pad = Group(name, parent);
        pad.position = waypoint - Vector3.up * 0.55f;
        var deck = CreateCube("Deck", pad, Vector3.zero, new Vector3(5.6f, 0.28f, 5.6f),
            materials.Surface(materialName, color), true);
        deck.tag = "SafePad";
        foreach (var side in new[] { -1, 1 })
            CreateCube(side < 0 ? "Left_Inlay" : "Right_Inlay", pad, new Vector3(side * 2.5f, 0.15f, 0),
                new Vector3(0.16f, 0.02f, 5.2f), materials.Surface("Flight_Pad_Inlay", 0xE3F6FB), false);
    }

    private static void SavePlayableScene(Scene scene)
    {
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Could not save " + ScenePath);
        var buildScenes = EditorBuildSettings.globalScenes;
        if (!buildScenes.Any(entry => entry.path == ScenePath && entry.enabled))
        {
            EditorBuildSettings.globalScenes = buildScenes.Where(entry => entry.path != ScenePath)
                .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }
        Debug.Log("Saved playable " + ScenePath);
    }

    private static void CreateEnvironment(Transform parent, StageMaterials materials)
    {
        var asphalt = materials.Surface("Ground_Asphalt", 0x364857);
        var sidewalk = materials.Surface("District_Paving", 0x829CA6);
        var path = materials.Surface("Main_Corridor_Paving", 0x486C78);
        var stripe = materials.Surface("Guide_Line_Teal", 0x72C6C4);
        var ground = Group("Ground_and_Streets", parent);
        CreateCube("Ground", ground, new Vector3(0, -0.5f, 10), new Vector3(192, 1, 186), asphalt, true);
        foreach (var lot in City)
            CreateCube(lot.Name + "_Podium", ground, new Vector3(lot.Center.x, 0.09f, lot.Center.z),
                new Vector3(lot.Size.x + 2f, 0.18f, lot.Size.z + 2f), sidewalk, true);

        RouteSurface("South_Approach", new Vector3(-21, 0, -67), new Vector3(-21, 0, -22), ground, path, stripe);
        RouteSurface("South_Cross_Street", new Vector3(-21, 0, -22), new Vector3(21, 0, -22), ground, path, stripe);
        RouteSurface("Atrium_East_Street", new Vector3(21, 0, -22), new Vector3(21, 0, 22), ground, path, stripe);
        RouteSurface("North_Cross_Street", new Vector3(21, 0, 22), new Vector3(-21, 0, 22), ground, path, stripe);
        RouteSurface("North_Approach", new Vector3(-21, 0, 22), new Vector3(-21, 0, 67), ground, path, stripe);
        foreach (var x in new[] { -21, 21 })
        foreach (var z in new[] { -22, 22 })
            CreateCube($"Junction_{x}_{z}", ground, new Vector3(x, 0.011f, z),
                new Vector3(7, 0.014f, 7), path, false);

        var lighting = Group("Lighting", parent);
        var sun = Group("Sun", lighting).gameObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.35f;
        sun.color = new Color(1f, 0.95f, 0.88f);
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(48, -33, 0);
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.58f, 0.70f, 0.86f);
        RenderSettings.ambientEquatorColor = new Color(0.39f, 0.47f, 0.58f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.35f, 0.40f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 145;
        RenderSettings.fogEndDistance = 340;
        RenderSettings.fogColor = new Color(0.57f, 0.72f, 0.83f);

        var camera = Group("Overview_Camera", lighting).gameObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = RenderSettings.fogColor;
        camera.fieldOfView = 48;
        camera.farClipPlane = 365;
        camera.transform.position = new Vector3(-105, 143, -147);
        camera.transform.LookAt(new Vector3(0, 13, 9));
    }

    private static void RouteSurface(string name, Vector3 start, Vector3 end, Transform parent,
        Material paving, Material stripe)
    {
        var segment = Group(name, parent);
        segment.position = (start + end) / 2;
        segment.rotation = Quaternion.LookRotation(end - start);
        var length = Vector3.Distance(start, end);
        CreateCube("Paving", segment, new Vector3(0, 0.011f, 0), new Vector3(7, 0.014f, length - 7), paving, false);
        foreach (var x in new[] { -3.2f, 3.2f })
            CreateCube(x < 0 ? "Left_Inlay" : "Right_Inlay", segment, new Vector3(x, 0.028f, 0),
                new Vector3(0.10f, 0.012f, length - 8), stripe, false);
    }

    private static void PlaceBuilding(Lot lot, Transform parent, StageMaterials materials)
    {
        PlaceObstacle(lot.Name, lot.Prefab, parent, lot.Center, lot.Size, lot.Yaw, lot.Color, materials);
    }

    private static void PlaceObstacle(string name, string path, Transform parent, Vector3 center, Vector3 size,
        float yaw, Palette color, StageMaterials materials)
    {
        var anchor = Group(name, parent);
        anchor.localPosition = center;
        var instance = Instantiate(path, parent.gameObject.scene);
        instance.transform.SetParent(anchor, false);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.Euler(0, yaw, 0);

        // HDRP decal projector children have missing scripts in this URP project.
        // Remove only those leaves as scene overrides, keeping the building and nested mesh links.
        foreach (var child in instance.GetComponentsInChildren<Transform>(true))
        {
            if (!child || child.childCount != 0 || child.GetComponent<Renderer>() ||
                GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0)
                continue;
            var original = PrefabUtility.GetCorrespondingObjectFromOriginalSource(child.gameObject);
            if (original && AssetDatabase.GetAssetPath(original) == Pack + "Decal Projector.prefab")
                Undo.DestroyObjectImmediate(child.gameObject);
        }

        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is MeshRenderer mesh && mesh.GetComponent<MeshFilter>()?.sharedMesh)
            {
                var source = mesh.sharedMaterials;
                mesh.sharedMaterials = source.Select(m => materials.FromSource(m, color)).ToArray();
                if (color == Palette.Skyline)
                    mesh.shadowCastingMode = ShadowCastingMode.Off;
                PrefabUtility.RecordPrefabInstancePropertyModifications(mesh);
            }
            else if (renderer.enabled)
            {
                renderer.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
        {
            if (!collider.enabled)
                continue;
            collider.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
        }

        // Fit in prefab-local axes first, then center using the real rotated render bounds.
        var bounds = RenderBounds(instance);
        var quarterTurn = Mathf.RoundToInt(yaw / 90f) % 2 != 0;
        var ratio = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
        if (quarterTurn)
            ratio = new Vector3(ratio.z, ratio.y, ratio.x);
        instance.transform.localScale = Vector3.Scale(instance.transform.localScale, ratio);
        bounds = RenderBounds(instance);
        instance.transform.position += anchor.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);

        bounds = RenderBounds(instance);
        var obstacle = anchor.gameObject.AddComponent<BoxCollider>();
        obstacle.size = bounds.size;
        obstacle.center = anchor.InverseTransformPoint(bounds.center);
        GameObjectUtility.SetStaticEditorFlags(anchor.gameObject, StaticEditorFlags.BatchingStatic);
        foreach (var renderer in MeshRenderers(instance))
        {
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic);
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer.gameObject);
        }
    }

    private static IEnumerable<MeshRenderer> MeshRenderers(GameObject root) =>
        root.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && r.GetComponent<MeshFilter>()?.sharedMesh);

    private static Bounds RenderBounds(GameObject root)
    {
        var renderers = MeshRenderers(root).ToArray();
        if (renderers.Length == 0)
            throw new InvalidOperationException(root.name + " has no active mesh renderers.");
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1))
            bounds.Encapsulate(renderer.bounds);
        if (Mathf.Min(bounds.size.x, bounds.size.y, bounds.size.z) < 0.01f)
            throw new InvalidOperationException(root.name + " has degenerate mesh bounds.");
        return bounds;
    }

    private static GameObject Instantiate(string relativePath, Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + relativePath);
        if (!prefab)
            throw new InvalidOperationException("Missing imported prefab: " + Pack + relativePath);
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
    }

    private static Transform Group(string name, Transform parent)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    private static GameObject CreateCube(string name, Transform parent, Vector3 center, Vector3 size, Material material,
        bool solid)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = center;
        cube.transform.localScale = size;
        cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!solid)
            UnityEngine.Object.DestroyImmediate(cube.GetComponent<BoxCollider>());
        GameObjectUtility.SetStaticEditorFlags(cube, StaticEditorFlags.BatchingStatic);
        return cube;
    }

    private static void CreateReferencePoints(Transform parent)
    {
        var spawn = new Vector3(-21, 10, -67);
        var southWest = new Vector3(-21, 13, -22);
        var southEast = new Vector3(21, 16, -22);
        var northEast = new Vector3(21, 19, 22);
        var northWest = new Vector3(-21, 17, 22);
        var finish = new Vector3(-21, 14, 67);
        Route(parent, "Main_Route", ("Start_DroneSpawn", spawn), ("South_West_Turn", southWest),
            ("South_East_Turn", southEast), ("North_East_Turn", northEast), ("North_West_Turn", northWest),
            ("Finish", finish));
        Route(parent, "Alternate_West_Alley", ("South_Junction", southWest), ("North_Junction", northWest));
        Route(parent, "Alternate_East_Alley", ("South_Concourse", spawn),
            ("East_Approach", new Vector3(21, 11, -67)), ("South_Junction", southEast),
            ("North_Junction", northEast), ("East_Exit", new Vector3(21, 14, 67)), ("North_Concourse", finish));
        Route(parent, "Alternate_Rooftop", ("South_Junction", southEast), ("Climb", new Vector3(21, 38, -22)),
            ("Above_Atrium_South", new Vector3(0, 38, -22)), ("Above_Atrium_North", new Vector3(0, 38, 22)),
            ("Descent_Approach", new Vector3(-21, 38, 22)), ("North_Junction", northWest));
    }

    private static void Route(Transform parent, string name, params (string name, Vector3 point)[] points)
    {
        var route = Group(name, parent);
        for (var i = 0; i < points.Length; i++)
        {
            var marker = Group($"{i + 1:00}_{points[i].name}", route);
            marker.position = points[i].point;
            var direction = i < points.Length - 1 ? points[i + 1].point - marker.position
                : marker.position - points[i - 1].point;
            marker.rotation = Quaternion.LookRotation(direction,
                Mathf.Abs(direction.normalized.y) > 0.99f ? Vector3.forward : Vector3.up);
        }
    }

    [MenuItem("Aerogate/Skyline/Validate Open Stage01")]
    public static void ValidateOpenStage() => Validate(SceneManager.GetSceneByPath(ScenePath));

    public static void VerifySavedStage()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Validate(scene);
    }

    private static void Validate(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            throw new InvalidOperationException("Open the Stage01 Skyline scene before validation.");
        var stage = scene.GetRootGameObjects().Single(g => g.name == "Stage01_Skyline").transform;
        Physics.SyncTransforms();
        var obstacles = new[] { "02_City_Blocks", "03_Background_Skyline", "04_Utility_Props" }
            .SelectMany(group => stage.Find(group).GetComponentsInChildren<BoxCollider>())
            .Where(c => c.enabled).ToArray();
        var solid = stage.GetComponentsInChildren<Collider>().Where(c =>
            c.enabled && !c.isTrigger && !c.attachedRigidbody && !c.CompareTag("SafePad")).ToArray();
        ValidateFlightSetup(stage, obstacles);
        var terminalColliders = stage.Find("02_City_Blocks/Terminal_Buildings").GetComponentsInChildren<BoxCollider>();
        var hull = stage.Find("06_Flight_Setup").GetComponentInChildren<DroneController>().GetComponent<BoxCollider>();
        var horizontalHull = new Vector2(hull.bounds.extents.x, hull.bounds.extents.z).magnitude + 0.15f;
        var terminalClearance = new Vector3(horizontalHull, hull.bounds.extents.y + 0.15f, horizontalHull);
        foreach (var obstacle in obstacles)
        {
            var instance = obstacle.transform.GetChild(0).gameObject;
            if (!PrefabUtility.IsPartOfPrefabInstance(instance) || !PrefabUtility.GetCorrespondingObjectFromSource(instance))
                throw new InvalidOperationException(obstacle.name + " lost its imported prefab link.");
            var visual = RenderBounds(instance);
            var collider = obstacle.bounds;
            if (!Near(collider.min, visual.min) || !Near(collider.max, visual.max))
                throw new InvalidOperationException(obstacle.name + " collider does not fit its exterior bounds.");
            if (obstacle.GetComponentsInChildren<Collider>().Count(c => c.enabled) != 1)
                throw new InvalidOperationException(obstacle.name + " has duplicate collision geometry.");
            var above = new Vector3(collider.center.x, collider.max.y + 1, collider.center.z);
            if (!obstacle.Raycast(new Ray(above, Vector3.down), out _, 2))
                throw new InvalidOperationException(obstacle.name + " did not register a roof collision.");
        }
        for (var i = 0; i < obstacles.Length; i++)
        for (var j = i + 1; j < obstacles.Length; j++)
            if (obstacles[i].bounds.Intersects(obstacles[j].bounds))
                throw new InvalidOperationException($"Overlapping obstacles: {obstacles[i].name}, {obstacles[j].name}");

        var segments = 0;
        foreach (Transform route in stage.Find("05_Integration_References"))
        {
            var markers = route.Cast<Transform>().ToArray();
            if (markers.Length < 2 || markers.Any(m => m.GetComponents<Component>().Length != 1))
                throw new InvalidOperationException(route.name + " must contain empty route references.");

            for (var i = 1; i < markers.Length; i++)
            {
                // Expand solids for a conservative swept sphere, including both ends of each turn.
                var start = markers[i - 1].position;
                var end = markers[i].position;
                var ray = new Ray(start, end - start);
                foreach (var collider in solid)
                {
                    var padded = collider.bounds;
                    // The terminal roofs deliberately sit under the safe decks. Check the
                    // drone's complete turning envelope there and keep 3 m elsewhere.
                    padded.Expand(2 * (terminalColliders.Contains(collider) ? terminalClearance : Vector3.one * FlightRadius));
                    if (padded.Contains(start) || padded.IntersectRay(ray, out var distance) &&
                        distance <= Vector3.Distance(start, end))
                        throw new InvalidOperationException($"{route.name} segment {i} is too close to {collider.name}.");
                }
                segments++;
            }
        }

        var renderers = MeshRenderers(stage.gameObject).ToArray();
        var usedMaterials = renderers.SelectMany(r => r.sharedMaterials).Distinct().ToArray();
        var incompatible = usedMaterials.Where(m => !IsUrpLit(m)).ToArray();
        if (incompatible.Length > 0)
            throw new InvalidOperationException("Skyline has missing or incompatible materials: " +
                string.Join(", ", incompatible.Select(m => m ? m.name : "<unassigned>")));
        var missingScripts = stage.GetComponentsInChildren<Transform>(true)
            .Where(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0).ToArray();
        if (missingScripts.Length > 0)
            throw new InvalidOperationException($"Skyline has {missingScripts.Length} objects with missing scripts: " +
                string.Join(", ", missingScripts.Take(5).Select(t => t.parent.name + "/" + t.name)));
        var triangles = renderers.Sum(r => TriangleCount(r.GetComponent<MeshFilter>().sharedMesh));
        Debug.Log($"Skyline validated: {obstacles.Length} linked physical obstacles, {segments} clear segments " +
            $"({FlightRadius:F1} m general clearance, hull clearance over terminal roofs), {renderers.Length} enabled mesh renderers, {triangles:N0} mesh triangles, " +
            $"{usedMaterials.Length} shared URP materials.");
    }

    private static void ValidateFlightSetup(Transform stage, BoxCollider[] obstacles)
    {
        var setup = stage.Find("06_Flight_Setup");
        var spawn = stage.Find("05_Integration_References/Main_Route/01_Start_DroneSpawn");
        var finish = stage.Find("05_Integration_References/Main_Route/06_Finish");
        var drone = setup.GetComponentInChildren<DroneController>();
        var body = drone.GetComponent<Rigidbody>();
        var hull = drone.GetComponent<BoxCollider>();
        var trigger = setup.GetComponentInChildren<FinishZone>().GetComponent<BoxCollider>();
        var manager = setup.GetComponentInChildren<GameManager>();
        var visualBounds = RenderBounds(drone.transform.Find("VisualModel").gameObject);
        var spawnPad = setup.Find("Spawn_Pad/Deck").GetComponent<BoxCollider>();
        var finishPad = setup.Find("Finish_Pad/Deck").GetComponent<BoxCollider>();
        if (!PrefabUtility.GetCorrespondingObjectFromSource(drone.gameObject) || !drone.CompareTag("Player") ||
            !Near(drone.transform.position, spawn.position) || !Near(drone.transform.forward, Vector3.ProjectOnPlane(spawn.forward, Vector3.up).normalized) ||
            body.useGravity || body.isKinematic || hull.isTrigger || hull.bounds.Intersects(spawnPad.bounds) ||
            !Near(visualBounds.center, hull.bounds.center) || visualBounds.size.x > hull.bounds.size.x + 0.02f ||
            visualBounds.size.z > hull.bounds.size.z + 0.02f ||
            !spawnPad.CompareTag("SafePad") || !finishPad.CompareTag("SafePad") || spawnPad.isTrigger || finishPad.isTrigger ||
            stage.GetComponentsInChildren<Camera>().Count(camera => camera.enabled) != 1 ||
            !drone.GetComponentInChildren<Camera>().enabled)
            throw new InvalidOperationException("Skyline has an invalid player drone or safe deck.");
        if (!trigger.isTrigger || !trigger.bounds.Contains(finish.position) || obstacles.Any(c => c.bounds.Intersects(trigger.bounds)))
            throw new InvalidOperationException("Skyline has an obstructed or misaligned finish trigger.");
        if (!manager.retryStartsCourse || manager.totalRings != 0 || !manager.uiManager ||
            !manager.uiManager.startPanel || !manager.uiManager.endPanel ||
            setup.GetComponentsInChildren<EventSystem>(true).Length != 1)
            throw new InvalidOperationException("Skyline has an invalid menu or Retry setup.");
        if (!SupportsDeck(stage, "Launch_Terminal", spawnPad) || !SupportsDeck(stage, "Arrival_Terminal", finishPad))
            throw new InvalidOperationException("A Skyline terminal does not meet its roof deck.");
    }

    private static bool SupportsDeck(Transform stage, string name, BoxCollider deck)
    {
        var roof = stage.Find("02_City_Blocks/Terminal_Buildings/" + name).GetComponent<BoxCollider>().bounds;
        return Mathf.Abs(roof.center.x - deck.bounds.center.x) < 0.05f &&
            Mathf.Abs(roof.center.z - deck.bounds.center.z) < 0.05f &&
            Mathf.Abs(roof.max.y - deck.bounds.min.y) < 0.05f;
    }

    private static bool IsUrpLit(Material material) =>
        material && material.shader && material.shader.isSupported &&
        material.shader.name == "Universal Render Pipeline/Lit";

    private static long TriangleCount(Mesh mesh)
    {
        long count = 0;
        for (var i = 0; i < mesh.subMeshCount; i++)
            if (mesh.GetTopology(i) == MeshTopology.Triangles)
                count += mesh.GetIndexCount(i) / 3;
        return count;
    }

    private static bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 0.01f;

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }

    private sealed class StageMaterials
    {
        private readonly Shader shader;
        private readonly Dictionary<(Material, Palette), Material> variants = new();

        public StageMaterials(Shader shader) => this.shader = shader;

        public Material Surface(string name, int color) => Create(name, Hex(color), 0f, 0.29f);

        public Material FromSource(Material source, Palette palette)
        {
            var key = (source, palette);
            if (variants.TryGetValue(key, out var result))
                return result;

            var name = source ? source.name : "plain";
            var surface = name.ToLowerInvariant();
            var glass = surface.Contains("window");
            var neutral = surface.Contains("metal") || surface.Contains("plastic") || surface.Contains("roof");
            var baseColor = glass ? Hex(0x385B73)
                : neutral ? Hex(0x778C98)
                : Color.Lerp(Color.white, Tint(palette), surface.Contains("concrate") ? 0.78f : 0.63f);
            if (surface.Contains("light"))
                baseColor = Hex(0xCCE5EA);
            var saved = source ? new SerializedObject(source) : null;
            var sourceColor = SavedProperty(saved, "m_Colors", "_BaseColor");
            if (sourceColor != null && !glass && !neutral)
                baseColor *= Color.Lerp(Color.white, sourceColor.colorValue, 0.22f);

            var assetName = name + "_" + palette;
            if (source && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long fileId))
                assetName += "_" + guid[..8] + "_" + fileId;
            var metallic = glass ? 0.14f
                : Mathf.Clamp(SavedProperty(saved, "m_Floats", "_Metallic")?.floatValue ?? 0, 0, 0.45f);
            result = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{assetName}.mat");
            if (result)
            {
                variants.Add(key, result);
                return result;
            }
            result = Create(assetName, baseColor, metallic, glass ? 0.76f : 0.33f);
            // Reuse the authored albedo and normal maps while mapping the HDRP properties to URP Lit.
            if (source)
            {
                TransferTexture(saved, "_BaseColorMap", result, "_BaseMap");
                if (SavedProperty(saved, "m_Floats", "_AlphaCutoffEnable")?.floatValue > 0.5f)
                {
                    result.SetFloat("_AlphaClip", 1);
                    result.SetFloat("_Cutoff", SavedProperty(saved, "m_Floats", "_AlphaCutoff")?.floatValue ?? 0.5f);
                    result.EnableKeyword("_ALPHATEST_ON");
                    result.SetOverrideTag("RenderType", "TransparentCutout");
                    result.renderQueue = (int)RenderQueue.AlphaTest;
                }
                if (TransferTexture(saved, "_NormalMap", result, "_BumpMap"))
                {
                    result.EnableKeyword("_NORMALMAP");
                    result.SetFloat("_BumpScale", Mathf.Clamp(
                        SavedProperty(saved, "m_Floats", "_NormalScale")?.floatValue ?? 0.65f, 0.15f, 1f));
                }
            }
            variants.Add(key, result);
            return result;
        }

        private Material Create(string name, Color color, float metallic, float smoothness)
        {
            var path = $"{MaterialFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing)
                return existing;

            var material = new Material(shader) { name = name, enableInstancing = true };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static SerializedProperty SavedProperty(SerializedObject source, string collection, string name)
        {
            var entries = source?.FindProperty("m_SavedProperties." + collection);
            if (entries == null)
                return null;
            for (var i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("first").stringValue == name)
                    return entry.FindPropertyRelative("second");
            }
            return null;
        }

        private static bool TransferTexture(SerializedObject source, string sourceProperty, Material target, string property)
        {
            var entry = SavedProperty(source, "m_TexEnvs", sourceProperty);
            var texture = entry?.FindPropertyRelative("m_Texture").objectReferenceValue as Texture;
            if (!texture)
                return false;
            target.SetTexture(property, texture);
            target.SetTextureScale(property, entry.FindPropertyRelative("m_Scale").vector2Value);
            target.SetTextureOffset(property, entry.FindPropertyRelative("m_Offset").vector2Value);
            EditorUtility.SetDirty(target);
            return true;
        }

        private static Color Tint(Palette palette) => palette switch
        {
            Palette.Ice => Hex(0xA1C6EA),
            Palette.Teal => Hex(0x65BDBA),
            Palette.Coral => Hex(0xCF9181),
            Palette.Lilac => Hex(0xA7A6D2),
            Palette.Amber => Hex(0xDCC18C),
            _ => Hex(0x9AAAB9)
        };

        private static Color Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}

