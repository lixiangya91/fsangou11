using UnityEngine;

namespace FSangou11.Hex
{
    /// <summary>大地图相机控制：平移 / 缩放 / 旋转，仿《三国志11》视角。</summary>
    public class HexMapCamera : MonoBehaviour
    {
        public bool ControlsEnabled = true;

        public Vector3 Focus = Vector3.zero;
        // 默认正北朝上、略带俯角的立体视角，进入大地图即是一幅斜看的 3D 山川。
        public float Yaw = 0f;
        public float Pitch = 52f;
        public float Distance = 22f;

        public float MinDistance = 7f;
        public float MaxDistance = 320f;
        public float PanSpeed = 22f;
        public float RotateSpeed = 90f;
        public float OrbitSpeed = 4f;      // 右键拖拽旋转灵敏度（度/像素）
        public float ZoomStep = 6f;
        public float MinPitch = 18f;
        public float MaxPitch = 85f;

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

            // 中键拖拽平移
            if (Input.GetMouseButton(2))
            {
                Focus -= (right * Input.GetAxis("Mouse X") + forward * Input.GetAxis("Mouse Y")) * (0.6f * speedScale);
            }

            // 右键拖拽：轨道旋转（水平转向 + 俯仰）
            if (Input.GetMouseButton(1))
            {
                Yaw += Input.GetAxis("Mouse X") * OrbitSpeed;
                Pitch -= Input.GetAxis("Mouse Y") * OrbitSpeed;
                Pitch = Mathf.Clamp(Pitch, MinPitch, MaxPitch);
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
