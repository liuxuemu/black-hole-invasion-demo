using System.Collections.Generic;
using UnityEngine;

namespace Demo2.BlackHole
{
    public sealed class HoleVisual : MonoBehaviour
    {
        private readonly List<Transform> swirls = new List<Transform>();
        private LineRenderer innerRim;
        private LineRenderer outerRim;
        private Transform rimRoot;
        private Transform wellRoot;
        private Material wellMaterial;
        private Mesh wellMesh;
        private Color accent;
        private float pulsePhase;

        public void Initialize(Color rimColor, bool isPlayer)
        {
            accent = rimColor;
            pulsePhase = Random.Range(0f, 6f);
            BuildVoidWell(isPlayer);
            BuildRim();
            BuildSwirls();
        }

        public void SetAccent(Color rimColor)
        {
            accent = rimColor;
            if (wellMaterial != null)
            {
                wellMaterial.SetColor("_RimColor", accent);
                wellMaterial.SetColor(
                    "_TopColor",
                    Color.Lerp(new Color(0.005f, 0.035f, 0.12f), accent, 0.34f));
            }

            if (innerRim != null)
            {
                innerRim.startColor = new Color(accent.r, accent.g, accent.b, 0.95f);
                innerRim.endColor = new Color(accent.r, accent.g, accent.b, 0.78f);
            }

            if (outerRim != null)
            {
                outerRim.startColor = new Color(accent.r, accent.g, accent.b, 0.32f);
                outerRim.endColor = new Color(accent.r, accent.g, accent.b, 0.015f);
            }
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            for (int i = 0; i < swirls.Count; i++)
            {
                float direction = i % 2 == 0 ? 1f : -1f;
                swirls[i].Rotate(
                    0f,
                    direction * Time.unscaledDeltaTime * (11f + i * 1.7f),
                    0f,
                    Space.Self);
            }

            float pulse = 0.5f + Mathf.Sin(time * 2.15f + pulsePhase) * 0.5f;
            if (wellMaterial != null)
            {
                wellMaterial.SetColor(
                    "_TopColor",
                    Color.Lerp(
                        new Color(0.005f, 0.035f, 0.12f),
                        accent,
                        0.3f + pulse * 0.1f));
            }

            if (rimRoot != null)
            {
                float scale = 1f + Mathf.Sin(time * 2.2f + pulsePhase) * 0.018f;
                rimRoot.localScale = new Vector3(scale, 1f, scale);
            }

            if (wellRoot != null)
            {
                float worldScale = Mathf.Max(0.01f, transform.lossyScale.x);
                float depthScale = Mathf.Clamp(4f / worldScale, 0.06f, 6f);
                wellRoot.localScale = new Vector3(1f, depthScale, 1f);
            }
        }

        private void BuildVoidWell(bool isPlayer)
        {
            GameObject well = new GameObject("Void Well");
            well.transform.SetParent(transform, false);
            well.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            wellRoot = well.transform;

            MeshFilter filter = well.AddComponent<MeshFilter>();
            wellMesh = CreateFunnelMesh(48, 1f, 0.55f, 1f);
            filter.sharedMesh = wellMesh;

            MeshRenderer renderer = well.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Shader shader = Shader.Find("BlackHole/HoleWell");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            wellMaterial = new Material(shader);
            wellMaterial.name = isPlayer ? "Player Void Well" : "AI Void Well";
            wellMaterial.SetColor(
                "_BottomColor",
                isPlayer
                    ? new Color(0.0005f, 0.002f, 0.009f, 1f)
                    : new Color(0.003f, 0.0005f, 0.008f, 1f));
            wellMaterial.SetColor(
                "_TopColor",
                Color.Lerp(new Color(0.005f, 0.035f, 0.12f), accent, 0.34f));
            wellMaterial.SetColor("_RimColor", accent);
            renderer.sharedMaterial = wellMaterial;
        }

