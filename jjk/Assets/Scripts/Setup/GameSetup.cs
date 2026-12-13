using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Bootstraps the entire scene procedurally:
/// - Terrain with grass-like material
/// - Procedural humanoid character (Megumi-inspired)
/// - Third-person camera
/// - Lighting and atmosphere
///
/// Attach this to an empty GameObject in the scene.
/// </summary>
public class GameSetup : MonoBehaviour
{
    [Header("Personagem")]
    [Tooltip("Modelo FBX do personagem. Se vazio, usa corpo procedural.")]
    [SerializeField] private GameObject characterModel;

    [Tooltip("AnimatorController do personagem. Se vazio, tenta encontrar automaticamente.")]
    [SerializeField] private RuntimeAnimatorController animatorController;

    private GameObject _player;

    void Awake()
    {
        CreateSkybox();
        CreateTerrain();
        CreateLighting();
        CreateAtmosphere();
    }

    void Start()
    {
        // Start roda depois que os Terrains já estão registrados como ativos
        CreateEnvironmentObjects();
        CreateBasicTokyoArena();
        _player = CreatePlayer();
        CreateSukunaPreview(_player.transform);
        CreateCamera(_player.transform);
    }

    // =========================================================
    // TERRAIN — usa o TerrainHigh.prefab do pacote URP Demo
    // =========================================================

    private Terrain _terrain;
    private static readonly string DEMO_PATH = "Assets/TerrainDemoScene_URP/";

    // Posição de spawn — centro do tile (2,2) do mapa 4x4
    // Cada tile = 1000 unidades, grid vai de (0,0) a (3000,3000)
    private static readonly Vector3 SPAWN_POS = new Vector3(2000f, 0f, 2000f);

    private void CreateTerrain()
    {
        // Instancia o terreno completo do pacote demo (16 tiles, já com texturas, grama, detalhes)
        GameObject terrainPrefab = LoadAsset<GameObject>(DEMO_PATH + "Prefabs/Terrain/TerrainHigh.prefab");
        if (terrainPrefab != null)
        {
            GameObject terrainObj = Instantiate(terrainPrefab, Vector3.zero, Quaternion.identity);
            terrainObj.name = "Terrain";

            // Encontra o terrain tile mais perto do spawn para referência de altura
            Terrain[] terrains = terrainObj.GetComponentsInChildren<Terrain>();
            float closestDist = float.MaxValue;
            foreach (var t in terrains)
            {
                float dist = Vector3.Distance(t.transform.position + t.terrainData.size * 0.5f, SPAWN_POS);
                if (dist < closestDist)
                {
                    closestDist = dist;
                    _terrain = t;
                }
            }

            Debug.Log($"[GameSetup] Terrain carregado: {terrains.Length} tiles. Spawn em {SPAWN_POS}");
        }
        else
        {
            Debug.LogWarning("[GameSetup] TerrainHigh.prefab não encontrado. Importou o pacote Unity Terrain URP Demo Scene?");
            // Fallback: plano simples
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(50f, 1f, 50f);
            ground.transform.position = SPAWN_POS;
        }
    }

    private float GetTerrainHeight(float worldX, float worldZ)
    {
        // Raycast de cima pra baixo — funciona com qualquer terrain/collider
        Vector3 origin = new Vector3(worldX, 1000f, worldZ);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 2000f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point.y;

        // Fallback: tenta SampleHeight nos terrains ativos
        foreach (var t in Terrain.activeTerrains)
        {
            Vector3 tPos = t.transform.position;
            Vector3 tSize = t.terrainData.size;
            if (worldX >= tPos.x && worldX <= tPos.x + tSize.x &&
                worldZ >= tPos.z && worldZ <= tPos.z + tSize.z)
            {
                return t.SampleHeight(new Vector3(worldX, 0, worldZ)) + tPos.y;
            }
        }
        return 0f;
    }


    /// <summary>Carrega asset do projeto (Editor only).</summary>
    private T LoadAsset<T>(string path) where T : Object
    {
        #if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
        #else
        return null;
        #endif
    }

