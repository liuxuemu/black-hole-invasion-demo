using UnityEngine;

namespace Demo2.City
{
    public sealed class CityBirdFlock : MonoBehaviour
    {
        public float orbitSpeed = 5.5f;
        public float bobSpeed = 2.2f;
        public float bobHeight = 0.55f;

        private Vector3[] basePositions;

        private void Start()
        {
            basePositions = new Vector3[transform.childCount];
            for (int i = 0; i < transform.childCount; i++)
            {
                basePositions[i] = transform.GetChild(i).localPosition;
            }
        }

        private void Update()
        {
            transform.Rotate(0f, orbitSpeed * Time.deltaTime, 0f, Space.World);

            if (basePositions == null)
            {
                return;
            }

            for (int i = 0; i < transform.childCount; i++)
            {
                Transform bird = transform.GetChild(i);
                Vector3 position = basePositions[i];
                position.y += Mathf.Sin(Time.time * bobSpeed + i * 1.4f) * bobHeight;
                bird.localPosition = position;
                bird.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time + i) * 8f, 0f);
            }
        }
    }
}
