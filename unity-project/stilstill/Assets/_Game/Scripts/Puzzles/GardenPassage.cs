using System;
using System.Collections;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using UnityEngine;

namespace MistAndEcho.Puzzles
{
    // House owns the return point. All changes to the orchard belong to its runtime instance.
    [DefaultExecutionOrder(150)]
    public sealed class GardenPassage : MonoBehaviour
    {
        public const string StepId = "garden.cross";
        public const string Completed = "garden.wicket";
        [SerializeField] private GameObject gardenPrefab;
        [SerializeField] private Shader surfaceShader, guideShader;
        private const float Near = -2.7f, Far = -6.8f, PathZ = 10.45f;
        private Transform orchard, hinge;
        private Quaternion open;
        private CharacterController player;
        private ThirdPersonMover mover;
        private BoolEventChannelSO overlay;
        private QuestObjectiveUI objective;
        private LivingPastPreview memory;
        private BoxCollider gap;
        private GameObject lastBoards;
        private Action finish;
        private bool entered, crossed, opening;
        private float nextPrompt;
        public QuestStepSO Step { get; private set; }
        public bool Crossed => crossed;
        public Transform Orchard => orchard;

        internal void Enter(CharacterController controller, BoolEventChannelSO channel,
            QuestObjectiveUI hud, Action onFinish)
        {
            player = controller;
            mover = player.GetComponent<ThirdPersonMover>();
            overlay = channel;
            objective = hud;
            finish = onFinish;
            orchard = Instantiate(gardenPrefab, new Vector3(140, 0, 0), Quaternion.identity).transform;
            hinge = orchard.Find("Wicket/Ajar");
            open = hinge.localRotation;
            hinge.localRotation = Quaternion.identity;
            var door = hinge.gameObject.AddComponent<BoxCollider>();
            door.center = new Vector3(1.45f, 1, 0);
            door.size = new Vector3(2.9f, 2, .16f);
            CutChannel();
            Respawn();
            memory = orchard.gameObject.AddComponent<LivingPastPreview>();
            memory.Initialize(surfaceShader, guideShader, player.GetComponent<MemoryFlashController>());
            mover.InteractPressed += OpenGate;
            Step = ScriptableObject.CreateInstance<QuestStepSO>();
            Step.stepId = StepId;
            Step.completedBy = Completed;
            Hint("goal.garden.arrive");
        }

        private void CutChannel()
        {
            // Replace the continuous floor with two banks. Only the Q deck spans the channel.
            var silt = orchard.Find("Floodplain/Silt");
            var floor = silt.GetComponent<BoxCollider>();
            var bounds = floor.bounds;
            floor.enabled = false;
            Vector3 min = orchard.InverseTransformPoint(bounds.min), max = orchard.InverseTransformPoint(bounds.max);
            Box("Cart bank", new Vector3(Near, min.y, min.z), max);
            Box("Swing bank", min, new Vector3(Far, max.y, max.z));
            const float half = .84f;
            Box("Deep water south", new Vector3(Far, -2, -70), new Vector3(Near, 1.1f, PathZ - half));
            Box("Deep water north", new Vector3(Far, -2, PathZ + half), new Vector3(Near, 1.1f, 70));
            gap = Box("Missing crossing", new Vector3(Far, -2, PathZ - half), new Vector3(Near, 1.1f, PathZ + half));
            // Salvaged boards mark both ends. If time runs out mid-crossing, retain just this span.
            var template = hinge.Find("Board");
            lastBoards = new GameObject("Last foothold");
            lastBoards.transform.SetParent(orchard, false);
            var support = lastBoards.AddComponent<BoxCollider>();
            support.center = new Vector3((Near + Far) * .5f, .115f, PathZ);
            support.size = new Vector3(Near - Far + .2f, .16f, half * 2);
            for (int i = -1; i <= 8; i++)
            {
                float x = Near - (i + .5f) * (Near - Far) / 8;
                bool end = i == -1 || i == 8;
                var plank = new GameObject(end ? "Broken edge" : "Foothold");
                plank.transform.SetParent(end ? orchard : lastBoards.transform, false);
                plank.transform.localPosition = new Vector3(x, end ? .132f : .155f, PathZ);
                plank.transform.localRotation = Quaternion.Euler(90, end ? i == -1 ? 5 : -7 : 0, 0);
                plank.transform.localScale = new Vector3(.48f, 1.66f, .08f);
                plank.AddComponent<MeshFilter>().sharedMesh = template.GetComponent<MeshFilter>().sharedMesh;
                plank.AddComponent<MeshRenderer>().sharedMaterial = template.GetComponent<MeshRenderer>().sharedMaterial;
            }
            // Pairs of broken pilings frame the only safe crossing even with sound off.
            var post = orchard.Find("Wicket/Post");
            foreach (float x in new[] { Near, Far })
            foreach (int side in new[] { -1, 1 })
            {
                var piling = Instantiate(post, orchard);
                piling.localPosition = new Vector3(x, .24f, PathZ + side * 1.04f);
                piling.localScale = new Vector3(.16f, side < 0 ? .87f : 1.12f, .16f);
                piling.localRotation = Quaternion.Euler(side * 6, 0, 0);
            }
            lastBoards.SetActive(false);
        }

