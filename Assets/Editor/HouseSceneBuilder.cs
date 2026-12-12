using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class HouseSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/ModernHouse.unity";
    private const string MaterialFolder = "Assets/Materials/Generated";
    private const string TextureFolder = "Assets/Materials/Generated/Textures";

    private static Material wallMat;
    private static Material wallAccentMat;
    private static Material roofMat;
    private static Material woodMat;
    private static Material lightWoodMat;
    private static Material darkWoodMat;
    private static Material stoneMat;
    private static Material concreteMat;
    private static Material grassMat;
    private static Material leafMat;
    private static Material leafLightMat;
    private static Material leafDarkMat;
    private static Material glassMat;
    private static Material metalMat;
    private static Material blackMetalMat;
    private static Material fabricMat;
    private static Material fabricLightMat;
    private static Material rugMat;
    private static Material terracottaMat;
    private static Material earthMat;
    private static Material flowerWhiteMat;
    private static Material flowerYellowMat;
    private static Material flowerPinkMat;
    private static Material lampMat;

    [MenuItem("Tools/Build Stylized House Scene")]
    public static void Build()
    {
        EnsureFolders();
        CreateMaterials();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "ModernHouse";

        Transform environment = CreateRoot("Environment");
        Transform house = CreateRoot("House");
        Transform interior = CreateRoot("Interior");
        Transform landscape = CreateRoot("Landscape");
        Transform lighting = CreateRoot("Lighting");

        BuildGround(environment);
        BuildHouse(house);
        BuildInterior(interior);
        BuildLandscape(landscape);
        BuildLighting(lighting);
        BuildCamera();

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.63f, 0.74f);
        RenderSettings.ambientEquatorColor = new Color(0.39f, 0.45f, 0.48f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.20f, 0.17f);
        RenderSettings.ambientIntensity = 1.05f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.66f, 0.72f, 0.78f);
        RenderSettings.fogStartDistance = 34f;
        RenderSettings.fogEndDistance = 82f;
        QualitySettings.shadowDistance = 70f;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        SceneView.lastActiveSceneView?.LookAt(new Vector3(0f, 2f, 1f), Quaternion.Euler(18f, 28f, 0f), 21f);
        Debug.Log("Modern house scene created at " + ScenePath);
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Materials/Generated");
        EnsureFolder("Assets/Materials/Generated/Textures");
        EnsureFolder("Assets/Scenes");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string name = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent))
        {
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }

    private static void CreateMaterials()
    {
        Texture2D wallTexture = CreateTexture("WarmPlaster", new Color(0.78f, 0.72f, 0.62f), new Color(0.95f, 0.90f, 0.80f), 3, false);
        Texture2D roofTexture = CreateTexture("CharcoalRoof", new Color(0.12f, 0.14f, 0.15f), new Color(0.23f, 0.24f, 0.24f), 9, false);
        Texture2D woodTexture = CreateTexture("OakGrain", new Color(0.28f, 0.14f, 0.07f), new Color(0.54f, 0.31f, 0.15f), 14, true);
        Texture2D lightWoodTexture = CreateTexture("LightOakGrain", new Color(0.55f, 0.36f, 0.20f), new Color(0.79f, 0.62f, 0.41f), 21, true);
        Texture2D stoneTexture = CreateTexture("StoneSpeckle", new Color(0.34f, 0.34f, 0.31f), new Color(0.66f, 0.64f, 0.58f), 5, false);
        Texture2D concreteTexture = CreateTexture("ConcreteSpeckle", new Color(0.38f, 0.39f, 0.38f), new Color(0.69f, 0.68f, 0.64f), 31, false);
        Texture2D grassTexture = CreateTexture("LawnBlades", new Color(0.08f, 0.24f, 0.08f), new Color(0.28f, 0.48f, 0.16f), 12, false);
        Texture2D leafTexture = CreateTexture("LeafTexture", new Color(0.06f, 0.22f, 0.07f), new Color(0.25f, 0.45f, 0.15f), 16, false);
        Texture2D fabricTexture = CreateTexture("Fabric", new Color(0.19f, 0.24f, 0.25f), new Color(0.32f, 0.38f, 0.38f), 44, false);
        Texture2D rugTexture = CreateTexture("RugPattern", new Color(0.41f, 0.18f, 0.13f), new Color(0.77f, 0.48f, 0.29f), 61, false);

        wallMat = CreateMaterial("WarmPlaster", new Color(0.88f, 0.82f, 0.72f), 0f, 0.18f, wallTexture, new Vector2(2f, 1.5f));
        wallAccentMat = CreateMaterial("DeepSage", new Color(0.19f, 0.28f, 0.23f), 0f, 0.22f);
        roofMat = CreateMaterial("RoofCharcoal", new Color(0.19f, 0.20f, 0.20f), 0.08f, 0.30f, roofTexture, new Vector2(4f, 2f));
        woodMat = CreateMaterial("WarmOak", new Color(0.44f, 0.24f, 0.11f), 0f, 0.32f, woodTexture, new Vector2(1.4f, 3f));
        lightWoodMat = CreateMaterial("LightOak", new Color(0.68f, 0.48f, 0.28f), 0f, 0.30f, lightWoodTexture, new Vector2(1.2f, 2.5f));
        darkWoodMat = CreateMaterial("Walnut", new Color(0.23f, 0.12f, 0.07f), 0f, 0.35f, woodTexture, new Vector2(2f, 2f));
        stoneMat = CreateMaterial("NaturalStone", new Color(0.54f, 0.53f, 0.48f), 0f, 0.24f, stoneTexture, new Vector2(2f, 2f));
        concreteMat = CreateMaterial("WarmConcrete", new Color(0.54f, 0.53f, 0.49f), 0f, 0.16f, concreteTexture, new Vector2(2f, 2f));
        grassMat = CreateMaterial("Lawn", new Color(0.92f, 0.98f, 0.84f), 0f, 0.05f, grassTexture, new Vector2(12f, 12f));
        leafMat = CreateMaterial("Leaves", new Color(0.92f, 1.00f, 0.82f), 0f, 0.08f, leafTexture, new Vector2(2f, 2f));
        leafLightMat = CreateMaterial("LeavesLight", new Color(1.00f, 1.00f, 0.88f), 0f, 0.07f, leafTexture, new Vector2(2f, 2f));
        leafDarkMat = CreateMaterial("LeavesDark", new Color(0.72f, 0.88f, 0.68f), 0f, 0.06f, leafTexture, new Vector2(2f, 2f));
        glassMat = CreateGlassMaterial();
        metalMat = CreateMaterial("BrushedMetal", new Color(0.35f, 0.38f, 0.38f), 0.85f, 0.65f);
        blackMetalMat = CreateMaterial("BlackMetal", new Color(0.045f, 0.055f, 0.06f), 0.78f, 0.56f);
        fabricMat = CreateMaterial("BlueFabric", new Color(0.18f, 0.26f, 0.27f), 0f, 0.08f, fabricTexture, new Vector2(2f, 2f));
        fabricLightMat = CreateMaterial("CreamFabric", new Color(0.76f, 0.69f, 0.57f), 0f, 0.10f, fabricTexture, new Vector2(2f, 2f));
        rugMat = CreateMaterial("Rug", new Color(0.74f, 0.45f, 0.28f), 0f, 0.06f, rugTexture, new Vector2(2f, 2f));
        terracottaMat = CreateMaterial("Terracotta", new Color(0.55f, 0.20f, 0.10f), 0f, 0.16f);
        earthMat = CreateMaterial("GardenSoil", new Color(0.24f, 0.15f, 0.09f), 0f, 0.04f);
        flowerWhiteMat = CreateMaterial("WhiteFlowers", new Color(0.95f, 0.92f, 0.80f), 0f, 0.20f);
        flowerYellowMat = CreateMaterial("YellowFlowers", new Color(0.98f, 0.66f, 0.12f), 0f, 0.22f);
        flowerPinkMat = CreateMaterial("PinkFlowers", new Color(0.90f, 0.34f, 0.43f), 0f, 0.22f);
        lampMat = CreateMaterial("WarmLamp", new Color(1f, 0.77f, 0.42f), 0f, 0.20f, null, Vector2.one, new Color(1f, 0.48f, 0.12f), 3.2f);

        CreateSkyMaterial();
    }

    private static Texture2D CreateTexture(string name, Color dark, Color light, int seed, bool horizontalGrain)
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear
        };

        System.Random random = new System.Random(seed);
        Color[] colors = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float wave = Mathf.Sin((x + seed * 2.3f) * (horizontalGrain ? 0.20f : 0.09f)) *
                             Mathf.Sin((y - seed * 1.7f) * (horizontalGrain ? 0.06f : 0.11f));
                float grain = horizontalGrain ? Mathf.PerlinNoise(x * 0.06f, y * 0.54f) - 0.5f : 0f;
                float randomValue = (float)random.NextDouble() - 0.5f;
                float blend = Mathf.Clamp01(0.48f + wave * 0.14f + grain * 0.38f + randomValue * 0.18f);
                colors[y * size + x] = Color.Lerp(dark, light, blend);
            }
        }

        texture.SetPixels(colors);
        texture.Apply(true, false);

        string path = TextureFolder + "/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private static Material CreateMaterial(string name, Color color, float metallic, float smoothness,
        Texture2D texture = null, Vector2? textureScale = null, Color? emissionColor = null, float emissionStrength = 0f)
    {
        Shader shader = Shader.Find("Standard");
        Material material = new Material(shader)
        {
            name = name,
            color = color,
            enableInstancing = true
        };
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);

        if (texture != null)
        {
            material.mainTexture = texture;
            material.mainTextureScale = textureScale ?? Vector2.one;
        }

        if (emissionColor.HasValue)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emissionColor.Value * emissionStrength);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        string path = MaterialFolder + "/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Material CreateGlassMaterial()
    {
        Shader shader = Shader.Find("Standard");
        Material material = new Material(shader)
        {
            name = "SoftBlueGlass",
            color = new Color(0.62f, 0.80f, 0.86f, 0.14f),
            enableInstancing = true
        };
        material.SetFloat("_Metallic", 0.15f);
        material.SetFloat("_Glossiness", 0.93f);
        material.SetFloat("_Mode", 3f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.renderQueue = 3000;

        string path = MaterialFolder + "/SoftBlueGlass.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void CreateSkyMaterial()
    {
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader == null)
        {
            return;
        }

        Material sky = new Material(skyShader)
        {
            name = "HouseSky",
            enableInstancing = false
        };
        sky.SetColor("_SkyTint", new Color(0.38f, 0.55f, 0.75f));
        sky.SetColor("_GroundColor", new Color(0.44f, 0.40f, 0.33f));
        sky.SetFloat("_Exposure", 1.08f);
        sky.SetFloat("_AtmosphereThickness", 0.82f);
        sky.SetFloat("_SunSize", 0.035f);

        string path = MaterialFolder + "/HouseSky.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(sky, path);
        RenderSettings.skybox = sky;
    }

    private static Transform CreateRoot(string name)
    {
        return new GameObject(name).transform;
    }

    private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 localPosition,
        Vector3 localScale, Material material, Quaternion? localRotation = null, bool keepCollider = false)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        go.transform.localRotation = localRotation ?? Quaternion.identity;
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        if (!keepCollider)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }
        }

        return go;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material,
        Quaternion? rotation = null, bool keepCollider = false)
    {
        GameObject cube = Primitive(name, PrimitiveType.Cube, parent, position, scale, material, rotation, keepCollider);
        cube.isStatic = true;
        return cube;
    }

    private static GameObject Cylinder(string name, Transform parent, Vector3 position, Vector3 scale, Material material,
        Quaternion? rotation = null, bool keepCollider = false)
    {
        return Primitive(name, PrimitiveType.Cylinder, parent, position, scale, material, rotation, keepCollider);
    }

    private static GameObject Sphere(string name, Transform parent, Vector3 position, Vector3 scale, Material material,
        bool keepCollider = false)
    {
        return Primitive(name, PrimitiveType.Sphere, parent, position, scale, material, null, keepCollider);
    }

    private static GameObject Empty(string name, Transform parent, Vector3 localPosition, Vector3? localEuler = null)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localEulerAngles = localEuler ?? Vector3.zero;
        return go;
    }

    private static void BuildGround(Transform root)
    {
        GameObject lawn = Primitive("Lawn", PrimitiveType.Plane, root, new Vector3(0f, 0f, 0f),
            new Vector3(4.6f, 1f, 4.1f), grassMat, null, true);
        lawn.isStatic = true;

        Cube("Garden Terrace", root, new Vector3(0f, 0.055f, -0.3f), new Vector3(18f, 0.12f, 17f), grassMat);
        Cube("Driveway", root, new Vector3(0f, 0.105f, 16f), new Vector3(5.2f, 0.08f, 10f), concreteMat);

        for (int i = 0; i < 9; i++)
        {
            float z = 5.5f + i * 0.82f;
            float x = Mathf.Sin(i * 1.3f) * 0.24f;
            Cube("Stepping Stone " + (i + 1), root, new Vector3(x, 0.14f, z),
                new Vector3(1.35f + (i % 3) * 0.12f, 0.08f, 0.62f), stoneMat,
                Quaternion.Euler(0f, (i % 2 == 0 ? 8f : -7f), 0f));
        }
    }

    private static void BuildHouse(Transform root)
    {
        Cube("Raised Foundation", root, new Vector3(0f, 0.32f, 0f), new Vector3(10.5f, 0.64f, 8f), concreteMat);
        Cube("Interior Floor", root, new Vector3(0f, 0.655f, 0f), new Vector3(10f, 0.08f, 7.5f), lightWoodMat);
        Cube("Rear Wall", root, new Vector3(0f, 2.29f, -3.61f), new Vector3(10f, 3.35f, 0.28f), wallMat);
        Cube("Left Wall", root, new Vector3(-4.86f, 2.29f, 0f), new Vector3(0.28f, 3.35f, 7.5f), wallMat);
        Cube("Right Wall", root, new Vector3(4.86f, 2.29f, 0f), new Vector3(0.28f, 3.35f, 7.5f), wallMat);

        Cube("Front Left Pier", root, new Vector3(-4.43f, 2.29f, 3.61f), new Vector3(1.15f, 3.35f, 0.28f), wallMat);
        Cube("Front Right Pier", root, new Vector3(4.43f, 2.29f, 3.61f), new Vector3(1.15f, 3.35f, 0.28f), wallMat);
        Cube("Front Bottom Rail", root, new Vector3(0f, 0.83f, 3.62f), new Vector3(8f, 0.48f, 0.30f), darkWoodMat);
        Cube("Front Top Beam", root, new Vector3(0f, 3.66f, 3.62f), new Vector3(9.6f, 0.42f, 0.34f), darkWoodMat);

        Cube("Front Glass Left", root, new Vector3(-2.55f, 2.25f, 3.72f), new Vector3(3.15f, 2.5f, 0.035f), glassMat);
        Cube("Front Glass Right", root, new Vector3(2.92f, 2.25f, 3.72f), new Vector3(3.65f, 2.5f, 0.035f), glassMat);
        Cube("Front Mullion 1", root, new Vector3(-0.83f, 2.25f, 3.74f), new Vector3(0.12f, 2.72f, 0.12f), darkWoodMat);
        Cube("Front Mullion 2", root, new Vector3(1.03f, 2.25f, 3.74f), new Vector3(0.12f, 2.72f, 0.12f), darkWoodMat);
        Cube("Front Mullion 3", root, new Vector3(2.96f, 2.25f, 3.74f), new Vector3(0.10f, 2.60f, 0.10f), darkWoodMat);
        Cube("Front Mullion 4", root, new Vector3(-3.73f, 2.25f, 3.74f), new Vector3(0.10f, 2.60f, 0.10f), darkWoodMat);
        Cube("Front Mid Rail", root, new Vector3(-2.43f, 2.25f, 3.73f), new Vector3(3.95f, 0.09f, 0.09f), darkWoodMat);

        GameObject door = Cube("Entry Door", root, new Vector3(0.08f, 1.74f, 3.79f), new Vector3(1.30f, 2.15f, 0.12f), woodMat);
        door.transform.localEulerAngles = new Vector3(0f, 0f, 0f);
        Cube("Door Header", root, new Vector3(0.08f, 2.86f, 3.76f), new Vector3(1.52f, 0.18f, 0.18f), darkWoodMat);
        Cube("Door Left Trim", root, new Vector3(-0.59f, 1.74f, 3.76f), new Vector3(0.13f, 2.35f, 0.16f), darkWoodMat);
        Cube("Door Right Trim", root, new Vector3(0.75f, 1.74f, 3.76f), new Vector3(0.13f, 2.35f, 0.16f), darkWoodMat);
        Sphere("Door Handle", root, new Vector3(0.55f, 1.70f, 3.90f), new Vector3(0.12f, 0.12f, 0.09f), metalMat);

        BuildSideWindow(root, -4.72f, -1.68f, true, 2.7f);
        BuildSideWindow(root, 4.72f, 0.55f, false, 2.45f);
        BuildSideWindow(root, -4.72f, 1.65f, true, 1.7f);

        Cube("Roof Slab", root, new Vector3(0f, 4.02f, 0f), new Vector3(10.9f, 0.30f, 8.45f), roofMat);
        Cube("Roof Front Fascia", root, new Vector3(0f, 3.88f, 4.12f), new Vector3(10.9f, 0.20f, 0.18f), darkWoodMat);
        Cube("Roof Back Fascia", root, new Vector3(0f, 3.88f, -4.12f), new Vector3(10.9f, 0.20f, 0.18f), darkWoodMat);
        Cube("Roof Left Fascia", root, new Vector3(-5.36f, 3.88f, 0f), new Vector3(0.18f, 0.20f, 8.45f), darkWoodMat);
        Cube("Roof Right Fascia", root, new Vector3(5.36f, 3.88f, 0f), new Vector3(0.18f, 0.20f, 8.45f), darkWoodMat);

        for (int i = 0; i < 8; i++)
        {
            Cube("Facade Slat " + (i + 1), root,
                new Vector3(4.34f, 1.35f + i * 0.30f, 3.79f),
                new Vector3(1.00f, 0.10f, 0.08f), lightWoodMat);
        }

        BuildPorch(root);
    }

    private static void BuildSideWindow(Transform parent, float x, float z, bool left, float width)
    {
        float outward = left ? -0.31f : 0.31f;
        Cube(left ? "Left Window Glass" : "Right Window Glass", parent,
            new Vector3(x + outward, 2.28f, z), new Vector3(0.03f, 1.72f, width), glassMat);
        Cube((left ? "Left" : "Right") + " Window Top", parent,
            new Vector3(x + outward * 1.1f, 3.20f, z), new Vector3(0.11f, 0.15f, width + 0.18f), darkWoodMat);
        Cube((left ? "Left" : "Right") + " Window Bottom", parent,
            new Vector3(x + outward * 1.1f, 1.36f, z), new Vector3(0.11f, 0.15f, width + 0.18f), darkWoodMat);
        Cube((left ? "Left" : "Right") + " Window Side 1", parent,
            new Vector3(x + outward * 1.1f, 2.28f, z - width * 0.5f), new Vector3(0.11f, 1.98f, 0.13f), darkWoodMat);
        Cube((left ? "Left" : "Right") + " Window Side 2", parent,
            new Vector3(x + outward * 1.1f, 2.28f, z + width * 0.5f), new Vector3(0.11f, 1.98f, 0.13f), darkWoodMat);
    }

    private static void BuildPorch(Transform root)
    {
        Transform porch = Empty("Front Porch", root, new Vector3(0f, 0f, 5.1f)).transform;
        Cube("Deck Base", porch, new Vector3(0f, 0.18f, 0f), new Vector3(8.3f, 0.28f, 2.7f), darkWoodMat);
        for (int i = 0; i < 18; i++)
        {
            float x = -3.88f + i * 0.456f;
            Cube("Deck Plank " + (i + 1), porch, new Vector3(x, 0.36f, 0f),
                new Vector3(0.40f, 0.10f, 2.58f), lightWoodMat);
        }

        Cube("Step 1", porch, new Vector3(0f, 0.12f, 1.63f), new Vector3(3.8f, 0.24f, 0.65f), stoneMat);
        Cube("Step 2", porch, new Vector3(0f, -0.08f, 2.18f), new Vector3(3.4f, 0.22f, 0.60f), stoneMat);

        Cube("Porch Canopy", porch, new Vector3(0f, 3.72f, -0.05f), new Vector3(8.7f, 0.20f, 2.9f), roofMat);
        Cube("Porch Beam", porch, new Vector3(0f, 3.54f, 1.25f), new Vector3(8.7f, 0.24f, 0.24f), darkWoodMat);
        Cube("Porch Post Left", porch, new Vector3(-4.05f, 2.02f, 1.18f), new Vector3(0.24f, 3.42f, 0.24f), darkWoodMat);
        Cube("Porch Post Right", porch, new Vector3(4.05f, 2.02f, 1.18f), new Vector3(0.24f, 3.42f, 0.24f), darkWoodMat);
        BuildHangingLamp(porch, new Vector3(-2.3f, 3.19f, 0.92f));
        BuildHangingLamp(porch, new Vector3(2.3f, 3.19f, 0.92f));
    }

    private static void BuildHangingLamp(Transform parent, Vector3 position)
    {
        Cylinder("Lamp Cord", parent, position + Vector3.up * 0.30f, new Vector3(0.025f, 0.36f, 0.025f), blackMetalMat);
        Cylinder("Lamp Shade", parent, position, new Vector3(0.32f, 0.18f, 0.32f), blackMetalMat);
        Sphere("Lamp Bulb", parent, position + Vector3.down * 0.08f, new Vector3(0.18f, 0.18f, 0.18f), lampMat);
    }

    private static void BuildInterior(Transform root)
    {
        Cube("Woven Rug", root, new Vector3(-2.1f, 0.72f, -0.35f), new Vector3(3.8f, 0.035f, 2.7f), rugMat);
        BuildSofa(root, new Vector3(-2.15f, 0f, -1.64f));
        BuildCoffeeTable(root, new Vector3(-2.1f, 0f, 0.22f));
        BuildArmchair(root, new Vector3(2.4f, 0f, 0.12f), -24f);

        BuildKitchen(root);
        BuildDiningArea(root);
        BuildBookshelf(root, new Vector3(4.46f, 0.72f, -2.95f), -90f);
        BuildIndoorPlant(root, new Vector3(-4.36f, 0.72f, 2.72f), 0.92f);
        BuildIndoorPlant(root, new Vector3(3.98f, 0.72f, 2.85f), 0.72f);

        Cube("Living Room Art", root, new Vector3(-0.8f, 2.35f, -3.42f), new Vector3(1.7f, 1.05f, 0.07f), wallAccentMat);
        Cube("Art Inner", root, new Vector3(-0.8f, 2.35f, -3.36f), new Vector3(1.35f, 0.76f, 0.035f), flowerWhiteMat);
    }

    private static void BuildSofa(Transform parent, Vector3 origin)
    {
        Transform sofa = Empty("Living Room Sofa", parent, origin).transform;
        Cube("Sofa Base", sofa, new Vector3(0f, 0.52f, 0f), new Vector3(3.15f, 0.30f, 1.15f), fabricMat);
        Cube("Sofa Back", sofa, new Vector3(0f, 0.96f, -0.47f), new Vector3(3.05f, 0.78f, 0.24f), fabricMat);
        Cube("Sofa Arm Left", sofa, new Vector3(-1.48f, 0.82f, 0f), new Vector3(0.28f, 0.58f, 1.10f), fabricMat);
        Cube("Sofa Arm Right", sofa, new Vector3(1.48f, 0.82f, 0f), new Vector3(0.28f, 0.58f, 1.10f), fabricMat);
        Cube("Sofa Cushion 1", sofa, new Vector3(-0.75f, 0.74f, 0.08f), new Vector3(1.30f, 0.20f, 0.84f), fabricLightMat);
        Cube("Sofa Cushion 2", sofa, new Vector3(0.75f, 0.74f, 0.08f), new Vector3(1.30f, 0.20f, 0.84f), fabricLightMat);
        Cube("Accent Pillow", sofa, new Vector3(-0.95f, 1.02f, -0.26f), new Vector3(0.55f, 0.48f, 0.16f), flowerYellowMat,
            Quaternion.Euler(-8f, 0f, 6f));

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Cube("Sofa Foot", sofa, new Vector3(x * 1.25f, 0.29f, z * 0.38f),
                    new Vector3(0.12f, 0.22f, 0.12f), darkWoodMat);
            }
        }
    }

    private static void BuildCoffeeTable(Transform parent, Vector3 origin)
    {
        Transform table = Empty("Coffee Table", parent, origin).transform;
        Cube("Table Top", table, new Vector3(0f, 0.48f, 0f), new Vector3(1.85f, 0.12f, 0.92f), lightWoodMat);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Cube("Table Leg", table, new Vector3(x * 0.72f, 0.25f, z * 0.31f),
                    new Vector3(0.10f, 0.48f, 0.10f), blackMetalMat);
            }
        }

        Cylinder("Vase", table, new Vector3(0.46f, 0.68f, 0f), new Vector3(0.18f, 0.25f, 0.18f), terracottaMat);
        Sphere("Little Bouquet", table, new Vector3(0.46f, 0.98f, 0f), new Vector3(0.42f, 0.34f, 0.42f), flowerPinkMat);
        Cube("Book 1", table, new Vector3(-0.35f, 0.58f, 0.04f), new Vector3(0.55f, 0.08f, 0.35f), fabricMat,
            Quaternion.Euler(0f, 13f, 0f));
        Cube("Book 2", table, new Vector3(-0.34f, 0.66f, 0.01f), new Vector3(0.49f, 0.06f, 0.31f), flowerWhiteMat,
            Quaternion.Euler(0f, 5f, 0f));
    }

    private static void BuildArmchair(Transform parent, Vector3 origin, float rotationY)
    {
        Transform chair = Empty("Reading Chair", parent, origin, new Vector3(0f, rotationY, 0f)).transform;
        Cube("Chair Seat", chair, new Vector3(0f, 0.52f, 0f), new Vector3(1.25f, 0.28f, 1.05f), fabricMat);
        Cube("Chair Back", chair, new Vector3(0f, 0.96f, -0.41f), new Vector3(1.20f, 0.72f, 0.22f), fabricMat);
        Cube("Chair Arm 1", chair, new Vector3(-0.57f, 0.77f, 0f), new Vector3(0.18f, 0.46f, 1.0f), fabricMat);
        Cube("Chair Arm 2", chair, new Vector3(0.57f, 0.77f, 0f), new Vector3(0.18f, 0.46f, 1.0f), fabricMat);
        Cube("Chair Cushion", chair, new Vector3(0f, 0.70f, 0.03f), new Vector3(0.92f, 0.15f, 0.78f), fabricLightMat);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Cube("Chair Foot", chair, new Vector3(x * 0.44f, 0.29f, z * 0.34f),
                    new Vector3(0.09f, 0.24f, 0.09f), lightWoodMat);
            }
        }
    }

    private static void BuildKitchen(Transform parent)
    {
        Transform kitchen = Empty("Kitchen", parent, new Vector3(2.0f, 0.72f, -3.04f)).transform;
        Cube("Base Cabinet Run", kitchen, new Vector3(0f, 0.49f, 0f), new Vector3(3.95f, 0.98f, 0.82f), lightWoodMat);
        Cube("Countertop", kitchen, new Vector3(0f, 1.02f, -0.01f), new Vector3(4.05f, 0.10f, 0.88f), stoneMat);
        Cube("Upper Cabinet Run", kitchen, new Vector3(0f, 2.06f, -0.27f), new Vector3(3.95f, 0.90f, 0.38f), wallAccentMat);
        Cube("Range", kitchen, new Vector3(-1.15f, 0.74f, 0.025f), new Vector3(0.68f, 0.48f, 0.74f), blackMetalMat);
        Cube("Range Top", kitchen, new Vector3(-1.15f, 1.01f, 0.05f), new Vector3(0.70f, 0.04f, 0.74f), glassMat);
        Cube("Sink", kitchen, new Vector3(0.62f, 1.06f, 0.03f), new Vector3(0.85f, 0.10f, 0.56f), metalMat);
        Cube("Fridge", kitchen, new Vector3(2.55f, 1.10f, 0f), new Vector3(0.82f, 2.16f, 0.82f), metalMat);
        Cube("Fridge Handle", kitchen, new Vector3(2.51f, 1.16f, 0.43f), new Vector3(0.05f, 0.72f, 0.05f), blackMetalMat);

        for (int i = 0; i < 3; i++)
        {
            Cylinder("Kitchen Pendant " + (i + 1), kitchen,
                new Vector3(-0.9f + i * 1.0f, 2.30f, 0.45f),
                new Vector3(0.22f, 0.12f, 0.22f), blackMetalMat);
            Sphere("Kitchen Pendant Bulb " + (i + 1), kitchen,
                new Vector3(-0.9f + i * 1.0f, 2.18f, 0.45f),
                new Vector3(0.13f, 0.13f, 0.13f), lampMat);
        }
    }

    private static void BuildDiningArea(Transform parent)
    {
        Transform dining = Empty("Dining Area", parent, new Vector3(2.0f, 0.72f, 1.05f)).transform;
        Cube("Dining Table Top", dining, new Vector3(0f, 0.77f, 0f), new Vector3(2.2f, 0.12f, 1.15f), darkWoodMat);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Cube("Dining Table Leg", dining, new Vector3(x * 0.84f, 0.39f, z * 0.38f),
                    new Vector3(0.12f, 0.77f, 0.12f), darkWoodMat);
            }
        }

        BuildDiningChair(dining, new Vector3(-0.67f, 0f, 0.88f), 180f);
        BuildDiningChair(dining, new Vector3(0.67f, 0f, 0.88f), 180f);
        BuildDiningChair(dining, new Vector3(-0.67f, 0f, -0.88f), 0f);
        BuildDiningChair(dining, new Vector3(0.67f, 0f, -0.88f), 0f);

        Cylinder("Table Vase", dining, new Vector3(0f, 0.98f, 0f), new Vector3(0.13f, 0.20f, 0.13f), terracottaMat);
        Sphere("Table Flowers", dining, new Vector3(0f, 1.24f, 0f), new Vector3(0.42f, 0.30f, 0.42f), flowerWhiteMat);
    }

    private static void BuildDiningChair(Transform parent, Vector3 position, float rotationY)
    {
        Transform chair = Empty("Dining Chair", parent, position, new Vector3(0f, rotationY, 0f)).transform;
        Cube("Seat", chair, new Vector3(0f, 0.45f, 0f), new Vector3(0.58f, 0.10f, 0.58f), lightWoodMat);
        Cube("Back", chair, new Vector3(0f, 0.82f, -0.26f), new Vector3(0.58f, 0.72f, 0.08f), lightWoodMat);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                Cube("Chair Leg", chair, new Vector3(x * 0.23f, 0.22f, z * 0.23f),
                    new Vector3(0.07f, 0.44f, 0.07f), darkWoodMat);
            }
        }
    }

    private static void BuildBookshelf(Transform parent, Vector3 origin, float rotationY)
    {
        Transform shelf = Empty("Bookshelf", parent, origin, new Vector3(0f, rotationY, 0f)).transform;
        Cube("Bookcase Back", shelf, new Vector3(0f, 1.2f, 0f), new Vector3(1.55f, 2.4f, 0.10f), darkWoodMat);
        Cube("Bookcase Left", shelf, new Vector3(-0.74f, 1.2f, 0.18f), new Vector3(0.10f, 2.5f, 0.34f), darkWoodMat);
        Cube("Bookcase Right", shelf, new Vector3(0.74f, 1.2f, 0.18f), new Vector3(0.10f, 2.5f, 0.34f), darkWoodMat);

        for (int i = 0; i < 4; i++)
        {
            Cube("Bookshelf Shelf " + (i + 1), shelf, new Vector3(0f, 0.35f + i * 0.62f, 0.18f),
                new Vector3(1.55f, 0.08f, 0.34f), darkWoodMat);
            Material bookMat = i % 3 == 0 ? flowerYellowMat : i % 3 == 1 ? fabricMat : wallAccentMat;
            Cube("Books " + (i + 1), shelf, new Vector3(-0.12f, 0.54f + i * 0.62f, 0.29f),
                new Vector3(0.82f, 0.32f, 0.22f), bookMat);
        }
    }

    private static void BuildIndoorPlant(Transform parent, Vector3 origin, float scale)
    {
        Transform plant = Empty("Indoor Plant", parent, origin).transform;
        plant.localScale = Vector3.one * scale;
        Cylinder("Plant Pot", plant, new Vector3(0f, 0.24f, 0f), new Vector3(0.55f, 0.30f, 0.55f), terracottaMat);
        Cylinder("Plant Stem", plant, new Vector3(0f, 0.72f, 0f), new Vector3(0.07f, 0.55f, 0.07f), leafDarkMat);
        Sphere("Plant Leaves 1", plant, new Vector3(-0.28f, 1.13f, 0.03f), new Vector3(0.55f, 0.36f, 0.42f), leafMat);
        Sphere("Plant Leaves 2", plant, new Vector3(0.25f, 1.32f, -0.06f), new Vector3(0.53f, 0.40f, 0.47f), leafLightMat);
        Sphere("Plant Leaves 3", plant, new Vector3(0.02f, 1.55f, 0.07f), new Vector3(0.46f, 0.56f, 0.38f), leafMat);
    }

    private static void BuildLandscape(Transform root)
    {
        BuildTree(root, new Vector3(-10.8f, 0f, 7.2f), 1.15f, 4);
        BuildTree(root, new Vector3(10.8f, 0f, -5.5f), 1.00f, 7);
        BuildTree(root, new Vector3(7.2f, 0f, -11.0f), 1.20f, 11);
        BuildTree(root, new Vector3(-9.0f, 0f, -10.2f), 0.90f, 19);
        BuildTree(root, new Vector3(13.2f, 0f, 9.0f), 0.72f, 24);

        BuildShrub(root, new Vector3(-6.4f, 0f, 6.2f), 1.05f);
        BuildShrub(root, new Vector3(-5.4f, 0f, 6.8f), 0.74f);
        BuildShrub(root, new Vector3(6.5f, 0f, 6.0f), 1.10f);
        BuildShrub(root, new Vector3(7.4f, 0f, 5.3f), 0.72f);
        BuildShrub(root, new Vector3(-7.7f, 0f, -4.8f), 1.15f);
        BuildShrub(root, new Vector3(8.3f, 0f, -2.4f), 0.88f);

        BuildFlowerBed(root, new Vector3(-7.0f, 0.15f, 3.65f), 3.6f, 0.85f);
        BuildFlowerBed(root, new Vector3(7.0f, 0.15f, 3.65f), 3.2f, 0.85f);

        for (int i = 0; i < 12; i++)
        {
            float angle = i / 12f * Mathf.PI * 2f;
            float radius = 15.0f + (i % 3) * 0.55f;
            Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 0.18f, Mathf.Sin(angle) * 13.8f);
            Sphere("Border Rock " + (i + 1), root, position,
                new Vector3(0.62f + (i % 2) * 0.22f, 0.32f, 0.48f + (i % 3) * 0.12f), stoneMat);
        }

        BuildGardenLamp(root, new Vector3(-4.5f, 0f, 8.7f));
        BuildGardenLamp(root, new Vector3(4.5f, 0f, 8.7f));
        BuildBench(root, new Vector3(-9.0f, 0f, 3.0f), 90f);
    }

    private static void BuildTree(Transform parent, Vector3 origin, float scale, int seed)
    {
        Transform tree = Empty("Tree", parent, origin, new Vector3(0f, seed * 17f, 0f)).transform;
        tree.localScale = Vector3.one * scale;
        Cylinder("Tree Trunk", tree, new Vector3(0f, 1.65f, 0f), new Vector3(0.38f, 1.65f, 0.38f), darkWoodMat);
        Sphere("Canopy Large", tree, new Vector3(0f, 3.68f, 0f), new Vector3(2.65f, 2.35f, 2.55f), leafMat);
        Sphere("Canopy Left", tree, new Vector3(-1.02f, 3.35f, 0.18f), new Vector3(1.75f, 1.55f, 1.70f), leafLightMat);
        Sphere("Canopy Right", tree, new Vector3(0.92f, 3.50f, -0.18f), new Vector3(1.90f, 1.72f, 1.83f), leafDarkMat);
        Sphere("Canopy Top", tree, new Vector3(0.10f, 4.45f, 0.06f), new Vector3(1.65f, 1.45f, 1.63f), leafMat);
    }

    private static void BuildShrub(Transform parent, Vector3 origin, float scale)
    {
        Transform shrub = Empty("Shrub", parent, origin).transform;
        shrub.localScale = Vector3.one * scale;
        Sphere("Shrub Center", shrub, new Vector3(0f, 0.46f, 0f), new Vector3(1.55f, 0.82f, 1.32f), leafMat);
        Sphere("Shrub Left", shrub, new Vector3(-0.66f, 0.35f, 0.15f), new Vector3(1.10f, 0.62f, 0.96f), leafLightMat);
        Sphere("Shrub Right", shrub, new Vector3(0.64f, 0.34f, -0.10f), new Vector3(1.02f, 0.58f, 0.92f), leafDarkMat);
    }

    private static void BuildFlowerBed(Transform parent, Vector3 origin, float width, float depth)
    {
        Transform bed = Empty("Flower Bed", parent, origin).transform;
        Cube("Soil", bed, Vector3.zero, new Vector3(width, 0.12f, depth), earthMat);
        System.Random random = new System.Random(Mathf.RoundToInt(origin.x * 100f + origin.z));
        for (int i = 0; i < 18; i++)
        {
            float x = ((float)random.NextDouble() - 0.5f) * (width - 0.35f);
            float z = ((float)random.NextDouble() - 0.5f) * (depth - 0.20f);
            Cylinder("Flower Stem", bed, new Vector3(x, 0.23f, z), new Vector3(0.025f, 0.16f, 0.025f), leafDarkMat);
            Material bloom = i % 4 == 0 ? flowerPinkMat : i % 3 == 0 ? flowerYellowMat : flowerWhiteMat;
            Sphere("Flower", bed, new Vector3(x, 0.42f, z), new Vector3(0.12f, 0.12f, 0.12f), bloom);
        }
    }

    private static void BuildGardenLamp(Transform parent, Vector3 origin)
    {
        Transform lamp = Empty("Garden Lantern", parent, origin).transform;
        Cylinder("Post", lamp, new Vector3(0f, 0.68f, 0f), new Vector3(0.10f, 0.68f, 0.10f), blackMetalMat);
        Cube("Lantern", lamp, new Vector3(0f, 1.48f, 0f), new Vector3(0.34f, 0.42f, 0.34f), glassMat);
        Sphere("Warm Bulb", lamp, new Vector3(0f, 1.47f, 0f), new Vector3(0.16f, 0.20f, 0.16f), lampMat);
        Cube("Lantern Cap", lamp, new Vector3(0f, 1.72f, 0f), new Vector3(0.42f, 0.08f, 0.42f), blackMetalMat);
    }

    private static void BuildBench(Transform parent, Vector3 origin, float rotationY)
    {
        Transform bench = Empty("Garden Bench", parent, origin, new Vector3(0f, rotationY, 0f)).transform;
        Cube("Bench Seat", bench, new Vector3(0f, 0.58f, 0f), new Vector3(2.2f, 0.14f, 0.62f), lightWoodMat);
        Cube("Bench Back", bench, new Vector3(0f, 1.00f, -0.25f), new Vector3(2.2f, 0.65f, 0.12f), lightWoodMat);
        for (int x = -1; x <= 1; x += 2)
        {
            Cube("Bench Leg", bench, new Vector3(x * 0.82f, 0.28f, 0f),
                new Vector3(0.12f, 0.55f, 0.50f), blackMetalMat);
        }
    }

    private static void BuildLighting(Transform root)
    {
        GameObject sunGo = new GameObject("Late Afternoon Sun");
        sunGo.transform.SetParent(root, false);
        sunGo.transform.localRotation = Quaternion.Euler(35f, -32f, 0f);
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.88f, 0.70f);
        sun.intensity = 1.35f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.64f;
        sun.shadowBias = 0.045f;
        RenderSettings.sun = sun;

        GameObject fillGo = new GameObject("Cool Sky Fill");
        fillGo.transform.SetParent(root, false);
        fillGo.transform.localRotation = Quaternion.Euler(52f, 148f, 0f);
        Light fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(0.58f, 0.72f, 0.90f);
        fill.intensity = 0.32f;
        fill.shadows = LightShadows.None;

        BuildPointLight(root, "Living Warm Light", new Vector3(-2.2f, 3.22f, 0.5f), new Color(1f, 0.61f, 0.31f), 1.85f, 8.5f);
        BuildPointLight(root, "Kitchen Warm Light", new Vector3(2.1f, 3.02f, -2.0f), new Color(1f, 0.71f, 0.43f), 1.65f, 7.5f);
        BuildPointLight(root, "Porch Warm Light", new Vector3(0f, 3.18f, 5.45f), new Color(1f, 0.56f, 0.23f), 2.2f, 8.0f);
        BuildPointLight(root, "Garden Light Left", new Vector3(-4.5f, 1.52f, 8.7f), new Color(1f, 0.60f, 0.28f), 1.25f, 5.0f);
        BuildPointLight(root, "Garden Light Right", new Vector3(4.5f, 1.52f, 8.7f), new Color(1f, 0.60f, 0.28f), 1.25f, 5.0f);
    }

    private static void BuildPointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
    {
        GameObject lightGo = new GameObject(name);
        lightGo.transform.SetParent(parent, false);
        lightGo.transform.localPosition = position;
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.45f;
    }

    private static void BuildCamera()
    {
        GameObject focus = new GameObject("House Focus");
        focus.transform.position = new Vector3(0f, 1.95f, 0.4f);

        GameObject cameraGo = new GameObject("House Camera");
        cameraGo.tag = "MainCamera";
        Camera camera = cameraGo.AddComponent<Camera>();
        cameraGo.AddComponent<AudioListener>();
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.fieldOfView = 42f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 160f;
        camera.allowHDR = true;
        camera.allowMSAA = true;

        Demo2.HouseOrbitCamera orbit = cameraGo.AddComponent<Demo2.HouseOrbitCamera>();
        orbit.focus = focus.transform;
        orbit.yaw = 145f;
        orbit.pitch = 18f;
        orbit.distance = 18.5f;

        Quaternion rotation = Quaternion.Euler(orbit.pitch, orbit.yaw, 0f);
        cameraGo.transform.position = focus.transform.position + rotation * (Vector3.back * orbit.distance);
        cameraGo.transform.LookAt(focus.transform.position);
    }
}
