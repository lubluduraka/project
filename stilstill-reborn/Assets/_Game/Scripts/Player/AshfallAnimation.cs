using MistAndEcho.Evidence;
using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Player
{
    [DefaultExecutionOrder(50)] // sample the mover, sensor and chapter after their Update
    [RequireComponent(typeof(Animator))]
    public sealed class AshfallAnimation : MonoBehaviour
    {
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Stride = Animator.StringToHash("Base Layer.Idle");
        static readonly int Pickup = Animator.StringToHash("Base Layer.Pickup");
        // Prop relative to hand.R, measured on the held frames 26–42 of Pickup.
        static readonly Vector3 GripOffset = new(.045f, .003f, -.105f);
        static readonly Quaternion GripRotation = new(.019f, .70685f, .70685f, .019f);
        Animator animator;
        ThirdPersonMover mover;
        InteractionSensor sensor;
        MemoryFlashController echo;
        FootstepFoley foley;
        ChapterOneController chapter;
        Transform chest, head, leftFoot, rightFoot, leftHand, rightHand;
        Transform indexTip, middleTip, ringTip, thumb;
        float bookWidth = .145f;
        MeshRenderer torch;
        Light beam;
        Transform notebook, letter;
        Material pageStock;
        int frontState;
        Vector3 gripTarget, clipGrip;
        Transform upperArm, elbow, wrist;

        void Start()
        {
            if (!chapter) return;
            pageStock = Resources.Load<Material>("Props/ReadingPaper");
            Transform Page(string asset)
            {
                var item = Instantiate(Resources.Load<GameObject>("Props/" + asset), transform, false);
                var renderer = item.GetComponentInChildren<MeshRenderer>();
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; ++i) slots[i] = pageStock;
                renderer.sharedMaterials = slots;
                item.SetActive(false);
                return item.transform;
            }
            notebook = Page("Primer");
            letter = Page("NoticeSheet");
            letter.localScale = new Vector3(.305f,.217f,.009f);
        }
        Vector3 visualOrigin;
        float previousSpeed, pitch, turn, leftLift, rightLift;
        int lastFoot = -1;
        float lastPhase;

        bool pickingUp, touching, inspecting;
        Vector3 contact, lastContact, focus;
        float inspectUntil, pan, nod, reach, read, radio, listen, inspect;

        // Animator can resample even at zero delta. Keep the final post-IK pose
        // through a pause rather than dropping it or accumulating bone offsets.
        Transform[] bones;
        Quaternion[] frozen;
        Vector3 frozenProp;
        bool paused;

        void Awake()
        {
            visualOrigin = transform.localPosition;
            if (!GetComponent<AshfallBlink>()) gameObject.AddComponent<AshfallBlink>();
            animator = GetComponent<Animator>();
            bones = GetComponentsInChildren<Transform>(true);
            frozen = new Quaternion[bones.Length];
            foreach (var bone in bones)
            {
                switch (bone.name)
                {
                    case "spine.002": chest = bone; break;
                    case "head": head = bone; break;
                    case "foot.L": leftFoot = bone; break;
                    case "foot.R": rightFoot = bone; break;
                    case "hand.L": leftHand = bone; break;
                    case "hand.R": rightHand = bone; break;
                    case "index.tip.R": indexTip = bone; break;
                    case "middle.tip.R": middleTip = bone; break;
                    case "ring.tip.R": ringTip = bone; break;
                    case "thumb.R": thumb = bone; break;
                    case "Flashlight": torch = bone.GetComponent<MeshRenderer>(); break;
                }
            }
            if (torch)
            {
                // Reuse the authored mesh and its prop.pickup parent, not a second prop.
                if (!torch.TryGetComponent(out beam)) beam = torch.gameObject.AddComponent<Light>();
                beam.enabled = false;
                beam.type = LightType.Spot;
                beam.color = new Color(1f, .88f, .68f);
                beam.range = 2.4f;
                beam.spotAngle = 46f;
            }
        }

        void OnEnable()
        {
            mover = GetComponentInParent<ThirdPersonMover>();
            echo = GetComponentInParent<MemoryFlashController>();
            chapter = FindAnyObjectByType<ChapterOneController>();
            if (chapter && chapter.mover != mover) chapter = null;
            // Only the visual child compensates for the controller's skin width.
            if (mover && mover.transform == transform.parent && mover.TryGetComponent(out CharacterController capsule))
                transform.localPosition = visualOrigin - Vector3.up * capsule.skinWidth;
            previousSpeed = mover ? mover.CurrentHorizontalSpeed : 0f;
            sensor = GetComponentInParent<InteractionSensor>();
            if (!sensor) return;
            sensor.InteractedWithPoint += Reach;
            sensor.ReachCancelled += Cancel;
            sensor.Interacted += Complete;
        }

        void OnDisable()
        {
            pickingUp = touching = inspecting = paused = false;
            frontState = 0;
            pitch = turn = leftLift = rightLift = pan = nod = 0f;
            reach = read = radio = listen = inspect = inspectUntil = 0f;
            lastFoot = -1;
            transform.localPosition = visualOrigin;
            if (notebook) notebook.gameObject.SetActive(false);
            if (letter) letter.gameObject.SetActive(false);
            if (torch) torch.enabled = false;
            if (beam) beam.enabled = false;
            if (!sensor) return;
            sensor.InteractedWithPoint -= Reach;
            sensor.ReachCancelled -= Cancel;
            sensor.Interacted -= Complete;
        }

        public void BootContact(int left)
        {
            if (!isActiveAndEnabled || !mover || !mover.IsGrounded || mover.CurrentHorizontalSpeed < .2f ||
                mover.IsInputPaused || pickingUp || Time.deltaTime <= 0f || Time.timeScale <= 0f) return;
            // The two clips fire at .004 and .006 in the same stride. They can
            // straddle a render frame; deduplicate by cycle, not by frame number.
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash != Stride) return;
            if (left == lastFoot && Mathf.Abs(state.normalizedTime - lastPhase) < .5f) return;
            lastFoot = left;
            lastPhase = state.normalizedTime;
            if (!foley) foley = mover.GetComponent<FootstepFoley>();
            if (foley) foley.Contact(left == 1);
        }

        void Update()
        {
            if (!mover || !animator.isActiveAndEnabled) return;
            float dt = Time.deltaTime;
            if (dt <= 0f || Time.timeScale <= 0f)
            {
                if (!paused)
                {
                    for (int i = 0; i < bones.Length; ++i) frozen[i] = bones[i].localRotation;
                    if (torch) frozenProp = torch.transform.parent.localPosition;
                    paused = true;
                }
                return;
            }
            paused = false;
            float speed = mover.CurrentHorizontalSpeed;
            if (!mover.IsGrounded || speed < .2f) lastFoot = -1;
            // After a successful contact the player can leave before the recovery
            // finishes. Do not keep sliding in a crouch until the exit time.
            var current = animator.GetCurrentAnimatorStateInfo(0);
            if (!pickingUp && speed > .24f && !animator.IsInTransition(0) &&
                (current.fullPathHash == Pickup || (frontState != 0 && current.fullPathHash == frontState)))
            {
                frontState = 0;
                animator.CrossFadeInFixedTime(Stride, .15f, 0, 0f);
            }

            float target = pickingUp || speed < .08f ? 0f : speed;
            if (target == 0f && animator.GetFloat(Speed) < .015f) animator.SetFloat(Speed, 0f);
            else animator.SetFloat(Speed, target, .055f, dt);

            float acceleration = (speed - previousSpeed) / dt;
            previousSpeed = speed;
            float k = 1f - Mathf.Exp(-10f * dt);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(acceleration * .38f, -5f, 6f), k);
            turn = Mathf.Lerp(turn, Mathf.Clamp(mover.SignedTurnRate / 240f, -1f, 1f), k);
        }

        void LateUpdate()
        {
            if (!mover || !animator.isActiveAndEnabled) return;
            if (paused)
            {
                for (int i = 0; i < bones.Length; ++i) bones[i].localRotation = frozen[i];
                if (torch) torch.transform.parent.localPosition = frozenProp;
                ShowTorch();
                return;
            }
            if (Time.deltaTime <= 0f) return;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            bool inFront = frontState != 0 &&
                (state.fullPathHash == frontState ||
                 (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).fullPathHash == frontState));
            if (frontState != 0 && !animator.IsInTransition(0) && state.fullPathHash != frontState && !pickingUp)
                frontState = 0;
            if (pickingUp || state.fullPathHash == Pickup || inFront ||
                (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).fullPathHash == Pickup))
            {
                if (frontState != 0 && !animator.IsInTransition(0) && state.fullPathHash == frontState)
                    FitReach(state.normalizedTime * 48f);
                // Pickup animates a ground flashlight, but our pickups are clues.
                // Leave the clip's hands and crouch intact, hide the unrelated mesh.
                inspect = reach = radio = read = listen = pan = nod = 0f;
                leftLift = rightLift = 0f;
                ShowTorch();
                return;
            }
            float phase = Mathf.Repeat(state.normalizedTime, 1f);
            float speed = animator.GetFloat(Speed);
            Plant(leftFoot, phase, speed, ref leftLift);
            Plant(rightFoot, Mathf.Repeat(phase + .5f, 1f), speed, ref rightLift);
            Gestures(phase);
        }

        // Generic two-bone IK. Keep bone lengths, elbow/knee side and the clip's
        // local rotations at weight zero. Never move the controller or the root.
        static void Solve(Transform end, Vector3 target, Vector3 hint, float weight)
        {
            if (weight <= 0f) return;
            Transform joint = end.parent, start = joint.parent;
            Vector3 upper = joint.position - start.position;
            Vector3 delta = target - start.position;
            float a = upper.magnitude, b = Vector3.Distance(joint.position, end.position);
            if (delta.sqrMagnitude < .0001f || a < .02f || b < .02f) return;
            Vector3 axis = delta.normalized;
            Vector3 pole = Vector3.ProjectOnPlane(hint, axis).normalized;
            if (pole.sqrMagnitude < .01f) return;
            float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .005f, a + b - .001f);
            float along = (a * a - b * b + d * d) / (2f * d);
            Vector3 bend = axis * along + pole * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Quaternion oldStart = start.rotation, oldJoint = joint.localRotation;
            start.rotation = Quaternion.FromToRotation(upper, bend) * oldStart;
            joint.rotation = Quaternion.FromToRotation(end.position - joint.position, axis * d - bend) * joint.rotation;
            start.rotation = Quaternion.Slerp(oldStart, start.rotation, weight);
            joint.localRotation = Quaternion.Slerp(oldJoint, joint.localRotation, weight);
        }

        void Plant(Transform foot, float phase, float speed, ref float lift)
        {
            if (!foot || !mover.IsGrounded) { lift = 0f; return; }
            // Both motions lead with the left heel after Jog's half-cycle offset.
            // Fade out earlier in Jog (flight), support both soles at rest.
            float jog = Mathf.InverseLerp(2f, 4.2f, speed);
            float t = Mathf.Repeat(phase + .065f, 1f) - .065f;
            float release = Mathf.Lerp(.53f, .43f, jog);
            float stance = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.065f, .015f, t)) *
                           Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(release - .12f, release, t));
            float weight = Mathf.Lerp(1f, stance, Mathf.Clamp01(speed / 2f));
            if (weight <= 0f) { lift = 0f; return; }

            Vector3 origin = foot.position;
            origin.y = transform.position.y + .26f;
            if (!Physics.Raycast(origin, Vector3.down, out var hit, .52f, Physics.DefaultRaycastLayers,
                                 QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(mover.transform) || hit.normal.y < .74f)
            {
                lift = 0f;
                return;
            }
            float offset = Mathf.Clamp(hit.point.y - transform.position.y, -.075f, .12f);
            lift = Mathf.MoveTowards(lift, offset, Time.deltaTime * 1.15f);
            // Pivot on the inside edge of the supporting boot. Unload the
            // leading foot, opening its toe without creating a walking event.
            float pivot = turn * (1f - Mathf.InverseLerp(.08f, .4f, speed));
            float unload = Mathf.Max(0f, foot == rightFoot ? pivot : -pivot);
            Quaternion rotation = Quaternion.AngleAxis(11f * pivot * unload, Vector3.up) * foot.rotation;
            float height = lift + .038f * unload;
            if (Mathf.Abs(height) > .0005f)
            {
                Vector3 target = foot.position + Vector3.up * height;
                Vector3 knee = foot.parent.position - foot.parent.parent.position;
                Vector3 pole = Vector3.ProjectOnPlane(knee, target - foot.parent.parent.position);
                Solve(foot, target, pole.sqrMagnitude < .0001f ? transform.forward : pole, weight);
            }
            foot.rotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(Vector3.up, hit.normal), weight * .72f) * rotation;
        }

        bool OnRadio()
        {
            if (!chapter) return false;
            if (chapter.IsCalling || (chapter.school && chapter.school.HandOnRadio) || chapter.StageRadio) return true;
            // Tape/replay and the children's memory are not calls to Nora.
            var state = chapter.state;
            return state.campRadioScene is "trail" or "list" or "compass" or "answer" or "glitch" ||
                   state.campRadioScene == "memory" && state.campRadioStep == 6;
        }

        void Gestures(float phase)
        {
            float dt = Time.deltaTime;
            bool reading = chapter && (chapter.IsNoteOpen || chapter.IsNotebookOpen);
            bool free = !reading && !mover.IsInputPaused && !MainMenuSession.IsMenuBlockingGameplay;
            Vector3 point = default;
            bool working = free && chapter && ((chapter.school && chapter.school.TryGetHandContact(out point)) || chapter.StageHand(out point));
            bool looking = free && sensor && sensor.TryGetCurrentTargetWorldPosition(out focus);
            if (!free || mover.CurrentHorizontalSpeed > .45f) inspectUntil = 0f;
            bool examining = free && !working && (inspecting || Time.time < inspectUntil);
            if (working) { focus = point; looking = true; }
            else if (examining || touching) { focus = contact; looking = true; }
            bool reaching = working || (free && touching && !inspecting);
            if (reaching) lastContact = focus;
            reach = Mathf.MoveTowards(reach, reaching ? 1f : 0f, dt * 5f);
            read = Mathf.MoveTowards(read, reading ? 1f : 0f, dt * 3.8f);
            inspect = Mathf.MoveTowards(inspect, examining ? 1f : 0f, dt * 4f);
            radio = Mathf.MoveTowards(radio, free && OnRadio() ? 1f : 0f, dt * 4f);
            listen = Mathf.MoveTowards(listen, free && echo ? echo.EchoBlend : 0f, dt * 5f);

            float moving = mover.NormalizedSpeed;
            float page = Mathf.SmoothStep(0f, 1f, read);
            float call = Mathf.SmoothStep(0f, 1f, radio) * (1f - page);
            float ear = Mathf.SmoothStep(0f, 1f, listen) * (1f - page - call);
            float touch = Mathf.SmoothStep(0f, 1f, reach) * (1f - page);
            float light = Mathf.SmoothStep(0f, 1f, inspect) * (1f - page - touch);
            if (chest)
            {
                chest.Rotate(transform.right, pitch + 6f * page + 5f * light + 4f * touch + 2f * ear, Space.World);
                chest.Rotate(transform.up, 5f * turn - 6f * touch + 5f * call, Space.World);
                chest.Rotate(transform.forward, -4f * turn * moving + 3f * ear, Space.World);
            }
            if (head)
            {
                Vector3 local = transform.InverseTransformDirection(focus - head.position);
                float k = 1f - Mathf.Exp(-9f * dt);
                float sight = looking && local.z > -.1f ? 1f - moving * .6f : 0f;
                float yaw = Mathf.Atan2(local.x, Mathf.Max(.1f, local.z)) * Mathf.Rad2Deg;
                // A short glance and settle, keyed to the four-second Idle loop.
                bool waiting = free && !looking && !reaching && mover.CurrentHorizontalSpeed < .08f &&
                               Mathf.Abs(turn) < .1f && radio + listen < .01f;
                float glance = waiting ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.28f, .35f, phase)) *
                                         Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.51f, .69f, phase)) : 0f;
                pan = Mathf.Lerp(pan, Mathf.Clamp(yaw, -27f, 27f) * sight + 3.2f * glance, k);
                nod = Mathf.Lerp(nod, Mathf.Clamp(-local.normalized.y * 33f, -12f, 22f) * sight - .9f * glance, k);
                head.Rotate(transform.up, pan + turn * 8f - 9f * call + 7f * ear, Space.World);
                head.Rotate(transform.right, nod + 23f * page + 9f * call + 3f * ear, Space.World);
                head.Rotate(transform.forward, 6f * ear + 3f * call, Space.World);
            }

            // Wrist positions in the visual root frame. Local -Z follows the
            // fingers and +Y points to the thumb on both of Ashfall's hands.
            if (reading) bookWidth = chapter.IsNotebookOpen ? .205f : .145f;
            Vector3 book = new Vector3(bookWidth, 1.18f, .38f);
            if (notebook && letter)
            {
                notebook.gameObject.SetActive(reading && chapter.IsNotebookOpen && page > .72f);
                letter.gameObject.SetActive(reading && chapter.IsNoteOpen && page > .72f);
                if (reading && leftHand && rightHand)
                {
                    var item = chapter.IsNoteOpen ? letter : notebook;
                    item.localPosition = new Vector3(0, book.y + .035f, book.z + .068f);
                    item.localRotation = Quaternion.Euler(chapter.IsNoteOpen ? 55f : -35f, 0, 0);
                }
            }
            float left = page + call + ear;
            if (leftHand && left > 0f)
            {
                Vector3 receiver = new Vector3(-.16f, 1.37f, .235f);
                Vector3 listenAt = new Vector3(-.185f, 1.49f, .09f);
                Vector3 position = (new Vector3(-bookWidth, book.y, book.z) * page + receiver * call + listenAt * ear) / left;
                Vector3 fingers = new Vector3(.42f, .38f, 1f) * page + new Vector3(.46f, 1f, -.34f) * call +
                                  new Vector3(.25f, 1f, -.15f) * ear;
                PoseHand(leftHand, position, fingers, left, -1f);
            }
            float right = page + touch + light;
            if (rightHand && right > 0f)
            {
                Vector3 local = transform.InverseTransformPoint(lastContact);
                Vector3 toward = local - new Vector3(.19f, 1.38f, 0f);
                Vector3 grip = new Vector3(.24f, 1.22f, .25f);
                Vector3 position = (book * page + (local - toward.normalized * .07f) * touch + grip * light) / right;
                Vector3 fingers = new Vector3(-.42f, .38f, 1f) * page + toward.normalized * touch + Vector3.down * light;
                PoseHand(rightHand, position, fingers, right, 1f);
            }
            // Relax the upper arms slightly against the coat in Idle, preserving
            // the authored finger curl and the full swing in Walk and Jog.
            float rest = 2.5f * (1f - Mathf.Clamp01(animator.GetFloat(Speed) / 2f));
            if (leftHand) leftHand.parent.parent.Rotate(transform.forward, rest * (1f - left), Space.World);
            if (rightHand) rightHand.parent.parent.Rotate(transform.forward, -rest * (1f - right), Space.World);
            if (light > 0f && rightHand)
            {
                // Aim the wrist rather than swivelling the metal through the palm.
                Vector3 aim = transform.InverseTransformDirection(contact - rightHand.TransformPoint(GripOffset));
                aim.z = Mathf.Max(.16f, aim.z);
                Quaternion lens = transform.rotation * Quaternion.LookRotation(aim, Vector3.up);
                rightHand.rotation = Quaternion.Slerp(rightHand.rotation, lens * Quaternion.Inverse(GripRotation), light);
                // Match the curled fingertips of the existing Pickup grip.
                if (indexTip) indexTip.Rotate(Vector3.up, -36f * light);
                if (middleTip) middleTip.Rotate(Vector3.up, -36f * light);
                if (ringTip) ringTip.Rotate(Vector3.up, -21f * light);
                if (thumb) thumb.Rotate(Vector3.up, -12f * light);
            }
            ShowTorch();
        }

        void PoseHand(Transform hand, Vector3 position, Vector3 fingers, float weight, float side)
        {
            Vector3 hint = transform.TransformDirection(new Vector3(side * .68f, -1f, .25f));
            Quaternion wrist = hand.rotation;
            Solve(hand, transform.TransformPoint(position), hint, weight);
            if (fingers.sqrMagnitude < .0001f) return;
            Quaternion pose = transform.rotation * Quaternion.FromToRotation(Vector3.forward, fingers) *
                              Quaternion.LookRotation(Vector3.back, Vector3.up);
            hand.rotation = Quaternion.Slerp(wrist, pose, weight);
        }

        void ShowTorch()
        {
            if (!torch || !rightHand) return;
            bool visible = inspect > .08f && reach < .35f && read < .35f;
            torch.enabled = beam.enabled = visible;
            if (!visible) return;
            torch.transform.parent.SetPositionAndRotation(rightHand.TransformPoint(GripOffset), rightHand.rotation * GripRotation);
            beam.intensity = 1.45f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.5f, 1f, inspect));
        }

        void Reach(IInteractable target, Transform targetRoot, Vector3 point)
        {
            contact = point;
            inspectUntil = 0f;
            pickingUp = target is EvidencePickupInteractable or SchoolPoint { clue: SchoolClue.FallenToken };
            touching = !pickingUp && target is not DialogueInteractable;
            inspecting = target is LoreInspectable or HomeObservation ||
                target is SchoolPoint school && (!string.IsNullOrEmpty(school.loreId) || school.clue == SchoolClue.Graduates) ||
                target is StoryPoint { examine: true } ||
                target is CampPoint camp && camp.id is "L19" or "L20" or "L21" or "L22" or "L23" or "L24";
            if (!pickingUp) return;
            lastFoot = -1;
            animator.SetFloat(Speed, 0f);
            float height = contact.y - transform.position.y;
            if (height < .65f)
            {
                frontState = 0;
                animator.CrossFadeInFixedTime(Pickup, .15f, 0, 0f);
                return;
            }

            string state = height < .83f ? "Base Layer.Pickup_Front_Low" :
                           height > 1.13f ? "Base Layer.Pickup_Front_High" : "Base Layer.Pickup_Front";
            frontState = Animator.StringToHash(state);
            clipGrip = height < .83f ? new Vector3(.149f, .759f, .544f) :
                       height > 1.13f ? new Vector3(.106f, 1.281f, .582f) : new Vector3(.148f, .902f, .623f);
            gripTarget = contact;
            sensor.WaitForGrip();
            // A microsecond avoids rounding the exact 60 Hz grip tick down to F21.99999.
            animator.CrossFadeInFixedTime(frontState, .11f, 0, .000001f);
        }

        // AnimationEvent on all three one-shots. Ignore outgoing clips after cancellation or retargeting.
        void OnFrontGrip(AnimationEvent key)
        {
            if (pickingUp && sensor && frontState != 0 && key.animatorStateInfo.fullPathHash == frontState &&
                !animator.IsInTransition(0)) sensor.GripReached();
        }

        // Generic rigs have no Humanoid IK pass. Preserve the keyed elbow plane and wrist rotation.
        void FitReach(float frame)
        {
            if (frame <= 4f || frame >= 41f) return;
            if (!upperArm)
            {
                upperArm = transform.Find("root/hips/spine/spine.001/spine.002/shoulder.R/upper_arm.R");
                elbow = upperArm.Find("forearm.R");
                wrist = elbow.Find("hand.R");
            }
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7, 19, frame)) *
                           Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(25, 33, frame));
            Vector3 offset = Vector3.ClampMagnitude(gripTarget - transform.TransformPoint(clipGrip), .26f);
            // The authored table is farther away than the sensor's closest stop. Gather
            // on the near side of the lip and lift before advancing over the surface.
            float gather = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4, 11, frame)) *
                           Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(12, 19, frame));
            float lift = Mathf.Lerp(.065f, .155f, Mathf.InverseLerp(.75f, .96f, clipGrip.y));
            float clearance = lift + Mathf.Max(0, offset.y) * .74f;
            Vector3 arc = (Vector3.up * clearance - transform.forward * .08f) * gather;
            float cushion = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12, 19, frame)) *
                            Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(20, 22, frame));
            arc.y += cushion * .018f;
            if (clipGrip.y < .8f || clipGrip.y > 1.2f) arc.y += .008f * weight;
            else arc.y += .005f * weight;
            if (clipGrip.y > 1.2f)
            {
                // Clear a shelf before lowering the hand; keep the folded elbow outside the coat.
                float withdraw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24, 31, frame)) *
                                 Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(34, 41, frame));
                arc += (-transform.forward * .105f + transform.right * .065f + Vector3.up * .055f) * withdraw;
            }
            Vector3 shoulder = upperArm.position;
            Vector3 reach = wrist.position + offset * weight + arc - shoulder;
            Vector3 axis = reach.normalized;
            Vector3 originalAxis = (wrist.position - shoulder).normalized;
            Vector3 pole = Quaternion.FromToRotation(originalAxis, axis) *
                           Vector3.ProjectOnPlane(elbow.position - shoulder, originalAxis);
            if (pole.sqrMagnitude < .000001f) return;
            float a = Vector3.Distance(elbow.position, shoulder), b = Vector3.Distance(wrist.position, elbow.position);
            float length = Mathf.Clamp(reach.magnitude, Mathf.Abs(a - b) + .001f, a + b - .008f);
            float along = (a * a - b * b + length * length) / (2 * length);
            Vector3 bend = axis * along + pole.normalized * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            Quaternion rotation = wrist.rotation;
            upperArm.rotation = Quaternion.FromToRotation(elbow.position - shoulder, bend) * upperArm.rotation;
            elbow.rotation = Quaternion.FromToRotation(wrist.position - elbow.position, axis * length - bend) * elbow.rotation;
            wrist.rotation = rotation;
        }

        void Cancel()
        {
            touching = inspecting = false;
            inspectUntil = 0f;
            frontState = 0;
            if (!pickingUp) return;
            pickingUp = false;
            animator.CrossFadeInFixedTime(Stride, .18f, 0, 0f);
        }

        void Complete(IInteractable target, Transform targetRoot)
        {
            if (inspecting) inspectUntil = Time.time + 1.65f;
            pickingUp = touching = inspecting = false;
        }
    }
}
