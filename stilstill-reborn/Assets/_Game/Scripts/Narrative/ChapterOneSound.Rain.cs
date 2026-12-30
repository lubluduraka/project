using UnityEngine;

namespace MistAndEcho.Narrative
{
    public sealed partial class ChapterOneSound
    {
        enum Surface { Soil, Tin, Pane, Boards }
        readonly AudioClip[] taps = new AudioClip[12];
        readonly AudioSource[] drops = new AudioSource[3];
        readonly int[] lastDrop = new int[4];
        int drip;
        float nextDrop, shelter, hush = 1, seep = 1, nextWind;
        ChapterOneController owner;
        StationStage station;
        ChapterOneAtmosphere air;
        AudioSource crosswind;

        void Start()
        {
            owner = GetComponent<ChapterOneController>();
            station = owner.Find<StationStage>();
            air = GetComponent<ChapterOneAtmosphere>();
            for (int i=0; i<taps.Length; i++) taps[i] = Clip("Rain" + (Surface)(i/3) + i%3);
            for (int i=0; i<drops.Length; i++)
            {
                var point = new GameObject("Rain · contact");
                point.transform.SetParent(transform, false);
                drops[i] = Source(point, radius:14, minDist:2.6f, bus:"Ambience");
                drops[i].dopplerLevel = 0;
                drops[i].priority = 186;
            }
            var gust = new GameObject("Wind · gaps");
            gust.transform.SetParent(transform,false);
            crosswind = Source(gust, radius:39, minDist:5, bus:"Ambience");
            crosswind.clip = Clip("Echo");
            crosswind.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 840;
            nextWind = Time.time + 8;
        }

        void RainOnSurfaces(bool indoors, bool reading, float level, float rain)
        {
            if (!owner || !air || !crosswind) return;
            Vector3 p = owner.mover.transform.position;
            float gain = level * rain * hush;
            foreach (var tap in drops) tap.volume = gain * .26f;
            bool exposed = !indoors && (p.x > 276 || p.z is > 13 and < 44 || p.z is > -113 and < -49);
            crosswind.volume = level * hush * (1-air.Stillness) * (1-.76f*air.dry) * (indoors ? .013f : .092f);
            if (reading || Time.timeScale <= 0) return;
            if (exposed && Time.time > nextWind && !crosswind.isPlaying)
            {
                nextWind = Time.time + Random.Range(24f,49f);
                crosswind.transform.position = p + new Vector3(-9, 3.2f, 4);
                crosswind.pitch = Random.Range(.63f,.83f);
                crosswind.Play();
            }
            if (gain < .01f || Time.time < nextDrop) return;
            // Fixed reflectors: placing an ear at either side of a window changes the pan.
            Surface material;
            Vector3 hit;
            if (p.z < -151 && p.z > -163)
            {
                material = Surface.Tin;
                hit = new Vector3(-2.3f,2.52f,Random.Range(-158f,-155f));
            }
            else if (indoors && SchoolChapter.Inside(p))
            {
                material = Surface.Pane;
                hit = new Vector3(p.x < 71 ? 57.1f : 84.9f,6.6f,Mathf.Clamp(46+3*Mathf.Round((p.z-46)/3),46,55));
            }
            else if (indoors && p.x < 13)
            {
                material = Surface.Pane;
                hit = new Vector3(p.x < 6 ? .18f : 11.84f,1.8f,p.z > 49 ? 52.1f : 47.05f);
            }
            else if (indoors && station && station.Here)
            {
                material=Surface.Tin;
                hit=new Vector3(p.x,5.25f,p.z+1.25f);
            }
            else if (indoors || air.UnderRoof || (p.x is > 228 and < 260 && p.z is > 136 and < 140))
            {
                material = Surface.Boards;
                hit = p + new Vector3(Random.Range(-1.7f,1.7f), indoors || air.UnderRoof ? 2.85f : 0, .9f);
            }
            else
            {
                material=Surface.Soil;
                hit=p + new Vector3(Random.Range(-2.3f,2.3f),.03f,Random.Range(-1f,2.3f));
            }
            nextDrop=Time.time+(material==Surface.Soil ? Random.Range(1.7f,4.6f) : Random.Range(.52f,2.6f));
            int bank=(int)material;
            int variant=lastDrop[bank]=(lastDrop[bank]+Random.Range(1,3))%3;
            var source=drops[drip];
            drip=(drip+1)%drops.Length;
            source.transform.position=hit;
            source.clip=taps[bank*3+variant];
            source.pitch=Random.Range(.86f,1.16f);
            if (source.clip) source.Play();
        }
    }
}
