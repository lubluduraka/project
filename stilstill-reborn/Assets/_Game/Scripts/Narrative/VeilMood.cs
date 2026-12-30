using System;
using MistAndEcho.Core;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    [Serializable]
    public struct VeilMood
    {
        public Color fog, sky, equator, ground, sun, clouds, dawn;
        public float density, sunPower, dusk, cover, dry;
        public Vector3 sunAngles;

        public static VeilMood Blend(VeilMood a, VeilMood b, float t)
        {
            t = Mathf.Clamp01(t);
            return new VeilMood
            {
                fog = Color.Lerp(a.fog, b.fog, t), sky = Color.Lerp(a.sky, b.sky, t),
                equator = Color.Lerp(a.equator, b.equator, t), ground = Color.Lerp(a.ground, b.ground, t),
                sun = Color.Lerp(a.sun, b.sun, t), clouds = Color.Lerp(a.clouds, b.clouds, t), dawn = Color.Lerp(a.dawn, b.dawn, t),
                cover = Mathf.Lerp(a.cover, b.cover, t), dry = Mathf.Lerp(a.dry, b.dry, t), density = Mathf.Lerp(a.density, b.density, t),
                sunPower = Mathf.Lerp(a.sunPower, b.sunPower, t), dusk = Mathf.Lerp(a.dusk, b.dusk, t),
                sunAngles = Quaternion.Slerp(Quaternion.Euler(a.sunAngles), Quaternion.Euler(b.sunAngles), t).eulerAngles
            };
        }
        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        // Night over the station: concrete, tube light, black water.
        public static readonly VeilMood Station = new()
        {
            fog = C("#1E282B"), density = .021f, sky = C("#2A3A3E"), equator = C("#242E30"), ground = C("#191E1E"),
            sun = C("#8FA3B4"), sunPower = .10f, dusk = 1, clouds = C("#FFFFFF"), sunAngles = new(38, 205, 0)
        };
        // The rooms keep a little of the tube light in every corner.
        public static readonly VeilMood StationRooms = new()
        {
            fog = C("#1E282B"), density = .012f, sky = C("#5C716C"), equator = C("#4B5A57"), ground = C("#353D39"),
            sun = C("#8FA3B4"), sunPower = .05f, dusk = 1, clouds = C("#FFFFFF"), sunAngles = new(38, 205, 0)
        };
        // Two warm lamps, green dado, rain light in the windows.
        public static readonly VeilMood PostRoom = new()
        {
            fog = C("#37342C"), density = .008f, sky = C("#77705F"), equator = C("#6B6351"), ground = C("#453E33"),
            sun = C("#A9B0B4"), sunPower = .05f, dusk = .75f, clouds = C("#FFFFFF"), sunAngles = new(38, 205, 0)
        };
        public static readonly VeilMood Shore = new()
        {
            fog = C("#425866"), density = .0135f, sky = C("#728794"), equator = C("#626D72"), ground = C("#444950"),
            sun = C("#A3B6CA"), sunPower = .32f, dusk = .74f, clouds = C("#EFF4FF"), dawn = C("#4C3532"), sunAngles = new(20, 302, 0)
        };
        // Light is time. Every anchored span moves the sky one step toward morning.
        public static readonly VeilMood FirstLight = new()
        {
            fog = C("#718393"), density = .0118f, sky = C("#9AAABD"), equator = C("#AB9D92"), ground = C("#686059"),
            sun = C("#F4CAB0"), sunPower = .66f, dusk = .12f, clouds = C("#FFF6ED") * 1.18f, dawn = C("#88503C"), dry = .57f, sunAngles = new(9, 306, 0)
        };
        public static readonly VeilMood Dawn = new()
        {
            fog = C("#A39C93"), density = .0092f, sky = C("#A9B4BF"), equator = C("#C9B79F"), ground = C("#665E52"),
            sun = C("#FFD9B0"), sunPower = .82f, dusk = -.5f, clouds = C("#FFF4EA") * 1.35f, dawn = C("#C97A48"), dry = 1, sunAngles = new(11, 268, 0)
        };
        public static readonly VeilMood Morning = new()
        {
            fog = C("#AFABA3"), density = .0085f, sky = C("#C6CED6"), equator = C("#DACDB9"), ground = C("#7C7363"),
            sun = C("#FFE2BD"), sunPower = 1.2f, dusk = -1.3f, clouds = C("#FFF8F0") * 1.5f, dawn = C("#8A5A3A"), dry = 1, sunAngles = new(17, 248, 0)
        };
        public static readonly VeilMood White = new()
        {
            fog = C("#C9C8C3"), density = .23f, sky = C("#C4C6C6"), equator = C("#C4C2BC"), ground = C("#A7A49C"),
            sun = C("#FFF1DC"), sunPower = .25f, dusk = -1.5f, clouds = C("#FFFFFF") * 1.6f, cover = 1, dry = 1, sunAngles = new(25, 255, 0)
        };
    }

    /// <summary>Owns the light after the lake. Runs after CampChapter so the two never fight over ambient colours.</summary>
    [DefaultExecutionOrder(70)]
    public sealed class VeilMoodDirector : MonoBehaviour
    {
        ChapterOneController chapter;
        Light sun;
        Color sky, equator, ground, sunColor;
        Quaternion sunRotation;
        VeilMood target;
        float weight, shown;
        bool touched, asked;
        VeilMood current;

        internal void Setup(ChapterOneController owner, Light light)
        {
            chapter = owner;
            sun = light;
            sky = RenderSettings.ambientSkyColor;
            equator = RenderSettings.ambientEquatorColor;
            ground = RenderSettings.ambientGroundColor;
            sunColor = sun.color;
            sunRotation = sun.transform.rotation;
        }

        /// <summary>Called every frame by whichever stage owns the air. The last request of the frame wins.</summary>
        public void Ask(VeilMood mood, float amount)
        {
            target = mood;
            weight = Mathf.Clamp01(amount);
            asked = true;
        }

        void LateUpdate()
        {
            // An overlay suspends stage ticks, not the current time of day.
            if (!chapter || chapter.IsNotebookOpen || MistAndEcho.UI.MainMenuSession.IsMenuBlockingGameplay ||
                UIOverlayGate.IsLocked(chapter.overlay) || (!asked && UIOverlayGate.GetLastReleaseFrame(chapter.overlay) == Time.frameCount))
            {
                asked = false;
                if (chapter && touched && shown > 0)
                    RenderSettings.ambientSkyColor = Color.Lerp(chapter.camp && chapter.camp.Lit ? RenderSettings.ambientSkyColor : sky, current.sky, shown);
                return;
            }
            if (!asked) weight = 0;
            asked = false;
            shown = weight;
            current = target;
            if (shown <= 0)
            {
                if (!touched) return;
                touched = false;
                chapter.SetMood(current, 0);
                RenderSettings.ambientSkyColor = sky;
                RenderSettings.ambientEquatorColor = equator;
                RenderSettings.ambientGroundColor = ground;
                sun.color = sunColor;
                sun.transform.rotation = sunRotation;
                return;
            }
            touched = true;
            chapter.SetMood(current, shown);
            RenderSettings.ambientSkyColor = Color.Lerp(chapter.camp && chapter.camp.Lit ? RenderSettings.ambientSkyColor : sky, current.sky, shown);
            RenderSettings.ambientEquatorColor = Color.Lerp(equator, current.equator, shown);
            RenderSettings.ambientGroundColor = Color.Lerp(ground, current.ground, shown);
            sun.color = Color.Lerp(sunColor, current.sun, shown);
            sun.transform.rotation = Quaternion.Slerp(sunRotation, Quaternion.Euler(current.sunAngles), shown);
        }
    }
}
