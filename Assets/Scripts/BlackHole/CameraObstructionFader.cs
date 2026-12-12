using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Demo2.BlackHole
{
    public sealed class CameraObstructionFader : MonoBehaviour
    {
        private sealed class FadeState
        {
            public Renderer Renderer;
            public Material[] OriginalMaterials;
            public Material[] TransparentMaterials;
            public float CurrentAlpha = 1f;
            public bool Obstructed;
            public ShadowCastingMode OriginalShadowMode;
            public bool OriginalReceiveShadows;
        }

        private readonly Dictionary<Renderer, FadeState> states =
            new Dictionary<Renderer, FadeState>();
        private readonly HashSet<Renderer> obstructedRenderers = new HashSet<Renderer>();
        private readonly RaycastHit[] raycastHits = new RaycastHit[32];
        private readonly Collider[] cameraOverlaps = new Collider[24];
        private HoleActor target;

        public void SetTarget(HoleActor actor)
        {
            target = actor;
            if (target == null)
            {
                ClearObstructions();
            }
        }

        private void LateUpdate()
        {
            obstructedRenderers.Clear();
            if (target == null || !target.IsAlive)
            {
                MarkAllUnobstructed();
                UpdateMaterials();
                return;
            }

            Vector3 start = target.transform.position + Vector3.up * 1f;
            Vector3 delta = transform.position - start;
            float distance = delta.magnitude;
            if (distance > 0.05f)
            {
                int hitCount = Physics.RaycastNonAlloc(
                    start,
                    delta / distance,
                    raycastHits,
                    distance,
                    ~0,
                    QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hitCount; i++)
                {
                    CollectBuilding(raycastHits[i].collider);
                }
            }

            int overlapCount = Physics.OverlapSphereNonAlloc(
                transform.position,
                0.9f,
                cameraOverlaps,
                ~0,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlapCount; i++)
            {
                CollectBuilding(cameraOverlaps[i]);
            }

            UpdateMaterials();
        }

        private void CollectBuilding(Collider collider)
        {
            if (collider == null)
            {
                return;
            }

            Swallowable building = collider.GetComponentInParent<Swallowable>();
            if (building == null || building.Category < SwallowCategory.House)
            {
                return;
            }

            Renderer[] renderers = building.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    obstructedRenderers.Add(renderers[i]);
                }
            }
        }

        private void UpdateMaterials()
        {
            foreach (Renderer renderer in obstructedRenderers)
            {
                if (renderer == null)
                {
                    continue;
                }

                if (!states.TryGetValue(renderer, out FadeState state))
                {
                    state = CreateState(renderer);
                    states.Add(renderer, state);
                }

                state.Obstructed = true;
            }

            List<Renderer> finished = null;
            foreach (KeyValuePair<Renderer, FadeState> pair in states)
            {
                FadeState state = pair.Value;
                if (state.Renderer == null)
                {
                    if (finished == null)
                    {
                        finished = new List<Renderer>();
                    }

                    finished.Add(pair.Key);
                    continue;
                }

                if (!obstructedRenderers.Contains(state.Renderer))
                {
                    state.Obstructed = false;
                }

                float targetAlpha = state.Obstructed ? 0.055f : 1f;
                state.CurrentAlpha = Mathf.MoveTowards(
                    state.CurrentAlpha,
                    targetAlpha,
                    Time.unscaledDeltaTime * 4.8f);
                ApplyAlpha(state, state.CurrentAlpha);

                if (!state.Obstructed && state.CurrentAlpha >= 0.995f)
                {
                    RestoreState(state);
                    if (finished == null)
                    {
                        finished = new List<Renderer>();
                    }

                    finished.Add(pair.Key);
                }
            }

            if (finished != null)
            {
                for (int i = 0; i < finished.Count; i++)
                {
                    states.Remove(finished[i]);
                }
            }
        }

        private FadeState CreateState(Renderer renderer)
        {
            Material[] originals = renderer.sharedMaterials;
            Material[] transparent = new Material[originals.Length];
            for (int i = 0; i < originals.Length; i++)
            {
                if (originals[i] == null)
                {
                    continue;
                }

                Material copy = new Material(originals[i]);
                ConfigureTransparent(copy);
                transparent[i] = copy;
            }

            FadeState state = new FadeState
            {
                Renderer = renderer,
                OriginalMaterials = originals,
                TransparentMaterials = transparent,
                CurrentAlpha = 1f,
                Obstructed = true,
                OriginalShadowMode = renderer.shadowCastingMode,
                OriginalReceiveShadows = renderer.receiveShadows
            };
            ApplyAlpha(state, 1f);
            renderer.sharedMaterials = transparent;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return state;
        }

        private static void ConfigureTransparent(Material material)
        {
            if (material.HasProperty("_Mode"))
            {
                material.SetFloat("_Mode", 3f);
            }

            if (material.HasProperty("_SrcBlend"))
            {
                material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            }

            if (material.HasProperty("_DstBlend"))
            {
                material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            }

            if (material.HasProperty("_ZWrite"))
            {
                material.SetInt("_ZWrite", 0);
            }

            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        private static void ApplyAlpha(FadeState state, float alpha)
        {
            Material[] materials = state.TransparentMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null || !material.HasProperty("_Color"))
                {
                    continue;
                }

                Color color = material.GetColor("_Color");
                color.a = alpha;
                material.SetColor("_Color", color);
            }
        }

        private void RestoreState(FadeState state)
        {
            if (state.Renderer == null)
            {
                return;
            }

            state.Renderer.sharedMaterials = state.OriginalMaterials;
            state.Renderer.shadowCastingMode = state.OriginalShadowMode;
            state.Renderer.receiveShadows = state.OriginalReceiveShadows;
            for (int i = 0; i < state.TransparentMaterials.Length; i++)
            {
                if (state.TransparentMaterials[i] != null)
                {
                    Destroy(state.TransparentMaterials[i]);
                }
            }
        }

        private void MarkAllUnobstructed()
        {
            foreach (KeyValuePair<Renderer, FadeState> pair in states)
            {
                pair.Value.Obstructed = false;
            }
        }

        private void ClearObstructions()
        {
            foreach (KeyValuePair<Renderer, FadeState> pair in states)
            {
                RestoreState(pair.Value);
            }

            states.Clear();
            obstructedRenderers.Clear();
        }

        private void OnDisable()
        {
            ClearObstructions();
        }
    }
}
