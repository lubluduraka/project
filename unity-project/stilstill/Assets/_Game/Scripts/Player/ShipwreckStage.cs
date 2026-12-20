using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Beat = MistAndEcho.Shore.PrologueShipwreckSequence.Beat;

namespace MistAndEcho.Shore
{
    // Only the viewpoint travels. The player capsule and its respawn trigger stay outside the set.
    public sealed partial class ShipwreckStage : MonoBehaviour
    {
        // Serialized on the wreck prefab: the additive cabin isn't loaded during rescue.
        [SerializeField, HideInInspector] CabinArt art = new();
        [Header("View")]
        public Camera eye;
        public DialogueManager dialogue;
        public TMP_Text prompt;
        public Image fade;

        [Header("Below deck")]
        public GameObject cabin;
        public Transform apple, handle, door, wave;
        public Light beam;
        public GameObject fish;

        [Header("Shingle")]
        public GameObject beach;
        public Transform bug, lamp, fisherman, fist, glove, wash;
        public Light flame;
        public Renderer glow;

        private Image subtitleBackdrop;
        private ShipwreckSound sound;
        private bool oldFog;
        private Color oldColor;
        private float oldDensity;
        private FogMode oldMode;
        private float hit;
        private PrologueLook look;
        private readonly List<Object> owned = new();
        private Material sky, pane, breaker;
        private Mesh oval, block, disc, quad;
        private static readonly Color SeaMist = Color.Lerp(Palette.FogMist, Palette.AccentMemory, .19f);
        private static readonly Color Skylight = Color.Lerp(Palette.HeroSecondary, Palette.AccentMemory, .41f);

        private T Own<T>(T resource) where T : Object
        {
            owned.Add(resource);
            return resource;
        }

        // Borrow primitive meshes from this instance. Set dressing never adds physics bodies.
        private static Transform Part(Transform parent, string label, Mesh mesh, Material material,
            Vector3 position, Vector3 scale, Vector3 angles = default)
        {
            var part = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            var item = part.transform;
            item.SetParent(parent, false);
            item.localPosition = position;
            item.localScale = scale;
            item.localRotation = Quaternion.Euler(angles);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return item;
        }

