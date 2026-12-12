using UnityEngine;

namespace Demo2.City
{
    public sealed class CityVehicleMover : MonoBehaviour
    {
        public Vector3 startPoint;
        public Vector3 endPoint;
        public float speed = 7f;

        [Range(0f, 1f)]
        public float initialProgress;

        private float progress;

        private void Start()
        {
            progress = initialProgress;
            ApplyProgress();
        }

        private void Update()
        {
            Vector3 delta = endPoint - startPoint;
            float length = delta.magnitude;
            if (length < 0.01f)
            {
                return;
            }

            progress += speed * Time.deltaTime / length;
            if (progress >= 1f)
            {
                progress -= 1f;
            }

            ApplyProgress();
        }

        private void ApplyProgress()
        {
            transform.position = Vector3.Lerp(startPoint, endPoint, progress);

            Vector3 direction = endPoint - startPoint;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            }
        }
    }
}
