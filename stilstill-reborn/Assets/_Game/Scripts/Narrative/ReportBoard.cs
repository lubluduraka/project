using System.Collections.Generic;
using MistAndEcho.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Two sheets for one night. The rough one is handwritten, the final one is typed.
    /// The pencil circles the lines that never made it across. Nothing tells the player how many are right.
    /// </summary>
    public sealed class ReportBoard : MonoBehaviour
    {
        public Texture2D rough, final;
        static readonly int[] Lost = { 8, 13, 16 };
        const float FirstRow = 196f / 1064f, RowHeight = 42f / 1064f;

        public bool Open { get; private set; }
        public bool Solved { get; private set; }
        readonly HashSet<int> marks = new();
        readonly Dictionary<int, float> drawn = new();
        int row { get => chapter.state.reportRow; set => chapter.state.reportRow = value; }
        float age, solvedFor, held;
        CursorLockMode cursor;
        bool cursorVisible;
        ChapterOneController chapter;
        AudioSource sound;
        AudioClip pencil, paper;
        Texture2D ring, shade;
        Font hand;
        string remark;
        float remarkFor;

        static bool En => SettingsManager.Current.languageCode == "en";

        public void Show(ChapterOneController owner)
        {
            chapter = owner;
            if (Open || !UIOverlayGate.Acquire(chapter.overlay, this)) return;
            Prepare();
            Open = true;
            age = held = solvedFor = 0;
            row = Mathf.Clamp(row, 0, 19);
            drawn.Clear();
            marks.Clear();
            for (int i = 0; i < 20 && marks.Count < 3; i++)
                if ((chapter.state.reportMarks & (1 << i)) != 0) marks.Add(i);
            if (marks.SetEquals(Lost)) solvedFor = .01f;
            cursor = Cursor.lockState;
            cursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            sound.PlayOneShot(paper, .7f * SettingsManager.Current.sfxVolume);
        }

        void Prepare()
        {
            if (sound) return;
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            VeilAudio.Route(sound, "SFX");
            pencil = Resources.Load<AudioClip>("Stage/Writing");
            paper = Resources.Load<AudioClip>("Notebook/Paper");
            hand = Resources.Load<Font>("Notebook/badscript");
            shade = new Texture2D(1, 1);
            shade.SetPixel(0, 0, Color.white);
            shade.Apply();
            // One uneven pencil loop that does not quite close.
            const int w = 512, h = 72;
            ring = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var ink = new float[w * h];
            for (int i = 0; i < 2600; i++)
            {
                float t = i / 2600f * 6.75f - 2.7f;
                float r = 1 + .05f * Mathf.Sin(t * 2.3f) - .035f * t * .3f;
                float x = w * .5f + Mathf.Cos(t) * w * .475f * r, y = h * .5f + Mathf.Sin(t) * h * .40f * r;
                float force = .55f + .45f * Mathf.PerlinNoise(i * .012f, 3.1f);
                for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                {
                    int px = (int)x + dx, py = (int)y + dy;
                    if (px < 0 || py < 0 || px >= w || py >= h) continue;
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(px, py));
                    ink[py * w + px] = Mathf.Max(ink[py * w + px], force * Mathf.Clamp01(1.7f - d) * (.7f + .3f * Mathf.PerlinNoise(px * .9f, py * .9f)));
                }
            }
            var pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(.62f, .16f, .13f, ink[i]);
            ring.SetPixels(pixels);
            ring.Apply();
        }

        void Close()
        {
            Open = false;
            UIOverlayGate.Release(chapter.overlay, this);
            Cursor.lockState = cursor;
            Cursor.visible = cursorVisible;
        }
        void OnDisable() { if (Open) Close(); }

        void Update()
        {
            if (!Open || MainMenuSession.IsMenuBlockingGameplay) return;
            age += Time.unscaledDeltaTime;
            remarkFor -= Time.unscaledDeltaTime;
            foreach (int key in new List<int>(drawn.Keys)) drawn[key] = Mathf.Min(1, drawn[key] + Time.unscaledDeltaTime * 2.1f);
            if (solvedFor > 0)
            {
                solvedFor += Time.unscaledDeltaTime;
                if (solvedFor > 2.6f) { Solved = true; Close(); }
                return;
            }
            var keys = Keyboard.current;
            if (keys == null || age < .25f) return;
            if (keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame) { Close(); return; }
            bool up = keys.wKey.isPressed || keys.upArrowKey.isPressed, down = keys.sKey.isPressed || keys.downArrowKey.isPressed;
            if (up || down)
            {
                if (held <= 0) { row = (row + (up ? 19 : 1)) % 20; held = held < 0 ? .10f : .34f; }
                held -= Time.unscaledDeltaTime;
                if (held <= 0) held = -.0001f;
            }
            else held = 0;
            if (chapter.mover.InteractDown || keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) Toggle(row);
        }

        void Toggle(int index)
        {
            if (!marks.Remove(index))
            {
                if (marks.Count >= 3) { Remark("Три круга уже есть. Какой-то лишний.", "Three circles already. One of them is wrong."); return; }
                marks.Add(index);
                drawn[index] = 0;
                sound.PlayOneShot(pencil, .8f * SettingsManager.Current.sfxVolume);
            }
            else sound.PlayOneShot(paper, .35f * SettingsManager.Current.sfxVolume);
            chapter.state.reportMarks = 0;
            foreach (int mark in marks) chapter.state.reportMarks |= 1 << mark;
            if (marks.Count < 3) return;
            foreach (int mark in marks)
                if (System.Array.IndexOf(Lost, mark) < 0)
                {
                    Remark("Нет. Кого-то из них переписали.", "No. One of these was copied over.");
                    return;
                }
            solvedFor = .01f;
        }

        void Remark(string ru, string en) { remark = En ? en : ru; remarkFor = 3.4f; }

        void OnGUI()
        {
            if (!Open || MainMenuSession.IsMenuBlockingGameplay) return;
            var old = GUI.matrix;
            GUI.depth = -110;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.color = new Color(.035f, .038f, .036f, .90f * Mathf.Clamp01(age * 3));
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), shade);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) * .5f, (Screen.height - 720 * scale) * .5f), Quaternion.identity, Vector3.one * scale);
            float slide = 1 - Mathf.Pow(1 - Mathf.Clamp01(age * 1.7f), 3);
            var left = new Rect(152, 26 + (1 - slide) * 60, 457, 640);
            var right = new Rect(664, 34 + (1 - slide) * 90, 457, 640);
            Sheet(left, rough, -.5f, slide);
            Sheet(right, final, .7f, slide);
            GUI.matrix = GUI.matrix * Around(left.center, -.5f);
            float h = left.height * RowHeight, x = left.x + left.width * .062f, w = left.width * .876f;
            var rect = new Rect(x, left.y + left.height * FirstRow + row * h, w, h);
            if (solvedFor <= 0)
            {
                GUI.color = new Color(.95f, .72f, .34f, .20f + .05f * Mathf.Sin(Time.unscaledTime * 3));
                GUI.DrawTexture(rect, shade);
                var mouse = Event.current;
                for (int i = 0; i < 20; i++)
                {
                    var line = new Rect(x, left.y + left.height * FirstRow + i * h, w, h);
                    if (!line.Contains(mouse.mousePosition)) continue;
                    if (mouse.type == EventType.MouseMove || mouse.type == EventType.Repaint && Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > .1f) row = i;
                    if (mouse.type == EventType.MouseDown && age > .3f) { row = i; Toggle(i); mouse.Use(); }
                }
            }
            foreach (int mark in marks)
            {
                float t = drawn.TryGetValue(mark, out float value) ? value : 1;
                var circle = new Rect(x - 5, left.y + left.height * FirstRow + mark * h - 3, w + 10, h + 6);
                GUI.color = new Color(1, 1, 1, .95f);
                GUI.DrawTextureWithTexCoords(new Rect(circle.x, circle.y, circle.width * t, circle.height), ring, new Rect(0, 0, t, 1));
            }
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) * .5f, (Screen.height - 720 * scale) * .5f), Quaternion.identity, Vector3.one * scale);
            var style = new GUIStyle { font = hand, fontSize = 23, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(.89f, .84f, .72f) } };
            string words = solvedFor > 0 ? En ? "Nine. Fourteen. Seventeen. Nobody crossed them out." : "Девятый. Четырнадцатый. Семнадцатый. Их не вычёркивали." :
                remarkFor > 0 ? remark : En ? "Circle who is missing from the final sheet" : "Обвести тех, кого нет в чистовике";
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(age * 2));
            GUI.Label(new Rect(0, 672, 1280, 30), words, style);
            if (solvedFor <= 0)
            {
                style.fontSize = 15;
                style.normal.textColor = new Color(.62f, .60f, .54f);
                GUI.Label(new Rect(0, 698, 1280, 20), En ? "[W / S]  line      [E]  circle      [Esc]  put down" : "[W / S]  строка      [E]  обвести      [Esc]  отложить", style);
            }
            GUI.color = Color.white;
            GUI.matrix = old;
        }

        static Matrix4x4 Around(Vector2 center, float angle) =>
            Matrix4x4.Translate(center) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle)) * Matrix4x4.Translate(-center);

        void Sheet(Rect rect, Texture2D sheet, float angle, float alpha)
        {
            var old = GUI.matrix;
            GUI.matrix = old * Around(rect.center, angle);
            GUI.color = new Color(0, 0, 0, .38f * alpha);
            GUI.DrawTexture(new Rect(rect.x + 7, rect.y + 9, rect.width, rect.height), shade);
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTexture(rect, sheet);
            GUI.matrix = old;
        }
    }
}
