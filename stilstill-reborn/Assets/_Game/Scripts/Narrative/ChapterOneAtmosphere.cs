using System.Collections.Generic;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// Atmospheric runtime layer for Chapter 1: drizzle, drifting leaves, mist wisps,
    /// bus exhaust, warm indoor dust motes, Echo ash motes, nursery dust burst,
    /// subtle breathing lamps, and wind/clock prop motion. Requires a graphics device.
    /// </summary>
    public sealed class ChapterOneAtmosphere : MonoBehaviour
    {
        /// <summary>One is a morning without rain.</summary>
        internal float dry;
        private ParticleSystem rainPS, leavesPS, lakeMistPS, streamMistPS, busExhaustPS, houseDustPS, echoMotesPS, burstPS;
        private Material streakMat, softMat, leafMat;
        private Texture2D streakTex, softTex, leafTex;

        private struct LampState { public Light light; public float baseInt; public float seed; public bool outdoor; }
        private readonly List<LampState> lamps = new();

        private Transform player;
        private Transform bus;
        private Transform swingPivot, lostSeat;
        private EchoTrace garden;
        private MemoryForm lostSwing;
        private float push, swingTime;
        private Transform clockHand;
        private Transform shutter;
        private Quaternion shutterBase;
        private float clockAngle;
        private float simTime, airClock, listening, rainWeight, dripTimer;
        private ParticleSystem runoff, chalkDust;
        private ParticleSystemRenderer streaks;
        private Mesh wires;
        private Material wireFinish, timber;
        private static readonly int Weather = Shader.PropertyToID("_VeilWeather");
        internal float Stillness => listening;
        internal float Rain => rainWeight;
        internal bool UnderRoof { get; private set; }

        public void Setup(Transform playerTransform, Transform busTransform, Transform cabinetTransform, Transform swingSeat)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) { enabled = false; return; }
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
            rainWeight = 1;
            BindWind();
            runoff = NewPS("Gutter drops", streakMat, null);
            var shape = runoff.shape;
            shape.enabled = false;
            var drops = runoff.main;
            drops.maxParticles = 24;
            drops.gravityModifier = 1;
            drops.startSpeed = 0;
            drops.startLifetime = .7f;
            drops.startSize = .015f;
            drops.startColor = new Color(.86f,.91f,1,.76f);
            var trails = runoff.GetComponent<ParticleSystemRenderer>();
            trails.renderMode = ParticleSystemRenderMode.Stretch;
            trails.velocityScale = .018f;
            var emission = runoff.emission;
            emission.enabled = false;
            runoff.Play();
            if (GetComponent<ChapterOneController>().school)
            {
                chalkDust = CreateHouseDust();
                chalkDust.name = "Chalk in the window light";
                chalkDust.transform.position = new Vector3(60.8f, 6.12f, 49.5f);
                var beam = chalkDust.shape;
                beam.scale = new Vector3(6.6f, 2.4f, 8);
                var dust = chalkDust.main;
                dust.maxParticles = 76;
                dust.startSize = new ParticleSystem.MinMaxCurve(.014f,.039f);
                dust.startColor = new Color(1,.9f,.61f,.65f);
            }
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

        void BindWind()
        {
            // One shared instanced variant for the whole forest. Never bend a house that
            // happens to use the same bark texture, or edit the developer's material.
            foreach (var view in FindObjectsByType<MeshRenderer>())
            {
                string key = view.name;
                if (key == "PowerLines_Veil_Crow" && view.TryGetComponent<MeshFilter>(out var filter) &&
                    filter.sharedMesh && filter.sharedMesh.isReadable && filter.sharedMesh.vertexCount % 60 == 0)
                {
                    // AddSaggingCable emits four vertices per ring, fourteen spans per line.
                    wires = Instantiate(filter.sharedMesh);
                    var colour = wires.colors32;
                    if (colour.Length != wires.vertexCount) { Destroy(wires); continue; }
                    for (int i = 0; i < colour.Length; i++)
                        colour[i].a = (byte)(255 * Mathf.Sin(Mathf.PI * (i / 4 % 15) / 14));
                    wires.colors32 = colour;
                    filter.sharedMesh = wires;
                    wireFinish = new Material(view.sharedMaterial);
                    wireFinish.SetFloat("_WindClass",2);
                    view.sharedMaterial = wireFinish;
                }
                else if (key.StartsWith("Trunk_", System.StringComparison.Ordinal) || key == "BareBranches_Veil_Bark")
                {
                    if (!view.sharedMaterial || view.sharedMaterial.name != "Veil_Bark") continue;
                    if (!timber)
                    {
                        timber = new Material(view.sharedMaterial) { enableInstancing = true };
                        timber.SetFloat("_WindClass",1);
                    }
                    view.sharedMaterial = timber;
                }
            }
        }

        private void OnDestroy()
        {
            Shader.SetGlobalVector(Weather, Vector4.zero);
            if (wires) Destroy(wires);
            if (wireFinish) Destroy(wireFinish);
            if (timber) Destroy(timber);
            if (streakMat) Destroy(streakMat);
            if (softMat) Destroy(softMat);
            if (leafMat) Destroy(leafMat);
            if (streakTex) Destroy(streakTex);
            if (softTex) Destroy(softTex);
            if (leafTex) Destroy(leafTex);
        }

        public void Tick(bool indoors, bool underShelter, float echoBlend, bool busMoving, float sfxLevel)
        {
            if (!enabled) return;
            float dt = Time.deltaTime;
            simTime += dt;
            UnderRoof = underShelter;
            listening = Mathf.MoveTowards(listening, echoBlend, dt * (echoBlend > listening ? 1.48f : .91f));
            float held = Mathf.SmoothStep(0, 1, listening);
            airClock += dt * (1 - .92f * held);
            rainWeight = (1 - dry) * (1 - held);
            Shader.SetGlobalVector(Weather, new Vector4(rainWeight, held, airClock, dry));
            if (player)
            {
                if (rainPS)
                {
                    rainPS.transform.position = player.position + Vector3.up * 10.5f;
                    var em = rainPS.emission;
                    bool raining = !indoors && !underShelter && dry < .98f;
                    if (!raining && em.enabled) rainPS.Clear(true);
                    em.enabled = raining;
                    em.rateOverTime = 920f * rainWeight;
                    var motion = rainPS.main;
                    motion.simulationSpeed = 1 - .93f * held;
                    streaks.velocityScale = .012f * (1 - .92f * held);
                    Gutter(dt);
                }
                if (leavesPS)
                {
                    leavesPS.transform.position = player.position + Vector3.up * 6.5f;
                    var em = leavesPS.emission;
                    if (indoors && em.enabled) leavesPS.Clear();
                    em.enabled = !indoors && !underShelter;
                    var fall = leavesPS.main;
                    fall.simulationSpeed = 1 - .86f * held;
                }
                if (echoMotesPS)
                {
                    echoMotesPS.transform.position = player.position + Vector3.up * 1.4f;
                    var em = echoMotesPS.emission;
                    if (echoBlend <= 0f && em.enabled) echoMotesPS.Clear();
                    em.enabled = echoBlend > 0f;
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
                if (!ls.light || !player || !ls.light.gameObject.activeInHierarchy) continue;
                float fade = LampFade(ls.light, player.position);
                if (ls.light.enabled != (fade > 0f)) ls.light.enabled = fade > 0f;
                if (fade <= 0f) continue;
                if (ls.seed == 0f)
                {
                    ls.light.intensity = ls.baseInt * fade;
                    continue;
                }
                float n = Mathf.PerlinNoise(simTime * (ls.outdoor ? 1.8f : 0.7f), ls.seed) - 0.5f;
                float dip = 1f;
                if (ls.outdoor && Mathf.PerlinNoise(simTime * 0.45f, ls.seed + 13.7f) > 0.86f)
                    dip = 0.88f;
                ls.light.intensity = ls.baseInt * fade * (1f + n * (ls.outdoor ? 0.12f : 0.06f)) * dip;
            }

            // One pivot for the wood, the ropes and the passenger. The swing keeps
            // the last push after she has gone; the torn second rope takes less weight.
            if (swingPivot && (player.position - swingPivot.position).sqrMagnitude < 42*42)
            {
                bool occupied = garden && garden.Playing;
                push = Mathf.MoveTowards(push, occupied ? 1 : 0, dt * (occupied ? .88f : .155f));
                swingTime += dt * Mathf.Lerp(1.42f, 2.15f, push);
                float angle = Mathf.Sin(swingTime) * (3.4f + 14 * push) + Mathf.Sin(simTime * .43f);
                swingPivot.localRotation = Quaternion.Euler(angle, 0, 0);
                if (garden && garden.moving) garden.moving.rotation = swingPivot.rotation;
                if (lostSwing)
                {
                    lostSwing.wanted = occupied && push > .36f;
                    // Rotate about the exposed ends, so the restored cords don't shear apart.
                    lostSeat.localRotation = Quaternion.Euler(5 * Mathf.Sin(swingTime - .84f), 0, 0);
                    lostSeat.localPosition = Vector3.right * 1.19f + (lostSeat.localRotation * Vector3.up - Vector3.up) * .402f;
                }
            }
            else if (lostSwing && lostSwing.wanted) lostSwing.wanted = false;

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

        void Gutter(float dt)
        {
            var p = player.position;
            if (chalkDust)
            {
                var dust = chalkDust.emission;
                dust.enabled = (p - chalkDust.transform.position).sqrMagnitude < 14 * 14;
                dust.rateOverTime = 4 + 8 * listening;
            }
            var flow = runoff.main;
            flow.simulationSpeed = Mathf.Lerp(.12f, 1, rainWeight);
            if (rainWeight < .1f || (dripTimer -= dt * rainWeight) > 0) return;
            dripTimer = Random.Range(.14f, .52f);
            Vector3 lip;
            if (p.z < -145 && p.z > -169)
                lip = new Vector3(-1.04f, 2.26f, Random.value < .68f ? -155.03f : -157.96f);
            else if (p.x < 14 && p.z is > 33 and < 46)
                lip = new Vector3(Random.value < .6f ? 3.49f : 8.53f, 2.65f, 42.78f);
            else if (p.x is > 212 and < 231 && p.z is > 149 and < 161)
                lip = new Vector3(218.63f,4.91f,156.46f);
            else return;
            runoff.Emit(new ParticleSystem.EmitParams { position = lip, velocity = new Vector3(.075f, -.34f, .012f) }, 1);
        }

        public void BurstNurseryDust(Vector3 worldPos)
        {
            if (!burstPS) return;
            burstPS.transform.position = worldPos;
            burstPS.Emit(14);
        }

        internal static float LampFade(Light lamp, Vector3 observer)
        {
            float distance = Vector3.Distance(lamp.transform.position, observer);
            return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(23f, 43f, distance));
        }

        internal void RegisterLamp(Light light) => lamps.Add(new LampState { light = light, baseInt = light.intensity });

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
            // Names repeat across the square and school. Do not take ownership of the Q desk light.
            var chapter = GetComponent<ChapterOneController>();
            foreach (var light in FindObjectsByType<Light>())
            {
                if (!light.enabled || (chapter && chapter.school && light == chapter.school.deskLight)) continue;
                if (light.name is "LanternWarmGlow" or "Living_OilLamp_Light" or "WarmPool" or "Amber")
                    RegisterLamp(light);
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
            garden = EchoResonance.Current ? EchoResonance.Current.Garden : null;
            if (!garden || !garden.moving) return;
            var model = Resources.Load<GameObject>("Props/OrchardSwing");
            if (!model) return;
            var swing = Instantiate(model, parent, false).transform;
            swing.position = pivot.position;
            var current = swing.Find("OrchardSeat");
            lostSeat = swing.Find("LostSeat");
            if (!current || !lostSeat) { Destroy(swing.gameObject); return; }
            // Retain the original L05 contact and collision, not the blockout renderers.
            foreach (var r in swingSeat.GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
            current.SetParent(pivot, false);
            current.localPosition = Vector3.zero;
            lostSeat.localPosition = Vector3.right * 1.19f;
            lostSwing = lostSeat.gameObject.AddComponent<MemoryForm>();
            lostSwing.sway = lostSwing.fade = 0;
            lostSwing.leave = 1.35f;
            lostSwing.light = _ => .65f;
            garden.moving.position = pivot.position;
            // Locate the hips over the slats, not over the old thick blockout.
            if (garden.forms.Length > 0) garden.forms[0].transform.localPosition = new Vector3(0, -2.265f, .04f);
        }

        private ParticleSystem NewPS(string name, Material mat, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent ? parent : transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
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
            main.startSize = new ParticleSystem.MinMaxCurve(.012f, .017f);
            main.startColor = new Color(.82f, .86f, .9f, .67f);
            main.maxParticles = 1080;
            main.gravityModifier = 0f;
            ps.transform.rotation = Quaternion.Euler(84f, 0f, 0f);
            if (player) ps.transform.position = player.position + Vector3.up * 10.5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(18f, 18f, 0.8f);
            var em = ps.emission;
            em.rateOverTime = 920f;
            streaks = ps.GetComponent<ParticleSystemRenderer>();
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.velocityScale = .012f;
            streaks.lengthScale = 1.15f;
            streaks.maxParticleSize = .025f;

            // Use the surface actually struck, not a second cloud following the player's feet.
            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.quality = ParticleSystemCollisionQuality.Medium;
            collision.enableDynamicColliders = false;
            collision.lifetimeLoss = 1f;
            var splashes = NewPS("RainSplashes", softMat, ps.transform);
            splashes.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            var drops = splashes.main;
            drops.loop = false;
            drops.playOnAwake = false;
            drops.startSpeed = new ParticleSystem.MinMaxCurve(.55f, .95f);
            drops.startLifetime = new ParticleSystem.MinMaxCurve(.085f, .145f);
            drops.startSize = new ParticleSystem.MinMaxCurve(.028f, .055f);
            drops.startColor = new Color(.77f, .85f, .95f, .65f);
            drops.gravityModifier = 1f;
            drops.maxParticles = 48;
            var cone = splashes.shape;
            cone.shapeType = ParticleSystemShapeType.Cone;
            cone.angle = 40f;
            cone.radius = .012f;
            var burst = splashes.emission;
            burst.rateOverTime = 0f;
            burst.SetBursts(new[] { new ParticleSystem.Burst(0f, 3) });
            var impacts = ps.subEmitters;
            impacts.enabled = true;
            impacts.AddSubEmitter(splashes, ParticleSystemSubEmitterType.Collision,
                ParticleSystemSubEmitterProperties.InheritNothing, .008f);
            ps.Play(false);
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
            main.startColor = new Color(1f, .71f, .32f, .58f);
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .18f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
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