        private void BuildRim()
        {
            rimRoot = new GameObject("Hole Rim").transform;
            rimRoot.SetParent(transform, false);
            rimRoot.localPosition = new Vector3(0f, 0.028f, 0f);

            Material lineMaterial = new Material(Shader.Find("Sprites/Default"));
            lineMaterial.name = "Hole Rim Lines";

            innerRim = rimRoot.gameObject.AddComponent<LineRenderer>();
            innerRim.material = lineMaterial;
            innerRim.useWorldSpace = false;
            innerRim.loop = true;
            innerRim.positionCount = 96;
            innerRim.widthMultiplier = 0.12f;
            innerRim.numCapVertices = 3;
            innerRim.numCornerVertices = 3;

            GameObject outerObject = new GameObject("Soft Outer Glow");
            outerObject.transform.SetParent(rimRoot, false);
            outerRim = outerObject.AddComponent<LineRenderer>();
            outerRim.material = lineMaterial;
            outerRim.useWorldSpace = false;
            outerRim.loop = true;
            outerRim.positionCount = innerRim.positionCount;
            outerRim.widthMultiplier = 0.36f;
            outerRim.numCapVertices = 3;
            outerRim.numCornerVertices = 3;

            SetCircle(innerRim, 0.985f);
            SetCircle(outerRim, 1.035f);
            SetAccent(accent);
        }

        private void BuildSwirls()
        {
            CreateSwirl("Accretion Swirl A", 0.055f, 0.18f, 3.4f);
            CreateSwirl("Accretion Swirl B", 0.035f, 0.08f, 2.6f);
        }

        private void CreateSwirl(
            string objectName,
            float width,
            float alpha,
            float turns)
        {
            GameObject swirlObject = new GameObject(objectName);
            swirlObject.transform.SetParent(transform, false);
            swirlObject.transform.localPosition = new Vector3(0f, 0.034f, 0f);
            swirls.Add(swirlObject.transform);

            LineRenderer line = swirlObject.AddComponent<LineRenderer>();
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.useWorldSpace = false;
            line.loop = false;
            line.positionCount = 100;
            line.widthMultiplier = width;
            line.numCapVertices = 2;
            line.startColor = new Color(accent.r, accent.g, accent.b, alpha);
            line.endColor = new Color(accent.r, accent.g, accent.b, 0.005f);

            Vector3[] points = new Vector3[line.positionCount];
            float phase = swirls.Count * 1.7f;
            for (int i = 0; i < points.Length; i++)
            {
                float t = i / (points.Length - 1f);
                float angle = t * Mathf.PI * 2f * turns + phase;
                float radius = Mathf.Lerp(0.08f, 0.9f, Mathf.Pow(t, 0.72f));
                points[i] = new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius);
            }

            line.SetPositions(points);
        }

        private static Mesh CreateFunnelMesh(
            int radialSegments,
            float topRadius,
            float bottomRadius,
            float depth)
        {
            const int rings = 4;
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();

            for (int ring = 0; ring < rings; ring++)
            {
                float t = ring / (rings - 1f);
                float radius = Mathf.Lerp(topRadius, bottomRadius, Mathf.Pow(t, 0.72f));
                float y = -depth * t;
                for (int segment = 0; segment <= radialSegments; segment++)
                {
                    float u = segment / (float)radialSegments;
                    float angle = u * Mathf.PI * 2f;
                    vertices.Add(new Vector3(
                        Mathf.Cos(angle) * radius,
                        y,
                        Mathf.Sin(angle) * radius));
                    uvs.Add(new Vector2(u, t));
                }
            }

            int ringStride = radialSegments + 1;
            for (int ring = 0; ring < rings - 1; ring++)
            {
                for (int segment = 0; segment < radialSegments; segment++)
                {
                    int current = ring * ringStride + segment;
                    int next = current + 1;
                    int lower = current + ringStride;
                    int lowerNext = lower + 1;
                    triangles.Add(current);
                    triangles.Add(lower);
                    triangles.Add(next);
                    triangles.Add(next);
                    triangles.Add(lower);
                    triangles.Add(lowerNext);
                }
            }

            int centerIndex = vertices.Count;
            vertices.Add(new Vector3(0f, -depth, 0f));
            uvs.Add(new Vector2(0.5f, 1f));
            int bottomRingStart = (rings - 1) * ringStride;
            for (int segment = 0; segment < radialSegments; segment++)
            {
                triangles.Add(centerIndex);
                triangles.Add(bottomRingStart + segment);
                triangles.Add(bottomRingStart + segment + 1);
            }

            Mesh mesh = new Mesh
            {
                name = "Hole Funnel"
            };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }

        private static void SetCircle(LineRenderer line, float radius)
        {
            Vector3[] points = new Vector3[line.positionCount];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i / (float)points.Length * Mathf.PI * 2f;
                points[i] = new Vector3(
                    Mathf.Cos(angle) * radius,
                    0f,
                    Mathf.Sin(angle) * radius);
            }

            line.SetPositions(points);
        }

        private void OnDestroy()
        {
            if (wellMesh != null)
            {
                Destroy(wellMesh);
            }
        }
    }
}
