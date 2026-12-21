using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.WeatherStudy
{
    /// <summary>Scene-only inspection camera. 1/2: location, R: reset, RMB: look, WASD + QE: fly.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class WeatherView : MonoBehaviour
    {
        [Tooltip("The two sets are independent. Each includes its own sky and lighting.")]
        public GameObject pier, field;
        public Transform pierView, fieldView;
        [Range(0.1f, 10f)] public float speed = 2.4f;

        void Start() => Show(field.activeSelf);

        public void Show(bool daylight)
        {
            pier.SetActive(!daylight);
            field.SetActive(daylight);
            var view = daylight ? fieldView : pierView;
            transform.SetPositionAndRotation(view.position, view.rotation);
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame) Show(false);
                else if (keys.digit2Key.wasPressedThisFrame) Show(true);
                else if (keys.rKey.wasPressedThisFrame) Show(field.activeSelf);

                var dir = new Vector3(keys.dKey.ReadValue() - keys.aKey.ReadValue(),
                    keys.eKey.ReadValue() - keys.qKey.ReadValue(), keys.wKey.ReadValue() - keys.sKey.ReadValue());
                transform.Translate(Vector3.ClampMagnitude(dir, 1) * (speed * Time.deltaTime));
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                var delta = mouse.delta.ReadValue() * 0.14f;
                var angles = transform.eulerAngles;
                float pitch = Mathf.DeltaAngle(0, angles.x) - delta.y;
                transform.rotation = Quaternion.Euler(Mathf.Clamp(pitch, -85, 85), angles.y + delta.x, 0);
            }
        }
    }
}
