using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    public sealed partial class EchoResonance
    {
        // A loose page from the mobile. It knows the way before Daniel does.
        MemoryForm swallow;
        Light paperLight;
        AudioSource paperSound;
        Material paperStock;
        Vector3 chest, perched, lastFold;
        float flight, falling, tail;
        bool following;

        void BindSwallow()
        {
            var cabinet = chapter.echoCabinet;
            if (!cabinet || !cabinet.echoObject) return;
            chest = cabinet.echoObject.transform.position;
            perched = chest + new Vector3(.3f, 1.63f, -.15f);
        }

        void MakeSwallow()
        {
            var model = Resources.Load<GameObject>("Props/FoldedSwallow");
            var bird = Instantiate(model, transform, false);
            bird.name = "FoldedSwallow";
            paperStock = new Material(Shader.Find("Stilstill/VeilMemory")) { color = new Color(1, .99f, .93f) };
            bird.GetComponentInChildren<MeshRenderer>().sharedMaterial = paperStock;
            swallow = bird.AddComponent<MemoryForm>();
            swallow.fade = swallow.sway = 0;
            swallow.amber = .27f;
            swallow.light = _ => .56f;
            swallow.leave = .85f;
            paperSound = Source("Paper in flight", 1);
            paperSound.rolloffMode = AudioRolloffMode.Linear;
            paperSound.minDistance = 2;
            paperSound.maxDistance = 7;
            paperSound.clip = Resources.Load<AudioClip>("Notebook/Paper");
            paperLight = new GameObject("Lind · late sun").AddComponent<Light>();
            paperLight.transform.SetParent(transform, false);
            paperLight.type = LightType.Point;
            paperLight.color = new Color(1, .77f, .46f);
            paperLight.intensity = 0;
            paperLight.range = 3.9f;
            paperLight.shadows = LightShadows.None;
        }

        void Paper(Vector3 p)
        {
            if (!chapter.echoCabinet || !echo.qUnlocked) return;
            bool room = p.z > chest.z - 4.1f && p.z < chest.z + .7f && p.x > chest.x - 4.5f && p.x < chest.x + 1.9f;
            // Echo of the same fold at the last desk, not a second item to collect.
            bool desk = chapter.school && chapter.school.desk.activeInHierarchy && chapter.state.HasStoryFlag("EchoCabinetOpened") &&
                        (p - chapter.school.desk.transform.position).sqrMagnitude < 12;
            if (!room && !desk && !swallow) return;
            bool on = Active && (room || desk) && !chapter.state.HasStoryFlag("ReturnWalk");
            if (room && !chapter.echoCabinet.isOpened) Focus = chapter.echoCabinet.transform.position;
            if (!swallow && !on) return;
            if (!swallow) MakeSwallow();
            if (!on && !following && tail <= 0 && !paperLight.enabled) return;

            float dt = Time.deltaTime;
            if (on && !following)
            {
                flight = 0;
                tail = 0;
            }
            if (desk && on)
            {
                Vector3 edge = chapter.school.desk.transform.TransformPoint(.34f, .742f, .183f);
                swallow.transform.SetPositionAndRotation(edge, Quaternion.Euler(0, 37, 0));
                swallow.transform.localScale = Vector3.one * .55f;
                swallow.wanted = true;
                swallow.insist = false;
            }
            else if (on)
            {
                var start = chest + new Vector3(-2.67f, 2.03f, -.6f);
                if (radius > Vector3.Distance(origin, start))
                {
                    if (flight == 0)
                    {
                        paperSound.volume = SettingsManager.Current.sfxVolume * .36f;
                        paperSound.pitch = 1.18f;
                        paperSound.Play();
                    }
                    flight += dt;
                }
                float u = Mathf.SmoothStep(0, 1, flight / 1.95f);
                float lift = Mathf.Sin(u * Mathf.PI);
                Vector3 path = Vector3.Lerp(start, perched, u) + new Vector3(0, .28f * lift, -.65f * lift);
                swallow.transform.SetPositionAndRotation(path, Quaternion.Euler(24 * Mathf.Sin(u * 6.28f), 76 + 86 * u, -42 * lift));
                swallow.transform.localScale = Vector3.one * 1.24f;
                paperSound.transform.position = path;
                swallow.wanted = flight > 0;
                swallow.insist = false;
                if (u is > .01f and < .99f) Shed(path, Vector3.one * .074f, 17);
                if (flight >= 1.95f && chapter.state.SetStoryFlag("PaperSwallow")) chapter.Mark(NotebookSpread.Home);
            }
            else
            {
                if (following)
                {
                    lastFold = swallow.transform.position;
                    falling = 0;
                    tail = room && flight > .62f ? 5.6f : 0;
                }
                if (!room) tail = 0;
                swallow.wanted = false;
                tail = Mathf.Max(0, tail - dt);
                swallow.insist = tail > 0;
                if (tail > 0)
                {
                    // The cabinet goes first. Only the paper continues to fall.
                    falling = Mathf.Min(1, falling + dt * .64f);
                    float a = falling * Mathf.PI;
                    Vector3 floor = chest + new Vector3(.57f, .033f, -.66f);
                    Vector3 pos = Vector3.Lerp(lastFold, floor, falling) + new Vector3(.26f * Mathf.Sin(3*a), .09f, -.2f) * Mathf.Sin(a);
                    swallow.transform.SetPositionAndRotation(pos, Quaternion.Euler(24 * Mathf.Sin(2*a), 162 + 145 * falling, 39 * Mathf.Sin(3*a)));
                    if (falling < 1) Shed(pos, Vector3.one * .05f, 11);
                }
            }
            following = on;
            float warm = on && room && flight > 0 ? 1 : 0;
            paperLight.intensity = Mathf.MoveTowards(paperLight.intensity, 1.34f * warm, dt * (on ? 1.5f : .65f));
            paperLight.enabled = paperLight.intensity > .01f;
            paperLight.transform.position = Vector3.Lerp(chest + new Vector3(-2.4f,1.66f,-.5f), chest + new Vector3(.48f,1.42f,-1.2f), Mathf.SmoothStep(0,1,flight/1.95f));
        }
    }
}
