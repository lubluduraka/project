using MistAndEcho.Core;
using MistAndEcho.Localization;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using static MistAndEcho.Core.Palette;

namespace MistAndEcho.Shore
{
    // Gameplay owns the checkpoint; the cutscene itself stays in memory.
    public sealed partial class CabinPreview
    {
#if UNITY_EDITOR
        const string SupperMenu = "Tools/Mist & Echo/TASK-40/";
        [MenuItem(SupperMenu + "Evening RU")] static void SupperRu() => Launch("ru", false, true);
        [MenuItem(SupperMenu + "Evening EN")] static void SupperEn() => Launch("en", false, true);

        bool standaloneReel;
#endif
        int eveningShot = -1;
        float shotStart;
        Transform glints;
        Light porchLight;
        Transform runningLight;

        // The son's boat is lost in the fog. Only its mast light makes it through.
        void AcrossTheSpit(float t)
        {
            if (!runningLight)
            {
                runningLight=Child("Mast light",Vector3.zero).transform;
                look.Halo(runningLight,Vector3.zero,2.1f,AccentWarm,1.35f);
                look.Halo(runningLight,Vector3.zero,.36f,HeroSecondary,4.7f);
            }
            float sail=BeatAt(t,.02f,4.65f);
            runningLight.position=new(1.93f+3.33f*sail,.38f+.058f*Mathf.Sin(3.21f*t),17);
            float visibility=1-BeatAt(t,2.72f,4.01f);
            runningLight.localScale=Vector3.one*(.79f*visibility);
            runningLight.gameObject.SetActive(visibility>.001f);
            eye.fieldOfView=Mathf.Lerp(38,32,sail);
            eye.transform.position=Vector3.Lerp(new(1.47f,1.68f,1.76f),new(1.63f,1.65f,2.14f),sail);
            eye.transform.LookAt(new Vector3(3.17f+2.01f*sail,.58f,17));
        }

        void StartEvening()
        {
            sequence.enabled = false;
            subtitle.fontSizeMax=23;
            subtitle.fontSizeMin=16;
            subtitle.lineSpacing=1;
            subtitle.rectTransform.anchorMin=new(.042f,.048f);
            subtitle.rectTransform.anchorMax=new(.958f,.61f);
            player.SetMoveInput(Vector2.zero);
            player.SetSequenceLocked(true);
            Stage(CabinPhase.Rain,3);
            blur.weight=0;
            foreach (var prop in new[]{chair,mug,fisherman,net,cupArms,cupShadow})
                prop.gameObject.SetActive(false);
            look.EveningGrade();
            int before = transform.childCount;
            FurnishSupper();
            if (inStory)
            {
                // The table stays in the room. Clear the food and utensils once supper is ready.
                for(int i=before;i<transform.childCount;i++)
                {
                    var item = transform.GetChild(i);
                    if (item.name is not ("Elm" or "Leg" or "Wax" or "Wick" or "Flame" or "Brass foot" or "Diffusion" or "Light") && item!=kettle)
                        kitchenTools.Add(item.gameObject);
                }
                Child("Table stop",new(.95f,.41f,.55f)).AddComponent<BoxCollider>().size=new(1.43f,.82f,.8f);
            }
            NextEveningShot();
        }

        void NextEveningShot()
        {
            if (runningLight) runningLight.gameObject.SetActive(false);
            eveningShot++;
            shotStart = Time.time;
            int insert = eveningShot - supperLines.Length;
            if (insert==0 && inStory) { BeginWatch(); return; }
            if (insert==0) PrepareWindow();
            if (insert==1)
            {
                foreach(var light in GetComponentsInChildren<Light>()) light.enabled=false;
                PrepareBoat();
            }
            if (insert>4)
            {
                enabled=false;
#if UNITY_EDITOR
                if (standaloneReel)
                {
                    EditorApplication.ExitPlaymode();
                    return;
                }
#endif
                var location = gameObject.scene;
                if (location.path==Location && UnityEngine.SceneManagement.SceneManager.sceneCount>1)
                    UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(location);
                else Destroy(gameObject);
            }
        }

