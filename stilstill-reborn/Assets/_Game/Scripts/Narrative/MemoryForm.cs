using System.Collections.Generic;
using MistAndEcho.Core;
using UnityEngine;

namespace MistAndEcho.Narrative
{
    /// <summary>
    /// A thing or a person that exists only while it is remembered.
    /// Once anchored it stays: a person as a warm trace, an object as itself, solid and real.
    /// </summary>
    public sealed partial class MemoryForm : MonoBehaviour
    {
        [Range(0, 1.3f)] public float presence = 1.15f;
        [Range(0, 1)] public float amber = .5f;
        [Range(0, 1)] public float cold;
        public float sway = .008f, fade = .34f;
        [Tooltip("After Anchor() the object keeps its own materials and its colliders.")]
        public bool becomesReal;
        public bool wanted;
        [Tooltip("Stays without Q: something under the player's feet, or someone not yet let go.")]
        public bool insist;
        [Tooltip("How fast it leaves")]
        public float leave = 2.4f;
        [Tooltip("Seen in glass, not in the room")]
        public float mirror;

        /// <summary>Extra light on single parts, for a memory the player is choosing from.</summary>
        public System.Func<Renderer, float> light;

        public float Shown { get; private set; }
        public bool Anchored { get; private set; }

        Renderer[] parts;
        bool[] headParts;
        Material[][] own, remembered;
        Collider[] solids;
        MaterialPropertyBlock block;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
        static readonly Dictionary<Material, Material> memories = new();

        void Awake() => Prepare();
        void OnDisable()
        {
            if (Anchored) return;
            Shown = 0;
            sampled = false;
            if (parts != null) foreach (var part in parts) if (part) part.enabled = false;
        }

        void Prepare()
        {
            if (parts != null) return;
            block = new MaterialPropertyBlock();
            parts = GetComponentsInChildren<Renderer>(true);
            headParts = new bool[parts.Length];
            solids = GetComponentsInChildren<Collider>(true);
            own = new Material[parts.Length][];
            remembered = new Material[parts.Length][];
            for (int i = 0; i < parts.Length; i++)
            {
                headParts[i] = parts[i].name.EndsWith("_Head", System.StringComparison.Ordinal);
                own[i] = parts[i].sharedMaterials;
                remembered[i] = new Material[own[i].Length];
                for (int j = 0; j < own[i].Length; j++) remembered[i][j] = Remember(own[i][j]);
                parts[i].sharedMaterials = remembered[i];
                parts[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                parts[i].enabled = false;
            }
            foreach (var solid in solids) if (!solid.isTrigger) solid.enabled = false;
        }

        static Material Remember(Material source)
        {
            if (!source || source.shader.name == "Stilstill/VeilMemory") return source;
            if (memories.TryGetValue(source, out var memory) && memory) return memory;
            memory = new Material(Shader.Find("Stilstill/VeilMemory")) { name = source.name + " · память" };
            memory.mainTexture = source.mainTexture;
            memory.color = source.color;
            if (source.HasProperty("_Tiles")) memory.SetFloat("_Tiles", source.GetFloat("_Tiles"));
            memories[source] = memory;
            return memory;
        }

        /// <summary>The memory has been given something true to hold on to.</summary>
        public void Anchor(bool instantly = false)
        {
            Prepare();
            if (Anchored) return;
            Anchored = true;
            if (!becomesReal) { if (instantly) Shown = presence; return; }
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].SetPropertyBlock(null);
                parts[i].sharedMaterials = own[i];
                parts[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                parts[i].enabled = true;
            }
            foreach (var solid in solids) solid.enabled = true;
            Shown = 1;
        }

        /// <summary>Lets a person go again. Objects that became real stay real.</summary>
        public void Release()
        {
            if (!becomesReal) Anchored = wanted = false;
        }

        void LateUpdate()
        {
            if (Anchored && becomesReal) return;
            var field = EchoResonance.Current;
            bool echo = field && field.Active;
            float goal = Anchored || insist || wanted && echo ? presence : 0;
            if (goal <= 0 && Shown <= 0) return;
            Shown = Mathf.MoveTowards(Shown, goal, Time.deltaTime * (goal > Shown ? 1.5f : leave));
            bool visible = Shown > .01f;
            Stride(visible);
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                if (part.enabled != visible) part.enabled = visible;
                if (!visible) continue;
                block.SetFloat("_Presence", Shown);
                block.SetFloat("_Amber", amber);
                block.SetFloat("_Cold", cold);
                block.SetFloat("_Sway", sway);
                block.SetFloat("_Mirror", mirror);
                // A separate head keeps its own pivot: only what touches the ground dissolves.
                block.SetFloat("_Fade", headParts[i] ? 0 : fade);
                block.SetFloat("_Steady", Anchored || insist ? 1 : 0);
                block.SetFloat("_Glow", light?.Invoke(part) ?? 0);
                part.SetPropertyBlock(block);
            }
        }
    }
}
