
using MistAndEcho.Core;
using MistAndEcho.Interaction;
using MistAndEcho.Localization;
using MistAndEcho.Narrative;
using MistAndEcho.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using Beat = MistAndEcho.Puzzles.SwingMemorySequence.Beat;

namespace MistAndEcho.Puzzles
{
    // An isolated rehearsal. No SaveSystem, PlayerPrefs writes, scene loads or production singleton.
    public sealed class SwingBench : MonoBehaviour
    {
        public SwingMemorySequence swing;
        public ThirdPersonMover player;
        public DialogueManager dialogue;
        public Camera cameraRig;
        public Light sun;
        public Transform tripod, proxy, other, elbow, seat;
        public BoolEventChannelSO overlay;
        public GameStateManager Session { get; private set; }
        private Vector3 home, cameraHome, seated;
        private Quaternion cameraRotation;
        private bool heldOverlay;
        private string language;
        private float time;
        private Vector3 seatPosition, jarHome, second;
        private Quaternion seatRotation;
        private Renderer[] bodies;
        private bool near;
        private Color summerSun = new Color32(255,219,170,255);
        private Color coldSun = new Color32(206,217,224,255);
        private GUIStyle label;
        private AudioClip testBed;

        // Low-level two-wing cue for the isolated timing rehearsal. No production mixer edit.
        private void CreateCue()
        {
            if (!swing.wasps || swing.wasps.clip) return;
            const int rate=24000;
            var data=new float[rate*4];
            for(int i=0;i<data.Length;i++)
            {
                float a=2*Mathf.PI*i/data.Length;
                float u=656*a+6.6f*Mathf.Sin(3*a)+.63f*Mathf.Sin(13*a);
                float v=778*a+3.1f*Mathf.Sin(5*a)+.24f*Mathf.Sin(11*a);
                data[i]=.009f*(1+.75f*Mathf.Sin(2*a))*(Mathf.Sin(u)+.54f*Mathf.Sin(2*u))+ .005f*Mathf.Sin(v);
            }
            testBed=AudioClip.Create("Orchard - rehearsal",data.Length,1,rate,false);
            testBed.SetData(data,0);swing.wasps.clip=testBed;
        }

        private void OnDestroy()
        {
            if(testBed) Destroy(testBed);
        }

        private void Start()
        {
            CreateCue();
            home = player.transform.position;
            cameraHome = cameraRig.transform.position;
            cameraRotation = cameraRig.transform.rotation;
            seated = proxy.localPosition;
            second = other.localPosition;
            seatPosition = seat.localPosition;
            seatRotation = seat.localRotation;
            jarHome = swing.jarProp.localPosition;
            bodies = player.GetComponentsInChildren<Renderer>(true);
            language = LocalizationService.CurrentLanguage;
            player.SetCameraTransform(cameraRig.transform);
            player.SetUIOverlayChannel(overlay);
            // The bench works even on a checkout whose shared sensor is awaiting repair.
            var sensor = player.GetComponent<InteractionSensor>();
            if (sensor) sensor.enabled = false;
            player.InteractPressed += Use;
            swing.BeatChanged += Stage;
            Restart();
        }

        public void Restart()
        {
            if (dialogue.CurrentSequence || heldOverlay) return;
            Session = new GameStateManager { currentScene = SceneLoader.House };
            swing.Bind(Session, dialogue, overlay);
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(home, Quaternion.identity);
            player.ResetVelocity();
            controller.enabled = true;
            Physics.SyncTransforms();
            Stage(Beat.Idle);
        }

        private void Use()
        {
            if (Vector3.Distance(player.transform.position, swing.transform.position) <= 2.8f &&
                UIOverlayGate.GetLastReleaseFrame(overlay) != Time.frameCount)
                swing.Interact(new PlayerContext(player.gameObject, cameraRig.transform, null, player));
        }

