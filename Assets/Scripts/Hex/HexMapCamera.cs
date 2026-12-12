using UnityEngine;

namespace FSangou11.Hex
{
    /// <summary>大地图相机控制：平移 / 缩放 / 旋转，仿《三国志11》视角。</summary>
    public class HexMapCamera : MonoBehaviour
    {
        public bool ControlsEnabled = true;

        public Vector3 Focus = Vector3.zero;
        public float Yaw = 35f;
        public float Pitch = 52f;
        public float Distance = 22f;

        public float MinDistance = 7f;
        public float MaxDistance = 190f;
        public float PanSpeed = 22f;
        public float RotateSpeed = 90f;
        public float ZoomStep = 6f;

        public Vector2 FocusMin = new Vector2(-40f, -40f);
        public Vector2 FocusMax = new Vector2(40f, 40f);

        void LateUpdate()
        {
            if (!ControlsEnabled)
            {
                Apply();
                return;
            }

            float dt = Time.unscaledDeltaTime;

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Quaternion yawRot = Quaternion.Euler(0f, Yaw, 0f);
            Vector3 right = yawRot * Vector3.right;
            Vector3 forward = yawRot * Vector3.forward;

            float speedScale = Mathf.Max(0.35f, Distance / 22f);
            Focus += (forward * v + right * h) * (PanSpeed * speedScale * dt);

            if (Input.GetMouseButton(2) || (Input.GetMouseButton(0) && Input.GetKey(KeyCode.LeftAlt)))
            {
                Focus -= (right * Input.GetAxis("Mouse X") + forward * Input.GetAxis("Mouse Y")) * (0.6f * speedScale);
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.0001f)
            {
                Distance -= scroll * ZoomStep;
                Distance = Mathf.Clamp(Distance, MinDistance, MaxDistance);
            }

            if (Input.GetKey(KeyCode.Q)) Yaw -= RotateSpeed * dt;
            if (Input.GetKey(KeyCode.E)) Yaw += RotateSpeed * dt;

            Focus.x = Mathf.Clamp(Focus.x, FocusMin.x, FocusMax.x);
            Focus.z = Mathf.Clamp(Focus.z, FocusMin.y, FocusMax.y);
            Focus.y = 0f;

            Apply();
        }

        void Apply()
        {
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            transform.position = Focus + (rot * Vector3.back) * Distance;
            transform.rotation = rot;
        }

        public void SnapToFocus(Vector3 focus)
        {
            Focus = focus;
            Apply();
        }
    }
}