        private BoxCollider Box(string label, Vector3 min, Vector3 max)
        {
            var box = new GameObject(label).AddComponent<BoxCollider>();
            box.transform.SetParent(orchard, false);
            box.center = (min + max) * .5f;
            box.size = max - min;
            return box;
        }

        private void Hint(string key)
        {
            if (Step.stepTitleKey == key && Time.time < nextPrompt) return;
            Step.stepTitleKey = key;
            objective.Show(Step);
            nextPrompt = Time.time + 4;
        }

        private void Update()
        {
            if (!orchard || opening || Time.timeScale <= 0) return;
            var p = orchard.InverseTransformPoint(player.transform.position);
            bool inLane = Mathf.Abs(p.z - PathZ) <= .86f;
            bool onSpan = inLane && p.x < Near + player.radius && p.x > Far - player.radius;
            bool raised = memory.Playing && memory.Age >= 1.1f && memory.Age < GardenMemoryTrail.Lifetime - 1;
            if (raised && onSpan) entered = true;
            if (entered && p.x <= Far) crossed = true;
            if (!onSpan) entered = false;
            if (p.x >= Near + player.radius) crossed = false;
            // Bring the remaining boards underfoot before the full deck sinks into the water.
            bool stranded = entered && (!memory.Playing || memory.Age >= GardenMemoryTrail.Lifetime - 1.4f);
            if (lastBoards.activeSelf != stranded) lastBoards.SetActive(stranded);
            gap.enabled = !raised && !entered;

            if (crossed) Hint(AtGate(p) ? "goal.garden.open" : "goal.garden.wicket");
            else if (memory.Playing || entered) Hint("goal.garden.follow");
            else if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(0, PathZ)) < 3.2f)
                Hint("goal.garden.memory");
            else Hint("goal.garden.arrive");
        }

        private static bool AtGate(Vector3 p) => Mathf.Abs(p.x + 9.5f) < 1.45f && Mathf.Abs(p.z - 24) < 1.9f;

        private void OpenGate()
        {
            if (!crossed || opening || !orchard || UIOverlayGate.IsLocked(overlay) || Time.timeScale <= 0 ||
                !AtGate(orchard.InverseTransformPoint(player.transform.position))) return;
            opening = true;
            StartCoroutine(ThroughGate());
        }

        private IEnumerator ThroughGate()
        {
            for (float t = 0; t < 1; t += Time.deltaTime / .8f)
            {
                hinge.localRotation = Quaternion.Slerp(Quaternion.identity, open, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            mover.InteractPressed -= OpenGate;
            orchard.gameObject.SetActive(false);
            Destroy(orchard.gameObject);
            Warp(transform.position, transform.rotation);
            finish();
            Destroy(Step);
            enabled = false;
        }

        internal void Respawn()
        {
            entered = crossed = false;
            Warp(orchard.TransformPoint(new Vector3(0, .84f, 2.3f)), Quaternion.identity);
        }

        private void Warp(Vector3 position, Quaternion rotation)
        {
            player.enabled = false;
            player.transform.SetPositionAndRotation(position, rotation);
            mover.ResetVelocity();
            player.enabled = true;
            Physics.SyncTransforms();
            var camera = FindAnyObjectByType<ThirdPersonCameraController>();
            if (camera && camera.CinemachineCam) camera.CinemachineCam.PreviousStateIsValid = false;
        }

        private void OnDestroy()
        {
            if (mover) mover.InteractPressed -= OpenGate;
            if (Step) Destroy(Step);
        }
    }
}