        private void Stage(Beat beat)
        {
            time = 0;
            bool summer = beat != Beat.Idle && beat != Beat.Done;
            var first = beat == Beat.First || beat == Beat.Reaction;
            var together = beat == Beat.After && swing.Timer != null && swing.Timer.Arrived;
            proxy.gameObject.SetActive(summer);
            other.gameObject.SetActive(first || together);
            elbow.gameObject.SetActive(beat == Beat.After && !together);
            proxy.localPosition = seated;
            proxy.localRotation = Quaternion.identity;
            other.localPosition = second;
            other.localRotation = Quaternion.identity;
            proxy.Find("Head").localRotation = Quaternion.Euler(beat == Beat.After && together ? -24 : 0,
                beat == Beat.After && !together ? -48 : -12,0);
            other.Find("Head").localRotation = Quaternion.Euler(together ? -26 : -4,25,0);
            foreach (var tag in new[]{"Wet-1","Wet1"})
                other.Find(tag).gameObject.SetActive(together || (beat == Beat.Reaction && swing.HeldSeat));
            if (beat != Beat.Done)
            {
                sun.color = summer ? summerSun : coldSun;
                sun.intensity = summer ? 1.65f : .91f;
                RenderSettings.fogDensity = summer ? .01f : .048f;
            }
            near = beat == Beat.Jar || beat == Beat.Setup || first || beat == Beat.After;
            foreach (var body in bodies) if (body) body.forceRenderingOff = near;
            cameraRig.transform.SetPositionAndRotation(near ? tripod.position : cameraHome, near ? tripod.rotation : cameraRotation);
            cameraRig.fieldOfView = near ? 32 : 56;
            swing.jarProp.localPosition = beat == Beat.Setup ? swing.liftedJar.localPosition : jarHome;
            swing.jarProp.localRotation = Quaternion.identity;
            seat.localPosition = seatPosition;
            seat.localRotation = seatRotation;
        }

        private static void Join(Transform part, Vector3 from, Vector3 to)
        {
            part.SetPositionAndRotation((from + to) / 2,Quaternion.FromToRotation(Vector3.up,to-from));
            var scale=part.localScale;
            scale.y = Vector3.Distance(from,to);
            part.localScale = scale;
        }

        private static void Reach(Transform who,string side,Vector3 hand)
        {
            float direction = side=="Right" ? 1 : -1;
            var shoulder=who.TransformPoint(new Vector3(direction*.19f,.516f,0));
            var mid=Vector3.Lerp(shoulder,hand,.515f);
            float length=Vector3.Distance(shoulder,hand);
            mid+=new Vector3(direction*.13f,-.167f,.055f)*Mathf.Clamp01(1.7f-length*2);
            Join(who.Find(side+" sleeve"),shoulder,mid);
            Join(who.Find(side+" forearm"),mid,hand);
            who.Find(side+" hand").position=hand;
        }

