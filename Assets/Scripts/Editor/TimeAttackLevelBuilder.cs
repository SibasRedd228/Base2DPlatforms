using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Crea la escena del curso una sola vez, con los sprites que ya trae el proyecto.
/// No forma parte de la partida: Unity no lo incluye en el build.
/// Menú: Curso → Crear nivel Time Attack.
/// </summary>
[InitializeOnLoad]
public static class TimeAttackLevelBuilder
{
    const string ScenePath = "Assets/Scenes/TimeAttack.unity";
    const float Tile = 0.7f;

    static TimeAttackLevelBuilder()
    {
        EditorApplication.delayCall += TryBuild;
    }

    static void TryBuild()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryBuild;
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        bool sceneMissing = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null;
        if (sceneMissing && !SessionState.GetBool("TimeAttackSkipped", false) && SceneLooksEmpty())
            Build();

        EnsureClassicInput();
        EnsureLevelExtras();
    }

    [MenuItem("Curso/Crear nivel Time Attack")]
    public static void BuildFromMenu()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            bool replace = EditorUtility.DisplayDialog(
                "Time Attack",
                "La escena TimeAttack ya existe. ¿Crearla de nuevo?",
                "Sí",
                "No");
            if (!replace)
                return;
        }

        Build();
        EnsureClassicInput();
    }

    static bool SceneLooksEmpty()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        // Una escena ya guardada (SampleScene, MainScene) no se sustituye sola.
        // Untitled sí: es la escena nueva que el usuario tiene abierta.
        if (!string.IsNullOrEmpty(scene.path))
        {
            Debug.Log("Time Attack: escena abierta " + scene.path + ". Menú Curso → Crear nivel Time Attack.");
            return false;
        }

        return true;
    }

    public static void Build()
    {
        Sprite grass = LoadSprite("Assets/Platformer Assets Base/PNG/Tiles/grassMid.png");
        Sprite dirt = LoadSprite("Assets/Platformer Assets Base/PNG/Tiles/dirtCenter.png");
        Sprite stone = LoadSprite("Assets/Platformer Assets Base/PNG/Tiles/stoneMid.png");
        Sprite stoneUnder = LoadSprite("Assets/Platformer Assets Base/PNG/Tiles/stoneCenter.png");
        Sprite castle = LoadSprite("Assets/Platformer Assets Base/PNG/Tiles/castleMid.png");
        Sprite castleUnder = LoadSprite("Assets/Platformer Assets Base/PNG/Tiles/castleCenter.png");
        Sprite playerSprite = LoadSprite("Assets/Platformer Assets Base/PNG/Player/p1_stand.png");
        Sprite flag = LoadSprite("Assets/Platformer Assets Base/PNG/Items/flagGreen.png");
        Sprite flagIdle = LoadSprite("Assets/Platformer Assets Base/PNG/Items/flagRed.png");
        Sprite flagUsed = LoadSprite("Assets/Platformer Assets Base/PNG/Items/flagYellow.png");
        Sprite bush = LoadSprite("Assets/Platformer Assets Base/PNG/Items/bush.png");
        Sprite plant = LoadSprite("Assets/Platformer Assets Base/PNG/Items/plant.png");
        Sprite rock = LoadSprite("Assets/Platformer Assets Base/PNG/Items/rock.png");
        Sprite fence = LoadSprite("Assets/Platformer Assets Base/PNG/Tiles/fence.png");
        Sprite cloud = LoadSprite("Assets/Platformer Assets Base/PNG/Items/cloud1.png");
        Sprite cloudB = LoadSprite("Assets/Platformer Assets Base/PNG/Items/cloud2.png");

        if (grass == null || playerSprite == null || flag == null || flagIdle == null)
        {
            Debug.LogError("Time Attack: no se encontraron los sprites del pack. El nivel no se creó.");
            return;
        }

        EnsureTagAndLayer();

        // Guardar sin diálogo: si la escena corta está sucia, NewScene se queda esperando al usuario.
        EditorSceneManager.SaveOpenScenes();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        GameObject sun = GameObject.Find("Directional Light");
        if (sun != null)
            UnityEngine.Object.DestroyImmediate(sun);

        CreateLight();

        Transform ground = new GameObject("Ground").transform;
        // Dos bifurcaciones. Saltar sube al camino alto; no saltar cae al bajo.
        // Los dos caminos se vuelven a juntar. Un escalón sube 1.4 como máximo.
        // Prado compartido.
        SolidRow(ground, grass, dirt, 0, 12, 0f);
        // Camino alto: puente. Un hueco (27-28) deja caer a la hondonada.
        SolidRow(ground, grass, null, 15, 15, 1.4f);
        SolidRow(ground, grass, null, 16, 17, 2.8f);
        SolidRow(ground, grass, null, 18, 26, 4.2f);
        SolidRow(ground, castle, null, 23, 24, 7.0f);
        SolidRow(ground, grass, null, 29, 32, 4.2f);
        // Camino bajo: hondonada debajo del puente.
        SolidRow(ground, stone, stoneUnder, 13, 34, -2.1f);
        // Escaleras del camino bajo hasta la plaza común.
        SolidRow(ground, stone, null, 35, 35, -0.7f);
        SolidRow(ground, stone, null, 36, 36, 0.7f);
        SolidRow(ground, stone, null, 37, 48, 1.4f);
        // Segunda bifurcación: torre arriba, cueva abajo.
        SolidRow(ground, castle, null, 51, 51, 2.8f);
        SolidRow(ground, castle, null, 52, 52, 4.2f);
        SolidRow(ground, castle, null, 53, 57, 5.6f);
        SolidRow(ground, castle, null, 61, 64, 5.6f);
        SolidRow(ground, stone, stoneUnder, 49, 64, -2.1f);
        // Techo bajo: se camina, no se salta. El hueco 58-60 es para los pinchos.
        SolidRow(ground, stone, null, 54, 57, 0.7f);
        SolidRow(ground, stone, null, 61, 62, 0.7f);
        SolidRow(ground, stone, null, 65, 65, -0.7f);
        SolidRow(ground, stone, null, 66, 66, 0.7f);
        SolidRow(ground, grass, null, 67, 67, 2.1f);
        SolidRow(ground, grass, dirt, 68, 94, 2.8f);
        Column(ground, castle, 78, 0f, 2.1f);
        Column(ground, castle, 88, 0f, 2.1f);

        Transform decor = new GameObject("Decor").transform;
        PlaceDecor(decor, bush, 2, 0f);
        PlaceDecor(decor, plant, 4, 0f);
        PlaceDecor(decor, bush, 8, 0f);
        PlaceDecor(decor, fence, 18, 4.2f);
        PlaceDecor(decor, bush, 31, 4.2f);
        PlaceDecor(decor, rock, 16, -2.1f);
        PlaceDecor(decor, rock, 34, -2.1f);
        PlaceDecor(decor, fence, 55, 5.6f);
        PlaceDecor(decor, rock, 64, -2.1f);
        PlaceDecor(decor, bush, 72, 2.8f);
        PlaceDecor(decor, plant, 89, 2.8f);
        PlaceDecor(decor, bush, 93, 2.8f);
        PlaceCloud(decor, cloud, 3f, 4.8f);
        PlaceCloud(decor, cloudB, 18f, 9.2f);
        PlaceCloud(decor, cloud, 28f, 1.2f);
        PlaceCloud(decor, cloudB, 44f, 6.2f);
        PlaceCloud(decor, cloud, 56f, 9.4f);
        PlaceCloud(decor, cloudB, 78f, 6.4f);
        PlaceCloud(decor, cloud, 90f, 6.8f);

        new GameObject("LevelMarker_v10");

        GameObject player = CreatePlayer(playerSprite);
        CreateCheckpoint("Checkpoint1", flagIdle, flagUsed, 11, 0f);
        CreateCheckpoint("Checkpoint2", flagIdle, flagUsed, 14, -2.1f);
        CreateCheckpoint("Checkpoint3", flagIdle, flagUsed, 20, 4.2f);
        CreateCheckpoint("Checkpoint4", flagIdle, flagUsed, 40, 1.4f);
        CreateCheckpoint("Checkpoint5", flagIdle, flagUsed, 54, 5.6f);
        CreateCheckpoint("Checkpoint6", flagIdle, flagUsed, 49, -2.1f);
        CreateCheckpoint("Checkpoint7", flagIdle, flagUsed, 74, 2.8f);
        CreateFinish(flag, 90, 2.8f);

        CreateCamera(player.transform);
        CreateEnemies();
        CreateUi();
        int collectibles = PlaceKeptExtras();
        TimerManager hud = UnityEngine.Object.FindAnyObjectByType<TimerManager>();
        if (hud != null)
        {
            hud.collectibleTotal = collectibles;
            if (hud.collectibleText != null)
                hud.collectibleText.text = "0/" + collectibles;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(item => item.path == ScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        EditorSceneManager.playModeStartScene = sceneAsset;

        AssetDatabase.SaveAssets();
        Debug.Log("Time Attack: escena guardada en " + ScenePath);
    }

    static void Column(Transform parent, Sprite sprite, int tile, float yBottom, float yTop)
    {
        if (sprite == null)
            return;

        int steps = Mathf.RoundToInt((yTop - yBottom) / Tile);
        for (int step = 0; step <= steps; step++)
        {
            float y = yBottom + step * Tile;
            CreateTile(parent, sprite, "Pillar_" + tile + "_" + y.ToString("0.0"), tile * Tile, y);
        }
    }

    static void SolidRow(Transform parent, Sprite top, Sprite under, int from, int to, float y, Sprite left = null, Sprite right = null)
    {
        if (top == null)
            return;

        for (int i = from; i <= to; i++)
        {
            Sprite use = top;
            if (i == from && left != null)
                use = left;
            else if (i == to && right != null)
                use = right;

            float x = i * Tile;
            CreateTile(parent, use, "Tile_" + i + "_" + y.ToString("0.0"), x, y);
            if (under != null)
                CreateTile(parent, under, "Dirt_" + i + "_" + y.ToString("0.0"), x, y - Tile);
        }
    }

    static void CreateTile(Transform parent, Sprite sprite, string name, float x, float y)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, y, 0f);
        go.layer = 6;
        go.isStatic = true;

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 0;

        var collider = go.AddComponent<BoxCollider2D>();
        collider.size = sprite.bounds.size;
    }

    static GameObject CreatePlayer(Sprite sprite)
    {
        var go = new GameObject("Player");
        go.tag = "Player";
        go.transform.position = new Vector3(Tile, 1.35f, 0f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 10;

        var capsule = go.AddComponent<CapsuleCollider2D>();
        capsule.size = new Vector2(0.4f, 0.86f);
        capsule.offset = new Vector2(0f, -0.02f);
        capsule.isTrigger = false;

        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 3.5f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.linearDamping = 0.4f;

        var feet = new GameObject("GroundCheck");
        feet.transform.SetParent(go.transform, false);
        feet.transform.localPosition = new Vector3(0f, -0.5f, 0f);

        var player = go.AddComponent<PlayerController>();
        player.groundCheck = feet.transform;
        player.groundLayer = 1 << 6;
        player.groundCheckRadius = 0.1f;
        player.moveSpeed = 6.5f;
        player.jumpForce = 13f;
        player.gravityScale = 3.5f;
        player.drag = 0.4f;
        player.fallLimitY = -6f;
        return go;
    }

    static void CreateCheckpoint(string name, Sprite sprite, Sprite usedSprite, int tile, float platformY, int gemSlot = -1)
    {
        if (sprite == null)
            return;

        var go = new GameObject(name);
        float y = platformY + Tile * 0.5f + sprite.bounds.extents.y + 0.02f;
        go.transform.position = new Vector3(tile * Tile, y, 0f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 8;

        var collider = go.AddComponent<BoxCollider2D>();
        collider.size = sprite.bounds.size;
        collider.isTrigger = true;

        var checkpoint = go.AddComponent<Checkpoint>();
        checkpoint.timeBonus = 15f;
        checkpoint.usedSprite = usedSprite;
        checkpoint.hudGem = gemSlot;
    }

    static void CreateFinish(Sprite sprite, int tile, float platformY)
    {
        var go = new GameObject("Finish");
        float y = platformY + Tile * 0.5f + sprite.bounds.extents.y;
        go.transform.position = new Vector3(tile * Tile, y, 0f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 8;

        var collider = go.AddComponent<BoxCollider2D>();
        collider.size = sprite.bounds.size;
        collider.isTrigger = true;

        go.AddComponent<FinishPoint>();
    }

    static void PlaceDecor(Transform parent, Sprite sprite, int tile, float platformY)
    {
        if (sprite == null)
            return;

        var go = new GameObject("Bush_" + tile);
        go.transform.SetParent(parent, true);
        float y = platformY + Tile * 0.5f + sprite.bounds.extents.y - 0.05f;
        go.transform.position = new Vector3(tile * Tile, y, 0f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 2;
    }

    static void PlaceCloud(Transform parent, Sprite sprite, float x, float y)
    {
        if (sprite == null)
            return;

        var go = new GameObject("Cloud");
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, y, 0f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = -5;
    }

    static void EnsureLevelExtras()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += EnsureLevelExtras;
            return;
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Scene scene = EditorSceneManager.GetActiveScene();
        string path = scene.path.Replace('\\', '/');
        if (path != ScenePath)
        {
            bool backupOrNew = string.IsNullOrEmpty(path) || path.Contains("__Backupscenes");
            if (!backupOrNew || AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                return;

            // Tras un domain reload Unity a veces deja abierta la escena de backup.
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        if (GameObject.Find("LevelMarker_v10") == null)
        {
            Build();
            return;
        }

        bool changed = false;

        GameObject paintedSky = GameObject.Find("Background");
        if (paintedSky != null)
        {
            paintedSky.SetActive(false);
            changed = true;
        }

        Camera cam = Camera.main;
        Color sky = new Color(0.53f, 0.8f, 0.98f, 1f);
        if (cam != null && (cam.clearFlags != CameraClearFlags.SolidColor || cam.backgroundColor != sky))
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = sky;
            changed = true;
        }

        if (UnityEngine.Object.FindAnyObjectByType<Enemy>(FindObjectsInactive.Exclude) == null)
        {
            CreateEnemies();
            changed = true;
        }

        GameObject timerObject = GameObject.Find("TimerText");
        if (timerObject != null)
        {
            var label = timerObject.GetComponent<UnityEngine.UI.Text>();
            if (label != null && label.text.IndexOf("Tiempo", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                label.text = "150.0";
                changed = true;
            }
        }

        if (!changed)
            return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Time Attack: escena actualizada.");
    }

    static void CreateEnemies()
    {
        Sprite walkA = LoadSprite("Assets/Platformer Assets Base/PNG/Enemies/slimeWalk1.png");
        Sprite walkB = LoadSprite("Assets/Platformer Assets Base/PNG/Enemies/slimeWalk2.png");
        Sprite dead = LoadSprite("Assets/Platformer Assets Base/PNG/Enemies/slimeDead.png");
        if (walkA == null)
        {
            Debug.LogError("Time Attack: no está el sprite del slime.");
            return;
        }

        Sprite snailA = LoadSprite("Assets/Platformer Assets Base/PNG/Enemies/snailWalk1.png");
        Sprite snailB = LoadSprite("Assets/Platformer Assets Base/PNG/Enemies/snailWalk2.png");
        Sprite shell = LoadSprite("Assets/Platformer Assets Base/PNG/Enemies/snailShell.png");

        Sprite flyA = LoadSprite("Assets/Platformer Assets Base/PNG/Enemies/flyFly1.png");
        Sprite flyB = LoadSprite("Assets/Platformer Assets Base/PNG/Enemies/flyFly2.png");
        Sprite flyDead = LoadSprite("Assets/Platformer Assets Base/PNG/Enemies/flyDead.png");

        Transform parent = new GameObject("Enemies").transform;
        CreateEnemy(parent, walkA, walkB, dead, 6, 0f, 1);
        CreateEnemy(parent, snailA != null ? snailA : walkA, snailB != null ? snailB : walkB, shell != null ? shell : dead, 10, 0f, -1);
        CreateEnemy(parent, walkA, walkB, dead, 20, 4.2f, 1, 1.5f, false, false, 18f * Tile, 22f * Tile);
        CreateEnemy(parent, walkA, walkB, dead, 31, 4.2f, -1, 1.5f, false, false, 29f * Tile, 32f * Tile);
        CreateEnemy(parent, snailA != null ? snailA : walkA, snailB != null ? snailB : walkB, shell != null ? shell : dead, 26, -2.1f, 1, 1.4f, false, false, 21f * Tile, 33f * Tile);
        CreateEnemy(parent, walkA, walkB, dead, 44, 1.4f, -1);
        CreateEnemy(parent, walkA, walkB, dead, 63, 5.6f, 1, 1.5f, false, false, 61f * Tile, 64f * Tile);
        CreateEnemy(parent, snailA != null ? snailA : walkA, snailB != null ? snailB : walkB, shell != null ? shell : dead, 51, -2.1f, -1, 1.3f, false, false, 49f * Tile, 53f * Tile);
        CreateEnemy(parent, walkA, walkB, dead, 87, 2.8f, -1, 1.5f, false, false, 83f * Tile, 89f * Tile);

        if (flyA != null)
        {
            CreateEnemy(parent, flyA, flyB != null ? flyB : flyA, flyDead != null ? flyDead : flyA, 30, 6.6f, 1, 1.3f, true, true, 29f * Tile, 32f * Tile, 1.8f);
            CreateEnemy(parent, flyA, flyB != null ? flyB : flyA, flyDead != null ? flyDead : flyA, 55, 7.8f, -1, 1.15f, true, true, 53f * Tile, 57f * Tile, 1.8f);
            CreateEnemy(parent, flyA, flyB != null ? flyB : flyA, flyDead != null ? flyDead : flyA, 84, 5.4f, 1, 1.2f, true, true, 76f * Tile, 90f * Tile, 1.8f);
        }
    }

    static void CreateEnemy(
        Transform parent,
        Sprite walkA,
        Sprite walkB,
        Sprite dead,
        int tile,
        float platformY,
        int direction,
        float speed = 1.5f,
        bool flying = false,
        bool absoluteY = false,
        float limitLeft = 0f,
        float limitRight = 0f,
        float scale = 2.2f)
    {
        float halfHeight = walkA.bounds.extents.y * scale;
        float x = tile * Tile;
        float y = absoluteY ? platformY : platformY + Tile * 0.5f + halfHeight + 0.04f;

        var go = new GameObject("Slime");
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = new Vector3(Mathf.Abs(scale), Mathf.Abs(scale), 1f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = walkA;
        renderer.sortingOrder = 6;

        var collider = go.AddComponent<BoxCollider2D>();
        collider.size = walkA.bounds.size;
        collider.isTrigger = false;

        var body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 3f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.linearDamping = 0f;

        var enemy = go.AddComponent<Enemy>();
        enemy.moveSpeed = speed;
        enemy.bounceForce = 9f;
        enemy.startDirection = direction;
        enemy.groundLayer = 1 << 6;
        enemy.walkSpriteA = walkA;
        enemy.walkSpriteB = walkB;
        enemy.deadSprite = dead;
        enemy.flying = flying;
        enemy.leftLimit = limitLeft;
        enemy.rightLimit = limitRight;
        if (flying)
            body.gravityScale = 0f;
    }

    static void CreateLight()
    {
        var go = new GameObject("Global Light 2D");
        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;
    }

    static void CreateCamera(Transform target)
    {
        Camera camera = Camera.main;
        if (camera == null)
            return;

        camera.orthographic = true;
        camera.orthographicSize = 4.2f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.53f, 0.8f, 0.98f, 1f);
        camera.transform.position = target.position + new Vector3(0f, 1.2f, -10f);

        if (camera.GetComponent<UniversalAdditionalCameraData>() == null)
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>();

        var follow = camera.gameObject.AddComponent<CameraFollow>();
        follow.target = target;
        follow.offset = new Vector3(0f, 1.2f, -10f);
        follow.smoothTime = 0.12f;
    }

    static void CreateUi()
    {
        var managerObject = new GameObject("GameManager");
        var manager = managerObject.AddComponent<TimerManager>();
        manager.currentTime = 150f;

        var canvasObject = new GameObject("Canvas");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<StandaloneInputModule>();
        }

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        Text timer = CreateText(canvasObject.transform, "TimerText", "150.0", 36, font, TextAnchor.MiddleCenter);
        RectTransform timerRect = timer.rectTransform;
        timerRect.anchorMin = new Vector2(0.5f, 1f);
        timerRect.anchorMax = new Vector2(0.5f, 1f);
        timerRect.pivot = new Vector2(0.5f, 1f);
        timerRect.anchoredPosition = new Vector2(0f, -28f);
        timerRect.sizeDelta = new Vector2(520f, 70f);
        timer.raycastTarget = false;

        GameObject gameOver = CreatePanel(canvasObject.transform, "GameOverPanel", "Se acabó el tiempo", font, manager);
        GameObject victory = CreatePanel(canvasObject.transform, "VictoryPanel", "¡Nivel completado!", font, manager);

        manager.timerText = timer;
        manager.gameOverPanel = gameOver;
        manager.victoryPanel = victory;

        Transform message = gameOver.transform.Find("Message");
        if (message != null)
            manager.gameOverMessage = message.GetComponent<Text>();

        BuildHud(canvasObject.transform, manager);
    }

    static GameObject CreatePanel(Transform parent, string name, string message, Font font, TimerManager manager)
    {
        var panel = new GameObject(name);
        panel.transform.SetParent(parent, false);

        var rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = panel.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.72f);

        Text label = CreateText(panel.transform, "Message", message, 42, font, TextAnchor.MiddleCenter);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0.5f, 0.5f);
        labelRect.anchorMax = new Vector2(0.5f, 0.5f);
        labelRect.anchoredPosition = new Vector2(0f, 50f);
        labelRect.sizeDelta = new Vector2(800f, 90f);
        label.raycastTarget = false;

        var buttonObject = new GameObject("RestartButton");
        buttonObject.transform.SetParent(panel.transform, false);
        var buttonRect = buttonObject.AddComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = new Vector2(0f, -40f);
        buttonRect.sizeDelta = new Vector2(240f, 56f);

        var buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(0.95f, 0.78f, 0.2f);
        var button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        UnityEventTools.AddPersistentListener(button.onClick, manager.RestartLevel);

        Text buttonLabel = CreateText(buttonObject.transform, "Label", "Reintentar", 26, font, TextAnchor.MiddleCenter);
        Stretch(buttonLabel.rectTransform);
        buttonLabel.color = new Color(0.15f, 0.12f, 0.05f);
        buttonLabel.raycastTarget = false;

        panel.SetActive(false);
        return panel;
    }

    static Text CreateText(Transform parent, string name, string value, int size, Font font, TextAnchor anchor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();

        var text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = anchor;
        text.color = Color.white;
        text.text = value;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        return text;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static Sprite Art(string path)
    {
        return LoadSprite("Assets/Platformer Assets Base/PNG/" + path);
    }

    static void BuildHud(Transform canvas, TimerManager manager)
    {
        Sprite heartFull = Art("HUD/hud_heartFull.png");
        Sprite heartHalf = Art("HUD/hud_heartHalf.png");
        Sprite heartEmpty = Art("HUD/hud_heartEmpty.png");
        manager.heartFull = heartFull;
        manager.heartHalf = heartHalf;
        manager.heartEmpty = heartEmpty;

        var hearts = new UnityEngine.UI.Image[3];
        for (int i = 0; i < hearts.Length; i++)
        {
            var go = new GameObject("Heart" + i);
            go.transform.SetParent(canvas, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(24f + i * 56f, -20f);
            rect.sizeDelta = new Vector2(48f, 48f);

            var image = go.AddComponent<UnityEngine.UI.Image>();
            image.sprite = heartFull;
            image.raycastTarget = false;
            image.preserveAspect = true;
            hearts[i] = image;
        }

        manager.hearts = hearts;

        Sprite coinIcon = Art("HUD/hud_coins.png");
        var iconObject = new GameObject("CollectibleIcon");
        iconObject.transform.SetParent(canvas, false);
        var iconRect = iconObject.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(1f, 1f);
        iconRect.anchorMax = new Vector2(1f, 1f);
        iconRect.pivot = new Vector2(1f, 1f);
        iconRect.anchoredPosition = new Vector2(-148f, -20f);
        iconRect.sizeDelta = new Vector2(48f, 48f);
        var iconImage = iconObject.AddComponent<Image>();
        iconImage.sprite = coinIcon;
        iconImage.raycastTarget = false;
        iconImage.preserveAspect = true;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        Text counter = CreateText(canvas, "CollectibleText", "0/0", 32, font, TextAnchor.MiddleLeft);
        RectTransform counterRect = counter.rectTransform;
        counterRect.anchorMin = new Vector2(1f, 1f);
        counterRect.anchorMax = new Vector2(1f, 1f);
        counterRect.pivot = new Vector2(0f, 1f);
        counterRect.anchoredPosition = new Vector2(-140f, -22f);
        counterRect.sizeDelta = new Vector2(120f, 44f);
        counter.raycastTarget = false;
        var outline = counter.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.08f, 0.12f, 0.2f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        manager.collectibleText = counter;
    }

    static int PlaceKeptExtras()
    {
        Sprite spike = Art("Items/spikes.png");
        CreateHazard(spike, 18, -2.1f);
        CreateHazard(spike, 19, -2.1f);
        CreateHazard(spike, 25, 4.2f);
        CreateHazard(spike, 59, -2.1f);
        CreateHazard(spike, 60, -2.1f);
        CreateHazard(spike, 80, 2.8f);
        CreateHazard(spike, 81, 2.8f);

        Sprite springUp = Art("Items/springboardUp.png");
        Sprite springDown = Art("Items/springboardDown.png");
        CreateSpring(springUp, springDown, 21, 4.2f);
        CreateSpring(springUp, springDown, 30, -2.1f);
        CreateSpring(springUp, springDown, 63, -2.1f);

        Sprite bronze = Art("Items/coinBronze.png");
        Sprite silver = Art("Items/coinSilver.png");
        Sprite gold = Art("Items/coinGold.png");
        int count = 0;
        count += CreatePickup(bronze, 3, 0f, 2f);
        count += CreatePickup(silver, 9, 0f, 2f);
        count += CreatePickup(gold, 22, 4.2f, 3f);
        count += CreatePickup(gold, 24, 7.0f, 3f);
        count += CreatePickup(gold, 23, -2.1f, 3f);
        count += CreatePickup(silver, 33, -2.1f, 2f);
        count += CreatePickup(silver, 43, 1.4f, 2f);
        count += CreatePickup(gold, 56, 5.6f, 3f);
        count += CreatePickup(silver, 62, 5.6f, 2f);
        count += CreatePickup(bronze, 53, -2.1f, 2f);
        count += CreatePickup(gold, 58, -2.1f, 3f);
        count += CreatePickup(bronze, 76, 2.8f, 2f);
        count += CreatePickup(silver, 85, 2.8f, 2f);

        Sprite halfHeart = Art("HUD/hud_heartHalf.png");
        CreateHalfHeart(halfHeart, 7, 0f);
        CreateHalfHeart(halfHeart, 26, 4.2f);
        CreateHalfHeart(halfHeart, 28, -2.1f);
        CreateHalfHeart(halfHeart, 47, 1.4f);
        CreateHalfHeart(halfHeart, 57, 5.6f);
        CreateHalfHeart(halfHeart, 64, -2.1f);
        CreateHalfHeart(halfHeart, 79, 2.8f);
        return count;
    }

    static void CreateHazard(Sprite sprite, int tile, float platformY)
    {
        if (sprite == null)
            return;

        var go = new GameObject("Hazard");
        float half = sprite.bounds.extents.y;
        go.transform.position = new Vector3(tile * Tile, platformY + Tile * 0.5f + half, 0f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 5;

        var collider = go.AddComponent<BoxCollider2D>();
        collider.size = sprite.bounds.size * 0.7f;
        collider.isTrigger = true;
        go.AddComponent<Hazard>();
    }

    static void CreateSpring(Sprite up, Sprite down, int tile, float platformY)
    {
        if (up == null)
            return;

        var go = new GameObject("Spring");
        float half = up.bounds.extents.y;
        go.transform.position = new Vector3(tile * Tile, platformY + Tile * 0.5f + half, 0f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = up;
        renderer.sortingOrder = 5;

        var collider = go.AddComponent<BoxCollider2D>();
        collider.size = up.bounds.size;
        collider.isTrigger = false;

        var spring = go.AddComponent<SpringPad>();
        spring.bounceForce = 16f;
        spring.upSprite = up;
        spring.downSprite = down;
    }

    static int CreatePickup(Sprite sprite, int tile, float platformY, float time)
    {
        if (sprite == null)
            return 0;

        var go = new GameObject("Pickup");
        float y = platformY + Tile * 0.5f + sprite.bounds.extents.y + 0.06f;
        go.transform.position = new Vector3(tile * Tile, y, 0f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 8;

        var collider = go.AddComponent<CircleCollider2D>();
        collider.radius = Mathf.Max(0.18f, Mathf.Max(sprite.bounds.extents.x, sprite.bounds.extents.y));
        collider.isTrigger = true;

        var pickup = go.AddComponent<Pickup>();
        pickup.timeBonus = time;
        pickup.coins = 1;
        return 1;
    }

    static void CreateHalfHeart(Sprite sprite, int tile, float platformY)
    {
        if (sprite == null)
            return;

        const float scale = 1.8f;
        var go = new GameObject("HalfHeart");
        float y = platformY + Tile * 0.5f + sprite.bounds.extents.y * scale + 0.08f;
        go.transform.position = new Vector3(tile * Tile, y, 0f);
        go.transform.localScale = new Vector3(scale, scale, 1f);

        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 8;

        var collider = go.AddComponent<CircleCollider2D>();
        collider.radius = Mathf.Max(0.2f, Mathf.Max(sprite.bounds.extents.x, sprite.bounds.extents.y));
        collider.isTrigger = true;

        var pickup = go.AddComponent<Pickup>();
        pickup.halfLife = true;
    }

    static Sprite LoadSprite(string path)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        if (assets == null)
            return null;

        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] is Sprite sprite)
                return sprite;
        }

        return null;
    }

    static void EnsureTagAndLayer()
    {
        UnityEngine.Object[] tagAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (tagAssets != null && tagAssets.Length > 0)
        {
            var tagsObject = new SerializedObject(tagAssets[0]);
            SerializedProperty tags = tagsObject.FindProperty("tags");
            bool hasPlayer = false;
            for (int i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == "Player")
                    hasPlayer = true;
            }

            if (!hasPlayer)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Player";
            }

            SerializedProperty layers = tagsObject.FindProperty("layers");
            layers.GetArrayElementAtIndex(6).stringValue = "Ground";
            tagsObject.ApplyModifiedProperties();
        }

        try
        {
            InternalEditorUtility.AddTag("Player");
        }
        catch (Exception)
        {
            // El tag ya existe.
        }
    }

    static void EnsureClassicInput()
    {
        if (SessionState.GetBool("TimeAttackInputTold", false))
            return;

        // En Unity 6 el ajuste vive en PlayerSettings a través de BuildProfile.
        // 0 = Input Manager, 1 = Input System, 2 = Both.
        SerializedProperty property = GetActiveInputHandlerProperty();
        if (property == null)
        {
            Debug.LogWarning("Time Attack: no se pudo leer Active Input Handling. Ponlo en Both a mano: Edit > Project Settings > Player.");
            return;
        }

        if (property.intValue == 2)
            return;

        property.intValue = 2;
        property.serializedObject.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        SessionState.SetBool("TimeAttackInputTold", true);

        EditorUtility.DisplayDialog(
            "Time Attack",
            "El nivel está en Assets/Scenes/TimeAttack.\n\n" +
            "Hay que cerrar Unity y volver a abrir el proyecto una vez. " +
            "Este proyecto usaba solo el Input System nuevo, y el curso pide Input.GetAxis (flechas y salto).\n\n" +
            "Después de reiniciar, pulsa Play.",
            "Entendido");
    }

    static SerializedProperty GetActiveInputHandlerProperty()
    {
        FieldInfo field = typeof(BuildProfile).GetField(
            "s_GlobalPlayerSettings",
            BindingFlags.Static | BindingFlags.NonPublic);
        if (field == null)
            return null;

        var playerSettings = field.GetValue(null) as PlayerSettings;
        BuildProfile activeProfile = BuildProfile.GetActiveBuildProfile();
        if (activeProfile != null)
        {
            FieldInfo overrideField = typeof(BuildProfile).GetField(
                "m_PlayerSettings",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var overrideSettings = overrideField?.GetValue(activeProfile) as PlayerSettings;
            if (overrideSettings != null)
                playerSettings = overrideSettings;
        }

        if (playerSettings == null)
            return null;

        var serialized = new SerializedObject(playerSettings);
        return serialized.FindProperty("activeInputHandler");
    }
}
