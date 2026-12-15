using Unity.Cinemachine;
using UnityEngine;

namespace MistAndEcho.Audio
{
    // Add to the frame's computed lens so sprint and user FOV remain independent.
    public sealed class MemoryFovPulse : CinemachineExtension
    {
        private float start = float.NegativeInfinity;
        internal void Trigger() => start = Time.time;

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            float t = (Time.time - start) / .4f;
            if (stage != CinemachineCore.Stage.Finalize || t < 0 || t >= 1) return;
            var lens = state.Lens;
            lens.FieldOfView += 1.5f * Mathf.Sin(t * 2 * Mathf.PI);
            state.Lens = lens;
        }
    }
}
