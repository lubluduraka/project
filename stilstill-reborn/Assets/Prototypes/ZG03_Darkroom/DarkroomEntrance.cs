using MistAndEcho.Interaction;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using MistAndEcho.UI;
using UnityEngine;

namespace Veil.Darkroom
{
    // Keep the chapter loaded: no checkpoint reload, duplicate story controllers or Build Settings entry.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class DarkroomEntrance : MonoBehaviour, IInteractable
    {
        public CampChapter camp;
        public DarkroomPuzzle interior;
        public Light outdoorSun;
        public bool Inside { get; private set; }
        ChapterOneController Chapter => camp.chapter;
        DarkroomPuzzle room;
        public Transform left, right;
        public BoxCollider barrier;
        SimpleFollowCamera follow;
        MistAndEcho.Core.BoolEventChannelSO localOverlay;
        bool audioPaused, sunEnabled, fogEnabled, entering, leaving, reserved;
        float outdoorDistance, sunPower;
        Vector3 outdoorOffset;
        public bool Crossing { get; private set; }

        public string GetPromptText() => SettingsManager.Current.languageCode == "en"
            ? "Enter the darkroom" : "Войти в проявочную";

        public bool CanInteract() => isActiveAndEnabled && !Inside && !Crossing && !entering && interior && camp &&
            Chapter && Chapter.isActiveAndEnabled && camp.InCamp && !camp.BoardOpen && !camp.Speaking &&
            camp.Acting.Length == 0 && !Chapter.state.noraGlitchPending && !Chapter.IsCalling &&
            !Chapter.dialogueManager.IsDialogueActive && !Chapter.school.Speaking &&
            !MainMenuSession.IsMenuBlockingGameplay && !UIOverlayGate.IsLocked(Chapter.overlay) &&
            Time.timeScale > 0 && transform.parent.InverseTransformPoint(Chapter.mover.transform.position).z < 0;

        public void Interact(PlayerContext context)
        {
            if (CanInteract() && context.Sensor == Chapter.sensor) entering = true;
        }

        // Finish the E contact before changing input ownership. The original controller never leaves the ground.
        void LateUpdate()
        {
            if (Crossing) return;
            if (entering)
            {
                entering = false;
                if (!CanInteract()) return;
                PrepareRoom();
                if (!UIOverlayGate.Acquire(Chapter.overlay, this)) return;
                reserved = true;
                Chapter.echoController.SetEchoActiveOverride(false);
                follow = Chapter.mover.CameraTransform.GetComponent<SimpleFollowCamera>();
                outdoorDistance = follow.distance;
                outdoorOffset = follow.targetOffset;
                audioPaused = AudioListener.pause;
                sunEnabled = outdoorSun.enabled;
                sunPower = outdoorSun.intensity;
                fogEnabled = RenderSettings.fog;
                Chapter.enabled = false;
                room.gameObject.SetActive(true);
                room.Refresh();
                StartCoroutine(Cross(true));
            }
            else if (leaving)
            {
                leaving = false;
                Chapter.echoController.SetEchoActiveOverride(false);
                BindControls(false);
                StartCoroutine(Cross(false));
            }
        }

        void PrepareRoom()
        {
            if (room) return;
            // Install the lining inside the actual 12 x 10 m cabin, with its threshold at local Z=0.
            var mount = new GameObject("Photo club · lining");
            mount.SetActive(false);
            mount.transform.SetParent(transform.parent, false);
            mount.transform.localPosition = new Vector3(0,.015f,3.6f);
            room = Instantiate(interior, mount.transform, false);
            localOverlay = room.echo.overlay;
            room.sensor.gameObject.SetActive(false);
            room.film.gameObject.SetActive(false);
            room.studioDoors.SetActive(false);
            room.sensor = Chapter.sensor;
            room.echo = Chapter.echoController;
            room.film = Chapter.mover.CameraTransform.GetComponent<VeilFilm>();
            var exit = new GameObject("E · Back to camp");
            exit.transform.SetParent(room.transform, false);
            exit.transform.localPosition = new Vector3(0,1.15f,-3.35f);
            var trigger = exit.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(2.15f,1.45f,.24f);
            var point = exit.AddComponent<DarkroomPoint>();
            point.puzzle = room;
            point.station = Station.Exit;
            room.ReturnToCamp = () => leaving = true;
            room.effects.ignoreListenerPause = true;
            room.gameObject.SetActive(false);
            mount.SetActive(true);
        }

        void BindControls(bool indoors)
        {
            // The chapter stays suspended (including F5/F9 and its pause menu); only local inspection locks the player.
            var channel = indoors ? localOverlay : Chapter.overlay;
            Chapter.mover.SetUIOverlayChannel(channel);
            Chapter.sensor.ConfigureChannels(channel, indoors ? null : Chapter.onPromptChanged);
            if (indoors) Chapter.sensor.SetDetectionParameters(1.82f,.24f,61,true);
            else Chapter.sensor.SetDetectionParameters(2.6f,.45f,80,true);
            Chapter.echoController.overlay = channel;
            follow.overlay = channel;
        }

        void Swing(float angle)
        {
            left.localRotation = Quaternion.Euler(0,-angle,0);
            right.localRotation = Quaternion.Euler(0,angle,0);
        }

        System.Collections.IEnumerator Cross(bool inward)
        {
            Crossing = room.Crossing = true;
            var actor = Chapter.mover;
            var frame = transform.parent;
            float sign = inward ? 1 : -1;
            float yaw = follow.yaw, pitch = follow.pitch;
            float distance = follow.distance;
            var offset = follow.targetOffset;
            var indoorOffset = new Vector3(.52f,1.52f,0);
            actor.SetInputPaused(false);
            actor.SetMoveInput(Vector2.zero);
            actor.SetSprintHeld(false);
            if (inward) Chapter.GetComponent<ChapterOneAtmosphere>()?.Tick(true,true,0,false,0);
            room.effects.PlayOneShot(room.wood,.45f);
            if (!inward)
            {
                outdoorSun.enabled = sunEnabled;
                RenderSettings.fog = fogEnabled;
                AudioListener.pause = audioPaused;
            }
            for (float t=0;t<1;t+=Time.deltaTime/.68f)
            {
                float k = Mathf.SmoothStep(0,1,t);
                Swing(sign*94*k);
                follow.yaw = Mathf.LerpAngle(yaw,inward ? 0 : 180,k);
                follow.pitch = Mathf.Lerp(pitch,6,k);
                follow.distance = Mathf.Lerp(distance,1.5f,k);
                follow.targetOffset = Vector3.Lerp(offset,new Vector3(.39f,1.48f,0),k);
                if (!inward) outdoorSun.intensity = sunPower*k;
                yield return null;
            }
            Swing(sign*94);
            barrier.enabled = false;
            var end = frame.TransformPoint(0,0,sign*2.7f);
            // Walk with the chapter's own acceleration, grounding, turn and footfall animation.
            float elapsed=0;
            while (true)
            {
                var here = frame.InverseTransformPoint(actor.transform.position);
                var delta = end-actor.transform.position;
                delta.y=0;
                if (delta.magnitude<.21f) break;
                if (elapsed>5) { Finish(here.z>0); yield break; }
                if (here.z*sign<.42f && Mathf.Abs(here.x)>.32f)
                    delta = frame.TransformDirection(-here.x,0,sign*.59f);
                var dir = Quaternion.Euler(0,-follow.yaw,0)*delta.normalized;
                actor.SetMoveInput(new Vector2(dir.x,dir.z));
                if (inward)
                {
                    outdoorSun.intensity = sunPower * (1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,2.4f,here.z)));
                    follow.pitch = Mathf.Lerp(6,10,Mathf.Clamp01(here.z/2.5f));
                }
                elapsed+=Time.deltaTime;
                yield return null;
            }
            actor.SetMoveInput(Vector2.zero);
            for (float t=0;t<1;t+=Time.deltaTime/.61f)
            {
                float k = Mathf.SmoothStep(0,1,t);
                Swing(sign*94*(1-k));
                follow.distance = Mathf.Lerp(1.5f,inward ? 1.77f : outdoorDistance,k);
                follow.targetOffset = Vector3.Lerp(new Vector3(.39f,1.48f,0),inward ? indoorOffset : outdoorOffset,k);
                yield return null;
            }
            if (inward) room.effects.PlayOneShot(room.click,.35f);
            Finish(inward);
        }

        void Finish(bool indoors)
        {
            Swing(0);
            barrier.enabled = true;
            Chapter.mover.ClearExternalMoveInput();
            Chapter.mover.ClearExternalSprint();
            follow.targetOffset = indoors ? new Vector3(.52f,1.52f,0) : outdoorOffset;
            follow.distance = indoors ? 1.77f : outdoorDistance;
            Inside = indoors;
            Crossing = room.Crossing = false;
            BindControls(indoors);
            AudioListener.pause = indoors || audioPaused;
            RenderSettings.fog = !indoors && fogEnabled;
            outdoorSun.enabled = !indoors && sunEnabled;
            outdoorSun.intensity = sunPower;
            if (indoors) return;
            room.gameObject.SetActive(false);
            Chapter.enabled = true;
            UIOverlayGate.Release(Chapter.overlay,this);
            reserved = false;
        }

        void OnDisable()
        {
            entering = leaving = false;
            if (!reserved) return;
            StopAllCoroutines();
            AudioListener.pause = audioPaused;
            RenderSettings.fog = fogEnabled;
            if (outdoorSun) { outdoorSun.enabled = sunEnabled; outdoorSun.intensity = sunPower; }
            if (!camp || !Chapter) return;
            if (follow && room && Chapter.mover && gameObject.scene.isLoaded)
            {
                // On an interrupted crossing don't leave Daniel imprisoned behind the restored barrier.
                bool stranded = transform.parent.InverseTransformPoint(Chapter.mover.transform.position).z > -.45f;
                room.gameObject.SetActive(false); // close any local pause before restoring chapter bindings
                Finish(false);
                if (stranded) { Swing(94); barrier.enabled = false; }
            }
            else UIOverlayGate.Release(Chapter.overlay,this);
        }
    }
}
