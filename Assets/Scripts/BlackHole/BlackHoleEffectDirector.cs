using System.Collections.Generic;
using UnityEngine;

namespace Demo2.BlackHole
{
    public sealed class BlackHoleEffectDirector : MonoBehaviour
    {
        private sealed class Shockwave
        {
            public GameObject Root;
            public LineRenderer Line;
            public float Age;
            public float Duration;
            public float StartRadius;
            public float EndRadius;
            public Color Color;
        }

        private sealed class Debris
        {
            public GameObject Root;
            public MeshRenderer Renderer;
            public Vector3 Velocity;
            public Vector3 AngularVelocity;
            public float Age;
            public float Duration;
            public Vector3 BaseScale;
        }

        private readonly List<ParticleSystem> particlePool = new List<ParticleSystem>();
        private readonly List<Shockwave> shockwaves = new List<Shockwave>();
        private readonly List<Debris> debrisPool = new List<Debris>();
        private BlackHoleCameraController cameraController;
        private Material particleMaterial;
        private Material ringMaterial;
        private Material debrisMaterial;
        private int qualityLevel = 2;
        private bool reducedMotion;

        public void Initialize(BlackHoleCameraController cameraRig)
        {
            cameraController = cameraRig;
            CreateMaterials();
            CreateParticlePool(18);
            CreateShockwavePool(12);
            CreateDebrisPool(28);
        }

        public void SetQuality(int level)
        {
            qualityLevel = Mathf.Clamp(level, 0, 2);
        }

        public void SetReducedMotion(bool value)
        {
            reducedMotion = value;
        }

        public void PlayConsume(SwallowCategory category, Vector3 position, float objectRadius)
        {
            int count = GetParticleCount(category);
            Color color = GetCategoryColor(category);
            PlayBurst(position + Vector3.up * 0.35f, color, count, GetParticleSize(category));

            if (category >= SwallowCategory.Vehicle)
            {
                PlayShockwave(
                    position,
                    color,
                    Mathf.Max(1.2f, objectRadius * 0.4f),
                    Mathf.Max(3f, objectRadius * 1.4f),
                    GetShockwaveDuration(category));
                cameraController?.Shake(GetShakeStrength(category), GetShakeDuration(category));
            }

            if (category >= SwallowCategory.House)
            {
                SpawnDebris(position, color, category);
            }
        }

        public void PlayReject(Vector3 position)
        {
            PlayShockwave(
                position,
                new Color(1f, 0.22f, 0.3f, 0.5f),
                0.4f,
                1.4f,
                0.22f);
        }

        public void PlayLevelUp(Vector3 position)
        {
            Color primary = new Color(1f, 0.8f, 0.28f, 0.9f);
            Color secondary = new Color(0.24f, 0.9f, 1f, 0.8f);
            PlayBurst(position + Vector3.up * 0.6f, primary, 60, 0.34f);
            PlayBurst(position + Vector3.up * 0.8f, secondary, 28, 0.24f);
            PlayShockwave(position, primary, 1f, 10f, 0.78f);
            PlayShockwave(position, secondary, 2f, 15f, 1.05f);
            cameraController?.Shake(reducedMotion ? 0.04f : 0.14f, 0.35f);
        }

        private void Update()
        {
            for (int i = shockwaves.Count - 1; i >= 0; i--)
            {
                Shockwave wave = shockwaves[i];
                if (wave.Root == null)
                {
                    shockwaves.RemoveAt(i);
                    continue;
                }

                wave.Age += Time.deltaTime;
                float t = Mathf.Clamp01(wave.Age / wave.Duration);
                if (t >= 1f)
                {
                    wave.Root.SetActive(false);
                    shockwaves.RemoveAt(i);
                    continue;
                }

                float eased = 1f - Mathf.Pow(1f - t, 3f);
                float radius = Mathf.Lerp(wave.StartRadius, wave.EndRadius, eased);
                wave.Root.transform.localScale = new Vector3(radius, 1f, radius);
                Color color = wave.Color;
                color.a *= (1f - t);
                wave.Line.startColor = color;
                wave.Line.endColor = color;
            }

            UpdateDebris();
        }

        private void CreateMaterials()
        {
            Texture2D dot = CreateSoftDotTexture();
            particleMaterial = new Material(Shader.Find("Particles/Standard Unlit"))
            {
                name = "Runtime Particle Glow",
                mainTexture = dot
            };
            particleMaterial.SetColor("_Color", Color.white);

            ringMaterial = new Material(Shader.Find("Sprites/Default"))
            {
                name = "Runtime Shockwave"
            };
            debrisMaterial = new Material(Shader.Find("Unlit/Color"))
            {
                name = "Runtime Debris",
                color = Color.white
            };
        }

        private void CreateParticlePool(int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject burst = new GameObject("Burst " + i);
                burst.transform.SetParent(transform, false);
                ParticleSystem system = burst.AddComponent<ParticleSystem>();
                system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule main = system.main;
                main.loop = false;
                main.playOnAwake = false;
                main.duration = 0.7f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 4.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.32f);
                main.gravityModifier = 0.28f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 120;
                main.stopAction = ParticleSystemStopAction.Disable;

