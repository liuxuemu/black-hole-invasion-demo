using System.IO;
using Demo2.City;
using Demo2.BlackHole;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public static class BlackHoleCitySceneBuilder
{
    private const string ScenePath = "Assets/Scenes/BlackHole.unity";
    private const string CityRootName = "Stylized City";
    private const string GameSystemsRootName = "Black Hole Game Systems";
    private const string SimpleCityRoot = "Assets/SimplePoly City - Low Poly Assets/Prefab";
    private const string CatronCityRoot = "Assets/CatronCity/ithappy/Cartoon_City_Free/Prefabs";
    private const string MaterialFolder = "Assets/Materials/BlackHole";
    private const string RuntimeUiFolder = "Assets/UI/BlackHoleRuntime";
    private const string PanelSettingsPath = RuntimeUiFolder + "/BlackHolePanelSettings.asset";
    private const string GameUiUxmlPath = RuntimeUiFolder + "/GameUI.uxml";

    private static Material pathMaterial;
    private static Material waterMaterial;
    private static Material outerGrassMaterial;
    private static Material playgroundRedMaterial;
    private static Material playgroundYellowMaterial;
    private static Material playgroundBlueMaterial;
    private static Material skinMaterial;
    private static Material clothingCreamMaterial;
    private static Material clothingNavyMaterial;
    private static Material birdMaterial;
    private static Material peopleSkinAdventurer;
    private static Material peopleSkinSkaterMale;
    private static Material peopleSkinCriminal;
    private static Material peopleSkinSkaterFemale;
    private static RuntimeAnimatorController people2PedestrianController;
    private static RuntimeAnimatorController peoplePedestrianController;

    [MenuItem("Tools/Black Hole/Build Stylized City Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Exit Play Mode before rebuilding the Black Hole city scene.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        GameObject previousCity = GameObject.Find(CityRootName);
        if (previousCity != null)
        {
            Object.DestroyImmediate(previousCity);
        }

        GameObject previousSystems = GameObject.Find(GameSystemsRootName);
        if (previousSystems != null)
        {
            Object.DestroyImmediate(previousSystems);
        }

        EnsureFolder("Assets/Materials");
        EnsureFolder(MaterialFolder);
        CreateDetailMaterials();
        CreatePedestrianControllers();

        GameObject city = new GameObject(CityRootName);
        Transform cityTransform = city.transform;

        Transform ground = CreateCategory("01 Ground", cityTransform);
        Transform roads = CreateCategory("02 Roads", cityTransform);
        Transform architecture = CreateCategory("03 Architecture", cityTransform);
        Transform park = CreateCategory("04 Central Park", cityTransform);
        Transform streetLife = CreateCategory("05 Street Life", cityTransform);
        Transform vehicles = CreateCategory("06 Vehicles", cityTransform);
        Transform landscape = CreateCategory("07 Landscape", cityTransform);
        Transform pedestrians = CreateCategory("08 Pedestrians", cityTransform);

        CreateGroundAndBlocks(ground);
        CreateRoadNetwork(roads);
        CreateArchitecture(architecture);
        CreatePark(park);
        CreateStreetLife(streetLife);
        CreateVehicles(vehicles);
        CreateOuterLandscape(landscape);
        CreatePedestrianActivity(pedestrians);
        CreateBirdFlock(landscape);
        ConfigureEnvironment();
        ConfigureCamera();
        CreateGameSystems();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.LookAt(
                new Vector3(0f, 14f, 0f),
                Quaternion.Euler(42f, -42f, 0f),
                170f);
            SceneView.lastActiveSceneView.Repaint();
        }

        Selection.activeGameObject = city;
        Debug.Log("Stylized low-poly city created in " + ScenePath);
    }

    private static void CreateGroundAndBlocks(Transform parent)
    {
        GameObject basePlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        basePlane.name = "Outer Grass";
        basePlane.transform.SetParent(parent, false);
        basePlane.transform.localPosition = new Vector3(0f, -0.08f, 0f);
        basePlane.transform.localScale = new Vector3(60f, 1f, 60f);

        basePlane.GetComponent<Renderer>().sharedMaterial = outerGrassMaterial;

        float[] blockCoordinates = { -150f, -90f, -30f, 30f, 90f, 150f };
        for (int xIndex = 0; xIndex < blockCoordinates.Length; xIndex++)
        {
            for (int zIndex = 0; zIndex < blockCoordinates.Length; zIndex++)
            {
                Vector2 center = new Vector2(blockCoordinates[xIndex], blockCoordinates[zIndex]);
                bool isPark = Mathf.Approximately(center.x, 30f) &&
                              Mathf.Approximately(center.y, 30f);
                bool isPocketPark = Mathf.Approximately(center.x, -90f) &&
                                    Mathf.Approximately(center.y, 90f);
                string tilePrefab = isPark || isPocketPark
                    ? SimpleCityRoot + "/Natures/Natures_Grass Tile.prefab"
                    : SimpleCityRoot + "/Roads/Road Concrete Tile.prefab";
                string tileName = isPark
                    ? "Park Grass"
                    : isPocketPark
                        ? "Pocket Park Grass"
                        : "City Block";

                for (int x = -1; x <= 1; x += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        SpawnPrefab(
                            tilePrefab,
                            tileName,
                            parent,
                            new Vector3(center.x + x * 10f, 0f, center.y + z * 10f),
                            0f);
                    }
                }
            }
        }
    }

    private static void CreateRoadNetwork(Transform parent)
    {
        int[] streetCenters = { -180, -120, -60, 0, 60, 120, 180 };
        for (int centerIndex = 0; centerIndex < streetCenters.Length; centerIndex++)
        {
            int xCenter = streetCenters[centerIndex];
            for (int z = -180; z <= 180; z += 20)
            {
                bool isIntersection = IsStreetCenter(z);
                SpawnPrefab(
                    isIntersection
                        ? SimpleCityRoot + "/Roads/Road Intersection_01.prefab"
                        : SimpleCityRoot + "/Roads/Road Lane_01.prefab",
                    isIntersection ? "Intersection" : "Avenue",
                    parent,
                    new Vector3(xCenter, 0f, z),
                    0f);
            }

            int zCenter = streetCenters[centerIndex];
            for (int x = -180; x <= 180; x += 20)
            {
                if (IsStreetCenter(x))
                {
                    continue;
                }

                SpawnPrefab(
                    SimpleCityRoot + "/Roads/Road Lane_01.prefab",
                    "Cross Street",
                    parent,
                    new Vector3(x, 0f, zCenter),
                    90f);
            }
        }
    }

    private static void CreateArchitecture(Transform parent)
    {
        Transform highriseDistrict = CreateCategory("Financial District", parent);
        Transform residentialDistrict = CreateCategory("Residential District", parent);
        Transform commercialDistrict = CreateCategory("Commercial District", parent);
        Transform outerResidential = CreateCategory("Residential Expansion", parent);
        Transform outerHighrise = CreateCategory("Highrise Expansion", parent);
        Transform outerCommercial = CreateCategory("Commercial Expansion", parent);
        Transform civicDistrict = CreateCategory("Civic District", parent);

        GameObject centralLandmark = SpawnPrefab(
            CatronCityRoot + "/Buildings/Regular_Building_TwistedTower_Large.prefab",
            "Central Spiral Skyscraper",
            highriseDistrict,
            new Vector3(-30f, 0.03f, 36.5f),
            180f);
        if (centralLandmark != null)
        {
            centralLandmark.transform.localScale = new Vector3(1f, 1.14f, 1f);
            float top = GetTopY(centralLandmark);
            CreatePrimitive(
                "Central Tower Beacon",
                PrimitiveType.Cylinder,
                highriseDistrict,
                new Vector3(-30f, top + 4f, 36.5f),
                new Vector3(0.3f, 4f, 0.3f),
                Quaternion.identity,
                playgroundRedMaterial);
        }

        GameObject towerC = SpawnBuilding(
            "Building_Residential_color02",
            "Blue Residence Tower",
            highriseDistrict,
            new Vector3(-40f, 0f, 20f),
            180f);
        AddRoofProp("Props_Roof Solar Panel", towerC, new Vector3(-2.5f, 0.02f, 0.5f), 0f);
        AddRoofProp("Props_Roof Solar Panel", towerC, new Vector3(2.4f, 0.02f, 0.5f), 0f);

        GameObject towerD = SpawnBuilding(
            "Building Sky_big_color03",
            "Terrace Tower",
            highriseDistrict,
            new Vector3(-20f, 0f, 20f),
            180f);
        AddRoofProp("Props_Roof prop air", towerD, new Vector3(-2f, 0.03f, 1f), 0f);
        AddRoofProp("Props_Roof prop air", towerD, new Vector3(2f, 0.03f, -1f), 90f);

        CreatePrimitive(
            "Skyline Tower Plaza",
            PrimitiveType.Cube,
            highriseDistrict,
            new Vector3(-30f, 0.02f, 90f),
            new Vector3(36f, 0.08f, 32f),
            Quaternion.identity,
            pathMaterial);
        SpawnPrefab(
            CatronCityRoot + "/Buildings/Regular_Building_TwistedTower_Large.prefab",
            "Skyline Landmark Tower",
            highriseDistrict,
            new Vector3(-30f, 0.03f, 90f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Big Tree.prefab",
            "Skyline Tower Tree",
            highriseDistrict,
            new Vector3(-50f, 0.04f, 82f),
            18f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Fir Tree.prefab",
            "Skyline Tower Tree",
            highriseDistrict,
            new Vector3(-10f, 0.04f, 82f),
            -18f);

        CreatePrimitive(
            "Eco Highrise Plaza",
            PrimitiveType.Cube,
            highriseDistrict,
            new Vector3(30f, 0.02f, 90f),
            new Vector3(36f, 0.08f, 32f),
            Quaternion.identity,
            pathMaterial);
        SpawnPrefab(
            CatronCityRoot + "/Buildings/Eco_Building_Grid.prefab",
            "Eco Highrise",
            highriseDistrict,
            new Vector3(30f, 0.03f, 90f),
            180f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Bush_01.prefab",
            "Eco Highrise Garden",
            highriseDistrict,
            new Vector3(16f, 0.04f, 84f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Bush_02.prefab",
            "Eco Highrise Garden",
            highriseDistrict,
            new Vector3(44f, 0.04f, 84f),
            0f);

        GameObject houseA = SpawnBuilding(
            "Building_House_01_color01",
            "Family House A",
            residentialDistrict,
            new Vector3(-40f, 0f, -20f),
            0f);
        AddRoofProp("Props_Roof Solar Panel", houseA, new Vector3(0f, 0.03f, 0f), 0f);

        SpawnBuilding(
            "Building_House_02_color02",
            "Family House B",
            residentialDistrict,
            new Vector3(-40f, 0f, -40f),
            0f);

        GameObject apartment = SpawnBuilding(
            "Building_Residential_color01",
            "Garden Apartments",
            residentialDistrict,
            new Vector3(-20f, 0f, -40f),
            0f);
        AddRoofProp("Props_Roof Antenna", apartment, new Vector3(-2f, 0f, 1f), 0f);

        SpawnBuilding(
            "Building_House_04_color03",
            "Courtyard House",
            residentialDistrict,
            new Vector3(-20f, 0f, -20f),
            0f);

        SpawnBuilding(
            "Building_Coffee Shop",
            "Corner Coffee",
            commercialDistrict,
            new Vector3(20f, 0f, -39f),
            0f);

        SpawnBuilding(
            "Building_Fast Food",
            "Fast Food",
            commercialDistrict,
            new Vector3(40f, 0f, -39f),
            0f);

        SpawnBuilding(
            "Building_Super Market",
            "Supermarket",
            commercialDistrict,
            new Vector3(30f, 0f, -20f),
            0f);

        CreateCourtyardDetails(parent, residentialDistrict);
        CreateCommercialDetails(parent, commercialDistrict);
        CreateResidentialNeighborhood(outerResidential, new Vector2(-90f, -30f), 0);
        CreateResidentialNeighborhood(outerResidential, new Vector2(-30f, -90f), 1);
        CreateStadiumBlock(outerHighrise, new Vector2(90f, -30f));
        CreateLandmarkBlock(outerHighrise, new Vector2(90f, 30f), 4);

        CreateCommercialNeighborhood(outerCommercial, new Vector2(-90f, 30f), 0);
        CreateCommercialNeighborhood(outerCommercial, new Vector2(30f, -90f), 1);
        CreateCommercialNeighborhood(outerCommercial, new Vector2(-90f, -90f), 2);
        CreateCommercialNeighborhood(outerCommercial, new Vector2(90f, -90f), 3);

        CreateHighriseNeighborhood(outerHighrise, new Vector2(90f, 90f), 0);
        CreateCivicPlaza(civicDistrict, new Vector2(-90f, 90f));
        CreatePocketGardens(parent);
        CreateOuterRingArchitecture(parent);
    }

    private static void CreateOuterRingArchitecture(Transform parent)
    {
        Transform skyline = CreateCategory("Skyline Ring", parent);
        Transform outerBlocks = CreateCategory("Outer City", parent);
        float[] blockCoordinates = { -150f, -90f, -30f, 30f, 90f, 150f };

        for (int xIndex = 0; xIndex < blockCoordinates.Length; xIndex++)
        {
            for (int zIndex = 0; zIndex < blockCoordinates.Length; zIndex++)
            {
                float x = blockCoordinates[xIndex];
                float z = blockCoordinates[zIndex];
                bool onOuterRing = Mathf.Approximately(Mathf.Abs(x), 150f) ||
                                   Mathf.Approximately(Mathf.Abs(z), 150f);
                if (!onOuterRing)
                {
                    continue;
                }

                Vector2 center = new Vector2(x, z);
                if (Mathf.Approximately(z, 150f))
                {
                    if (xIndex % 2 == 0)
                    {
                        CreateLandmarkBlock(skyline, center, xIndex / 2);
                    }
                    else
                    {
                        CreateHighriseNeighborhood(outerBlocks, center, zIndex + xIndex);
                    }
                }
                else if (Mathf.Approximately(z, -150f))
                {
                    if (xIndex % 2 == 0)
                    {
                        CreateCommercialNeighborhood(outerBlocks, center, 3);
                    }
                    else
                    {
                        CreateResidentialNeighborhood(outerBlocks, center, xIndex + 2);
                    }
                }
                else if ((xIndex + zIndex) % 2 == 0)
                {
                    CreateResidentialNeighborhood(outerBlocks, center, xIndex + zIndex);
                }
                else
                {
                    CreateCommercialNeighborhood(outerBlocks, center, xIndex + zIndex);
                }
            }
        }
    }

    private static void CreateStadiumBlock(Transform parent, Vector2 center)
    {
        Transform stadiumRoot = CreateCategory("City Stadium", parent);
        CreatePrimitive(
            "Stadium Plaza",
            PrimitiveType.Cube,
            stadiumRoot,
            new Vector3(center.x, 0.035f, center.y),
            new Vector3(39f, 0.08f, 39f),
            Quaternion.identity,
            pathMaterial);

        GameObject stadium = SpawnPrefab(
            SimpleCityRoot + "/Buildings/Building_Stadium.prefab",
            "City Stadium",
            stadiumRoot,
            new Vector3(center.x, 0.05f, center.y),
            90f);
        if (stadium != null)
        {
            stadium.transform.localScale = new Vector3(0.82f, 0.82f, 0.82f);
        }

        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_BillBoard_medium.prefab",
            "Stadium Sign",
            stadiumRoot,
            new Vector3(center.x, 0.05f, center.y - 17f),
            180f);

        Vector3[] treePositions =
        {
            new Vector3(center.x - 18f, 0.04f, center.y - 18f),
            new Vector3(center.x + 18f, 0.04f, center.y - 18f),
            new Vector3(center.x - 18f, 0.04f, center.y + 18f),
            new Vector3(center.x + 18f, 0.04f, center.y + 18f)
        };
        for (int i = 0; i < treePositions.Length; i++)
        {
            SpawnPrefab(
                SimpleCityRoot + "/Natures/Natures_Cube Tree.prefab",
                "Stadium Tree",
                stadiumRoot,
                treePositions[i],
                i * 45f);
        }

        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Stadium Bench",
            stadiumRoot,
            new Vector3(center.x - 17f, 0.1f, center.y - 10f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Stadium Bench",
            stadiumRoot,
            new Vector3(center.x + 17f, 0.1f, center.y - 10f),
            -90f);

        CreateMarketStall(
            stadiumRoot,
            new Vector3(center.x - 15f, 0f, center.y - 15f),
            playgroundRedMaterial);
        CreateMarketStall(
            stadiumRoot,
            new Vector3(center.x + 15f, 0f, center.y - 15f),
            playgroundYellowMaterial);

        string[] parkedCars =
        {
            "Vehicle_Car_color01",
            "Vehicle_Taxi",
            "Vehicle_SUV_color02"
        };
        for (int i = 0; i < parkedCars.Length; i++)
        {
            SpawnPrefab(
                SimpleCityRoot + "/Vehicles/Vehicle with Static Wheels/" + parkedCars[i] + ".prefab",
                "Stadium Parking Car",
                stadiumRoot,
                new Vector3(center.x - 7f + i * 7f, 0.22f, center.y - 16.3f),
                90f);
        }
    }

    private static void CreateLandmarkBlock(Transform parent, Vector2 center, int variant)
    {
        string[] landmarks =
        {
            CatronCityRoot + "/Buildings/Eco_Building_Slope.prefab",
            CatronCityRoot + "/Buildings/Regular_Building_TwistedTower_Large.prefab",
            CatronCityRoot + "/Buildings/Eco_Building_Grid.prefab",
            CatronCityRoot + "/Buildings/Regular_Building_TwistedTower_Large.prefab",
            CatronCityRoot + "/Buildings/Eco_Building_Grid.prefab",
            CatronCityRoot + "/Buildings/Eco_Building_Grid.prefab"
        };
        string[] names =
        {
            "Grand Eco Spire",
            "Grand Wrapped Tower",
            "Grand Park Tower",
            "Grand Business Tower",
            "Grand East Tower",
            "Grand Harbor Tower"
        };

        int index = variant % landmarks.Length;
        CreatePrimitive(
            names[index] + " Plaza",
            PrimitiveType.Cube,
            parent,
            new Vector3(center.x, 0.02f, center.y),
            new Vector3(38f, 0.08f, 38f),
            Quaternion.identity,
            pathMaterial);

        Transform landmarkGroup = CreateCategory(names[index], parent);
        landmarkGroup.localPosition = new Vector3(center.x, 0.03f, center.y);
        GameObject tower = SpawnPrefab(
            landmarks[index],
            names[index],
            landmarkGroup,
            Vector3.zero,
            index % 2 == 0 ? 90f : 0f);
        if (tower == null)
        {
            return;
        }

        if (index == 1 || index == 5)
        {
            tower.transform.localScale = new Vector3(1f, 1.16f, 1f);
        }

        float top = GetTopY(tower);
        CreatePrimitive(
            "Beacon Mast",
            PrimitiveType.Cylinder,
            landmarkGroup,
            new Vector3(0f, top + 4f, 0f),
            new Vector3(0.28f, 4f, 0.28f),
            Quaternion.identity,
            playgroundRedMaterial);
        CreatePrimitive(
            "Aircraft Warning Light",
            PrimitiveType.Sphere,
            landmarkGroup,
            new Vector3(0f, top + 8.1f, 0f),
            new Vector3(0.8f, 0.8f, 0.8f),
            Quaternion.identity,
            playgroundRedMaterial);

        if (index == 2 || index == 5)
        {
            AddRoofProp("Props_Roof Helipad", tower, Vector3.zero, 0f);
        }

        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Big Tree.prefab",
            "Landmark Plaza Tree",
            landmarkGroup,
            new Vector3(-15f, 0.02f, -14f),
            index * 34f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Fir Tree.prefab",
            "Landmark Plaza Tree",
            landmarkGroup,
            new Vector3(15f, 0.02f, -14f),
            -index * 28f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Landmark Plaza Bench",
            landmarkGroup,
            new Vector3(-14f, 0.1f, 11f),
            90f);
    }

    private static void CreateResidentialNeighborhood(
        Transform parent,
        Vector2 center,
        int variant)
    {
        string[] houses = GetResidentialSet(variant);
        Vector2[] offsets =
        {
            new Vector2(-10f, -10f),
            new Vector2(10f, -10f),
            new Vector2(-10f, 10f),
            new Vector2(10f, 10f)
        };

        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2 offset = offsets[i];
            float yaw = offset.y > 0f ? 180f : 0f;
            GameObject building = SpawnBuilding(
                houses[i],
                "Residential Building",
                parent,
                new Vector3(center.x + offset.x, 0f, center.y + offset.y),
                yaw);

            if (houses[i].Contains("Residential") && i % 2 == 0)
            {
                AddRoofProp(
                    "Props_Roof Solar Panel",
                    building,
                    new Vector3(-1.8f, 0.03f, 0.4f),
                    0f);
            }
        }

        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Big Tree.prefab",
            "Neighborhood Tree",
            parent,
            new Vector3(center.x, 0.03f, center.y),
            variant * 41f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Dustbin.prefab",
            "Neighborhood Bin",
            parent,
            new Vector3(center.x - 16f, 0.22f, center.y - 16f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Neighborhood Bench",
            parent,
            new Vector3(center.x + 16f, 0.22f, center.y - 15.5f),
            -90f);
    }

    private static void CreateCommercialNeighborhood(
        Transform parent,
        Vector2 center,
        int variant)
    {
        string[] shops = GetCommercialSet(variant);
        GameObject firstShop = SpawnBuilding(
            shops[0],
            "Neighborhood Shop",
            parent,
            new Vector3(center.x - 10f, 0f, center.y - 10f),
            0f);
        GameObject secondShop = SpawnBuilding(
            shops[1],
            "Neighborhood Shop",
            parent,
            new Vector3(center.x + 10f, 0f, center.y - 10f),
            0f);
        GameObject thirdShop = SpawnBuilding(
            shops[2],
            "Neighborhood Shop",
            parent,
            new Vector3(center.x, 0f, center.y + 10f),
            180f);

        AddRoofProp("Props_Roof prop air", firstShop, new Vector3(-2f, 0.04f, 0f), 0f);
        AddRoofProp("Props_Roof prop air", secondShop, new Vector3(2f, 0.04f, 0f), 90f);
        AddRoofProp("Props_Roof Solar Panel", thirdShop, new Vector3(0f, 0.04f, 0f), 0f);

        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_BillBoard_medium.prefab",
            "Neighborhood Billboard",
            parent,
            new Vector3(center.x + 14f, 0.02f, center.y + 15f),
            225f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Shop Bench",
            parent,
            new Vector3(center.x - 16f, 0.22f, center.y + 12f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Pot Bush_small.prefab",
            "Shop Planter",
            parent,
            new Vector3(center.x + 16f, 0.22f, center.y - 14f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic cone.prefab",
            "Shop Cone",
            parent,
            new Vector3(center.x - 3f, 0.22f, center.y - 16.5f),
            variant * 30f);

        CreatePrimitive(
            "Outdoor Cafe Table",
            PrimitiveType.Cylinder,
            parent,
            new Vector3(center.x - 13.5f, 0.68f, center.y + 7.5f),
            new Vector3(1.5f, 0.07f, 1.5f),
            Quaternion.identity,
            clothingCreamMaterial);
        CreatePrimitive(
            "Cafe Table Leg",
            PrimitiveType.Cylinder,
            parent,
            new Vector3(center.x - 13.5f, 0.35f, center.y + 7.5f),
            new Vector3(0.16f, 0.6f, 0.16f),
            Quaternion.identity,
            playgroundBlueMaterial);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Coffee shop chair.prefab",
            "Cafe Chair",
            parent,
            new Vector3(center.x - 15f, 0.23f, center.y + 7.5f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Coffee shop chair.prefab",
            "Cafe Chair",
            parent,
            new Vector3(center.x - 12f, 0.23f, center.y + 7.5f),
            -90f);
    }

    private static void CreateHighriseNeighborhood(Transform parent, Vector2 center, int variant)
    {
        string[] towers =
        {
            "Building Sky_big_color02",
            "Building Sky_small_color03",
            "Building Sky_big_color01",
            "Building_Residential_color03"
        };
        Vector2[] offsets =
        {
            new Vector2(-10f, -10f),
            new Vector2(10f, -10f),
            new Vector2(-10f, 10f),
            new Vector2(10f, 10f)
        };

        GameObject tallest = null;
        for (int i = 0; i < towers.Length; i++)
        {
            float yaw = offsets[i].y > 0f ? 180f : 0f;
            GameObject tower = SpawnBuilding(
                towers[(i + variant) % towers.Length],
                "Expansion Tower",
                parent,
                new Vector3(center.x + offsets[i].x, 0f, center.y + offsets[i].y),
                yaw);
            if (i == 0)
            {
                tallest = tower;
            }
        }

        AddRoofProp("Props_Roof Helipad", tallest, Vector3.zero, 0f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Big Tree.prefab",
            "Highrise Plaza Tree",
            parent,
            new Vector3(center.x - 16f, 0.03f, center.y),
            24f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Cube Tree.prefab",
            "Highrise Plaza Tree",
            parent,
            new Vector3(center.x + 16f, 0.03f, center.y),
            -24f);
    }

    private static void CreateCivicPlaza(Transform parent, Vector2 center)
    {
        Transform plaza = CreateCategory("Town Plaza", parent);
        CreatePrimitive(
            "Civic Paved Plaza",
            PrimitiveType.Cylinder,
            plaza,
            new Vector3(center.x, 0.035f, center.y),
            new Vector3(28f, 0.06f, 28f),
            Quaternion.identity,
            pathMaterial);

        SpawnPrefab(
            CatronCityRoot + "/Props/Fountain_03.prefab",
            "Civic Fountain",
            plaza,
            new Vector3(center.x, 0.08f, center.y),
            30f);

        Vector3 stageCenter = new Vector3(center.x + 11f, 0f, center.y + 8f);
        CreatePrimitive(
            "Community Stage",
            PrimitiveType.Cube,
            plaza,
            stageCenter + new Vector3(0f, 0.22f, 0f),
            new Vector3(9f, 0.44f, 6.5f),
            Quaternion.identity,
            playgroundBlueMaterial);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                CreatePrimitive(
                    "Canopy Post",
                    PrimitiveType.Cube,
                    plaza,
                    stageCenter + new Vector3(x * 3.7f, 2.2f, z * 2.5f),
                    new Vector3(0.2f, 4.2f, 0.2f),
                    Quaternion.identity,
                    playgroundYellowMaterial);
            }
        }

        CreatePrimitive(
            "Community Canopy",
            PrimitiveType.Cube,
            plaza,
            stageCenter + new Vector3(0f, 4.35f, 0f),
            new Vector3(9.6f, 0.24f, 7f),
            Quaternion.identity,
            playgroundRedMaterial);

        CreateMarketStall(plaza, new Vector3(center.x - 11f, 0f, center.y + 10f), playgroundRedMaterial);
        CreateMarketStall(plaza, new Vector3(center.x - 15f, 0f, center.y + 3f), playgroundYellowMaterial);
        CreateMarketStall(plaza, new Vector3(center.x + 7f, 0f, center.y - 13f), playgroundBlueMaterial);

        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Plaza Bench",
            plaza,
            new Vector3(center.x - 15f, 0.09f, center.y - 8f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Plaza Bench",
            plaza,
            new Vector3(center.x + 15f, 0.09f, center.y - 8f),
            -90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Plaza Bench",
            plaza,
            new Vector3(center.x - 15f, 0.09f, center.y + 12f),
            90f);

        Vector3[] treePositions =
        {
            new Vector3(center.x - 16f, 0.03f, center.y - 16f),
            new Vector3(center.x + 16f, 0.03f, center.y + 16f),
            new Vector3(center.x + 17f, 0.03f, center.y - 16f)
        };
        for (int i = 0; i < treePositions.Length; i++)
        {
            SpawnPrefab(
                SimpleCityRoot + "/Natures/Natures_Big Tree.prefab",
                "Civic Plaza Tree",
                plaza,
                treePositions[i],
                i * 67f);
        }
    }

    private static void CreateMarketStall(Transform parent, Vector3 position, Material awningMaterial)
    {
        Transform stall = CreateCategory("Market Stall", parent);
        stall.localPosition = position;
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                CreatePrimitive(
                    "Stall Post",
                    PrimitiveType.Cube,
                    stall,
                    new Vector3(x * 1.45f, 1.25f, z * 1.05f),
                    new Vector3(0.12f, 2.5f, 0.12f),
                    Quaternion.identity,
                    playgroundBlueMaterial);
            }
        }

        CreatePrimitive(
            "Stall Counter",
            PrimitiveType.Cube,
            stall,
            new Vector3(0f, 0.72f, -0.8f),
            new Vector3(3.1f, 1.25f, 0.65f),
            Quaternion.identity,
            clothingCreamMaterial);
        CreatePrimitive(
            "Stall Awning",
            PrimitiveType.Cube,
            stall,
            new Vector3(0f, 2.55f, 0f),
            new Vector3(3.7f, 0.18f, 2.6f),
            Quaternion.Euler(0f, 0f, 5f),
            awningMaterial);
    }

    private static void CreatePocketGardens(Transform parent)
    {
        Vector3[] treePositions =
        {
            new Vector3(-168f, 0.03f, -168f),
            new Vector3(-132f, 0.03f, -168f),
            new Vector3(132f, 0.03f, 168f),
            new Vector3(168f, 0.03f, 132f),
            new Vector3(132f, 0.03f, -168f),
            new Vector3(168f, 0.03f, -132f),
            new Vector3(-168f, 0.03f, 132f),
            new Vector3(-132f, 0.03f, 168f)
        };
        for (int i = 0; i < treePositions.Length; i++)
        {
            SpawnPrefab(
                i % 2 == 0
                    ? SimpleCityRoot + "/Natures/Natures_Cube Tree.prefab"
                    : SimpleCityRoot + "/Natures/Natures_Fir Tree.prefab",
                "Block Garden Tree",
                parent,
                treePositions[i],
                i * 29f);
        }

        for (int x = -150; x <= 150; x += 60)
        {
            for (int z = -150; z <= 150; z += 60)
            {
                if (x == 30 && z == 30)
                {
                    continue;
                }

                int bushVariant = (Mathf.Abs(x + z) / 30) % 3 + 1;
                SpawnPrefab(
                    SimpleCityRoot + "/Natures/Natures_Bush_0" + bushVariant + ".prefab",
                    "Block Garden Bush",
                    parent,
                    new Vector3(x - 17f, 0.03f, z - 17f),
                    x + z);
            }
        }
    }

    private static string[] GetResidentialSet(int variant)
    {
        switch (variant % 4)
        {
            case 0:
                return new[]
                {
                    "Building_House_01_color02",
                    "Building_House_02_color03",
                    "Building_Residential_color03",
                    "Building_House_03_color01"
                };
            case 1:
                return new[]
                {
                    "Building_House_03_color02",
                    "Building_House_04_color01",
                    "Building_House_01_color03",
                    "Building_Residential_color02"
                };
            case 2:
                return new[]
                {
                    "Building_Residential_color01",
                    "Building_House_02_color01",
                    "Building_House_04_color02",
                    "Building_House_03_color03"
                };
            default:
                return new[]
                {
                    "Building_House_02_color02",
                    "Building_Residential_color03",
                    "Building_House_01_color01",
                    "Building_House_04_color03"
                };
        }
    }

    private static string[] GetCommercialSet(int variant)
    {
        switch (variant % 4)
        {
            case 0:
                return new[] { "Building_Coffee Shop", "Building_Bakery", "Building_Books Shop" };
            case 1:
                return new[] { "Building_Fast Food", "Building_Pizza", "Building_Gift Shop" };
            case 2:
                return new[] { "Building_Super Market", "Building_Drug Store", "Building_Music Store" };
            default:
                return new[] { "Building_Gas Station", "Building_Auto Service", "Building_Factory" };
        }
    }

    private static void CreateCourtyardDetails(Transform cityParent, Transform district)
    {
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Big Tree.prefab",
            "Apartment Tree",
            district,
            new Vector3(-30f, 0.03f, -30f),
            28f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Bush_02.prefab",
            "Apartment Hedge",
            district,
            new Vector3(-29f, 0.02f, -23f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Bush_03.prefab",
            "Apartment Hedge",
            district,
            new Vector3(-11.5f, 0.02f, -31f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Courtyard Bench",
            district,
            new Vector3(-27f, 0.24f, -31.5f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Fence.prefab",
            "Courtyard Fence",
            district,
            new Vector3(-30f, 0.02f, -11.2f),
            0f);

        CreateTownhouseLabelSign(cityParent);
    }

    private static void CreateTownhouseLabelSign(Transform parent)
    {
        GameObject sign = new GameObject("Residential District Sign");
        sign.transform.SetParent(parent, false);
        sign.transform.localPosition = new Vector3(-50f, 0f, -12f);
        sign.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

        CreatePrimitive(
            "Sign Post Left",
            PrimitiveType.Cube,
            sign.transform,
            new Vector3(-1.8f, 1.35f, 0f),
            new Vector3(0.16f, 2.7f, 0.16f),
            Quaternion.identity,
            playgroundBlueMaterial);
        CreatePrimitive(
            "Sign Post Right",
            PrimitiveType.Cube,
            sign.transform,
            new Vector3(1.8f, 1.35f, 0f),
            new Vector3(0.16f, 2.7f, 0.16f),
            Quaternion.identity,
            playgroundBlueMaterial);
        CreatePrimitive(
            "District Board",
            PrimitiveType.Cube,
            sign.transform,
            new Vector3(0f, 2.35f, 0f),
            new Vector3(4.2f, 1.2f, 0.14f),
            Quaternion.identity,
            playgroundYellowMaterial);
    }

    private static void CreateCommercialDetails(Transform cityParent, Transform district)
    {
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_BillBoard_large.prefab",
            "Shopping Billboard",
            district,
            new Vector3(50f, 0.02f, -12f),
            180f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Cafe Bench",
            district,
            new Vector3(10.8f, 0.22f, -33f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Coffee shop chair.prefab",
            "Cafe Chair",
            district,
            new Vector3(11.2f, 0.22f, -29f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Coffee shop chair.prefab",
            "Cafe Chair",
            district,
            new Vector3(13.3f, 0.22f, -29f),
            180f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic cone.prefab",
            "Road Works Cone",
            cityParent,
            new Vector3(8.4f, 0.22f, -50f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic cone.prefab",
            "Road Works Cone",
            cityParent,
            new Vector3(8.4f, 0.22f, -46f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic Control Barrier Fence.prefab",
            "Road Works Barrier",
            cityParent,
            new Vector3(8.6f, 0.22f, -43f),
            90f);
    }

    private static void CreatePark(Transform parent)
    {
        Material path = pathMaterial;

        CreatePrimitive(
            "Park East West Path",
            PrimitiveType.Cube,
            parent,
            new Vector3(30f, 0.035f, 30f),
            new Vector3(31f, 0.07f, 2.2f),
            Quaternion.identity,
            path);
        CreatePrimitive(
            "Park North South Path",
            PrimitiveType.Cube,
            parent,
            new Vector3(30f, 0.035f, 30f),
            new Vector3(2.2f, 0.07f, 31f),
            Quaternion.identity,
            path);
        CreatePrimitive(
            "Fountain Plaza",
            PrimitiveType.Cylinder,
            parent,
            new Vector3(30f, 0.04f, 30f),
            new Vector3(11f, 0.05f, 11f),
            Quaternion.identity,
            path);

        SpawnPrefab(
            CatronCityRoot + "/Props/Fountain_03.prefab",
            "Central Fountain",
            parent,
            new Vector3(30f, 0.08f, 30f),
            0f);

        CreatePond(parent);
        CreatePlayground(parent);
        CreateParkFurniture(parent);
    }

    private static void CreatePond(Transform parent)
    {
        Transform pondRoot = CreateCategory("Pond", parent);

        CreatePrimitive(
            "Pond Stone Rim",
            PrimitiveType.Cylinder,
            pondRoot,
            new Vector3(18f, 0.06f, 41f),
            new Vector3(10f, 0.07f, 7f),
            Quaternion.identity,
            pathMaterial);
        CreatePrimitive(
            "Pond Water",
            PrimitiveType.Cylinder,
            pondRoot,
            new Vector3(18f, 0.12f, 41f),
            new Vector3(9.1f, 0.035f, 6.2f),
            Quaternion.identity,
            waterMaterial);

        Vector3[] rockPositions =
        {
            new Vector3(13f, 0.16f, 39f),
            new Vector3(15.2f, 0.16f, 44.5f),
            new Vector3(21.5f, 0.16f, 44.3f),
            new Vector3(23.1f, 0.16f, 40.5f)
        };
        for (int i = 0; i < rockPositions.Length; i++)
        {
            SpawnPrefab(
                i % 2 == 0
                    ? SimpleCityRoot + "/Natures/Natures_Rock_Big.prefab"
                    : SimpleCityRoot + "/Natures/Natures_Rock_small.prefab",
                "Pond Rock",
                pondRoot,
                rockPositions[i],
                i * 37f);
        }

        CreatePrimitive(
            "Pond Path",
            PrimitiveType.Cube,
            parent,
            new Vector3(23f, 0.04f, 37.5f),
            new Vector3(2.2f, 0.07f, 6f),
            Quaternion.identity,
            pathMaterial);

        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Pond Bench",
            parent,
            new Vector3(18f, 0.08f, 46.2f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Pond Bench",
            parent,
            new Vector3(24f, 0.08f, 41.2f),
            90f);
    }

    private static void CreatePlayground(Transform parent)
    {
        Transform playground = CreateCategory("Playground", parent);
        CreatePrimitive(
            "Playground Safety Surface",
            PrimitiveType.Cube,
            playground,
            new Vector3(41f, 0.075f, 20f),
            new Vector3(12f, 0.1f, 10f),
            Quaternion.identity,
            playgroundYellowMaterial);

        CreatePrimitive(
            "Slide Platform",
            PrimitiveType.Cube,
            playground,
            new Vector3(44f, 1.15f, 21f),
            new Vector3(2.4f, 0.28f, 2.4f),
            Quaternion.identity,
            playgroundRedMaterial);
        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                CreatePrimitive(
                    "Slide Post",
                    PrimitiveType.Cube,
                    playground,
                    new Vector3(44f + x * 0.95f, 0.65f, 21f + z * 0.95f),
                    new Vector3(0.16f, 1.7f, 0.16f),
                    Quaternion.identity,
                    playgroundBlueMaterial);
            }
        }

        CreatePrimitive(
            "Slide Ramp",
            PrimitiveType.Cube,
            playground,
            new Vector3(44f, 0.67f, 18.2f),
            new Vector3(1.25f, 0.16f, 4.2f),
            Quaternion.Euler(-24f, 0f, 0f),
            playgroundRedMaterial);
        CreatePrimitive(
            "Slide Side Rail Left",
            PrimitiveType.Cube,
            playground,
            new Vector3(43.4f, 0.95f, 18.2f),
            new Vector3(0.08f, 0.55f, 4.2f),
            Quaternion.Euler(-24f, 0f, 0f),
            playgroundYellowMaterial);
        CreatePrimitive(
            "Slide Side Rail Right",
            PrimitiveType.Cube,
            playground,
            new Vector3(44.6f, 0.95f, 18.2f),
            new Vector3(0.08f, 0.55f, 4.2f),
            Quaternion.Euler(-24f, 0f, 0f),
            playgroundYellowMaterial);

        CreatePrimitive(
            "Swing Left Post",
            PrimitiveType.Cube,
            playground,
            new Vector3(37.2f, 1.5f, 19f),
            new Vector3(0.18f, 3f, 0.18f),
            Quaternion.identity,
            playgroundBlueMaterial);
        CreatePrimitive(
            "Swing Right Post",
            PrimitiveType.Cube,
            playground,
            new Vector3(40.8f, 1.5f, 19f),
            new Vector3(0.18f, 3f, 0.18f),
            Quaternion.identity,
            playgroundBlueMaterial);
        CreatePrimitive(
            "Swing Top Bar",
            PrimitiveType.Cube,
            playground,
            new Vector3(39f, 2.98f, 19f),
            new Vector3(3.8f, 0.18f, 0.18f),
            Quaternion.identity,
            playgroundBlueMaterial);

        for (int i = 0; i < 2; i++)
        {
            float x = 38f + i * 2f;
            CreatePrimitive(
                "Swing Chain",
                PrimitiveType.Cube,
                playground,
                new Vector3(x - 0.55f, 1.92f, 19f),
                new Vector3(0.055f, 2.05f, 0.055f),
                Quaternion.identity,
                playgroundYellowMaterial);
            CreatePrimitive(
                "Swing Chain",
                PrimitiveType.Cube,
                playground,
                new Vector3(x + 0.55f, 1.92f, 19f),
                new Vector3(0.055f, 2.05f, 0.055f),
                Quaternion.identity,
                playgroundYellowMaterial);
            CreatePrimitive(
                "Swing Seat",
                PrimitiveType.Cube,
                playground,
                new Vector3(x, 0.9f, 19f),
                new Vector3(1.2f, 0.12f, 0.48f),
                Quaternion.identity,
                playgroundRedMaterial);
        }
    }

    private static void CreateParkFurniture(Transform parent)
    {
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Park Bench",
            parent,
            new Vector3(25f, 0.08f, 26.7f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_1.prefab",
            "Park Bench",
            parent,
            new Vector3(35f, 0.08f, 33.3f),
            180f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_2.prefab",
            "Park Bench",
            parent,
            new Vector3(26.7f, 0.08f, 35f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bench_2.prefab",
            "Park Bench",
            parent,
            new Vector3(33.3f, 0.08f, 25f),
            270f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Dustbin.prefab",
            "Park Bin",
            parent,
            new Vector3(24f, 0.08f, 24f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Dustbin.prefab",
            "Park Bin",
            parent,
            new Vector3(36f, 0.08f, 36f),
            0f);

        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Street Light.prefab",
            "Park Lamp",
            parent,
            new Vector3(20f, 0.08f, 30f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Street Light.prefab",
            "Park Lamp",
            parent,
            new Vector3(40f, 0.08f, 30f),
            180f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Street Light.prefab",
            "Park Lamp",
            parent,
            new Vector3(30f, 0.08f, 20f),
            -90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Street Light.prefab",
            "Park Lamp",
            parent,
            new Vector3(30f, 0.08f, 40f),
            90f);

        Vector3[] treePositions =
        {
            new Vector3(14.5f, 0.03f, 15f),
            new Vector3(45.5f, 0.03f, 15f),
            new Vector3(14.5f, 0.03f, 45.5f),
            new Vector3(45.5f, 0.03f, 45.5f),
            new Vector3(23f, 0.03f, 18f),
            new Vector3(37f, 0.03f, 42f)
        };
        for (int i = 0; i < treePositions.Length; i++)
        {
            string treeName = i == 3 ? "Natures_Fir Tree" : "Natures_Big Tree";
            SpawnPrefab(
                SimpleCityRoot + "/Natures/" + treeName + ".prefab",
                "Park Tree",
                parent,
                treePositions[i],
                i * 47f);
        }

        Vector3[] bushPositions =
        {
            new Vector3(16f, 0.03f, 23f),
            new Vector3(24f, 0.03f, 45f),
            new Vector3(44f, 0.03f, 35f),
            new Vector3(36f, 0.03f, 14f)
        };
        for (int i = 0; i < bushPositions.Length; i++)
        {
            SpawnPrefab(
                SimpleCityRoot + "/Natures/Natures_Bush_0" + (i % 3 + 1) + ".prefab",
                "Park Bush",
                parent,
                bushPositions[i],
                i * 31f);
        }

        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_BillBoard_medium.prefab",
            "Park Welcome Board",
            parent,
            new Vector3(30f, 0.03f, 11.2f),
            180f);
    }

    private static void CreateStreetLife(Transform parent)
    {
        CreateStreetLights(parent);
        CreateTrafficSignals(parent);

        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Bus Stop.prefab",
            "Bus Stop",
            parent,
            new Vector3(12.1f, 0.22f, -42f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Hydrant.prefab",
            "Hydrant",
            parent,
            new Vector3(-8.5f, 0.22f, -33f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Hydrant.prefab",
            "Hydrant",
            parent,
            new Vector3(33f, 0.22f, 8.5f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Dustbin.prefab",
            "Street Bin",
            parent,
            new Vector3(-8.3f, 0.22f, 24f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Dustbin.prefab",
            "Street Bin",
            parent,
            new Vector3(24f, 0.22f, -8.3f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic Sign_speed limit.prefab",
            "Speed Sign",
            parent,
            new Vector3(-8.6f, 0.22f, -12f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic Sign_stop.prefab",
            "Stop Sign",
            parent,
            new Vector3(53f, 0.22f, 8.6f),
            180f);

        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Pot Bush_small.prefab",
            "Street Planter",
            parent,
            new Vector3(-8.2f, 0.22f, 12f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Natures/Natures_Pot Bush_small.prefab",
            "Street Planter",
            parent,
            new Vector3(52f, 0.22f, -8.2f),
            0f);

        CreateStreetGreenery(parent);
        CreateNeighborhoodBusStops(parent);
        CreatePedestrianSkybridge(parent, new Vector3(0f, 0f, 42f));
    }

    private static void CreatePedestrianSkybridge(Transform parent, Vector3 center)
    {
        Transform bridge = CreateCategory("Pedestrian Skybridge", parent);
        CreatePrimitive(
            "Skybridge Deck",
            PrimitiveType.Cube,
            bridge,
            center + new Vector3(0f, 6.4f, 0f),
            new Vector3(24f, 0.34f, 3f),
            Quaternion.identity,
            pathMaterial);

        for (int side = -1; side <= 1; side += 2)
        {
            CreatePrimitive(
                "Skybridge Rail",
                PrimitiveType.Cube,
                bridge,
                center + new Vector3(0f, 7.55f, side * 1.45f),
                new Vector3(24f, 0.12f, 0.12f),
                Quaternion.identity,
                playgroundBlueMaterial);

            for (int postIndex = -5; postIndex <= 5; postIndex++)
            {
                CreatePrimitive(
                    "Skybridge Rail Post",
                    PrimitiveType.Cube,
                    bridge,
                    center + new Vector3(postIndex * 2.1f, 7f, side * 1.45f),
                    new Vector3(0.09f, 1.2f, 0.09f),
                    Quaternion.identity,
                    playgroundBlueMaterial);
            }

            CreatePrimitive(
                "Skybridge Support",
                PrimitiveType.Cylinder,
                bridge,
                center + new Vector3(side * 8f, 3.2f, 0f),
                new Vector3(0.65f, 6.4f, 0.65f),
                Quaternion.identity,
                clothingCreamMaterial);
        }

        for (int direction = -1; direction <= 1; direction += 2)
        {
            for (int step = 0; step < 9; step++)
            {
                float x = direction * (17.8f - step * 0.75f);
                float y = 0.35f + step * 0.67f;
                CreatePrimitive(
                    "Skybridge Stair",
                    PrimitiveType.Cube,
                    bridge,
                    center + new Vector3(x, y, 0f),
                    new Vector3(0.9f, 0.3f, 3f),
                    Quaternion.identity,
                    pathMaterial);
            }
        }
    }

    private static void CreateStreetGreenery(Transform parent)
    {
        Vector3[] treePositions =
        {
            new Vector3(-8.9f, 0.22f, -92f),
            new Vector3(8.9f, 0.22f, -35f),
            new Vector3(-8.9f, 0.22f, 42f),
            new Vector3(8.9f, 0.22f, 94f),
            new Vector3(-68.9f, 0.22f, -92f),
            new Vector3(-51.1f, 0.22f, 45f),
            new Vector3(51.1f, 0.22f, -45f),
            new Vector3(68.9f, 0.22f, 92f),
            new Vector3(-92f, 0.22f, -8.9f),
            new Vector3(-38f, 0.22f, 8.9f),
            new Vector3(38f, 0.22f, -8.9f),
            new Vector3(92f, 0.22f, 8.9f),
            new Vector3(-145f, 0.22f, -8.9f),
            new Vector3(145f, 0.22f, 8.9f),
            new Vector3(8.9f, 0.22f, -145f),
            new Vector3(-8.9f, 0.22f, 145f),
            new Vector3(-128.9f, 0.22f, -75f),
            new Vector3(128.9f, 0.22f, 75f),
            new Vector3(-75f, 0.22f, 128.9f),
            new Vector3(75f, 0.22f, -128.9f)
        };

        for (int i = 0; i < treePositions.Length; i++)
        {
            SpawnPrefab(
                i % 3 == 0
                    ? SimpleCityRoot + "/Natures/Natures_Cube Tree.prefab"
                    : SimpleCityRoot + "/Natures/Natures_Big Tree.prefab",
                "Sidewalk Tree",
                parent,
                treePositions[i],
                i * 37f);
        }

        Vector3[] planterPositions =
        {
            new Vector3(-8.2f, 0.22f, -72f),
            new Vector3(8.2f, 0.22f, 72f),
            new Vector3(-72f, 0.22f, -8.2f),
            new Vector3(72f, 0.22f, 8.2f),
            new Vector3(-128.2f, 0.22f, 34f),
            new Vector3(128.2f, 0.22f, -34f)
        };
        for (int i = 0; i < planterPositions.Length; i++)
        {
            SpawnPrefab(
                SimpleCityRoot + "/Natures/Natures_Pot Bush_small.prefab",
                "Sidewalk Planter",
                parent,
                planterPositions[i],
                i * 30f);
        }
    }

    private static void CreateNeighborhoodBusStops(Transform parent)
    {
        Vector3[] positions =
        {
            new Vector3(-51.2f, 0.22f, 82f),
            new Vector3(51.2f, 0.22f, -82f),
            new Vector3(82f, 0.22f, -51.2f),
            new Vector3(-82f, 0.22f, 51.2f),
            new Vector3(142f, 0.22f, -51.2f),
            new Vector3(-142f, 0.22f, 51.2f)
        };
        float[] yaws = { 180f, 0f, 90f, -90f, 90f, -90f };

        for (int i = 0; i < positions.Length; i++)
        {
            SpawnPrefab(
                SimpleCityRoot + "/Props/Props_Bus Stop.prefab",
                "Neighborhood Bus Stop",
                parent,
                positions[i],
                yaws[i]);
        }
    }

    private static void CreateStreetLights(Transform parent)
    {
        int[] streets = { -180, -120, -60, 0, 60, 120, 180 };
        for (int streetIndex = 0; streetIndex < streets.Length; streetIndex++)
        {
            int street = streets[streetIndex];
            for (int along = -160; along <= 160; along += 40)
            {
                if (IsStreetCenter(along))
                {
                    continue;
                }

                SpawnPrefab(
                    SimpleCityRoot + "/Props/Props_Street Light.prefab",
                    "East Side Street Light",
                    parent,
                    new Vector3(street - 8.4f, 0.22f, along),
                    0f);
                SpawnPrefab(
                    SimpleCityRoot + "/Props/Props_Street Light.prefab",
                    "West Side Street Light",
                    parent,
                    new Vector3(street + 8.4f, 0.22f, along),
                    180f);
                SpawnPrefab(
                    SimpleCityRoot + "/Props/Props_Street Light.prefab",
                    "North Side Street Light",
                    parent,
                    new Vector3(along, 0.22f, street - 8.4f),
                    -90f);
                SpawnPrefab(
                    SimpleCityRoot + "/Props/Props_Street Light.prefab",
                    "South Side Street Light",
                    parent,
                    new Vector3(along, 0.22f, street + 8.4f),
                    90f);
            }
        }
    }

    private static void CreateTrafficSignals(Transform parent)
    {
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic Signal_big.prefab",
            "Central Traffic Signal",
            parent,
            new Vector3(-9.4f, 0.22f, -9.4f),
            90f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic Signal_big.prefab",
            "Central Traffic Signal",
            parent,
            new Vector3(9.4f, 0.22f, 9.4f),
            270f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic Signal_small.prefab",
            "Traffic Signal",
            parent,
            new Vector3(9.4f, 0.22f, -9.4f),
            180f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic Signal_small.prefab",
            "Traffic Signal",
            parent,
            new Vector3(-9.4f, 0.22f, 9.4f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic Signal_small.prefab",
            "Traffic Signal",
            parent,
            new Vector3(-59.4f, 0.22f, 9.4f),
            0f);
        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Traffic Signal_small.prefab",
            "Traffic Signal",
            parent,
            new Vector3(59.4f, 0.22f, -9.4f),
            180f);

        int[] majorIntersections = { -180, -120, -60, 60, 120, 180 };
        for (int xIndex = 0; xIndex < majorIntersections.Length; xIndex++)
        {
            for (int zIndex = 0; zIndex < majorIntersections.Length; zIndex++)
            {
                if (xIndex % 2 == 0 && zIndex % 2 == 0)
                {
                    continue;
                }

                SpawnPrefab(
                    SimpleCityRoot + "/Props/Props_Traffic Signal_small.prefab",
                    "Outer Traffic Signal",
                    parent,
                    new Vector3(majorIntersections[xIndex] - 9.4f, 0.22f, majorIntersections[zIndex] + 9.4f),
                    (xIndex + zIndex) % 2 == 0 ? 90f : -90f);
            }
        }
    }

    private static void CreateVehicles(Transform parent)
    {
        AddMovingVehicle(
            parent,
            "Vehicle_Bus_color01",
            "City Bus",
            new Vector3(-4f, 0.22f, -178f),
            new Vector3(-4f, 0.22f, 178f),
            0.08f,
            8f);
        AddMovingVehicle(
            parent,
            "Vehicle_Taxi",
            "Taxi",
            new Vector3(4f, 0.22f, 178f),
            new Vector3(4f, 0.22f, -178f),
            0.31f,
            10.5f);
        AddMovingVehicle(
            parent,
            "Vehicle_Car_color01",
            "Compact Car",
            new Vector3(-4f, 0.22f, -178f),
            new Vector3(-4f, 0.22f, 178f),
            0.54f,
            9f);
        AddMovingVehicle(
            parent,
            "Vehicle_Police Car",
            "Police Car",
            new Vector3(4f, 0.22f, 178f),
            new Vector3(4f, 0.22f, -178f),
            0.77f,
            12f);
        AddMovingVehicle(
            parent,
            "Vehicle_SUV_color02",
            "SUV",
            new Vector3(-178f, 0.22f, -4f),
            new Vector3(178f, 0.22f, -4f),
            0.12f,
            9.5f);
        AddMovingVehicle(
            parent,
            "Vehicle_Pick up Truck_color03",
            "Pickup",
            new Vector3(178f, 0.22f, 4f),
            new Vector3(-178f, 0.22f, 4f),
            0.46f,
            8.5f);
        AddMovingVehicle(
            parent,
            "Vehicle_Car_color03",
            "City Car",
            new Vector3(-178f, 0.22f, -4f),
            new Vector3(178f, 0.22f, -4f),
            0.72f,
            11f);
        AddMovingVehicle(
            parent,
            "Vehicle_Truck_color01",
            "Delivery Truck",
            new Vector3(178f, 0.22f, 4f),
            new Vector3(-178f, 0.22f, 4f),
            0.24f,
            7.2f);
        AddMovingVehicle(
            parent,
            "Vehicle_Bus_color02",
            "Outer Bus",
            new Vector3(-64f, 0.22f, -178f),
            new Vector3(-64f, 0.22f, 178f),
            0.65f,
            7.6f);
        AddMovingVehicle(
            parent,
            "Vehicle_SUV_color01",
            "Outer SUV",
            new Vector3(-56f, 0.22f, 178f),
            new Vector3(-56f, 0.22f, -178f),
            0.18f,
            10f);
        AddMovingVehicle(
            parent,
            "Vehicle_Taxi",
            "Outer Taxi",
            new Vector3(64f, 0.22f, 178f),
            new Vector3(64f, 0.22f, -178f),
            0.52f,
            9f);
        AddMovingVehicle(
            parent,
            "Vehicle_Ambulance",
            "Ambulance",
            new Vector3(56f, 0.22f, -178f),
            new Vector3(56f, 0.22f, 178f),
            0.86f,
            11.5f);
        AddMovingVehicle(
            parent,
            "Vehicle_Car_color02",
            "Cross Street Car",
            new Vector3(-178f, 0.22f, -64f),
            new Vector3(178f, 0.22f, -64f),
            0.34f,
            9.5f);
        AddMovingVehicle(
            parent,
            "Vehicle_SUV_color03",
            "Cross Street SUV",
            new Vector3(178f, 0.22f, -56f),
            new Vector3(-178f, 0.22f, -56f),
            0.7f,
            8.8f);
        AddMovingVehicle(
            parent,
            "Vehicle_Pick up Truck_color01",
            "Outer Pickup",
            new Vector3(-178f, 0.22f, 64f),
            new Vector3(178f, 0.22f, 64f),
            0.21f,
            9.2f);
        AddMovingVehicle(
            parent,
            "Vehicle_Car_color01",
            "Outer Car",
            new Vector3(178f, 0.22f, 56f),
            new Vector3(-178f, 0.22f, 56f),
            0.58f,
            10.7f);
        AddMovingVehicle(
            parent,
            "Vehicle_Bus_color03",
            "Outer Bus",
            new Vector3(-178f, 0.22f, 4f),
            new Vector3(178f, 0.22f, 4f),
            0.42f,
            7.4f);
        AddMovingVehicle(
            parent,
            "Vehicle_SUV_color02",
            "Outer SUV",
            new Vector3(178f, 0.22f, -4f),
            new Vector3(-178f, 0.22f, -4f),
            0.03f,
            9.8f);
        AddMovingVehicle(
            parent,
            "Vehicle_Car_color01",
            "Outer Ring Car",
            new Vector3(-124f, 0.22f, -178f),
            new Vector3(-124f, 0.22f, 178f),
            0.27f,
            10.2f);
        AddMovingVehicle(
            parent,
            "Vehicle_SUV_color01",
            "Outer Ring SUV",
            new Vector3(-116f, 0.22f, 178f),
            new Vector3(-116f, 0.22f, -178f),
            0.59f,
            9.4f);
        AddMovingVehicle(
            parent,
            "Vehicle_Taxi",
            "Outer Ring Taxi",
            new Vector3(124f, 0.22f, 178f),
            new Vector3(124f, 0.22f, -178f),
            0.14f,
            11.2f);
        AddMovingVehicle(
            parent,
            "Vehicle_Pick up Truck_color02",
            "Outer Ring Pickup",
            new Vector3(116f, 0.22f, -178f),
            new Vector3(116f, 0.22f, 178f),
            0.76f,
            8.6f);
        AddMovingVehicle(
            parent,
            "Vehicle_Car_color02",
            "Outer Ring Car",
            new Vector3(-178f, 0.22f, -124f),
            new Vector3(178f, 0.22f, -124f),
            0.38f,
            10.5f);
        AddMovingVehicle(
            parent,
            "Vehicle_SUV_color03",
            "Outer Ring SUV",
            new Vector3(178f, 0.22f, -116f),
            new Vector3(-178f, 0.22f, -116f),
            0.62f,
            9.7f);
        AddMovingVehicle(
            parent,
            "Vehicle_Car_color03",
            "Outer Ring Car",
            new Vector3(-178f, 0.22f, 124f),
            new Vector3(178f, 0.22f, 124f),
            0.08f,
            10f);
        AddMovingVehicle(
            parent,
            "Vehicle_Bus_color02",
            "Outer Ring Bus",
            new Vector3(178f, 0.22f, 116f),
            new Vector3(-178f, 0.22f, 116f),
            0.48f,
            7.8f);

        SpawnVehicle("Vehicle_Car_color03", "Parked Car", new Vector3(12f, 0.22f, -45f), 90f);
        SpawnVehicle("Vehicle_Taxi", "Parked Taxi", new Vector3(-12f, 0.22f, 45f), 270f);
        SpawnVehicle("Vehicle_Pick up Truck_color02", "Parked Pickup", new Vector3(45f, 0.22f, 12f), 0f);
    }

    private static void CreateOuterLandscape(Transform parent)
    {
        Vector3[] treePositions =
        {
            new Vector3(-212f, 0.03f, 212f),
            new Vector3(-212f, 0.03f, 166f),
            new Vector3(-212f, 0.03f, -166f),
            new Vector3(-212f, 0.03f, -212f),
            new Vector3(212f, 0.03f, 212f),
            new Vector3(212f, 0.03f, 166f),
            new Vector3(212f, 0.03f, -166f),
            new Vector3(212f, 0.03f, -212f),
            new Vector3(-166f, 0.03f, 212f),
            new Vector3(-106f, 0.03f, 212f),
            new Vector3(106f, 0.03f, -212f),
            new Vector3(166f, 0.03f, -212f)
        };
        for (int i = 0; i < treePositions.Length; i++)
        {
            SpawnPrefab(
                i % 3 == 0
                    ? SimpleCityRoot + "/Natures/Natures_Fir Tree.prefab"
                    : SimpleCityRoot + "/Natures/Natures_Big Tree.prefab",
                "Perimeter Tree",
                parent,
                treePositions[i],
                i * 43f);
        }

        Vector3[] rockPositions =
        {
            new Vector3(-208f, 0.05f, 138f),
            new Vector3(208f, 0.05f, -138f),
            new Vector3(-138f, 0.05f, 208f),
            new Vector3(138f, 0.05f, -208f)
        };
        for (int i = 0; i < rockPositions.Length; i++)
        {
            SpawnPrefab(
                SimpleCityRoot + "/Natures/Natures_Rock_Big.prefab",
                "Perimeter Rock",
                parent,
                rockPositions[i],
                i * 53f);
        }

        SpawnPrefab(
            SimpleCityRoot + "/Props/Props_Windmill.prefab",
            "Green Energy Windmill",
            parent,
            new Vector3(208f, 0.05f, 124f),
            -35f);
    }

    private static void CreateBirdFlock(Transform parent)
    {
        GameObject flock = new GameObject("Bird Flock");
        flock.transform.SetParent(parent, false);
        flock.transform.localPosition = new Vector3(0f, 76f, 14f);
        flock.AddComponent<CityBirdFlock>();

        for (int i = 0; i < 9; i++)
        {
            float angle = i * 40f;
            float radius = 62f + (i % 3) * 8f;
            float radians = angle * Mathf.Deg2Rad;
            GameObject bird = new GameObject("Bird");
            bird.transform.SetParent(flock.transform, false);
            bird.transform.localPosition = new Vector3(
                Mathf.Cos(radians) * radius,
                (i % 3) * 1.4f,
                Mathf.Sin(radians) * radius);

            CreatePrimitive(
                "Body",
                PrimitiveType.Sphere,
                bird.transform,
                Vector3.zero,
                new Vector3(0.45f, 0.18f, 0.9f),
                Quaternion.identity,
                birdMaterial);
            CreatePrimitive(
                "Left Wing",
                PrimitiveType.Cube,
                bird.transform,
                new Vector3(-0.62f, 0f, 0f),
                new Vector3(1.05f, 0.06f, 0.32f),
                Quaternion.Euler(0f, 0f, 10f),
                birdMaterial);
            CreatePrimitive(
                "Right Wing",
                PrimitiveType.Cube,
                bird.transform,
                new Vector3(0.62f, 0f, 0f),
                new Vector3(1.05f, 0.06f, 0.32f),
                Quaternion.Euler(0f, 0f, -10f),
                birdMaterial);
        }
    }

    private static void CreatePedestrianControllers()
    {
        EnsureFolder("Assets/Animations");
        EnsureFolder("Assets/Animations/CityPeople");

        AnimationClip people2Idle = FindClip(
            "Assets/People2/Models/FBX format/character-a.fbx",
            "idle");
        AnimationClip people2Walk = FindClip(
            "Assets/People2/Models/FBX format/character-a.fbx",
            "walk");
        people2PedestrianController = CreateAnimationController(
            "Assets/Animations/CityPeople/People2_WalkIdle.controller",
            people2Idle,
            people2Walk);

        AnimationClip peopleIdle = FindClip(
            "Assets/People/Animations/FBX format/idle.fbx",
            "Root|Idle");
        AnimationClip peopleWalk = FindClip(
            "Assets/People/Animations/FBX format/walk.fbx",
            "Root|Walk");
        peoplePedestrianController = CreateAnimationController(
            "Assets/Animations/CityPeople/People_WalkIdle.controller",
            peopleIdle,
            peopleWalk);
    }

    private static RuntimeAnimatorController CreateAnimationController(
        string controllerPath,
        AnimationClip idleClip,
        AnimationClip walkClip)
    {
        SetClipLooping(idleClip);
        SetClipLooping(walkClip);
        AssetDatabase.DeleteAsset(controllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        AnimatorState idleState = stateMachine.AddState("idle");
        idleState.motion = idleClip;

        AnimatorState walkState = stateMachine.AddState("walk");
        walkState.motion = walkClip;
        stateMachine.defaultState = walkState;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static void SetClipLooping(AnimationClip clip)
    {
        if (clip == null)
        {
            return;
        }

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
    }

    private static AnimationClip FindClip(string assetPath, string exactName)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        for (int i = 0; i < assets.Length; i++)
        {
            AnimationClip clip = assets[i] as AnimationClip;
            if (clip != null && clip.name == exactName)
            {
                return clip;
            }
        }

        Debug.LogWarning("Missing animation clip: " + exactName + " in " + assetPath);
        return null;
    }

    private static void CreatePedestrianActivity(Transform parent)
    {
        string[] people2Names =
        {
            "character-a", "character-b", "character-c", "character-d",
            "character-e", "character-f", "character-g", "character-h",
            "character-i", "character-j", "character-k", "character-l",
            "character-m", "character-n", "character-o", "character-p",
            "character-q", "character-r"
        };

        Vector3[] routeA =
        {
            new Vector3(-8.4f, 0.24f, -118f),
            new Vector3(8.4f, 0.24f, -118f),
            new Vector3(-8.4f, 0.24f, 118f),
            new Vector3(8.4f, 0.24f, 118f),
            new Vector3(-118f, 0.24f, -8.4f),
            new Vector3(-118f, 0.24f, 8.4f),
            new Vector3(118f, 0.24f, -8.4f),
            new Vector3(118f, 0.24f, 8.4f),
            new Vector3(-68.4f, 0.24f, -110f),
            new Vector3(68.4f, 0.24f, 110f),
            new Vector3(18f, 0.1f, 30f),
            new Vector3(30f, 0.1f, 42f)
        };
        Vector3[] routeB =
        {
            new Vector3(-8.4f, 0.24f, 118f),
            new Vector3(8.4f, 0.24f, 118f),
            new Vector3(-8.4f, 0.24f, -118f),
            new Vector3(8.4f, 0.24f, -118f),
            new Vector3(118f, 0.24f, -8.4f),
            new Vector3(118f, 0.24f, 8.4f),
            new Vector3(-118f, 0.24f, -8.4f),
            new Vector3(-118f, 0.24f, 8.4f),
            new Vector3(-68.4f, 0.24f, 110f),
            new Vector3(68.4f, 0.24f, -110f),
            new Vector3(42f, 0.1f, 30f),
            new Vector3(30f, 0.1f, 18f)
        };

        for (int i = 0; i < routeA.Length; i++)
        {
            string modelName = people2Names[i % people2Names.Length];
            SpawnAnimatedPedestrian(
                parent,
                "Assets/People2/Models/FBX format/" + modelName + ".fbx",
                people2PedestrianController,
                0.64f,
                routeA[i],
                routeB[i],
                (i * 0.137f) % 1f,
                false,
                null);
        }

        Vector3[] idlePositions =
        {
            new Vector3(23f, 0.12f, 27f),
            new Vector3(37f, 0.12f, 33f),
            new Vector3(21f, 0.12f, 17f),
            new Vector3(43f, 0.12f, 43f),
            new Vector3(-78f, 0.12f, 98f),
            new Vector3(-84f, 0.12f, 82f)
        };
        for (int i = 0; i < idlePositions.Length; i++)
        {
            int modelIndex = 12 + i;
            string modelName = people2Names[modelIndex % people2Names.Length];
            SpawnAnimatedPedestrian(
                parent,
                "Assets/People2/Models/FBX format/" + modelName + ".fbx",
                people2PedestrianController,
                0.64f,
                idlePositions[i],
                idlePositions[i],
                0f,
                true,
                null);
        }

        string[] peopleModels =
        {
            "character-medium",
            "character-small",
            "character-large",
            "character-feminine"
        };
        Vector3[] peopleStarts =
        {
            new Vector3(-9.1f, 0.24f, -48f),
            new Vector3(9.1f, 0.24f, 46f),
            new Vector3(-44f, 0.24f, -9.1f),
            new Vector3(42f, 0.24f, 9.1f)
        };
        Vector3[] peopleEnds =
        {
            new Vector3(-9.1f, 0.24f, 24f),
            new Vector3(9.1f, 0.24f, -24f),
            new Vector3(44f, 0.24f, -9.1f),
            new Vector3(-42f, 0.24f, 9.1f)
        };
        for (int i = 0; i < peopleModels.Length; i++)
        {
            SpawnAnimatedPedestrian(
                parent,
                "Assets/People/Models/FBX format/" + peopleModels[i] + ".fbx",
                peoplePedestrianController,
                0.47f,
                peopleStarts[i],
                peopleEnds[i],
                0.12f + i * 0.2f,
                false,
                "Root");
        }

        Vector3[] outerRouteA =
        {
            new Vector3(-128.4f, 0.24f, -150f),
            new Vector3(-111.6f, 0.24f, 150f),
            new Vector3(128.4f, 0.24f, -150f),
            new Vector3(111.6f, 0.24f, 150f),
            new Vector3(-150f, 0.24f, -128.4f),
            new Vector3(150f, 0.24f, -111.6f),
            new Vector3(-150f, 0.24f, 128.4f),
            new Vector3(150f, 0.24f, 111.6f)
        };
        Vector3[] outerRouteB =
        {
            new Vector3(-128.4f, 0.24f, 150f),
            new Vector3(-111.6f, 0.24f, -150f),
            new Vector3(128.4f, 0.24f, 150f),
            new Vector3(111.6f, 0.24f, -150f),
            new Vector3(150f, 0.24f, -128.4f),
            new Vector3(-150f, 0.24f, -111.6f),
            new Vector3(150f, 0.24f, 128.4f),
            new Vector3(-150f, 0.24f, 111.6f)
        };

        for (int i = 0; i < outerRouteA.Length; i++)
        {
            string modelName = people2Names[(i * 2 + 3) % people2Names.Length];
            SpawnAnimatedPedestrian(
                parent,
                "Assets/People2/Models/FBX format/" + modelName + ".fbx",
                people2PedestrianController,
                0.64f,
                outerRouteA[i],
                outerRouteB[i],
                (i * 0.173f + 0.11f) % 1f,
                false,
                null);
        }

        Vector3[] extraIdlePositions =
        {
            new Vector3(-93f, 0.12f, 91f),
            new Vector3(-88f, 0.12f, 84f),
            new Vector3(147f, 0.12f, -146f),
            new Vector3(154f, 0.12f, -146f),
            new Vector3(31f, 0.12f, 87f)
        };
        for (int i = 0; i < extraIdlePositions.Length; i++)
        {
            string modelName = people2Names[(i + 7) % people2Names.Length];
            SpawnAnimatedPedestrian(
                parent,
                "Assets/People2/Models/FBX format/" + modelName + ".fbx",
                people2PedestrianController,
                0.64f,
                extraIdlePositions[i],
                extraIdlePositions[i],
                0f,
                true,
                null);
        }
    }

    private static void SpawnAnimatedPedestrian(
        Transform parent,
        string modelPath,
        RuntimeAnimatorController controller,
        float scale,
        Vector3 pointA,
        Vector3 pointB,
        float initialProgress,
        bool stationary,
        string animatorTarget)
    {
        Vector3 initialPosition = Vector3.Lerp(pointA, pointB, initialProgress);
        GameObject model = SpawnPrefab(
            modelPath,
            stationary ? "Idle Pedestrian" : "Walking Pedestrian",
            parent,
            initialPosition,
            initialProgress * 360f);
        if (model == null || controller == null)
        {
            return;
        }

        model.transform.localScale = Vector3.one * scale;
        AssignPeopleSkin(model, modelPath);

        Transform animationTarget = model.transform;
        if (!string.IsNullOrEmpty(animatorTarget))
        {
            Transform found = FindChildByName(model.transform, animatorTarget);
            if (found != null)
            {
                animationTarget = found;
            }
        }

        Animator animator = animationTarget.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        CityAnimatedPedestrian walker = model.AddComponent<CityAnimatedPedestrian>();
        walker.pointA = pointA;
        walker.pointB = pointB;
        walker.initialProgress = initialProgress;
        walker.speed = stationary ? 0f : 0.65f + (initialProgress % 0.5f) * 0.6f;
        walker.stationary = stationary;
        walker.walkState = "walk";
        walker.idleState = "idle";
    }

    private static void AssignPeopleSkin(GameObject model, string modelPath)
    {
        if (!modelPath.Contains("/People/Models/"))
        {
            return;
        }

        Material skin = peopleSkinAdventurer;
        if (modelPath.Contains("character-small"))
        {
            skin = peopleSkinSkaterMale;
        }
        else if (modelPath.Contains("character-large"))
        {
            skin = peopleSkinCriminal;
        }
        else if (modelPath.Contains("character-feminine"))
        {
            skin = peopleSkinSkaterFemale;
        }

        if (skin == null)
        {
            return;
        }

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sharedMaterial = skin;
        }
    }

    private static Transform FindChildByName(Transform root, string childName)
    {
        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i].name == childName)
            {
                return children[i];
            }
        }

        return null;
    }

    private static void CreateDetailMaterials()
    {
        pathMaterial = CreateMaterial(
            "ParkPathStone",
            new Color(0.84f, 0.79f, 0.67f),
            0f,
            0.18f);
        waterMaterial = CreateMaterial(
            "PondWater",
            new Color(0.13f, 0.58f, 0.72f),
            0.1f,
            0.88f);
        outerGrassMaterial = CreateMaterial(
            "OuterGrass",
            new Color(0.43f, 0.66f, 0.34f),
            0f,
            0.06f);
        playgroundRedMaterial = CreateMaterial(
            "PlaygroundCoral",
            new Color(0.92f, 0.31f, 0.25f),
            0f,
            0.32f);
        playgroundYellowMaterial = CreateMaterial(
            "PlaygroundSun",
            new Color(0.98f, 0.72f, 0.16f),
            0f,
            0.28f);
        playgroundBlueMaterial = CreateMaterial(
            "PlaygroundBlue",
            new Color(0.12f, 0.46f, 0.63f),
            0f,
            0.35f);
        clothingCreamMaterial = CreateMaterial(
            "CreamFabric",
            new Color(0.88f, 0.82f, 0.67f),
            0f,
            0.16f);
        clothingNavyMaterial = CreateMaterial(
            "NavyFabric",
            new Color(0.08f, 0.17f, 0.25f),
            0f,
            0.2f);
        skinMaterial = CreateMaterial(
            "PedestrianSkin",
            new Color(0.72f, 0.52f, 0.38f),
            0f,
            0.16f);
        birdMaterial = CreateMaterial(
            "CityBird",
            new Color(0.09f, 0.12f, 0.15f),
            0f,
            0.18f);
        peopleSkinAdventurer = CreateTexturedMaterial(
            "PeopleSkin_Adventurer",
            "Assets/People/Skins/adventurer.png");
        peopleSkinSkaterMale = CreateTexturedMaterial(
            "PeopleSkin_SkaterMale",
            "Assets/People/Skins/skater-masculine.png");
        peopleSkinCriminal = CreateTexturedMaterial(
            "PeopleSkin_Criminal",
            "Assets/People/Skins/criminal-masculine.png");
        peopleSkinSkaterFemale = CreateTexturedMaterial(
            "PeopleSkin_SkaterFemale",
            "Assets/People/Skins/skater-feminine.png");
    }

    private static Material CreateTexturedMaterial(string materialName, string texturePath)
    {
        string path = MaterialFolder + "/" + materialName + ".mat";
        AssetDatabase.DeleteAsset(path);

        Material material = new Material(Shader.Find("Standard"))
        {
            name = materialName,
            color = Color.white,
            enableInstancing = true
        };
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        material.SetFloat("_Glossiness", 0.15f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Material CreateMaterial(string materialName, Color color, float metallic, float smoothness)
    {
        string path = MaterialFolder + "/" + materialName + ".mat";
        AssetDatabase.DeleteAsset(path);

        Shader shader = Shader.Find("Standard");
        Material material = new Material(shader)
        {
            name = materialName,
            color = color,
            enableInstancing = true
        };
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void ConfigureEnvironment()
    {
        Material skybox = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/CatronCity/ithappy/Cartoon_City_Free/Skyboxes/Skybox_5.mat");
        if (skybox != null)
        {
            RenderSettings.skybox = skybox;
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.67f, 0.79f, 0.91f);
        RenderSettings.ambientEquatorColor = new Color(0.58f, 0.64f, 0.64f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.25f);
        RenderSettings.ambientIntensity = 0.95f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.73f, 0.85f, 0.94f);
        RenderSettings.fogStartDistance = 330f;
        RenderSettings.fogEndDistance = 700f;
        QualitySettings.shadowDistance = 280f;

        Light light = null;
        Light[] lights = Object.FindObjectsOfType<Light>();
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i].type == LightType.Directional)
            {
                light = lights[i];
                break;
            }
        }

        if (light == null)
        {
            GameObject lightObject = new GameObject("Directional Light");
            light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
        }

        light.name = "Directional Light";
        light.transform.rotation = Quaternion.Euler(48f, -34f, 0f);
        light.color = new Color(1f, 0.93f, 0.82f);
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.82f;
        RenderSettings.sun = light;
    }

    private static void ConfigureCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        camera.transform.position = new Vector3(202f, 134f, -230f);
        camera.transform.rotation = Quaternion.LookRotation(
            new Vector3(0f, 16f, -2f) - camera.transform.position);
        camera.fieldOfView = 43f;
        camera.nearClipPlane = 0.2f;
        camera.farClipPlane = 500f;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.allowHDR = true;
        camera.allowMSAA = true;
    }

    private static void CreateGameSystems()
    {
        EnsureFolder(RuntimeUiFolder);
        ConfigureRuntimeFontImport();
        EnsureAlwaysIncludedShader("Unlit/Color");
        EnsureAlwaysIncludedShader("Sprites/Default");
        EnsureAlwaysIncludedShader("Particles/Standard Unlit");

        PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
        if (panelSettings == null)
        {
            panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(panelSettings, PanelSettingsPath);
        }

        panelSettings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(
            "Assets/UI Toolkit/UnityThemes/UnityDefaultRuntimeTheme.tss");
        panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        panelSettings.referenceResolution = new Vector2Int(1920, 1080);
        panelSettings.match = 0.5f;
        panelSettings.clearColor = false;
        panelSettings.colorClearValue = new Color(0f, 0f, 0f, 0f);
        panelSettings.sortingOrder = 20;
        panelSettings.referenceDpi = 96f;
        panelSettings.fallbackDpi = 96f;
        DynamicAtlasSettings atlasSettings = panelSettings.dynamicAtlasSettings;
        atlasSettings.minAtlasSize = 512;
        atlasSettings.maxAtlasSize = 4096;
        atlasSettings.maxSubTextureSize = 1024;
        panelSettings.dynamicAtlasSettings = atlasSettings;

        panelSettings.textSettings = null;
        EditorUtility.SetDirty(panelSettings);

        VisualTreeAsset uiTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(GameUiUxmlPath);
        if (uiTree == null)
        {
            Debug.LogError("Unable to load runtime UI tree at " + GameUiUxmlPath);
        }

        GameObject gameSystems = new GameObject(GameSystemsRootName);
        BlackHoleGameManager manager = gameSystems.AddComponent<BlackHoleGameManager>();
        AssignManagerAudio(
            manager,
            "Assets/UI/Sounds/click-a.ogg",
            "Assets/UI/Sounds/tap-a.ogg",
            "Assets/UI/Sounds/switch-b.ogg");

        GameObject uiObject = new GameObject("Black Hole UI");
        uiObject.transform.SetParent(gameSystems.transform, false);
        UIDocument document = uiObject.AddComponent<UIDocument>();
        document.panelSettings = panelSettings;
        document.visualTreeAsset = uiTree;
        document.sortingOrder = 20;
        BlackHoleUIController uiController = uiObject.AddComponent<BlackHoleUIController>();
        SerializedObject serializedUi = new SerializedObject(uiController);
        SerializedProperty fontProperty = serializedUi.FindProperty("uiFont");
        if (fontProperty != null)
        {
            fontProperty.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Font>(
                "Assets/UI/Font/Kenney Future.ttf");
        }

        serializedUi.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureAlwaysIncludedShader(string shaderName)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogWarning("Unable to find shader: " + shaderName);
            return;
        }

        Object[] settingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (settingsAssets.Length == 0)
        {
            return;
        }

        SerializedObject settings = new SerializedObject(settingsAssets[0]);
        SerializedProperty shaders = settings.FindProperty("m_AlwaysIncludedShaders");
        if (shaders == null)
        {
            return;
        }

        for (int i = 0; i < shaders.arraySize; i++)
        {
            if (shaders.GetArrayElementAtIndex(i).objectReferenceValue == shader)
            {
                return;
            }
        }

        shaders.InsertArrayElementAtIndex(shaders.arraySize);
        shaders.GetArrayElementAtIndex(shaders.arraySize - 1).objectReferenceValue = shader;
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    private static void ConfigureRuntimeFontImport()
    {
        const string fontPath = "Assets/UI/Font/Kenney Future.ttf";
        TrueTypeFontImporter importer = AssetImporter.GetAtPath(fontPath) as TrueTypeFontImporter;
        if (importer == null)
        {
            return;
        }

        bool changed = false;
        if (importer.fontSize < 72)
        {
            importer.fontSize = 72;
            changed = true;
        }

        if (importer.characterPadding < 2)
        {
            importer.characterPadding = 2;
            changed = true;
        }

        if (importer.fontTextureCase != FontTextureCase.Dynamic)
        {
            importer.fontTextureCase = FontTextureCase.Dynamic;
            changed = true;
        }

        if (!string.IsNullOrEmpty(importer.customCharacters))
        {
            importer.customCharacters = string.Empty;
            changed = true;
        }

        if (importer.fontRenderingMode != FontRenderingMode.HintedSmooth)
        {
            importer.fontRenderingMode = FontRenderingMode.HintedSmooth;
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }

    private static void AssignManagerAudio(
        BlackHoleGameManager manager,
        string uiClickPath,
        string consumePath,
        string levelUpPath)
    {
        SerializedObject serializedManager = new SerializedObject(manager);
        AssignAudioClip(serializedManager, "uiClickClip", uiClickPath);
        AssignAudioClip(serializedManager, "consumeClip", consumePath);
        AssignAudioClip(serializedManager, "levelUpClip", levelUpPath);
        serializedManager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignAudioClip(
        SerializedObject serializedObject,
        string propertyName,
        string assetPath)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property != null)
        {
            property.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        }
    }

    private static GameObject SpawnBuilding(
        string prefabName,
        string objectName,
        Transform parent,
        Vector3 position,
        float yaw)
    {
        return SpawnPrefab(
            SimpleCityRoot + "/Buildings/" + prefabName + ".prefab",
            objectName,
            parent,
            position,
            yaw);
    }

    private static void AddRoofProp(
        string prefabName,
        GameObject building,
        Vector3 roofOffset,
        float extraYaw)
    {
        if (building == null)
        {
            return;
        }

        float roofHeight = GetTopY(building);
        Vector3 localOffset = Quaternion.Euler(0f, building.transform.eulerAngles.y, 0f) * roofOffset;
        SpawnPrefab(
            SimpleCityRoot + "/Props/" + prefabName + ".prefab",
            prefabName.Replace("Props_", string.Empty),
            building.transform.parent,
            new Vector3(
                building.transform.position.x + localOffset.x,
                roofHeight + 0.03f + roofOffset.y,
                building.transform.position.z + localOffset.z),
            building.transform.eulerAngles.y + extraYaw);
    }

    private static void AddMovingVehicle(
        Transform parent,
        string prefabName,
        string objectName,
        Vector3 start,
        Vector3 end,
        float initialProgress,
        float speed)
    {
        GameObject vehicle = SpawnPrefab(
            SimpleCityRoot + "/Vehicles/Vehicle with Static Wheels/" + prefabName + ".prefab",
            objectName,
            parent,
            start,
            0f);
        if (vehicle == null)
        {
            return;
        }

        Vector3 initialPosition = Vector3.Lerp(start, end, initialProgress);
        Vector3 direction = end - start;
        direction.y = 0f;
        vehicle.transform.localPosition = initialPosition;
        if (direction.sqrMagnitude > 0.01f)
        {
            vehicle.transform.localRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        CityVehicleMover mover = vehicle.AddComponent<CityVehicleMover>();
        mover.startPoint = start;
        mover.endPoint = end;
        mover.initialProgress = initialProgress;
        mover.speed = speed;
    }

    private static void SpawnVehicle(string prefabName, string objectName, Vector3 position, float yaw)
    {
        Transform vehiclesRoot = GameObject.Find("06 Vehicles").transform;
        SpawnPrefab(
            SimpleCityRoot + "/Vehicles/Vehicle with Static Wheels/" + prefabName + ".prefab",
            objectName,
            vehiclesRoot,
            position,
            yaw);
    }

    private static GameObject SpawnPrefab(
        string assetPath,
        string objectName,
        Transform parent,
        Vector3 position,
        float yaw)
    {
        GameObject prefab = LoadPrefab(assetPath);
        if (prefab == null)
        {
            return null;
        }

        GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (instance == null)
        {
            return null;
        }

        instance.name = objectName;
        instance.transform.SetParent(parent, false);
        instance.transform.localPosition = position;
        instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(instance);
        TryConfigureSwallowable(instance, assetPath);
        return instance;
    }

    private static void TryConfigureSwallowable(GameObject instance, string assetPath)
    {
        if (instance == null || instance.GetComponent<Swallowable>() != null)
        {
            return;
        }

        float requiredRadius;
        int experience;
        float mass;
        SwallowCategory category;
        bool swallowable = true;

        if (assetPath.Contains("/Buildings/"))
        {
            if (assetPath.Contains("Building_Stadium"))
            {
                requiredRadius = 10.10f;
                experience = 1000;
                mass = 1600f;
                category = SwallowCategory.Landmark;
            }
            else if (assetPath.Contains("Eco_Building") ||
                     assetPath.Contains("Regular_Building_TwistedTower") ||
                     assetPath.Contains("Building Sky_big"))
            {
                requiredRadius = assetPath.Contains("Eco_Building") ||
                                 assetPath.Contains("Regular_Building_TwistedTower")
                    ? 8.20f
                    : 6.20f;
                experience = assetPath.Contains("Eco_Building") ||
                             assetPath.Contains("Regular_Building_TwistedTower")
                    ? 520
                    : 220;
                mass = experience * 1.55f;
                category = SwallowCategory.Landmark;
            }
            else if (assetPath.Contains("Building_Residential") ||
                     assetPath.Contains("Building Sky_small"))
            {
                requiredRadius = 5.20f;
                experience = 135;
                mass = 190f;
                category = SwallowCategory.Residential;
            }
            else if (assetPath.Contains("Building_House"))
            {
                requiredRadius = 3.60f;
                experience = 48;
                mass = 60f;
                category = SwallowCategory.House;
            }
            else
            {
                requiredRadius = 4.20f;
                experience = 78;
                mass = 100f;
                category = SwallowCategory.Commercial;
            }
        }
        else if (assetPath.Contains("/Vehicles/"))
        {
            if (assetPath.Contains("Bus") || assetPath.Contains("Truck") || assetPath.Contains("Container"))
            {
                requiredRadius = 2.35f;
                experience = 18;
                mass = 22f;
            }
            else if (assetPath.Contains("SUV") || assetPath.Contains("Pick up") || assetPath.Contains("Van"))
            {
                requiredRadius = 1.85f;
                experience = 12;
                mass = 14f;
            }
            else
            {
                requiredRadius = 1.55f;
                experience = 9;
                mass = 10f;
            }

            category = SwallowCategory.Vehicle;
        }
        else if (assetPath.Contains("/People2/Models/") || assetPath.Contains("/People/Models/"))
        {
            requiredRadius = 0.65f;
            experience = 2;
            mass = 2f;
            category = SwallowCategory.Person;
        }
        else if (assetPath.Contains("/Natures/"))
        {
            if (assetPath.Contains("Natures_Grass") || assetPath.Contains("House Floor"))
            {
                swallowable = false;
                requiredRadius = 0f;
                experience = 0;
                mass = 0f;
                category = SwallowCategory.Debris;
            }
            else if (assetPath.Contains("Natures_Big Tree"))
            {
                requiredRadius = 2.80f;
                experience = 24;
                mass = 28f;
                category = SwallowCategory.Vegetation;
            }
            else if (assetPath.Contains("Tree"))
            {
                requiredRadius = 2.00f;
                experience = 12;
                mass = 14f;
                category = SwallowCategory.Vegetation;
            }
            else if (assetPath.Contains("Rock"))
            {
                requiredRadius = 0.70f;
                experience = 2;
                mass = 2f;
                category = SwallowCategory.Debris;
            }
            else
            {
                requiredRadius = 0.45f;
                experience = 1;
                mass = 1f;
                category = SwallowCategory.Debris;
            }
        }
        else if (assetPath.Contains("/Props/"))
        {
            if (assetPath.Contains("Roof"))
            {
                requiredRadius = 0.80f;
                experience = 2;
                mass = 2f;
                category = SwallowCategory.StreetProp;
            }
            else if (assetPath.Contains("Bus Stop") ||
                     assetPath.Contains("Street Light") ||
                     assetPath.Contains("Traffic Signal") ||
                     assetPath.Contains("BillBoard"))
            {
                requiredRadius = 1.20f;
                experience = 5;
                mass = 5f;
                category = SwallowCategory.StreetProp;
            }
            else if (assetPath.Contains("Fountain"))
            {
                requiredRadius = 1.80f;
                experience = 8;
                mass = 9f;
                category = SwallowCategory.StreetProp;
            }
            else
            {
                requiredRadius = 0.60f;
                experience = 2;
                mass = 2f;
                category = SwallowCategory.StreetProp;
            }
        }
        else if (assetPath.Contains("/Roads/"))
        {
            swallowable = false;
            requiredRadius = 0f;
            experience = 0;
            mass = 0f;
            category = SwallowCategory.Debris;
        }
        else
        {
            swallowable = false;
            requiredRadius = 0f;
            experience = 0;
            mass = 0f;
            category = SwallowCategory.Debris;
        }

        if (!swallowable)
        {
            return;
        }

        Swallowable component = instance.AddComponent<Swallowable>();
        component.Configure(requiredRadius, Mathf.Max(1, experience), mass, category);
        if (category >= SwallowCategory.House)
        {
            EnsureBuildingOcclusionCollider(instance);
        }
    }

    private static void EnsureBuildingOcclusionCollider(GameObject building)
    {
        if (building.GetComponentInChildren<Collider>(true) != null)
        {
            return;
        }

        Renderer[] renderers = building.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            return;
        }

        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;
        for (int i = 0; i < renderers.Length; i++)
        {
            Bounds bounds = renderers[i].bounds;
            Vector3 center = bounds.center;
            Vector3 extents = bounds.extents;
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 worldCorner = center + new Vector3(
                            extents.x * x,
                            extents.y * y,
                            extents.z * z);
                        Vector3 localCorner = building.transform.InverseTransformPoint(worldCorner);
                        min = Vector3.Min(min, localCorner);
                        max = Vector3.Max(max, localCorner);
                    }
                }
            }
        }

        BoxCollider collider = building.AddComponent<BoxCollider>();
        collider.center = (min + max) * 0.5f;
        collider.size = max - min;
    }

    private static GameObject LoadPrefab(string assetPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning("Missing city prefab: " + assetPath);
        }

        return prefab;
    }

    private static GameObject CreatePrimitive(
        string objectName,
        PrimitiveType primitiveType,
        Transform parent,
        Vector3 localPosition,
        Vector3 localScale,
        Quaternion localRotation,
        Material material)
    {
        GameObject gameObject = GameObject.CreatePrimitive(primitiveType);
        gameObject.name = objectName;
        gameObject.transform.SetParent(parent, false);
        gameObject.transform.localPosition = localPosition;
        gameObject.transform.localScale = localScale;
        gameObject.transform.localRotation = localRotation;

        Renderer renderer = gameObject.GetComponent<Renderer>();
        if (renderer != null && material != null)
        {
            renderer.sharedMaterial = material;
        }

        return gameObject;
    }

    private static Transform CreateCategory(string objectName, Transform parent)
    {
        GameObject category = new GameObject(objectName);
        category.transform.SetParent(parent, false);
        return category.transform;
    }

    private static float GetTopY(GameObject gameObject)
    {
        Renderer[] renderers = gameObject.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return gameObject.transform.position.y;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return bounds.max.y;
    }

    private static bool IsStreetCenter(int coordinate)
    {
        return coordinate == -120 ||
               coordinate == -60 ||
               coordinate == 0 ||
               coordinate == 60 ||
               coordinate == 120 ||
               coordinate == -180 ||
               coordinate == 180;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string folderName = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent))
        {
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
