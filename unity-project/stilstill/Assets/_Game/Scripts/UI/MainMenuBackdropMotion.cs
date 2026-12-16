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

        [Header("Harbour")]
        [SerializeField] private Transform crow;
        [SerializeField] private Transform lighthouse;
        [SerializeField] private Material beaconMaterial;
        private Transform head, tail, leftWing, rightWing, beacon;
        private float harbourStart;
        private Vector3 _baseCamPos;
        private Quaternion _baseCamRot;
        private Quaternion _baseLanternRot;
        private bool _captured;

        private void Awake()
        {
            CaptureInitialTransforms();
            harbourStart = Time.unscaledTime;
            if (crow)
            {
                head = crow.Find("Head");
                tail = crow.Find("Tail");
                leftWing = crow.Find("WingL");
                rightWing = crow.Find("WingR");
            }
            if (!lighthouse || !beaconMaterial) return;

            var beam = GameObject.CreatePrimitive(PrimitiveType.Quad);
            beam.name = "Rotating beacon";
            var collider = beam.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            beacon = beam.transform;
            beacon.SetParent(lighthouse, false);
            beacon.localPosition = Vector3.up * 17.64f;
            var renderer = beam.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = beaconMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // The vertex shader expands a unit quad into a 22 metre ribbon.
            renderer.localBounds = new Bounds(Vector3.forward * 23, new Vector3(16, 16, 48));
            var lens = beam.AddComponent<Light>();
            lens.type = LightType.Spot;
            lens.color = new Color(1, .81f, .56f);
            lens.spotAngle = 19;
            lens.innerSpotAngle = 7;
            lens.range = 22;
            lens.intensity = 36;
        }

        private static float Gesture(float t, float start, float end, float ease) =>
            Mathf.SmoothStep(0, 1, (t - start) / ease) * Mathf.SmoothStep(0, 1, (end - t) / ease);

        private void AnimateHarbour(float time)
        {
            if (beacon)
                beacon.rotation = Quaternion.Euler(0, time * 30 + 55, 0);
            if (!head) return;
            float t = time % 11.7f;
            float glance = Gesture(t, .65f, 3.2f, .36f);
            float dip = Gesture(t, 3.85f, 4.7f, .3f) + .65f * Gesture(t, 4.78f, 5.4f, .22f);
            float stretch = Gesture(t, 7.4f, 8.65f, .48f);
            float rustle = stretch * (1 + .14f * Mathf.Sin(23 * t));
            head.localRotation = Quaternion.Euler(3 * Mathf.Sin(time * 2) + 38 * dip - 15 * stretch,
                -54 * glance + 37 * Gesture(t, 8.1f, 10.9f, .32f), 12 * glance);
            tail.localRotation = Quaternion.Euler(3 * Mathf.Sin(time * 2) + 16 * dip - 20 * stretch, 0, 0);
            leftWing.localRotation = Quaternion.Euler(-16 * rustle, 0, -48 * rustle);
            rightWing.localRotation = Quaternion.Euler(-16 * rustle, 0, 48 * rustle);
        }

        private void OnEnable()
        {
            CaptureInitialTransforms();
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            AnimateHarbour(t - harbourStart);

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
