using UnityEngine;

namespace Demo2
{
    public sealed class HouseOrbitCamera : MonoBehaviour
    {
        public Transform focus;
        public float yaw = 34f;
        public float pitch = 20f;
        public float distance = 20f;
        public float minDistance = 9f;
        public float maxDistance = 32f;
        public float orbitSensitivity = 3.2f;
        public float zoomSensitivity = 1.4f;

        private void LateUpdate()
        {
            if (focus == null)
            {
                return;
            }

            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * orbitSensitivity;
                pitch -= Input.GetAxis("Mouse Y") * orbitSensitivity;
                pitch = Mathf.Clamp(pitch, 8f, 65f);
            }

            distance -= Input.mouseScrollDelta.y * zoomSensitivity;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = focus.position + rotation * (Vector3.back * distance);
            transform.rotation = Quaternion.LookRotation(focus.position - transform.position);
        }

        private void OnGUI()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            GUIStyle style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(12, 12, 8, 8)
            };
            GUI.Box(new Rect(18f, 18f, 244f, 34f), "Right-drag to orbit  |  Scroll to zoom", style);
        }
    }
}