        void FrameEvening()
        {
            float t = Time.time - shotStart;
            int insert = eveningShot - supperLines.Length;
            string line;
            if (insert<0)
            {
                blur.weight=0;
                SkyAndFire(CabinPhase.Rain,t);
                horizon.SetFloat("_Dusk", Mathf.Lerp(.65f,1,Mathf.Clamp01(eveningShot/11f)));
                inlet.SetFloat("_Dusk",horizon.GetFloat("_Dusk"));
                DirectSupper(eveningShot,t);
                if (inStory) SupperEyes(eveningShot);
                line = LocalizationService.GetText(supperLines[eveningShot]);
            }
            else if (insert==0)
            {
                WindowLight(t);
                line = LocalizationService.GetText("supper.window");
            }
            else
            {
                DirectBoat(insert-1,t);
                line = insert switch
                {
                    1 => LocalizationService.GetText("supper.hull"),
                    2 => LocalizationService.GetText("supper.print"),
                    3 => "",
                    _ => LocalizationService.GetText("supper.wet")
                };
            }
            blink.color = ShadowCool * new Color(1,1,1, insert is 0 or 1 || eveningShot==0 ? 1-Mathf.SmoothStep(0,1,t/.42f) : 0);
            panel.gameObject.SetActive(true);
            string prompt=insert==4 ? LocalizationService.GetText("supper.close") : Text("next");
            float wait=eveningShot switch { 0=>2.9f, 1=>4.12f, 2=>3.67f, 13=>3.9f, 18=>1.9f, 20=>2.9f, 21=>2.8f, 22=>1.96f, 23=>3.1f, 24=>2.09f, _=>.62f };
            int opacity=Mathf.RoundToInt(255*BeatAt(t,wait,wait+.28f));
            subtitle.text = (insert==3 ? "" : line+"\n")+$"<size=74%><color=#F4C996{opacity:X2}>{prompt}</color></size>";
        }

        void PrepareWindow()
        {
            blur.weight=0;
            lens.gaussianStart.Override(.1f);
            lens.gaussianEnd.Override(.4f);
            CloseLogbook();
            if (chartHand) chartHand.gameObject.SetActive(false);
            clothes.SetActive(false);
            ripple.gameObject.SetActive(false);
            window.intensity=.78f;
            rain.SetActive(false);
            supperCandle.intensity=.42f;
            glints=Child("Crescent in the glass",new(1.725f,1.416f,2.994f)).transform;
            for (int i=0;i<13;i++)
            {
                float a = Mathf.Lerp(-1.39f,1.48f,i/12f);
                var edge=Shape("Chip",new(.031f*Mathf.Cos(a),.032f*Mathf.Sin(a),0),new(.002f,.009f,.003f),
                    HeroSecondary,parent:glints);
                edge.localEulerAngles=new(0,0,a*Mathf.Rad2Deg);
                edge.GetComponent<Renderer>().sharedMaterial=look.Lit(AccentWarm,.65f);
            }
            foreach (int side in new[]{-1,1})
            {
                Vector3 p = new(.021f,side*.019f,.005f);
                Shape("Reflection",p,new(.014f,.024f,.007f),HeroSecondary,type:PrimitiveType.Sphere,parent:glints)
                    .GetComponent<Renderer>().sharedMaterial=look.Lit(Color.Lerp(AccentWarm,HeroSecondary,.5f),7);
                look.Halo(glints,p,.207f,AccentWarm,.81f);
            }
            porchLight=Lamp(new(1.5f,1.4f,3.37f),AccentWarm,2.2f);
            wickGlow.localPosition=new(0,.19f,.104f);
            wickGlow.localScale = Vector3.one*.46f;
            lanternLight.transform.localPosition = new(0,.19f,.134f);
        }

        void WindowLight(float t)
        {
            float approach=Mathf.SmoothStep(0,1,t/2.6f);
            float release=Mathf.SmoothStep(0,1,(t-2.83f)/.92f);
            float drift=Mathf.SmoothStep(0,1,t/5);
            lamp.position=Vector3.Lerp(new(1.63f,1.28f,2.37f),new(1.57f,1.22f,2.81f),approach)
                + Vector3.up*.121f*Mathf.Sin(approach*Mathf.PI);
            fisherman.SetPositionAndRotation(new(2.122f,0,2.143f),Quaternion.Euler(0,184,0));
            PoseFisherman(0,16-release*17,-9,null,Vector3.Lerp(lamp.position+new Vector3(0,.334f,-.044f),
                new(1.824f,1.11f,2.42f),release)+Vector3.up*(.091f*Mathf.Sin(release*Mathf.PI)));
            var left=fishermanPose.Left;
            left.Turn(Quaternion.Slerp(Quaternion.identity,left.Palm.rotation,release),1-.82f*BeatAt(t,2.6f,2.98f));
            lanternLight.intensity = .27f+.027f*Mathf.Sin(t*9);
            porchLight.intensity = .22f+.44f*approach;
            glints.gameObject.SetActive(approach>.72f);
            if (inStory) return;
            eye.fieldOfView = 39-5*drift;
            eye.transform.position = Vector3.Lerp(new(2.33f,1.48f,5.15f),new(1.98f,1.44f,4.43f),drift);
            eye.transform.LookAt(new Vector3(1.786f,1.51f,2.84f));
        }
    }
}
