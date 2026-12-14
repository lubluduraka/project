using MistAndEcho.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace MistAndEcho.Rendering
{
    /// <summary>
    /// Generates twin drooping catenary power lines (LineRenderers) between a sequence of utility poles.
    /// Slices silhouettes across the upper overcast sky to lead the player along the road without HUD waypoints.
    /// </summary>
    [ExecuteAlways]
    public sealed class PowerLineSpan : MonoBehaviour
    {
        [Header("Pole Chain")]
        [SerializeField] private Transform[] poles;
        [SerializeField] private Material wireMaterial;

        [Header("Insulator Local Offsets")]
        [SerializeField] private Vector3 leftInsulatorLocalOffset = new Vector3(-0.62f, 5.28f, 0f);
        [SerializeField] private Vector3 rightInsulatorLocalOffset = new Vector3(0.62f, 5.28f, 0f);

        [Header("Catenary Appearance")]
        [SerializeField, Range(0.015f, 0.08f)] private float wireWidth = 0.038f;
        [SerializeField, Range(0.1f, 2.5f)] private float sagAmount = 0.72f;
        [SerializeField, Range(4, 24)] private int segmentsPerSpan = 12;

        private LineRenderer _leftWire;
        private LineRenderer _rightWire;

        public LineRenderer LeftWire => _leftWire;
        public LineRenderer RightWire => _rightWire;

        private void OnEnable()
        {
            RebuildWires();
        }

        private void OnValidate()
        {
            if (isActiveAndEnabled)
                RebuildWires();
        }

        public void Configure(
            Transform[] poleTransforms,
            Material material,
            Vector3 leftOffset,
            Vector3 rightOffset,
            float width = 0.038f,
            float sag = 0.72f,
            int segments = 12)
        {
            poles = poleTransforms;
            wireMaterial = material;
            leftInsulatorLocalOffset = leftOffset;
            rightInsulatorLocalOffset = rightOffset;
            wireWidth = Mathf.Clamp(width, 0.015f, 0.08f);
            sagAmount = Mathf.Clamp(sag, 0.1f, 2.5f);
            segmentsPerSpan = Mathf.Clamp(segments, 4, 24);
            RebuildWires();
        }

        public void RebuildWires()
        {
            _leftWire = EnsureWireChild("Wire_Left");
            _rightWire = EnsureWireChild("Wire_Right");

            if (poles == null || poles.Length < 2)
            {
                if (_leftWire != null) _leftWire.positionCount = 0;
                if (_rightWire != null) _rightWire.positionCount = 0;
                return;
            }

            PopulateCatenary(_leftWire, leftInsulatorLocalOffset);
            PopulateCatenary(_rightWire, rightInsulatorLocalOffset);
        }

        private LineRenderer EnsureWireChild(string childName)
        {
            Transform child = transform.Find(childName);
            GameObject go;
            if (child == null)
            {
                go = new GameObject(childName);
                go.transform.SetParent(transform, false);
            }
            else
            {
                go = child.gameObject;
            }

            if (!go.TryGetComponent<LineRenderer>(out var lr))
                lr = go.AddComponent<LineRenderer>();

            lr.useWorldSpace = true;
            lr.startWidth = wireWidth;
            lr.endWidth = wireWidth;
            lr.numCornerVertices = 2;
            lr.numCapVertices = 0;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.startColor = Palette.TimberDark;
            lr.endColor = Palette.TimberDark;
            if (wireMaterial != null)
                lr.sharedMaterial = wireMaterial;

            return lr;
        }

        private void PopulateCatenary(LineRenderer lr, Vector3 localOffset)
        {
            int validSpans = 0;
            for (int i = 0; i < poles.Length - 1; i++)
            {
                if (poles[i] != null && poles[i + 1] != null)
                    validSpans++;
            }

            if (validSpans == 0)
            {
                lr.positionCount = 0;
                return;
            }

            int totalPoints = validSpans * segmentsPerSpan + 1;
            Vector3[] points = new Vector3[totalPoints];
            int cursor = 0;

            for (int i = 0; i < poles.Length - 1; i++)
            {
                Transform a = poles[i];
                Transform b = poles[i + 1];
                if (a == null || b == null)
                    continue;

                Vector3 p0 = a.TransformPoint(localOffset);
                Vector3 p1 = b.TransformPoint(localOffset);
                float spanDist = Vector3.Distance(p0, p1);
                float effectiveSag = sagAmount * Mathf.Clamp(spanDist / 13f, 0.45f, 1.85f);

                for (int s = 0; s < segmentsPerSpan; s++)
                {
                    float t = s / (float)segmentsPerSpan;
                    points[cursor++] = EvaluateCatenary(p0, p1, effectiveSag, t);
                }

                if (cursor < totalPoints)
                    points[cursor] = p1;
            }

            lr.positionCount = totalPoints;
            lr.SetPositions(points);
        }

        private static Vector3 EvaluateCatenary(Vector3 p0, Vector3 p1, float sag, float t)
        {
            Vector3 pos = Vector3.Lerp(p0, p1, t);
            // Parabolic approximation of a hanging catenary: 0 at poles, -sag at midpoint t=0.5
            float droop = 4f * t * (1f - t) * sag;
            pos.y -= droop;
            return pos;
        }
    }
}
