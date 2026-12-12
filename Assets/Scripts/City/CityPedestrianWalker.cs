using UnityEngine;

namespace Demo2.City
{
    public sealed class CityPedestrianWalker : MonoBehaviour
    {
        public Vector3 pointA;
        public Vector3 pointB;
        public float speed = 0.85f;

        [Range(0f, 1f)]
        public float initialProgress;

        public Transform visualRoot;
        public Transform leftLeg;
        public Transform rightLeg;
        public Transform leftArm;
        public Transform rightArm;

        private bool movingToB = true;
        private float phase;

        private void Start()
        {
            phase = initialProgress * 11f;
            transform.position = Vector3.Lerp(pointA, pointB, initialProgress);
            movingToB = initialProgress < 0.7f;
            FaceTarget();
        }

        private void Update()
        {
            Vector3 target = movingToB ? pointB : pointA;
            transform.position = Vector3.MoveTowards(
                transform.position,
                target,
                speed * Time.deltaTime);

            if ((transform.position - target).sqrMagnitude < 0.04f)
            {
                movingToB = !movingToB;
                FaceTarget();
            }

            float wave = Mathf.Sin(Time.time * 7.5f + phase);
            float swing = wave * 27f;
            if (leftLeg != null)
            {
                leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
            }

            if (rightLeg != null)
            {
                rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            }

            if (leftArm != null)
            {
                leftArm.localRotation = Quaternion.Euler(-swing * 0.75f, 0f, 0f);
            }

            if (rightArm != null)
            {
                rightArm.localRotation = Quaternion.Euler(swing * 0.75f, 0f, 0f);
            }

            if (visualRoot != null)
            {
                Vector3 localPosition = visualRoot.localPosition;
                localPosition.y = Mathf.Abs(wave) * 0.045f;
                visualRoot.localPosition = localPosition;
            }
        }

        private void FaceTarget()
        {
            Vector3 target = movingToB ? pointB : pointA;
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            }
        }
    }
}