        private void LateUpdate()
        {
            if (Session == null || heldOverlay) return;
            time += Time.deltaTime;
            Beat beat = swing.Current;
            if(beat==Beat.Idle) return;
            if(beat==Beat.Done)
            {
                float t=Mathf.SmoothStep(0,1,time/.77f);
                sun.color=Color.Lerp(summerSun,coldSun,t);
                sun.intensity=Mathf.Lerp(1.65f,.91f,t);
                RenderSettings.fogDensity=Mathf.Lerp(.01f,.048f,t);
                seat.localPosition=seatPosition;
                seat.localRotation=seatRotation;
                seat.RotateAround(swing.transform.TransformPoint(.559f,2.52f,5.9f),swing.transform.right,
                    8*Mathf.Exp(-time*1.35f)*Mathf.Sin(time*5.1f));
                return;
            }
            if (beat == Beat.Reaction || beat == Beat.After)
            {
                bool falling=beat==Beat.Reaction && !swing.HeldSeat;
                bool together=beat==Beat.After && swing.Timer.Arrived;
                float t = Mathf.SmoothStep(0,1,time/.335f);
                if (falling)
                {
                    proxy.localPosition = seated + t * new Vector3(.039f,-.19f,-.33f);
                    proxy.localRotation=Quaternion.Euler(0,0,t*86);
                    swing.jarProp.localPosition=Vector3.Lerp(jarHome,new Vector3(-.433f,.611f,5.28f),t);
                    seat.localPosition=seatPosition;
                    seat.localRotation=seatRotation;
                    seat.RotateAround(swing.transform.TransformPoint(.559f,2.52f,5.9f),swing.transform.right,
                        11*Mathf.Exp(-time*1.74f)*Mathf.Sin(time*6.7f));
                }
                else if (together || beat==Beat.Reaction)
                {
                    proxy.localPosition=seated+t*Vector3.right*.197f;
                    other.localPosition=second+t*Vector3.left*.191f;
                    proxy.localRotation=Quaternion.Euler(0,0,-12*t);
                    other.localRotation=Quaternion.Euler(0,0,12*t);
                    swing.jarProp.localPosition=Vector3.Lerp(jarHome,new Vector3(-.113f,.641f,5.5f),t);
                    swing.jarProp.localRotation=Quaternion.Euler(0,0,-41*t);
                }
            }
            Reach(proxy,"Right",swing.jarProp.position+new Vector3(.078f,.105f,-.045f));
            Reach(proxy,"Left",proxy.TransformPoint(-.22f,.199f,-.28f));
            if (other.gameObject.activeSelf)
            {
                Reach(other,"Left",other.TransformPoint(-.224f,.197f,-.27f));
                Reach(other,"Right",other.TransformPoint(.277f,.404f,-.16f));
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                return;
            }

            var keys = Keyboard.current;
            if (keys == null || Session == null) return;
            if (keys.lKey.wasPressedThisFrame)
                LocalizationService.SetLanguage(LocalizationService.CurrentLanguage == "ru" ? "en" : "ru", false);
            if (keys.tabKey.wasPressedThisFrame && swing.Current == Beat.Running)
            {
                if (heldOverlay) { UIOverlayGate.Release(overlay, this); heldOverlay = false; }
                else heldOverlay = UIOverlayGate.Acquire(overlay, this);
            }
            if (heldOverlay) return;
            if (keys.rKey.wasPressedThisFrame && !dialogue.CurrentSequence) Restart();
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(12, Screen.height-28, 180, 26), LocalizationService.CurrentLanguage == "en" ? "F4   Main menu" : "F4   Главное меню");
            if (Session == null || dialogue.CurrentSequence) return;
            label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            label.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height / 36f), 12, 24);
            string key = heldOverlay ? "ep24.bench.paused" : swing.Current switch
            {
                Beat.Idle => "ep24.bench.start",
                Beat.First => "ep24.bench.hold",
                Beat.Tripod => "ep24.bench.second",
                Beat.Running => "ep24.bench.run",
                Beat.Done => "ep24.bench.reset",
                _ => null
            };
            if (key == null) return;
            var region = new Rect(0, 0, Screen.width, label.fontSize * 2.7f);
            var previous = GUI.color;
            GUI.color = new Color32(27,31,36,225);
            GUI.DrawTexture(region, Texture2D.whiteTexture);
            GUI.color = new Color32(213,216,220,255);
            GUI.Label(region, LocalizationService.GetText(key, key), label);
            GUI.color = previous;
        }

        private void OnDisable()
        {
            if (player) player.InteractPressed -= Use;
            if (bodies != null) foreach (var body in bodies) if (body) body.forceRenderingOff = false;
            if (swing) swing.BeatChanged -= Stage;
            UIOverlayGate.Release(overlay, this);
            if (!string.IsNullOrEmpty(language)) LocalizationService.SetLanguage(language, false);
        }
    }
}