        private static LineRenderer Stroke(Transform parent, string label, Material material,
            float width, params Vector3[] points)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false);
            line.useWorldSpace = false;
            line.sharedMaterial = material;
            line.widthMultiplier = width;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.generateLightingData = true;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.positionCount = points.Length;
            line.SetPositions(points);
            return line;
        }

        internal void Open()
        {
            oldFog = RenderSettings.fog;
            oldColor = RenderSettings.fogColor;
            oldDensity = RenderSettings.fogDensity;
            oldMode = RenderSettings.fogMode;
            RenderSettings.fog = false;
            gameObject.SetActive(true);
            sound = new ShipwreckSound(gameObject);
            look = new PrologueLook(eye,art);
            oval = bug.Find("Plate").GetComponent<MeshFilter>().sharedMesh;
            block = door.Find("Slat").GetComponent<MeshFilter>().sharedMesh;
            disc = cabin.transform.Find("Porthole/Bezel").GetComponent<MeshFilter>().sharedMesh;
            quad = glow.GetComponent<MeshFilter>().sharedMesh;
            var shader = Resources.Load<Shader>("Shipwreck");
            if (shader && shader.isSupported)
            {
                Material View(int index)
                {
                    var mat = Own(new Material(shader));
                    mat.SetFloat("_View", index);
                    mat.SetColor("_Frost", Skylight);
                    mat.SetColor("_Mist", SeaMist);
                    mat.SetColor("_Storm", Color.Lerp(Palette.ShadowCool, Palette.OvercastSky, .37f));
                    return mat;
                }
                sky = View(0);
                pane = View(1);
                breaker = View(2);
            }
            DressCabin();
            DressShore();
            dialogue.SubtitleUI.SetTypewriterSpeed(0);
            dialogue.SubtitleUI.SetFadeSpeed(0);
            var body = dialogue.SubtitleUI.BodyText.rectTransform;
            subtitleBackdrop = body.parent.GetComponent<Image>();
            look.Caption(subtitleBackdrop);
            var strip = (RectTransform)subtitleBackdrop.transform.parent;
            strip.anchorMin = Vector2.zero;
            strip.anchorMax = new(1, .285f);
            strip.anchoredPosition = strip.sizeDelta = Vector2.zero;
            body.anchorMin = new(.055f, .34f);
            body.anchorMax = new(.945f, .34f);
            body.sizeDelta = new(-24,70);
            var actions = prompt.transform.parent.GetComponent<Image>();
            look.Caption(actions);
            actions.rectTransform.anchorMin = new(0,.82f);
            actions.rectTransform.anchorMax = Vector2.one;
            actions.rectTransform.anchoredPosition = actions.rectTransform.sizeDelta = Vector2.zero;
            actions.rectTransform.localRotation = Quaternion.Euler(0,0,180);
            prompt.rectTransform.localRotation = actions.rectTransform.localRotation;
            prompt.rectTransform.anchorMin = new(.05f,.31f);
            prompt.rectTransform.anchorMax = new(.95f,.31f);
            prompt.rectTransform.sizeDelta = new(-24,43);
        }

        internal void Close()
        {
            sound.Close();
            pose?.Dispose();
            look.Dispose();
            foreach (var resource in owned) if (resource) Destroy(resource);
            owned.Clear();
            RenderSettings.fog = oldFog;
            RenderSettings.fogColor = oldColor;
            RenderSettings.fogDensity = oldDensity;
            RenderSettings.fogMode = oldMode;
            gameObject.SetActive(false);
        }

        internal void Text(string line, string hint)
        {
            // The sequence owns line duration. DialogueManager normally uses unscaled time.
            if (line.Length == 0) dialogue.SkipDialogue();
            else dialogue.ShowTransientSubtitle(line, duration: float.PositiveInfinity);
            prompt.text = hint;
            prompt.transform.parent.gameObject.SetActive(hint.Length != 0);
        }

        internal void PauseSound(bool value) => sound.Pause(value);
        internal void Cue(string key) => sound.Cue(key);
        internal void Knock()
        {
            if (strikes < scars.Length && scars[strikes]) scars[strikes++].gameObject.SetActive(true);
            hit = 1;
            sound.Knock();
        }

        private static float Ease(float t, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        private void Fade(float alpha)
        {
            var color = Color.black;
            color.a = alpha;
            fade.color = color;
        }

        internal void Cabin(float t)
        {
            sound.Cabin(t);
            RollApple(t);
            float turn = Ease(t, 8, 17);
            float up = Ease(t, 16, 21);
            float down = Ease(t, 27, 30.5f);
            float flood = Ease(t, 33.9f, 36.5f);
            float shudder = Mathf.Sin(t * 32) * (1 - Ease(t, 27, 28.8f)) * (t >= 27 ? 1 : 0);
            float breath = Mathf.Sin(1.63f*t);
            float track = Ease(t,0,3.8f) - Ease(t,3.8f,7.5f);
            float drift = Ease(t,20,27);
            float latch = Ease(t,29,33);
            eye.fieldOfView = 42 + turn*6 + up*9 - drift*5 - latch*9 + flood*19;
            eye.transform.localPosition = new Vector3(-.12f + track*.31f + up*drift*.14f + down*.46f,
                .215f + turn*.52f + .007f*breath + latch*.08f,
                -.89f + up*.46f - down*.23f + latch*.36f - flood*.48f);
            float pitch = Mathf.Lerp(Mathf.Lerp(3, -9, turn), -76 - 5*drift, up);
            float yaw = Mathf.Lerp(-9 + track*22, -9, turn) * (1 - up);
            eye.transform.localRotation = Quaternion.Euler(Mathf.Lerp(pitch,-3-5*Ease(t,31.6f,32.96f),down) + shudder*2 + flood*24,
                Mathf.Lerp(yaw, 8 + latch*5 - 4*Ease(t,31,33), down), 1.24f*RollPhase(t) + shudder*1.7f + flood*16);
            // Rise from the bunk and cover the last step before reaching for the lever.
            float reach = Ease(t,28.7f,30.18f)*(1-Ease(t,31.76f,33.05f));
            eye.transform.localPosition = Vector3.Lerp(eye.transform.localPosition,new(.838f,1.176f,.722f),reach);
            eye.transform.localRotation = Quaternion.Slerp(eye.transform.localRotation,Quaternion.Euler(20,12,-2),reach);
            eye.fieldOfView += 13*reach;
            float sweep = Ease(t, 14, 23);
            Vector3 target = Vector3.Lerp(new Vector3(-.15f, 0, -.24f),
                new Vector3(-.49f + .96f * Ease(t,19,26), 1.58f, -.21f), sweep);
            beam.transform.LookAt(transform.TransformPoint(target));
            beam.intensity = Mathf.Lerp(6, 34, sweep) * (1 - Ease(t, 25.8f, 27.4f));
            // The drawing is always there: only the passing beam reveals the pencil marks.
            if (!fish.activeSelf) fish.SetActive(true);
            PressLatch(t);
            OpenHatch(t);
            // Keep the first spray inside the opening, then let the crest spread across the deck.
            wave.gameObject.SetActive(t >= 34.18f && t < 35.45f);
            wave.localScale = new Vector3(.37f + 1.5f * Ease(t, 34.3f, 35.32f), 1, 1);
            wave.localPosition = Vector3.Lerp(new Vector3(.79f, .18f, 2.68f), new Vector3(.3f, .6f, -1.5f), flood);
            LightCabin(t);
            subtitleBackdrop.enabled = t < 35.42f;
            Fade(Mathf.Max(1 - Ease(t, 0, 1.7f), Ease(t, 34.97f, 35.42f)));
        }

        internal void Land()
        {
            subtitleBackdrop.enabled = true;
            cabin.SetActive(false);
            beach.SetActive(true);
            fist.gameObject.SetActive(true);
            fisherman.gameObject.SetActive(true);
            lamp.gameObject.SetActive(true);
            lampContact = Part(beach.transform, "Lantern contact", quad,
                appleShadow.GetComponent<Renderer>().sharedMaterial, default, Vector3.zero, new(90, 0, 0));
            RenderSettings.fog = true;
            RenderSettings.fogColor = eye.backgroundColor = SeaMist;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .088f;
        }

        internal void Shingle(Beat beat, float t, float time, float head, float crawl, float glance,
            bool called, bool answered)
        {
            float stride = Mathf.Sin(crawl * Mathf.PI * 5) * Mathf.Sin(crawl * Mathf.PI);
            float roll = Mathf.Sin(time * 1.6f);
            float stumble = beat == Beat.Lift ? Mathf.Sin(Mathf.PI * Ease(t, 1.1f, 2.8f)) : 0;
            float height = .092f + .38f * head + stumble * .32f + stride * .05f + glance * .11f;
            float z = -.12f + 2.38f * crawl;
            Vector3 pos = new(.53f + stride * .065f, height + .006f * roll, z);
            float pitch = 24 - head * 31 - glance * 9 + stride * 3 - 5 * crawl;
            float yaw = -4 * head - crawl * 4;
            float tilt = -14 * (1 - head) + .85f * roll + stride * 3;
            float crossing = Ease(time, .6f, 3.4f);
            bug.localPosition = new Vector3(.465f + .13f * crossing,
                .011f + .012f * Mathf.Sin(crossing * Mathf.PI), .06f + .023f * crossing);
            wash.localPosition = new Vector3(0, -.06f, 7 + .52f * Mathf.Sin(time * .64f));

            eye.transform.localPosition = pos;
            AnimateRescue(beat, t, time, crawl, called, answered, ref yaw, ref pitch);
            eye.transform.localRotation = Quaternion.Euler(pitch, yaw, tilt);
            Brace(beat,t,pos,stride,crawl);
            sound.Beach(beat, stepPhase, lamp.localPosition.x);
            LightShore(time, head, crawl, beat, t);
            float relax = beat == Beat.Name ? 1 : beat == Beat.Found ? Ease(t, 0, 1.6f) : 0;
            fist.localPosition = new Vector3(.129f + stride*.024f, -.114f + .037f * crawl + .08f * hit - .135f * relax,
                .265f + .45f * hit);
            fist.localRotation = Quaternion.Euler(12 - 38 * hit, -22 + roll*1.6f, -7 + stride*4);
            hit = Mathf.Max(0, hit - Time.deltaTime * 3.5f);
            glow.enabled = lamp.gameObject.activeSelf;
            glow.transform.localRotation = eye.transform.localRotation;
            glow.transform.position = flame.transform.position - eye.transform.forward * .14f;
            Fade(Mathf.Max(1 - Ease(time, 0, 1.4f), beat == Beat.Name ? Ease(t, 8.5f, 12) : 0));
        }
    }
}
