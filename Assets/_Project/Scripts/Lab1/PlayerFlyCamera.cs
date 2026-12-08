using UnityEngine;

namespace PCTrainer
{
    /// <summary>
    /// Вільна камера для тестування без VR-шолома:
    /// WASD — рух, Q/E — вниз/вгору, Shift — прискорення,
    /// утримання правої кнопки миші — огляд.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerFlyCamera : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 2.0f;
        [SerializeField] float sprintMultiplier = 2.5f;
        [SerializeField] float lookSensitivity = 2.0f;
        [SerializeField] float minPitch = -85f;
        [SerializeField] float maxPitch = 85f;

        float yaw;
        float pitch;

        void Start()
        {
            var euler = transform.eulerAngles;
            yaw = euler.y;
            pitch = NormalizeAngle(euler.x);
        }

        void Update()
        {
            HandleLook();
            HandleMove();
        }

        void HandleLook()
        {
            bool looking = InputShim.LookHeld();
            Cursor.lockState = looking ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !looking;
            if (!looking) return;

            Vector2 delta = InputShim.LookDelta();
            yaw += delta.x * lookSensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity, minPitch, maxPitch);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        void HandleMove()
        {
            Vector3 axes = InputShim.MoveAxes();
            if (axes == Vector3.zero) return;

            float speed = moveSpeed * (InputShim.SprintHeld() ? sprintMultiplier : 1f);
            Vector3 direction = transform.right * axes.x + Vector3.up * axes.y + transform.forward * axes.z;
            transform.position += direction.normalized * (speed * Time.deltaTime);
        }

        static float NormalizeAngle(float angle) => angle > 180f ? angle - 360f : angle;
    }
}
