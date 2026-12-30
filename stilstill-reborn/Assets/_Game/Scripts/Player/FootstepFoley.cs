using System.Collections.Generic;
using MistAndEcho.Core;
using MistAndEcho.Narrative;
using MistAndEcho.UI;
using UnityEngine;

namespace MistAndEcho.Player
{
    // BootContact is sent by the animated child. No stride timer or world-coordinate zones.
    [RequireComponent(typeof(ThirdPersonMover))]
    public sealed class FootstepFoley : MonoBehaviour
    {
        public BoolEventChannelSO overlay;
        readonly Dictionary<string, AudioClip[]> banks = new();
        readonly RaycastHit[] hits = new RaycastHit[12];
        ThirdPersonMover mover;
        AudioSource left, right, cloth;
        Transform leftFoot, rightFoot;
        AudioClip previous;
        AudioClip[] coats;
        int lastCoat;
        public event System.Action<AudioSource> Footfall;
        internal event System.Action<RaycastHit, Vector3, string> GroundContact;
        bool running, lastLeft;
        float lastStep = -1;

        AudioSource Channel(string label,float side)
        {
            var owner = new GameObject(label);
            owner.transform.SetParent(transform,false);
            owner.transform.localPosition = new Vector3(side,side == 0 ? 1.2f : .12f,0);
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = .68f;
            source.minDistance = 3.8f;
            source.dopplerLevel = 0;
            VeilAudio.Route(source,"SFX");
            return source;
        }

        void Awake()
        {
            mover = GetComponent<ThirdPersonMover>();
            foreach(var bone in GetComponentsInChildren<Transform>(true))
            {
                if(bone.name == "foot.L") leftFoot=bone;
                if(bone.name == "foot.R") rightFoot=bone;
            }
            left = Channel("Boot L",-.16f);
            right = Channel("Boot R",.16f);
            cloth = Channel("Straps",0);
            coats = new[] {VeilAudio.Gear, Resources.Load<AudioClip>("Chapter01/Gear2"),
                Resources.Load<AudioClip>("Chapter01/Gear3"), Resources.Load<AudioClip>("Chapter01/Gear4")};
            foreach(var id in new[]{"Wood","Stone","Gravel","Grass","Water"})
                banks[id] = Resources.LoadAll<AudioClip>("Footsteps/"+id);
            var dirt=Resources.LoadAll<AudioClip>("Footsteps/Dirt");
            banks["Dirt"] = System.Array.FindAll(dirt, clip=>clip.name.StartsWith("Boot"));
            banks["MudRun"] = System.Array.FindAll(dirt, clip=>clip.name.StartsWith("Run"));
        }

        void Update()
        {
            if(!running || mover.CurrentHorizontalSpeed >= .22f) return;
            running=false;
            if(mover.IsGrounded && !UIOverlayGate.IsLocked(overlay)) Rustle();
        }

        void Rustle()
        {
            if(cloth.isPlaying) return;
            lastCoat=(lastCoat+Random.Range(1,coats.Length))%coats.Length;
            if(coats[lastCoat]) cloth.PlayOneShot(coats[lastCoat],.055f * SettingsManager.Current.sfxVolume);
        }

        public void Contact(bool isLeft)
        {
            if (!isActiveAndEnabled || !mover.IsGrounded || mover.CurrentHorizontalSpeed < .2f || UIOverlayGate.IsLocked(overlay)) return;
            // During a blend both clips can emit the same contact. Keep one attack per footfall.
            if(Time.time-lastStep < (isLeft==lastLeft ? .24f : .105f)) return;
            var channel=isLeft ? left : right;
            var foot=isLeft ? leftFoot : rightFoot;
            var origin=(foot ? foot.position : channel.transform.position) + Vector3.up*.29f;
            int count=Physics.RaycastNonAlloc(origin,Vector3.down,hits,.86f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            int best=-1;
            for(int i=0;i<count;i++)
            {
                if(hits[i].transform.IsChildOf(transform) || hits[i].normal.y < .45f) continue;
                if(best<0 || hits[i].distance < hits[best].distance) best=i;
            }
            if(best<0) return;
            var hit=hits[best];
            var surface=hit.collider.sharedMaterial;
            var id=surface ? surface.name : "Stone";
            if(hit.collider.TryGetComponent(out TrailSurface trail)) id=trail.Sample(hit);
            if(id=="Dirt" && mover.IsSprinting) id="MudRun";
            if(!banks.TryGetValue(id,out var clips) || clips.Length==0) return;
            int index=Random.Range(0,clips.Length);
            if(clips[index]==previous && clips.Length>1) index=(index+1)%clips.Length;
            lastStep=Time.time;
            lastLeft=isLeft;
            previous=clips[index];
            channel.pitch=Random.Range(.96f,1.04f);
            channel.clip=previous;
            channel.volume=SettingsManager.Current.sfxVolume*Random.Range(.22f,.28f)*(mover.IsSprinting?1.18f:1f);
            channel.Play();
            Footfall?.Invoke(channel);
            GroundContact?.Invoke(hit, transform.forward, id);
            if(!mover.IsSprinting) return;
            running=true;
            if(isLeft) Rustle();
        }
    }
}