    /// <summary>Carrega todos os prefabs de uma pasta.</summary>
    private GameObject[] LoadPrefabsFromFolder(string folderPath)
    {
        #if UNITY_EDITOR
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });
        GameObject[] prefabs = new GameObject[guids.Length];
        for (int i = 0; i < guids.Length; i++)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
            prefabs[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        return prefabs;
        #else
        return new GameObject[0];
        #endif
    }

    // =========================================================
    // ENVIRONMENT — objetos espalhados pelo terreno real
    // =========================================================

    private void CreateEnvironmentObjects()
    {
        GameObject[] treePrefabs = LoadPrefabsFromFolder(DEMO_PATH + "Prefabs/Trees");
        GameObject[] rockPrefabs = LoadPrefabsFromFolder(DEMO_PATH + "Prefabs/Rocks");
        GameObject[] bushPrefabs = LoadPrefabsFromFolder(DEMO_PATH + "Prefabs/Details");
        GameObject waterPrefab = LoadAsset<GameObject>(DEMO_PATH + "Prefabs/Water/WaterPlane.prefab");
        GameObject skyboxPrefab = LoadAsset<GameObject>(DEMO_PATH + "Prefabs/Skybox/Skybox_Mountains.prefab");

        GameObject envParent = new GameObject("Environment");

        // --- SKYBOX de montanhas (panorama 3D ao redor do mapa) ---
        if (skyboxPrefab != null)
        {
            GameObject skybox = Instantiate(skyboxPrefab, Vector3.zero, Quaternion.identity);
            skybox.name = "SkyboxMountains";
            skybox.transform.parent = envParent.transform;
        }

        // --- ÁRVORES espalhadas ao redor do spawn ---
        if (treePrefabs.Length > 0)
        {
            GameObject treesParent = new GameObject("Trees");
            treesParent.transform.parent = envParent.transform;

            for (int i = 0; i < 60; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float dist = Random.Range(30f, 400f);
                float tx = SPAWN_POS.x + Mathf.Cos(angle) * dist;
                float tz = SPAWN_POS.z + Mathf.Sin(angle) * dist;
                float ty = GetTerrainHeight(tx, tz);

                if (ty < 0.1f) continue; // Pular se não achou terreno

                GameObject prefab = treePrefabs[Random.Range(0, treePrefabs.Length)];
                GameObject tree = Instantiate(prefab, new Vector3(tx, ty, tz),
                    Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                tree.transform.localScale = Vector3.one * Random.Range(0.7f, 1.5f);
                tree.transform.parent = treesParent.transform;
            }
        }

        // --- PEDRAS espalhadas ---
        if (rockPrefabs.Length > 0)
        {
            GameObject rocksParent = new GameObject("Rocks");
            rocksParent.transform.parent = envParent.transform;

            for (int i = 0; i < 25; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float dist = Random.Range(20f, 300f);
                float rx = SPAWN_POS.x + Mathf.Cos(angle) * dist;
                float rz = SPAWN_POS.z + Mathf.Sin(angle) * dist;
                float ry = GetTerrainHeight(rx, rz);

                if (ry < 0.1f) continue;

                GameObject prefab = rockPrefabs[Random.Range(0, rockPrefabs.Length)];
                GameObject rock = Instantiate(prefab, new Vector3(rx, ry, rz),
                    Quaternion.Euler(Random.Range(-5f, 5f), Random.Range(0f, 360f), Random.Range(-5f, 5f)));
                rock.transform.localScale = Vector3.one * Random.Range(0.5f, 2.5f);
                rock.transform.parent = rocksParent.transform;
            }
        }

        // --- ARBUSTOS e GRAMA ---
        if (bushPrefabs.Length > 0)
        {
            GameObject bushParent = new GameObject("Bushes");
            bushParent.transform.parent = envParent.transform;

            for (int i = 0; i < 40; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float dist = Random.Range(15f, 250f);
                float bx = SPAWN_POS.x + Mathf.Cos(angle) * dist;
                float bz = SPAWN_POS.z + Mathf.Sin(angle) * dist;
                float by = GetTerrainHeight(bx, bz);

                if (by < 0.1f) continue;

                GameObject prefab = bushPrefabs[Random.Range(0, bushPrefabs.Length)];
                GameObject bush = Instantiate(prefab, new Vector3(bx, by, bz),
                    Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                bush.transform.localScale = Vector3.one * Random.Range(0.6f, 1.4f);
                bush.transform.parent = bushParent.transform;
            }
        }

        // --- ÁGUA (lago) ---
        if (waterPrefab != null)
        {
            // Procura um ponto mais baixo do terreno perto do spawn pra colocar água
            float bestY = float.MaxValue;
            float bestX = SPAWN_POS.x + 150f, bestZ = SPAWN_POS.z + 100f;
            for (int i = 0; i < 20; i++)
            {
                float wx = SPAWN_POS.x + Random.Range(-300f, 300f);
                float wz = SPAWN_POS.z + Random.Range(-300f, 300f);
                float wy = GetTerrainHeight(wx, wz);
                if (wy > 0.1f && wy < bestY)
                {
                    bestY = wy;
                    bestX = wx;
                    bestZ = wz;
                }
            }

            GameObject water = Instantiate(waterPrefab, new Vector3(bestX, bestY - 0.5f, bestZ), Quaternion.identity);
            water.name = "Lake";
            water.transform.localScale = new Vector3(8f, 1f, 8f);
            water.transform.parent = envParent.transform;
        }

        // --- TORII GATE ---
        float toriiX = SPAWN_POS.x + 30f;
        float toriiZ = SPAWN_POS.z + 30f;
        float toriiY = GetTerrainHeight(toriiX, toriiZ);
        CreateToriiGate(new Vector3(toriiX, toriiY, toriiZ));
    }

    // Simple, intentionally rough blockout city for the Gojo vs Sukuna arena.
    private void CreateBasicTokyoArena()
    {
        float groundY = GetTerrainHeight(SPAWN_POS.x, SPAWN_POS.z);
        GameObject city = new GameObject("Basic Tokyo Blockout");
        city.transform.position = new Vector3(SPAWN_POS.x, groundY, SPAWN_POS.z);

        Material road = MakeArenaMaterial("Blockout Road", new Color(0.20f, 0.21f, 0.22f));
        Material sidewalk = MakeArenaMaterial("Blockout Sidewalk", new Color(0.43f, 0.42f, 0.39f));
        Material concrete = MakeArenaMaterial("Blockout Concrete", new Color(0.49f, 0.48f, 0.45f));
        Material fadedTan = MakeArenaMaterial("Faded Shop Tan", new Color(0.58f, 0.49f, 0.38f));
        Material fadedBrick = MakeArenaMaterial("Faded Brick", new Color(0.42f, 0.30f, 0.27f));
        Material window = MakeArenaMaterial("Simple Blue Windows", new Color(0.28f, 0.40f, 0.44f));
        Material litWindow = MakeArenaMaterial("A Few Lit Windows", new Color(0.66f, 0.55f, 0.34f));
        Material rubble = MakeArenaMaterial("Rubble Gray", new Color(0.32f, 0.31f, 0.29f));
        Material sign = MakeArenaMaterial("Plain Shop Sign", new Color(0.61f, 0.37f, 0.24f));

        // A dark road and raised, plain sidewalks make a small fight plaza.
        CreateArenaCube("Road", city.transform, new Vector3(0f, 0.035f, 3f),
            new Vector3(31f, 0.07f, 34f), road, true);
        CreateArenaCube("Left sidewalk", city.transform, new Vector3(-16f, 0.14f, 3f),
            new Vector3(2.5f, 0.28f, 34f), sidewalk, true);
        CreateArenaCube("Right sidewalk", city.transform, new Vector3(16f, 0.14f, 3f),
            new Vector3(2.5f, 0.28f, 34f), sidewalk, true);

        // Simple road marks, deliberately made from plain white rectangles.
        for (int i = 0; i < 6; i++)
        {
            CreateArenaCube("Crosswalk stripe " + (i + 1), city.transform,
                new Vector3(-6.5f + i * 2.6f, 0.078f, -8f),
                new Vector3(1.5f, 0.025f, 0.55f), sidewalk, false);
        }
        for (int i = 0; i < 4; i++)
        {
            CreateArenaCube("Rough lane mark " + (i + 1), city.transform,
                new Vector3(0f, 0.078f, 1f + i * 4f),
                new Vector3(0.12f, 0.025f, 2f), sidewalk, false);
        }

        // Boxy buildings frame the street and leave the center open for the fight.
        CreateBlockBuilding(city.transform, "Short shop left", new Vector3(-12f, 0f, -18f),
            new Vector3(8f, 8f, 8f), fadedTan, window, litWindow, sign, 3, 2, false);
        CreateBlockBuilding(city.transform, "Short shop right", new Vector3(12f, 0f, -20f),
            new Vector3(8f, 9f, 8f), fadedBrick, window, litWindow, sign, 3, 2, false);
        CreateBlockBuilding(city.transform, "Tall plain block left", new Vector3(-22f, 0f, -31f),
            new Vector3(11f, 17f, 10f), concrete, window, litWindow, sign, 6, 3, true);
        CreateBlockBuilding(city.transform, "Tall plain block right", new Vector3(22f, 0f, -34f),
            new Vector3(12f, 21f, 10f), fadedTan, window, litWindow, sign, 7, 3, false);
        CreateBlockBuilding(city.transform, "Far skyline box", new Vector3(0f, 0f, -47f),
            new Vector3(13f, 27f, 11f), fadedBrick, window, litWindow, sign, 9, 3, true);

        // A few crooked concrete chunks make it look like a small, handmade battle map.
        CreateArenaCube("Broken slab near left curb", city.transform, new Vector3(-7f, 0.28f, -6f),
            new Vector3(2.2f, 0.5f, 1.0f), rubble, true).transform.rotation = Quaternion.Euler(0f, 0f, 9f);
        CreateArenaCube("Broken slab near right curb", city.transform, new Vector3(8f, 0.20f, -9f),
            new Vector3(1.6f, 0.35f, 1.3f), concrete, true).transform.rotation = Quaternion.Euler(0f, 18f, -12f);
        for (int i = 0; i < 9; i++)
        {
            float x = (i % 3 - 1) * 0.9f + (i < 5 ? -10f : 10f);
            float z = -10f - (i % 4) * 1.1f;
            float size = 0.35f + (i % 3) * 0.12f;
            GameObject chunk = CreateArenaCube("Loose rubble " + (i + 1), city.transform,
                new Vector3(x, size * 0.5f, z), new Vector3(size, size, size * 0.8f), rubble, true);
            chunk.transform.rotation = Quaternion.Euler(i * 11f, i * 23f, i * 7f);
        }
    }

    private Material MakeArenaMaterial(string materialName, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = materialName, color = color };
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.05f);
        return material;
    }

    private GameObject CreateArenaCube(string objectName, Transform parent, Vector3 localPosition,
        Vector3 scale, Material material, bool keepCollider)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = objectName;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = localPosition;
        cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider) Destroy(cube.GetComponent<Collider>());
        return cube;
    }

    private void CreateBlockBuilding(Transform parent, string buildingName, Vector3 basePosition,
        Vector3 size, Material wall, Material window, Material litWindow, Material sign,
        int floors, int columns, bool damaged)
    {
        GameObject building = new GameObject(buildingName);
        building.transform.SetParent(parent, false);
        building.transform.localPosition = basePosition + Vector3.up * (size.y * 0.5f);
        CreateArenaCube(buildingName + " main box", building.transform, Vector3.zero,
            size, wall, true);

        float frontZ = size.z * 0.5f + 0.055f;
        for (int floor = 0; floor < floors; floor++)
        {
            float y = -size.y * 0.5f + 1.4f + floor * (size.y - 1.2f) / floors;
            for (int column = 0; column < columns; column++)
            {
                if (damaged && floor == floors - 1 && column == columns - 1) continue;
                float x = -size.x * 0.5f + (column + 0.5f) * size.x / columns;
                Material pane = ((floor + column) % 5 == 0) ? litWindow : window;
                CreateArenaCube("Simple window", building.transform, new Vector3(x, y, frontZ),
                    new Vector3(Mathf.Min(1.15f, size.x / (columns + 1f)), 0.95f, 0.08f), pane, false);
            }
        }

        // One blank sign per shop keeps the buildings visibly simple.
        if (size.y <= 10f)
        {
            CreateArenaCube("Blank shop sign", building.transform,
                new Vector3(0f, -size.y * 0.5f + 2.2f, frontZ + 0.06f),
                new Vector3(size.x * 0.62f, 0.55f, 0.12f), sign, false);
        }
        if (damaged)
        {
            CreateArenaCube("Rough broken roof piece", building.transform,
                new Vector3(size.x * 0.3f, size.y * 0.5f + 0.25f, 0f),
                new Vector3(size.x * 0.42f, 0.5f, size.z * 0.55f), wall, true)
                .transform.rotation = Quaternion.Euler(0f, 0f, -8f);
        }
    }

    private void CreateToriiGate(Vector3 position)
    {
        GameObject gate = new GameObject("ToriiGate");
        gate.transform.position = position;

        Material toriiMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        toriiMat.color = new Color(0.7f, 0.1f, 0.05f);
        toriiMat.SetFloat("_Smoothness", 0.2f);

        GameObject leftPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        leftPillar.transform.parent = gate.transform;
        leftPillar.transform.localPosition = new Vector3(-2f, 3f, 0);
        leftPillar.transform.localScale = new Vector3(0.35f, 3f, 0.35f);
        leftPillar.GetComponent<Renderer>().material = toriiMat;

        GameObject rightPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rightPillar.transform.parent = gate.transform;
        rightPillar.transform.localPosition = new Vector3(2f, 3f, 0);
        rightPillar.transform.localScale = new Vector3(0.35f, 3f, 0.35f);
        rightPillar.GetComponent<Renderer>().material = toriiMat;

        GameObject topBeam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        topBeam.transform.parent = gate.transform;
        topBeam.transform.localPosition = new Vector3(0, 6.2f, 0);
        topBeam.transform.localScale = new Vector3(5.5f, 0.35f, 0.5f);
        topBeam.GetComponent<Renderer>().material = toriiMat;

        GameObject lowerBeam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lowerBeam.transform.parent = gate.transform;
        lowerBeam.transform.localPosition = new Vector3(0, 5.2f, 0);
        lowerBeam.transform.localScale = new Vector3(4.5f, 0.2f, 0.35f);
        lowerBeam.GetComponent<Renderer>().material = toriiMat;
    }

    // =========================================================
    // PLAYER (procedural humanoid)
    // =========================================================

    private GameObject CreatePlayer()
    {
        GameObject player = new GameObject("Player");
        float spawnY = GetTerrainHeight(SPAWN_POS.x, SPAWN_POS.z);
        player.transform.position = new Vector3(SPAWN_POS.x, spawnY, SPAWN_POS.z);

        GameObject modelPrefab = FindCharacterModel();
        if (modelPrefab != null)
        {
            // --- Modelo 3D (FBX) ---
            GameObject model = Instantiate(modelPrefab, player.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            // Configura Animator com o controller
            Animator animator = model.GetComponentInChildren<Animator>();
            if (animator == null)
                animator = model.AddComponent<Animator>();

            // Desativa Root Motion — movimento é controlado pelo CharacterController
            animator.applyRootMotion = false;

            RuntimeAnimatorController ctrl = FindAnimatorController();
            if (ctrl != null)
                animator.runtimeAnimatorController = ctrl;
            else
                Debug.LogWarning("[GameSetup] AnimatorController não encontrado. Rode JJK → Configurar Gojo no menu.");
        }
        else
        {
            // --- Fallback: corpo procedural ---
            CreateProceduralBody(player.transform);
        }

        // --- CharacterController ---
        CharacterController cc = player.AddComponent<CharacterController>();
        cc.skinWidth = 0.01f;
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0, 0.9f, 0);
        cc.slopeLimit = 45f;
        cc.stepOffset = 0.3f;

        // --- PlayerInput (Input System) ---
        PlayerInput input = player.AddComponent<PlayerInput>();
        InputActionAsset inputActions = FindInputActions();
        if (inputActions != null)
        {
            input.actions = inputActions;
            input.defaultActionMap = "Player";
            input.notificationBehavior = PlayerNotifications.SendMessages;
        }
        else
        {
            Debug.LogWarning("[GameSetup] InputSystem_Actions não encontrado. Player não responderá a input.");
        }

        // --- Player Controller ---
        player.AddComponent<PlayerController>();

        // --- HUD ---
        player.AddComponent<PlayerHUD>();

        // Animação procedural só quando não tem modelo 3D
        if (modelPrefab == null)
            player.AddComponent<ProceduralWalkAnimation>();

        return player;
    }

    /// <summary>
    /// Shows the downloaded Sukuna OBJ beside Gojo as a static preview.
    /// The Sketchfab download is OBJ, so it has no rig or animations.
    /// </summary>
    private void CreateSukunaPreview(Transform playerTransform)
    {
        GameObject modelPrefab = LoadAsset<GameObject>(
            "Assets/Models/Sukuna_Sketchfab/Ryomen Sukuna.obj");
        if (modelPrefab == null)
        {
            Debug.LogWarning("[GameSetup] Sukuna OBJ was not imported; preview was skipped.");
            return;
        }

        Vector3 position = playerTransform.position + new Vector3(1.6f, 0f, 0.25f);
        GameObject sukuna = Instantiate(modelPrefab, position, Quaternion.Euler(0f, -90f, 0f));
        sukuna.name = "Sukuna (Static Preview)";
        sukuna.transform.localScale = Vector3.one * 0.022f;
    }

    private void CreateProceduralBody(Transform parent)
    {
        GameObject body = new GameObject("Body");
        body.transform.parent = parent;
        body.transform.localPosition = Vector3.zero;

        Material bodyMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        bodyMat.color = new Color(0.1f, 0.08f, 0.2f);
        bodyMat.SetFloat("_Smoothness", 0.3f);

        Material skinMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        skinMat.color = new Color(0.85f, 0.72f, 0.6f);
        skinMat.SetFloat("_Smoothness", 0.4f);

        Material hairMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        hairMat.color = new Color(0.05f, 0.05f, 0.1f);
        hairMat.SetFloat("_Smoothness", 0.5f);

        Material eyeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        eyeMat.color = new Color(0.2f, 0.6f, 0.3f);
        eyeMat.SetFloat("_Smoothness", 0.8f);
        eyeMat.EnableKeyword("_EMISSION");
        eyeMat.SetColor("_EmissionColor", new Color(0.1f, 0.4f, 0.2f));

        // Torso
        GameObject torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        torso.name = "Torso";
        torso.transform.parent = body.transform;
        torso.transform.localPosition = new Vector3(0, 1.1f, 0);
        torso.transform.localScale = new Vector3(0.45f, 0.5f, 0.3f);
        torso.GetComponent<Renderer>().material = bodyMat;
        Destroy(torso.GetComponent<Collider>());

        // Head
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.parent = body.transform;
        head.transform.localPosition = new Vector3(0, 1.75f, 0);
        head.transform.localScale = new Vector3(0.28f, 0.3f, 0.28f);
        head.GetComponent<Renderer>().material = skinMat;
        Destroy(head.GetComponent<Collider>());

        // Hair
        GameObject hair = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hair.name = "Hair";
        hair.transform.parent = body.transform;
        hair.transform.localPosition = new Vector3(0, 1.82f, -0.02f);
        hair.transform.localScale = new Vector3(0.32f, 0.28f, 0.32f);
        hair.GetComponent<Renderer>().material = hairMat;
        Destroy(hair.GetComponent<Collider>());

        // Spiky hair bangs
        GameObject bangs = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bangs.name = "Bangs";
        bangs.transform.parent = body.transform;
        bangs.transform.localPosition = new Vector3(0, 1.88f, 0.1f);
        bangs.transform.localScale = new Vector3(0.22f, 0.08f, 0.08f);
        bangs.transform.rotation = Quaternion.Euler(15, 0, 0);
        bangs.GetComponent<Renderer>().material = hairMat;
        Destroy(bangs.GetComponent<Collider>());

        // Eyes
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = side < 0 ? "LeftEye" : "RightEye";
            eye.transform.parent = body.transform;
            eye.transform.localPosition = new Vector3(side * 0.065f, 1.76f, 0.12f);
            eye.transform.localScale = Vector3.one * 0.045f;
            eye.GetComponent<Renderer>().material = eyeMat;
            Destroy(eye.GetComponent<Collider>());
        }

        // Arms
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject upperArm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            upperArm.name = side < 0 ? "LeftUpperArm" : "RightUpperArm";
            upperArm.transform.parent = body.transform;
            upperArm.transform.localPosition = new Vector3(side * 0.35f, 1.2f, 0);
            upperArm.transform.localScale = new Vector3(0.12f, 0.22f, 0.12f);
            upperArm.transform.localRotation = Quaternion.Euler(0, 0, side * 10f);
            upperArm.GetComponent<Renderer>().material = bodyMat;
            Destroy(upperArm.GetComponent<Collider>());

            GameObject lowerArm = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            lowerArm.name = side < 0 ? "LeftLowerArm" : "RightLowerArm";
            lowerArm.transform.parent = body.transform;
            lowerArm.transform.localPosition = new Vector3(side * 0.38f, 0.82f, 0);
            lowerArm.transform.localScale = new Vector3(0.1f, 0.2f, 0.1f);
            lowerArm.GetComponent<Renderer>().material = skinMat;
            Destroy(lowerArm.GetComponent<Collider>());

            GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hand.name = side < 0 ? "LeftHand" : "RightHand";
            hand.transform.parent = body.transform;
            hand.transform.localPosition = new Vector3(side * 0.38f, 0.62f, 0);
            hand.transform.localScale = Vector3.one * 0.09f;
            hand.GetComponent<Renderer>().material = skinMat;
            Destroy(hand.GetComponent<Collider>());
        }

        // Legs
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject upperLeg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            upperLeg.name = side < 0 ? "LeftUpperLeg" : "RightUpperLeg";
            upperLeg.transform.parent = body.transform;
            upperLeg.transform.localPosition = new Vector3(side * 0.12f, 0.55f, 0);
            upperLeg.transform.localScale = new Vector3(0.15f, 0.25f, 0.15f);
            upperLeg.GetComponent<Renderer>().material = bodyMat;
            Destroy(upperLeg.GetComponent<Collider>());

            GameObject lowerLeg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            lowerLeg.name = side < 0 ? "LeftLowerLeg" : "RightLowerLeg";
            lowerLeg.transform.parent = body.transform;
            lowerLeg.transform.localPosition = new Vector3(side * 0.12f, 0.18f, 0);
            lowerLeg.transform.localScale = new Vector3(0.12f, 0.2f, 0.12f);
            lowerLeg.GetComponent<Renderer>().material = bodyMat;
            Destroy(lowerLeg.GetComponent<Collider>());

            GameObject foot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            foot.name = side < 0 ? "LeftFoot" : "RightFoot";
            foot.transform.parent = body.transform;
            foot.transform.localPosition = new Vector3(side * 0.12f, 0.04f, 0.04f);
            foot.transform.localScale = new Vector3(0.1f, 0.06f, 0.18f);
            foot.GetComponent<Renderer>().material = bodyMat;
            Destroy(foot.GetComponent<Collider>());
        }
    }

    private GameObject FindCharacterModel()
    {
        if (characterModel != null) return characterModel;

        #if UNITY_EDITOR
        string[] guids = UnityEditor.AssetDatabase.FindAssets("Gojo t:Model", new[] { "Assets/Models" });
        if (guids.Length > 0)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        #endif
        return null;
    }

    private RuntimeAnimatorController FindAnimatorController()
    {
        if (animatorController != null) return animatorController;

        #if UNITY_EDITOR
        string[] guids = UnityEditor.AssetDatabase.FindAssets("GojoAnimator t:AnimatorController");
        if (guids.Length > 0)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
            return UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
        }
        #endif
        return null;
    }

    private InputActionAsset FindInputActions()
    {
        var asset = Resources.Load<InputActionAsset>("InputSystem_Actions");
        if (asset != null) return asset;

        #if UNITY_EDITOR
        string[] guids = UnityEditor.AssetDatabase.FindAssets("InputSystem_Actions t:InputActionAsset");
        if (guids.Length > 0)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
            return UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        }
        #endif
        return null;
    }

    private void CreateCamera(Transform playerTransform)
    {
        // Use existing main camera or create one
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            cam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
            camObj.AddComponent<AudioListener>();
        }

        cam.transform.position = playerTransform.position + new Vector3(0, 3f, -5f);
        cam.transform.LookAt(playerTransform.position + Vector3.up * 1.5f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 500f;

        ThirdPersonCamera tpc = cam.gameObject.AddComponent<ThirdPersonCamera>();
        tpc.target = playerTransform;
    }

    private void CreateLighting()
    {
        // Remove existing directional lights
        foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type == LightType.Directional)
                Destroy(light.gameObject);
        }

        // Main sun
        GameObject sunObj = new GameObject("Sun");
        Light sun = sunObj.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.85f);
        sun.intensity = 1.5f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.7f;
        sunObj.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

        // Ambient fill light (slightly purple/blue for JJK vibe)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.3f, 0.25f, 0.35f);
    }

    private void CreateSkybox()
    {
        // Dark atmosphere — we'll use a gradient-ish feel
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.15f, 0.18f, 0.3f); // Twilight blue
        }
    }

    private void CreateAtmosphere()
    {
        // Fog for depth
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.15f, 0.18f, 0.28f);
        RenderSettings.fogStartDistance = 100f;
        RenderSettings.fogEndDistance = 400f;
    }
}
