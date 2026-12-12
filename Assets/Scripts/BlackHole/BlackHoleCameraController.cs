using UnityEngine;

namespace Demo2.BlackHole
{
    public sealed class BlackHoleCameraController : MonoBehaviour
    {
        private Camera cameraComponent;
        private HoleActor target;
        private Vector3 overviewPosition;
        private Quaternion overviewRotation;
        private float overviewSize;
        private bool following;
        private float blend;
        private float shakeAmount;
        private float shakeRemaining;
        private float shakeDuration;
        private float shakeMultiplier = 1f;
        private CameraObstructionFader obstructionFader;

        public void Initialize()
        {
            cameraComponent = GetComponent<Camera>();
            if (cameraComponent == null)
            {
                cameraComponent = Camera.main;
            }

            overviewPosition = new Vector3(202f, 134f, -230f);
            overviewRotation = Quaternion.LookRotation(
                new Vector3(0f, 16f, -2f) - overviewPosition);
            overviewSize = cameraComponent != null ? cameraComponent.fieldOfView : 44f;

            if (cameraComponent != null)
            {
                cameraComponent.transform.position = overviewPosition;
                cameraComponent.transform.rotation = overviewRotation;
            }

            obstructionFader = GetComponent<CameraObstructionFader>();
            if (obstructionFader == null)
            {
                obstructionFader = gameObject.AddComponent<CameraObstructionFader>();
            }
        }

        public void Follow(HoleActor actor)
        {
            target = actor;
            following = actor != null;
            blend = 0f;
            obstructionFader?.SetTarget(actor);
        }

        public void ShowOverview()
        {
            target = null;
            following = false;
            obstructionFader?.SetTarget(null);
            if (cameraComponent != null)
            {
                cameraComponent.transform.position = overviewPosition;
                cameraComponent.transform.rotation = overviewRotation;
            }
        }

        public void Shake(float amplitude, float duration)
        {
            amplitude *= shakeMultiplier;
            if (amplitude <= 0f || duration <= 0f)
            {
                return;
            }

            shakeAmount = Mathf.Max(shakeAmount, amplitude);
            shakeDuration = Mathf.Max(shakeDuration, duration);
            shakeRemaining = Mathf.Max(shakeRemaining, duration);
        }

        public void SetShakeMultiplier(float value)
        {
            shakeMultiplier = Mathf.Clamp01(value);
        }

        private void LateUpdate()
        {
            if (cameraComponent == null)
            {
                return;
            }

            if (following && target != null && target.IsAlive)
            {
                blend = Mathf.MoveTowards(blend, 1f, Time.unscaledDeltaTime * 0.9f);
                float radius = target.CurrentRadius;
                float height = 26f + radius * 0.9f;
                float backDistance = 18f + radius * 0.65f;
                float lookAhead = 10f + radius * 0.5f;
                Vector3 desired = target.transform.position + new Vector3(0f, height, -backDistance);
                Vector3 lookTarget = target.transform.position +
                                      new Vector3(0f, 0.8f, lookAhead);
                Quaternion desiredRotation = Quaternion.LookRotation(
                    lookTarget - desired);

                Vector3 startPosition = Vector3.Lerp(overviewPosition, desired, blend);
                Quaternion startRotation = Quaternion.Slerp(overviewRotation, desiredRotation, blend);
                cameraComponent.transform.position = Vector3.Lerp(
                    cameraComponent.transform.position,
                    startPosition,
                    Time.unscaledDeltaTime * 5f);
                cameraComponent.transform.rotation = Quaternion.Slerp(
                    cameraComponent.transform.rotation,
                    startRotation,
                    Time.unscaledDeltaTime * 5f);
                cameraComponent.fieldOfView = Mathf.Lerp(
                    cameraComponent.fieldOfView,
                    48f + Mathf.Clamp((radius - 1f) * 1.4f, 0f, 8f),
                    Time.unscaledDeltaTime * 2f);
            }
            else
            {
                float t = Time.unscaledTime * 0.06f;
                Vector3 orbit = new Vector3(Mathf.Sin(t) * 2.8f, Mathf.Cos(t * 0.8f) * 1.5f, 0f);
                cameraComponent.transform.position = Vector3.Lerp(
                    cameraComponent.transform.position,
                    overviewPosition + orbit,
                    Time.unscaledDeltaTime * 1.5f);
                cameraComponent.transform.rotation = Quaternion.Slerp(
                    cameraComponent.transform.rotation,
                    overviewRotation,
                    Time.unscaledDeltaTime * 1.5f);
                cameraComponent.fieldOfView = Mathf.Lerp(
                    cameraComponent.fieldOfView,
                    overviewSize,
                    Time.unscaledDeltaTime * 2f);
            }

            if (shakeRemaining > 0f)
            {
                shakeRemaining -= Time.unscaledDeltaTime;
                float falloff = Mathf.Clamp01(shakeRemaining / Mathf.Max(0.01f, shakeDuration));
                float strength = shakeAmount * falloff;
                Vector3 noise = new Vector3(
                    Mathf.PerlinNoise(Time.unscaledTime * 23f, 4.2f) - 0.5f,
                    Mathf.PerlinNoise(8.7f, Time.unscaledTime * 27f) - 0.5f,
                    0f);
                cameraComponent.transform.position += noise * (strength * 2f);
                cameraComponent.transform.Rotate(0f, 0f, noise.x * strength * 3f, Space.Self);
                if (shakeRemaining <= 0f)
                {
                    shakeAmount = 0f;
                }
            }
        }
    }
}
