using System;
using UnityEngine;

namespace MistAndEcho.PlayerVisuals
{
    [DisallowMultipleComponent]
    public sealed class RyeExpression : MonoBehaviour
    {
        private SkinnedMeshRenderer face;
        private int left = -1;
        private int right = -1;
        private float clock;
        private readonly System.Random intervals = new System.Random();

        private void OnEnable()
        {
            face = GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (!face || !face.sharedMesh) return;

            Mesh mesh = face.sharedMesh;
            left = right = -1;
            for (int i = 0; i < mesh.blendShapeCount; ++i)
            {
                string key = mesh.GetBlendShapeName(i);
                if (key.EndsWith("Blink_L", StringComparison.Ordinal)) left = i;
                if (key.EndsWith("Blink_R", StringComparison.Ordinal)) right = i;
            }
            clock = -2f;
        }

        private void LateUpdate()
        {
            if (!face || left < 0 || right < 0) return;
            clock += Time.deltaTime;
            if (clock < 0f) return;

            // Fast closure, brief contact, slower opening. Leave expression keys to the animator.
            float t = clock < .075f ? clock / .075f : 1f - (clock - .11f) / .125f;
            SetLids(Mathf.SmoothStep(0f, 100f, t));
            if (clock >= .235f) clock = -3f - (float)intervals.NextDouble() * 3f;
        }

        private void OnDisable()
        {
            if (face && left >= 0 && right >= 0) SetLids(0f);
        }

        private void SetLids(float weight)
        {
            face.SetBlendShapeWeight(left, weight);
            face.SetBlendShapeWeight(right, weight);
        }
    }
}
