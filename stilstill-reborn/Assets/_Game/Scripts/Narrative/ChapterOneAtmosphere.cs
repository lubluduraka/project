using System.Collections.Generic;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Atmospheric runtime layer for Chapter 1: drizzle, drifting leaves, mist wisps,
    /// bus exhaust, warm indoor dust motes, Echo ash motes, nursery dust burst,
    /// subtle breathing lamps, and wind/clock prop motion. Skipped in batchmode.
    /// </summary>
    public sealed class ChapterOneAtmosphere : MonoBehaviour
    {
        private ParticleSystem rainPS, leavesPS, lakeMistPS, streamMistPS, busExhaustPS, houseDustPS, echoMotesPS, burstPS;
        private Material streakMat, softMat, leafMat;
        private Texture2D streakTex, softTex, leafTex;

        private struct LampState { public Light light; public float baseInt; public float seed; public bool outdoor; }
        private readonly List<LampState> lamps = new();

        private Transform player;
        private Transform bus;
        private Transform swingPivot;
        private Transform clockHand;
        private Transform shutter;
        private Quaternion shutterBase;
        private float clockAngle;
        private float simTime;

        public void Setup(Transform playerTransform, Transform busTransform, Transform cabinetTransform, Transform swingSeat)
        {
            if (Application.isBatchMode) { enabled = false; return; }
            player = playerTransform;
            bus = busTransform;

            streakTex = MakeStreakTexture();
            softTex = MakeRadialTexture();
            leafTex = MakeLeafTexture();
            streakMat = MakeParticleMat(streakTex);
            softMat = MakeParticleMat(softTex);
            leafMat = MakeParticleMat(leafTex);

            rainPS = CreateRain();
            leavesPS = CreateLeaves();
            lakeMistPS = CreateMist("LakeMist", new Vector3(21f, 0.35f, -79f), new Vector3(26f, 0.6f, 16f), 4.8f, 1.3f);
            streamMistPS = CreateMist("StreamMist", new Vector3(28f, 0.45f, 29f), new Vector3(6f, 0.5f, 18f), 3.4f, 1.1f);
            houseDustPS = CreateHouseDust();
            echoMotesPS = CreateEchoMotes(cabinetTransform ? cabinetTransform.position : new Vector3(4.5f, 1f, 53.5f));
            burstPS = CreateNurseryBurst();
            if (bus) busExhaustPS = CreateBusExhaust(bus);

            CacheLights();
            SetupSwing(swingSeat);

            var handGo = GameObject.Find("WallClockHand");
            if (handGo) clockHand = handGo.transform;

            var shutterGo = GameObject.Find("SwayShutter");
            if (shutterGo)
            {
                shutter = shutterGo.transform;
                shutterBase = shutter.localRotation;
            }
        }

        private void OnDestroy()
        {
            if (streakMat) Destroy(streakMat);
            if (softMat) Destroy(softMat);
            if (leafMat) Destroy(leafMat);
            if (streakTex) Destroy(streakTex);
            if (softTex) Destroy(softTex);
            if (leafTex) Destroy(leafTex);
        }

        public void Tick(bool indoors, bool underShelter, float echoBlend, bool busMoving, float sfxLevel)
        {
            if (Application.isBatchMode) return;
            float dt = Time.deltaTime;
            simTime += dt;

            if (player)
            {
                if (rainPS)
                {
                    rainPS.transform.position = player.position + Vector3.up * 10.5f;
                    var em = rainPS.emission;
                    em.enabled = !indoors && !underShelter;
                }
                if (leavesPS)
                {
                    leavesPS.transform.position = player.position + Vector3.up * 6.5f;
                    var em = leavesPS.emission;
                    em.enabled = !indoors;
                }
                if (echoMotesPS)
                {
                    echoMotesPS.transform.position = player.position + Vector3.up * 1.4f;
                    var em = echoMotesPS.emission;
                    em.enabled = echoBlend > 0.05f;
                    em.rateOverTime = 16f * echoBlend;
                }
            }
            if (busExhaustPS)
            {
                var em = busExhaustPS.emission;
                em.enabled = bus && bus.gameObject.activeSelf && busMoving;
            }

            // Living lights: gentle Perlin breath + subtle outdoor filament dip
            for (int i = 0; i < lamps.Count; i++)
            {
                var ls = lamps[i];
                if (!ls.light) continue;
                float n = Mathf.PerlinNoise(simTime * (ls.outdoor ? 1.8f : 0.7f), ls.seed) - 0.5f;
                float dip = 1f;
                if (ls.outdoor && Mathf.PerlinNoise(simTime * 0.45f, ls.seed + 13.7f) > 0.86f)
                    dip = 0.88f;
                ls.light.intensity = ls.baseInt * (1f + n * (ls.outdoor ? 0.12f : 0.06f)) * dip;
            }

            // Gentle wind sway on garden swing
            if (swingPivot)
            {
                float angle = Mathf.Sin(simTime * 1.05f) * 5.8f + Mathf.Sin(simTime * 0.43f) * 2.1f;
                swingPivot.localRotation = Quaternion.Euler(angle, 0f, 0f);
            }

            // Wall clock ticks steadily and pauses while holding Q
            if (clockHand && echoBlend < 0.35f)
            {
                clockAngle -= dt * 6f;
                clockHand.localRotation = Quaternion.Euler(0f, 0f, clockAngle);
            }

            // Faint wind creak on an open village shutter
            if (shutter)
            {
                float sway = Mathf.Sin(simTime * 0.65f) * 5.5f + Mathf.Sin(simTime * 1.45f) * 2.2f;
                shutter.localRotation = shutterBase * Quaternion.Euler(0f, sway, 0f);
            }
        }

        public void BurstNurseryDust(Vector3 worldPos)
        {
            if (Application.isBatchMode || !burstPS) return;
            burstPS.transform.position = worldPos;
            burstPS.Emit(14);
        }

        private void CacheLights()
        {
            string[] outdoorNames = { "Stop_Lamp", "Porch_Lamp" };
            string[] indoorNames = { "KitchenLamp", "Living_Lamp", "Nursery_Lamp" };
            float seed = 1.7f;
            foreach (var n in outdoorNames)
            {
                var go = GameObject.Find(n);
                var l = go ? go.GetComponent<Light>() : null;
                if (l) lamps.Add(new LampState { light = l, baseInt = l.intensity, seed = seed, outdoor = true });
                seed += 7.3f;
            }
            foreach (var n in indoorNames)
            {
                var go = GameObject.Find(n);
                var l = go ? go.GetComponent<Light>() : null;
                if (l) lamps.Add(new LampState { light = l, baseInt = l.intensity, seed = seed, outdoor = false });
                seed += 5.1f;
            }
        }

        private void SetupSwing(Transform swingSeat)
        {
            if (!swingSeat || !swingSeat.parent) return;
            var parent = swingSeat.parent;
            var pivot = new GameObject("SwingPivot").transform;
            pivot.SetParent(parent, false);
            // Top bar sits directly above the seat (~1.9m higher)
            pivot.position = new Vector3(swingSeat.position.x, swingSeat.position.y + 1.9f, swingSeat.position.z);
            swingSeat.SetParent(pivot, true);
            swingPivot = pivot;
        }

        private ParticleSystem NewPS(string name, Material mat, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ? parent : transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var main = ps.main;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            return ps;
        }

        private ParticleSystem CreateRain()
        {
            var ps = NewPS("AutumnDrizzle", streakMat);
            var main = ps.main;
            main.startLifetime = 1.05f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(10.5f, 13.5f);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.012f, 0.017f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.115f, 0.165f);
            main.startSizeZ = 0.01f;
            main.startRotation = -6f * Mathf.Deg2Rad;
            main.startColor = new Color(0.82f, 0.86f, 0.90f, 0.76f);
            main.maxParticles = 1280;
            main.gravityModifier = 0f;
            ps.transform.rotation = Quaternion.Euler(90f, 0f, 6f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18f, 18f, 0.8f);
            var em = ps.emission;
            em.rateOverTime = 1080f;
            var ren = ps.GetComponent<ParticleSystemRenderer>();
            ren.renderMode = ParticleSystemRenderMode.Billboard;
            ren.maxParticleSize = 0.025f;
            ps.Play();
            return ps;
        }

        private ParticleSystem CreateLeaves()
        {
            var ps = NewPS("FallingLeaves", leafMat);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.5f, 9.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.54f, 0.43f, 0.28f, 0.78f),
                new Color(0.42f, 0.32f, 0.22f, 0.75f));
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 32;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16f, 0.5f, 16f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.95f, -0.55f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.35f);
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.separateAxes = true;
            rot.x = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            rot.y = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            rot.z = new ParticleSystem.MinMaxCurve(-1.1f, 1.1f);
            var em = ps.emission;
            em.rateOverTime = 2.6f;
            ps.Play();
            return ps;
        }

        private ParticleSystem CreateMist(string name, Vector3 pos, Vector3 scale, float size, float rate)
        {
            var ps = NewPS(name, softMat);
            ps.transform.position = pos;
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 13f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.75f, size * 1.25f);
            main.startColor = new Color(0.58f, 0.58f, 0.60f, 0.10f);
            main.maxParticles = 24;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = scale;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
            vel.y = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.12f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var em = ps.emission;
            em.rateOverTime = rate;
            ps.Play();
            return ps;
        }

        private ParticleSystem CreateHouseDust()
        {
            var ps = NewPS("HouseDust", softMat);
            ps.transform.position = new Vector3(6f, 1.85f, 49.5f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.028f, 0.052f);
            main.startColor = new Color(0.89f, 0.81f, 0.64f, 0.24f);
            main.maxParticles = 50;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(11f, 2.3f, 8.5f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var em = ps.emission;
            em.rateOverTime = 7f;
            ps.Play();
            return ps;
        }

        private ParticleSystem CreateEchoMotes(Vector3 fallbackPos)
        {
            var ps = NewPS("EchoMotes", softMat);
            ps.transform.position = fallbackPos;
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
            main.startColor = new Color(0.59f, 0.61f, 0.55f, 0.30f);
            main.maxParticles = 48;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(5.5f, 2.4f, 5.5f);
            var em = ps.emission;
            em.enabled = false;
            em.rateOverTime = 16f;
            ps.Play();
            return ps;
        }

        private ParticleSystem CreateNurseryBurst()
        {
            var ps = NewPS("NurseryDustBurst", softMat);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.85f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.startColor = new Color(0.76f, 0.74f, 0.68f, 0.34f);
            main.maxParticles = 24;
            main.gravityModifier = 0.06f;
            var em = ps.emission;
            em.rateOverTime = 0f;
            return ps;
        }

        private ParticleSystem CreateBusExhaust(Transform busTransform)
        {
            var ps = NewPS("BusExhaust", softMat, busTransform);
            ps.transform.localPosition = new Vector3(0.65f, 0.42f, -3.72f);
            ps.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
            main.startColor = new Color(0.55f, 0.56f, 0.56f, 0.16f);
            main.maxParticles = 32;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.2f));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var em = ps.emission;
            em.rateOverTime = 14f;
            ps.Play();
            return ps;
        }

        private static Material MakeParticleMat(Texture2D tex)
        {
            var shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (!shader) shader = Shader.Find("Particles/Standard Unlit");
            if (!shader) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader) { mainTexture = tex };
            return mat;
        }

        private static Texture2D MakeRadialTexture()
        {
            const int s = 32;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c);
                float a = (1f - d) * (1f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeStreakTexture()
        {
            const int w = 8, h = 32;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = 1f - Mathf.Abs((x - (w - 1) * 0.5f) / ((w - 1) * 0.5f));
                float dy = Mathf.Sin((y / (float)(h - 1)) * Mathf.PI);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(dx * dy)));
            }
            t.Apply();
            return t;
        }

        private static Texture2D MakeLeafTexture()
        {
            const int s = 16;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float nx = (x - c) / c;
                float ny = (y - c) / c;
                float d = nx * nx * 1.9f + ny * ny;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, d <= 0.85f ? 1f : 0f));
            }
            t.Apply();
            return t;
        }
    }
}
