using MistAndEcho.Core;
using MistAndEcho.Narrative;
using UnityEngine;

namespace MistAndEcho.Player
{
    /// <summary>
    /// Distance-driven surface footsteps for Chapter 1. Skipped in batchmode and while overlays lock input.
    /// </summary>
    [RequireComponent(typeof(ThirdPersonMover))]
    public sealed class FootstepFoley : MonoBehaviour
    {
        public BoolEventChannelSO overlay;
        public float walkStride = 0.62f;
        public float jogStride = 0.88f;

        private ThirdPersonMover mover;
        private AudioSource source;
        private AudioClip[] dirt, stone, wood, grass;
        private float accum;
        private int lastIndex = -1;

        private void Awake()
        {
            mover = GetComponent<ThirdPersonMover>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            dirt = LoadClips("StepDirt1", "StepDirt2", "StepDirt3");
            stone = LoadClips("StepStone1", "StepStone2");
            wood = LoadClips("StepWood1", "StepWood2");
            grass = LoadClips("StepGrass1", "StepGrass2");
        }

        private static AudioClip[] LoadClips(params string[] names)
        {
            var list = new System.Collections.Generic.List<AudioClip>(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                var c = Resources.Load<AudioClip>("Chapter01/" + names[i]);
                if (c) list.Add(c);
            }
            return list.ToArray();
        }

        private void Update()
        {
            if (Application.isBatchMode || !mover || !mover.IsGrounded || UIOverlayGate.IsLocked(overlay))
            {
                accum = 0f;
                return;
            }

            float speed = mover.CurrentHorizontalSpeed;
            if (speed < 0.25f)
            {
                accum = Mathf.MoveTowards(accum, 0f, Time.deltaTime * 2f);
                return;
            }

            float stride = mover.IsSprinting ? jogStride : walkStride;
            accum += speed * Time.deltaTime;
            if (accum < stride) return;
            accum -= stride;

            PlayStep(mover.transform.position, mover.IsSprinting);
        }

        private static float RoadLane(float z)
        {
            if (z >= -31f)
            {
                float r1 = Smooth(-27f, -4f, z);
                float r2 = Smooth(-4f, 18f, z);
                return 4f * r1 - 3f * r2;
            }
            return 13f * Smooth(-151f, -110f, z) - 24f * Smooth(-110f, -63f, z) + 11f * Smooth(-63f, -34f, z);
        }

        private static float Smooth(float a, float b, float t)
        {
            float u = Mathf.Clamp01((t - a) / (b - a));
            return u * u * (3f - 2f * u);
        }

        private void PlayStep(Vector3 pos, bool sprinting)
        {
            AudioClip[] bank;
            float baseVol;
            if (SchoolChapter.Inside(pos))
            {
                bank = pos.x < 69 && pos.z > 44 ? wood : stone;
                baseVol = .24f;
            }
            else if (pos.x is > -0.2f and < 12.2f && pos.z is > 43.2f and < 54.8f)
            {
                bank = wood;
                baseVol = 0.28f;
            }
            else if (pos.z is > 13f and < 43.5f && pos.x is > -8f and < 34f)
            {
                bank = stone;
                baseVol = 0.24f;
            }
            else if (Mathf.Abs(pos.x - RoadLane(pos.z)) < 3.4f && pos.z >= -168f && pos.z <= 15f)
            {
                bank = dirt;
                baseVol = 0.26f;
            }
            else
            {
                bank = grass;
                baseVol = 0.22f;
            }

            if (bank == null || bank.Length == 0) return;
            int idx = Random.Range(0, bank.Length);
            if (bank.Length > 1 && idx == lastIndex) idx = (idx + 1) % bank.Length;
            lastIndex = idx;

            float sfx = MistAndEcho.UI.SettingsManager.Current.sfxVolume;
            source.pitch = Random.Range(0.91f, 1.09f) * (sprinting ? 1.05f : 1f);
            source.PlayOneShot(bank[idx], sfx * baseVol * (sprinting ? 1.28f : 0.92f));
        }
    }
}
