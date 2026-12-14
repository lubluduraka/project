using UnityEngine;

namespace MistAndEcho.UI
{
    /// <summary>
    /// Subtle ambient motion for the MainMenu.unity foggy diorama: slow camera breathing sway
    /// and gentle kerosene lantern light flicker/sway using unscaled time.
    /// </summary>
    public sealed class MainMenuBackdropMotion : MonoBehaviour
    {
        [Header("Camera Sway")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Vector3 positionAmplitude = new Vector3(0.14f, 0.06f, 0.04f);
        [SerializeField] private Vector3 rotationAmplitude = new Vector3(0.45f, 0.85f, 0.18f);
        [SerializeField, Min(0.01f)] private float swayFrequency = 0.22f;

        [Header("Lantern Flicker & Sway")]
        [SerializeField] private Transform lanternTransform;
        [SerializeField] private Light lanternLight;
        [SerializeField] private float lanternSwayAngle = 2.4f;
        [SerializeField] private float lanternSwaySpeed = 0.75f;
        [SerializeField] private float baseLightIntensity = 6.2f;
        [SerializeField] private float flickerAmplitude = 0.65f;
        [SerializeField] private float flickerSpeed = 3.2f;

        private Vector3 _baseCamPos;
        private Quaternion _baseCamRot;
        private Quaternion _baseLanternRot;
        private bool _captured;

        private void Awake()
        {
            CaptureInitialTransforms();
        }

        private void OnEnable()
        {
            CaptureInitialTransforms();
        }

        private void Update()
        {
            float t = Time.unscaledTime;

            if (cameraTransform != null)
            {
                float s1 = Mathf.Sin(t * swayFrequency * Mathf.PI * 2f);
                float s2 = Mathf.Cos(t * swayFrequency * 0.71f * Mathf.PI * 2f);
                Vector3 posOffset = new Vector3(
                    positionAmplitude.x * s1,
                    positionAmplitude.y * s2,
                    positionAmplitude.z * Mathf.Sin(t * swayFrequency * 0.43f * Mathf.PI * 2f));
                Vector3 rotOffset = new Vector3(
                    rotationAmplitude.x * s2,
                    rotationAmplitude.y * s1,
                    rotationAmplitude.z * s1);

                cameraTransform.localPosition = _baseCamPos + posOffset;
                cameraTransform.localRotation = _baseCamRot * Quaternion.Euler(rotOffset);
            }

            if (lanternTransform != null)
            {
                float swing = Mathf.Sin(t * lanternSwaySpeed * Mathf.PI * 2f) * lanternSwayAngle;
                lanternTransform.localRotation = _baseLanternRot * Quaternion.Euler(swing * 0.35f, 0f, swing);
            }

            if (lanternLight != null)
            {
                float flicker =
                    Mathf.Sin(t * flickerSpeed * 2.1f) * 0.55f +
                    Mathf.Sin(t * flickerSpeed * 4.7f + 1.3f) * 0.30f +
                    Mathf.Cos(t * flickerSpeed * 8.3f) * 0.15f;
                lanternLight.intensity = Mathf.Max(0.5f, baseLightIntensity + flicker * flickerAmplitude);
            }
        }

        public void Bind(Transform cam, Transform lantern, Light pointLight, float intensity = 6.2f)
        {
            cameraTransform = cam;
            lanternTransform = lantern;
            lanternLight = pointLight;
            baseLightIntensity = intensity;
            _captured = false;
            CaptureInitialTransforms();
        }

        private void CaptureInitialTransforms()
        {
            if (_captured)
                return;

            if (cameraTransform != null)
            {
                _baseCamPos = cameraTransform.localPosition;
                _baseCamRot = cameraTransform.localRotation;
            }

            if (lanternTransform != null)
                _baseLanternRot = lanternTransform.localRotation;

            if (lanternLight != null && baseLightIntensity <= 0f)
                baseLightIntensity = lanternLight.intensity;

            _captured = true;
        }
    }
}