                ParticleSystem.EmissionModule emission = system.emission;
                emission.enabled = false;

                ParticleSystem.ShapeModule shape = system.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.22f;

                ParticleSystem.ColorOverLifetimeModule colorOverLifetime = system.colorOverLifetime;
                colorOverLifetime.enabled = true;
                Gradient gradient = new Gradient();
                gradient.SetKeys(
                    new[]
                    {
                        new GradientColorKey(Color.white, 0f),
                        new GradientColorKey(Color.white, 0.55f),
                        new GradientColorKey(Color.white, 1f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(1f, 0f),
                        new GradientAlphaKey(0.8f, 0.45f),
                        new GradientAlphaKey(0f, 1f)
                    });
                colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

                ParticleSystemRenderer renderer = burst.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
                renderer.sharedMaterial = particleMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                burst.SetActive(false);
                particlePool.Add(system);
            }
        }

        private void CreateShockwavePool(int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject wave = new GameObject("Shockwave " + i);
                wave.transform.SetParent(transform, false);
                LineRenderer line = wave.AddComponent<LineRenderer>();
                line.material = ringMaterial;
                line.useWorldSpace = false;
                line.loop = true;
                line.positionCount = 64;
                line.widthMultiplier = 0.055f;
                line.numCapVertices = 2;

                Vector3[] points = new Vector3[64];
                for (int p = 0; p < points.Length; p++)
                {
                    float angle = p / (float)points.Length * Mathf.PI * 2f;
                    points[p] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                }

                line.SetPositions(points);
                wave.SetActive(false);
                shockwaves.Add(new Shockwave
                {
                    Root = wave,
                    Line = line,
                    Duration = 1f,
                    StartRadius = 1f,
                    EndRadius = 5f,
                    Color = Color.white
                });
            }
        }

        private void CreateDebrisPool(int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
                chunk.name = "Debris " + i;
                chunk.transform.SetParent(transform, false);
                Destroy(chunk.GetComponent<Collider>());
                MeshRenderer renderer = chunk.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = debrisMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                chunk.SetActive(false);
                debrisPool.Add(new Debris
                {
                    Root = chunk,
                    Renderer = renderer,
                    BaseScale = Vector3.one
                });
            }
        }

        private void SpawnDebris(Vector3 position, Color color, SwallowCategory category)
        {
            int count = category >= SwallowCategory.Residential ? 16 :
                category >= SwallowCategory.Commercial ? 12 : 8;
            count = Mathf.RoundToInt(count * (qualityLevel == 0 ? 0.4f : qualityLevel == 1 ? 0.7f : 1f));

            int spawned = 0;
            for (int i = 0; i < debrisPool.Count && spawned < count; i++)
            {
                Debris chunk = debrisPool[i];
                if (chunk.Root.activeSelf)
                {
                    continue;
                }

                chunk.Root.SetActive(true);
                chunk.Root.transform.position = position + new Vector3(
                    Random.Range(-1.2f, 1.2f),
                    Random.Range(0.4f, 2.4f),
                    Random.Range(-1.2f, 1.2f));
                chunk.BaseScale = new Vector3(
                    Random.Range(0.18f, 0.54f),
                    Random.Range(0.18f, 0.62f),
                    Random.Range(0.18f, 0.54f));
                chunk.Root.transform.localScale = chunk.BaseScale;
                chunk.Velocity = new Vector3(
                    Random.Range(-3.8f, 3.8f),
                    Random.Range(1.8f, 5.2f),
                    Random.Range(-3.8f, 3.8f));
                chunk.AngularVelocity = new Vector3(
                    Random.Range(-220f, 220f),
                    Random.Range(-220f, 220f),
                    Random.Range(-220f, 220f));
                chunk.Age = 0f;
                chunk.Duration = Random.Range(0.7f, 1.15f);

                MaterialPropertyBlock properties = new MaterialPropertyBlock();
                chunk.Renderer.GetPropertyBlock(properties);
                properties.SetColor("_Color", Color.Lerp(color, Color.white, Random.Range(0f, 0.4f)));
                chunk.Renderer.SetPropertyBlock(properties);
                spawned++;
            }
        }

        private void UpdateDebris()
        {
            for (int i = 0; i < debrisPool.Count; i++)
            {
                Debris chunk = debrisPool[i];
                if (!chunk.Root.activeSelf)
                {
                    continue;
                }

                chunk.Age += Time.deltaTime;
                if (chunk.Age >= chunk.Duration)
                {
                    chunk.Root.SetActive(false);
                    continue;
                }

                chunk.Velocity += Vector3.down * (9.8f * Time.deltaTime);
                chunk.Root.transform.position += chunk.Velocity * Time.deltaTime;
                chunk.Root.transform.Rotate(
                    chunk.AngularVelocity * Time.deltaTime,
                    Space.Self);

                float remaining = 1f - chunk.Age / chunk.Duration;
                chunk.Root.transform.localScale = chunk.BaseScale * Mathf.Clamp01(remaining * 1.5f);
            }
        }

        private void PlayBurst(Vector3 position, Color color, int count, float size)
        {
            ParticleSystem system = GetFreeParticleSystem();
            if (system == null)
            {
                return;
            }

            system.gameObject.SetActive(true);
            system.transform.position = position;
            ParticleSystem.MainModule main = system.main;
            main.startColor = color;
            float qualityScale = qualityLevel == 0 ? 0.42f : qualityLevel == 1 ? 0.72f : 1f;
            main.startSizeMultiplier = size * qualityScale;

            int finalCount = Mathf.Max(2, Mathf.RoundToInt(count * qualityScale));
            system.Clear(true);
            system.Emit(finalCount);
            system.Play(false);
        }

        private ParticleSystem GetFreeParticleSystem()
        {
            for (int i = 0; i < particlePool.Count; i++)
            {
                if (!particlePool[i].gameObject.activeSelf)
                {
                    return particlePool[i];
                }
            }

            return particlePool.Count > 0 ? particlePool[0] : null;
        }

        private void PlayShockwave(
            Vector3 position,
            Color color,
            float startRadius,
            float endRadius,
            float duration)
        {
            Shockwave free = null;
            for (int i = 0; i < shockwaves.Count; i++)
            {
                if (!shockwaves[i].Root.activeSelf)
                {
                    free = shockwaves[i];
                    break;
                }
            }

            if (free == null)
            {
                return;
            }

            free.Root.SetActive(true);
            free.Root.transform.position = position + Vector3.up * 0.06f;
            free.Root.transform.localScale = new Vector3(startRadius, 1f, startRadius);
            free.Color = color;
            free.StartRadius = startRadius;
            free.EndRadius = endRadius;
            free.Duration = duration;
            free.Age = 0f;
            free.Line.startColor = color;
            free.Line.endColor = color;
        }

        private int GetParticleCount(SwallowCategory category)
        {
            switch (category)
            {
                case SwallowCategory.Debris: return 5;
                case SwallowCategory.Person: return 6;
                case SwallowCategory.StreetProp: return 8;
                case SwallowCategory.Vegetation: return 10;
                case SwallowCategory.Vehicle: return 18;
                case SwallowCategory.House: return 24;
                case SwallowCategory.Commercial: return 30;
                case SwallowCategory.Residential: return 36;
                case SwallowCategory.Landmark: return 52;
                default: return 8;
            }
        }

        private float GetParticleSize(SwallowCategory category)
        {
            if (category >= SwallowCategory.Landmark)
            {
                return 0.42f;
            }

            if (category >= SwallowCategory.House)
            {
                return 0.34f;
            }

            return category == SwallowCategory.Vehicle ? 0.26f : 0.2f;
        }

        private float GetShakeStrength(SwallowCategory category)
        {
            switch (category)
            {
                case SwallowCategory.Vehicle: return 0.025f;
                case SwallowCategory.House: return 0.07f;
                case SwallowCategory.Commercial: return 0.1f;
                case SwallowCategory.Residential: return 0.14f;
                case SwallowCategory.Landmark: return 0.2f;
                default: return 0f;
            }
        }

        private float GetShakeDuration(SwallowCategory category)
        {
            switch (category)
            {
                case SwallowCategory.Vehicle: return 0.08f;
                case SwallowCategory.House: return 0.18f;
                case SwallowCategory.Commercial: return 0.22f;
                case SwallowCategory.Residential: return 0.28f;
                case SwallowCategory.Landmark: return 0.38f;
                default: return 0.05f;
            }
        }

        private float GetShockwaveDuration(SwallowCategory category)
        {
            if (category >= SwallowCategory.Residential)
            {
                return 0.62f;
            }

            if (category >= SwallowCategory.House)
            {
                return 0.46f;
            }

            return 0.3f;
        }

        private Color GetCategoryColor(SwallowCategory category)
        {
            switch (category)
            {
                case SwallowCategory.Vegetation:
                    return new Color(0.46f, 0.95f, 0.34f, 0.9f);
                case SwallowCategory.Vehicle:
                    return new Color(1f, 0.54f, 0.18f, 0.92f);
                case SwallowCategory.Person:
                    return new Color(0.28f, 0.88f, 0.92f, 0.9f);
                case SwallowCategory.House:
                    return new Color(0.94f, 0.78f, 0.54f, 0.9f);
                case SwallowCategory.Landmark:
                    return new Color(1f, 0.77f, 0.22f, 0.92f);
                case SwallowCategory.Commercial:
                case SwallowCategory.Residential:
                    return new Color(0.74f, 0.86f, 0.96f, 0.92f);
                default:
                    return new Color(0.54f, 0.82f, 1f, 0.8f);
            }
        }

        private Texture2D CreateSoftDotTexture()
        {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Runtime Soft Particle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha = alpha * alpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
