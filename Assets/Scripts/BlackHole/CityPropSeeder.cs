using UnityEngine;

namespace Demo2.BlackHole
{
    public static class CityPropSeeder
    {
        private static readonly float[] RoadCenters = { -180f, -120f, -60f, 0f, 60f, 120f, 180f };
        private static readonly float[] FenceX = { 5f, 20f, 45f, 75f, 105f, 135f, 155f, 165f, 175f };
        private static readonly float[] FenceZ = { -25f, 15f, 55f, 95f, 135f, 175f, -65f, -105f, -145f };
        private static readonly float[] BarrelX = { -166f, -111f, -54f, 14f, 71f, 128f, 168f };
        private static readonly float[] BarrelZ = { -141f, -84f, -31f, 22f, 79f, 132f, 169f };

        private static Material orange;
        private static Material cream;
        private static Material wood;
        private static Material darkMetal;
        private static Material yellow;

        public static void Populate()
        {
            if (GameObject.Find("新增街道障碍") != null)
            {
                return;
            }

            Transform parent = GameObject.Find("05 Street Life")?.transform;
            GameObject root = new GameObject("新增街道障碍");
            root.transform.SetParent(parent, false);

            orange = CreateMaterial("Roadblock Orange", new Color(0.95f, 0.28f, 0.06f));
            cream = CreateMaterial("Roadblock Stripe", new Color(1f, 0.92f, 0.72f));
            wood = CreateMaterial("Fence Wood", new Color(0.48f, 0.25f, 0.10f));
            darkMetal = CreateMaterial("Barrier Metal", new Color(0.18f, 0.22f, 0.24f));
            yellow = CreateMaterial("Warning Yellow", new Color(1f, 0.7f, 0.08f));

            SpawnRoadblocks(root.transform);
            SpawnFences(root.transform);
            SpawnWarningBarrels(root.transform);
        }

        private static void SpawnRoadblocks(Transform parent)
        {
            for (int i = 0; i < 16; i++)
            {
                float road = RoadCenters[i % RoadCenters.Length];
                float side = InwardSide(road, i % 2 == 0 ? -8.8f : 8.8f);
                float along = i < 7 ? -82f : 88f;
                Vector3 position;
                float yaw;
                if (i < 14)
                {
                    position = new Vector3(road + side, 0.21f, along + (i % 3 - 1) * 12f);
                    yaw = 90f;
                }
                else
                {
                    position = new Vector3(along + (i - 14) * 18f, 0.21f, road + side);
                    yaw = 0f;
                }

                GameObject barrier = new GameObject("施工路障");
                barrier.transform.SetParent(parent, false);
                barrier.transform.position = position;
                barrier.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                AddPart(barrier.transform, "横板", new Vector3(0f, 0.82f, 0f), new Vector3(2.7f, 0.35f, 0.16f), orange);
                AddPart(barrier.transform, "反光条 A", new Vector3(-0.65f, 0.82f, -0.09f), new Vector3(0.38f, 0.29f, 0.04f), cream);
                AddPart(barrier.transform, "反光条 B", new Vector3(0.65f, 0.82f, -0.09f), new Vector3(0.38f, 0.29f, 0.04f), cream);
                AddPart(barrier.transform, "左支脚", new Vector3(-0.88f, 0.4f, 0f), new Vector3(0.14f, 0.8f, 0.14f), darkMetal);
                AddPart(barrier.transform, "右支脚", new Vector3(0.88f, 0.4f, 0f), new Vector3(0.14f, 0.8f, 0.14f), darkMetal);
                AddPart(barrier.transform, "左底脚", new Vector3(-0.88f, 0.08f, 0f), new Vector3(0.45f, 0.16f, 1.15f), darkMetal);
                AddPart(barrier.transform, "右底脚", new Vector3(0.88f, 0.08f, 0f), new Vector3(0.45f, 0.16f, 1.15f), darkMetal);
                Register(barrier, 1.0f, 4, 5f);
            }
        }

        private static void SpawnFences(Transform parent)
        {
            for (int i = 0; i < 18; i++)
            {
                int pair = i / 2;
                float x = FenceX[pair];
                float z = FenceZ[pair];
                float yaw = i % 2 == 0 ? 0f : 90f;
                if (i >= 14)
                {
                    int wrap = i - 14;
                    x = 28f + wrap * 32f;
                    z = 32f + wrap * 20f;
                    yaw = wrap % 2 == 0 ? 0f : 90f;
                }

                GameObject fence = new GameObject("木质围栏");
                fence.transform.SetParent(parent, false);
                fence.transform.position = new Vector3(x, 0.2f, z);
                fence.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                AddPart(fence.transform, "左立柱", new Vector3(-2.75f, 0.9f, 0f), new Vector3(0.2f, 1.8f, 0.2f), wood);
                AddPart(fence.transform, "右立柱", new Vector3(2.75f, 0.9f, 0f), new Vector3(0.2f, 1.8f, 0.2f), wood);
                AddPart(fence.transform, "上横梁", new Vector3(0f, 1.28f, 0f), new Vector3(5.7f, 0.24f, 0.2f), wood);
                AddPart(fence.transform, "下横梁", new Vector3(0f, 0.58f, 0f), new Vector3(5.7f, 0.24f, 0.2f), wood);
                Register(fence, 1.35f, 5, 7f);
            }
        }

        private static void SpawnWarningBarrels(Transform parent)
        {
            for (int i = 0; i < 24; i++)
            {
                int roadIndex = i % BarrelX.Length;
                float road = RoadCenters[roadIndex % RoadCenters.Length];
                float along = BarrelZ[i % BarrelZ.Length] + (i / BarrelZ.Length) * 7f;
                float side = InwardSide(road, i % 2 == 0 ? -6.8f : 6.8f);
                Vector3 position = i % 3 == 0
                    ? new Vector3(along, 0.2f, road + side)
                    : new Vector3(road + side, 0.2f, along);

                GameObject barrelRoot = new GameObject("警示桶");
                barrelRoot.transform.SetParent(parent, false);
                barrelRoot.transform.position = position;
                AddCylinderPart(barrelRoot.transform, "桶身", new Vector3(0f, 0.42f, 0f), new Vector3(0.72f, 0.42f, 0.72f), orange);
                AddCylinderPart(barrelRoot.transform, "警示环 A", new Vector3(0f, 0.55f, 0f), new Vector3(0.75f, 0.09f, 0.75f), cream);
                AddCylinderPart(barrelRoot.transform, "警示环 B", new Vector3(0f, 0.3f, 0f), new Vector3(0.75f, 0.09f, 0.75f), yellow);
                Register(barrelRoot, 0.45f, 2, 2f);
            }
        }

        private static Material CreateMaterial(string name, Color color)
        {
            Material material = new Material(Shader.Find("Standard"))
            {
                name = name,
                color = color
            };
            material.SetFloat("_Glossiness", 0.18f);
            material.SetFloat("_Metallic", 0f);
            material.enableInstancing = true;
            return material;
        }

        private static float InwardSide(float roadCenter, float preferredSide)
        {
            if (roadCenter <= -175f)
            {
                return Mathf.Abs(preferredSide);
            }

            if (roadCenter >= 175f)
            {
                return -Mathf.Abs(preferredSide);
            }

            return preferredSide;
        }

        private static void AddPart(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void AddCylinderPart(
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void Register(
            GameObject obstacle,
            float radius,
            int xp,
            float mass)
        {
            Swallowable swallowable = obstacle.AddComponent<Swallowable>();
            swallowable.Configure(radius, xp, mass, SwallowCategory.StreetProp);
        }
    }
}
