using System.Collections.Generic;
using UnityEngine;

namespace Demo2.BlackHole
{
    public sealed class GroundHoleController : MonoBehaviour
    {
        private static readonly int HoleZonesId = Shader.PropertyToID("_BlackHoleZones");
        private static readonly int HoleCountId = Shader.PropertyToID("_BlackHoleCount");

        private readonly Vector4[] holeZones = new Vector4[3];
        private readonly List<Material> runtimeMaterials = new List<Material>();

        public void Initialize()
        {
            Shader cutout = Shader.Find("BlackHole/GroundCutout");
            if (cutout == null)
            {
                Debug.LogError("BlackHole/GroundCutout shader was not found.");
                return;
            }

            Renderer[] renderers = FindObjectsOfType<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (!ShouldUseHoleCutout(renderer))
                {
                    continue;
                }

                Material[] sourceMaterials = renderer.sharedMaterials;
                Material[] cutoutMaterials = new Material[sourceMaterials.Length];
                for (int materialIndex = 0; materialIndex < sourceMaterials.Length; materialIndex++)
                {
                    Material source = sourceMaterials[materialIndex];
                    Material copy = new Material(cutout)
                    {
                        name = source != null
                            ? source.name + " (Hole Cutout)"
                            : "Ground Hole Cutout"
                    };
                    if (source != null)
                    {
                        CopyGroundProperties(source, copy);
                    }

                    runtimeMaterials.Add(copy);
                    cutoutMaterials[materialIndex] = copy;
                }

                renderer.sharedMaterials = cutoutMaterials;
            }
        }

        private void LateUpdate()
        {
            BlackHoleGameManager game = BlackHoleGameManager.Instance;
            if (game == null)
            {
                Shader.SetGlobalInt(HoleCountId, 0);
                return;
            }

            int count = 0;
            IReadOnlyList<HoleActor> actors = game.Actors;
            for (int i = 0; i < actors.Count && count < holeZones.Length; i++)
            {
                HoleActor actor = actors[i];
                if (actor == null || !actor.IsAlive)
                {
                    continue;
                }

                Vector3 position = actor.transform.position;
                holeZones[count] = new Vector4(
                    position.x,
                    position.y,
                    position.z,
                    actor.CurrentRadius);
                count++;
            }

            for (int i = count; i < holeZones.Length; i++)
            {
                holeZones[i] = Vector4.zero;
            }

            Shader.SetGlobalVectorArray(HoleZonesId, holeZones);
            Shader.SetGlobalInt(HoleCountId, count);
        }

        private static bool ShouldUseHoleCutout(Renderer renderer)
        {
            if (renderer == null ||
                !renderer.enabled ||
                renderer.sharedMaterials.Length == 0 ||
                renderer.GetComponentInParent<HoleVisual>() != null)
            {
                return false;
            }

            Bounds bounds = renderer.bounds;
            bool flatGround =
                bounds.max.y <= 0.45f &&
                Mathf.Max(bounds.size.x, bounds.size.z) >= 1.2f;
            return flatGround;
        }

        private static void CopyGroundProperties(Material source, Material destination)
        {
            Texture mainTexture = null;
            if (source.HasProperty("_MainTex"))
            {
                mainTexture = source.GetTexture("_MainTex");
            }
            else if (source.HasProperty("_BaseMap"))
            {
                mainTexture = source.GetTexture("_BaseMap");
            }

            if (mainTexture != null)
            {
                destination.SetTexture("_MainTex", mainTexture);
            }

            Color tint = Color.white;
            if (source.HasProperty("_Color"))
            {
                tint = source.GetColor("_Color");
            }
            else if (source.HasProperty("_BaseColor"))
            {
                tint = source.GetColor("_BaseColor");
            }

            destination.SetColor("_Color", tint);
        }

        private void OnDestroy()
        {
            Shader.SetGlobalInt(HoleCountId, 0);
            for (int i = 0; i < runtimeMaterials.Count; i++)
            {
                if (runtimeMaterials[i] != null)
                {
                    Destroy(runtimeMaterials[i]);
                }
            }
        }
    }
}
