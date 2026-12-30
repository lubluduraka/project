using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using MistAndEcho.Core;
using MistAndEcho.UI;
using MistAndEcho.Evidence;
using MistAndEcho.Puzzles;
using MistAndEcho.Localization;

namespace MistAndEcho.Narrative
{
    public sealed partial class CampChapter
    {
        string observation;
        float observeTime;
        Transform skyDome;
        Vector3 domeHome;
        Color ambient;
        float[] lampPower;
        float insideLight;
        bool lit,initialized;
        public Transform[] figures;
        public Transform falling, paperPart;
        void SetupLight()
        {
            skyDome=GameObject.Find("SkyDome").transform;
            domeHome=skyDome.position;
            ambient=RenderSettings.ambientSkyColor;
            lampPower=new float[lamps.Length];
            for(int i=0;i<lamps.Length;i++)
                if(lamps[i]) lampPower[i]=lamps[i].intensity;
            FadeLamps();
            initialized=true;
            var tint=new MaterialPropertyBlock();
            tint.SetColor("_Color",new Color(.84f,.85f,.81f,.58f));
            foreach(var scene in visions)
                foreach(var mesh in scene.GetComponentsInChildren<MeshRenderer>(true))
                    if(mesh.name=="Silhouette")mesh.SetPropertyBlock(tint);
        }
        void FadeLamps()
        {
            var player=P;
            for(int i=0;i<lamps.Length;i++)
            {
                var lamp=lamps[i];
                if(!lamp)continue;
                float fade=ChapterOneAtmosphere.LampFade(lamp,player);
                if(lamp.enabled!=(fade>0))lamp.enabled=fade>0;
                if(fade>0)
                {
                    float warmth = chapter.echoController.EchoBlend;
                    lamp.intensity = lampPower[i] * fade * (1 + warmth * .28f);
                }
            }
        }
        public bool Lit => lit;
        void RestoreLight()
        {
            if(!initialized || !lit)return;
            if (skyDome)skyDome.position=domeHome;
            if(chapter) chapter.SetCampLight(0);
            RenderSettings.ambientSkyColor=ambient;
            lit=false;
        }
        void UpdateLight()
        {
            if(!initialized)return;
            float amount=Mathf.SmoothStep(0,1,Mathf.InverseLerp(85,184,P.x)*Mathf.Clamp01((P.z-58)/30));
            if(amount==0 && !lit)return;
            FadeLamps();
            if(amount==0){RestoreLight();return;}
            lit=true;
            skyDome.position=Vector3.Lerp(domeHome,P,amount);
            chapter.SetCampLight(amount);
            insideLight = Mathf.MoveTowards(insideLight, Inside ? 1 : 0, Time.deltaTime * 1.4f);
            var cold = Color.Lerp(new Color(.365f,.421f,.495f),new Color(.47f,.49f,.52f),insideLight);
            RenderSettings.ambientSkyColor=Color.Lerp(ambient,cold,amount);
            if(!InCamp)return;
            // Under the hand and along the returning boards: the same ash that follows Q everywhere.
            var resonance=EchoResonance.Current;
            if(resonance)
            {
                if(launched && (span.Active || span.Age<2.4f || span.Age>=12.4f))
                    resonance.Shed(new Vector3(241.6f,1.9f,138),new Vector3(6.6f,.25f,1),34);
                if(Reaching) resonance.Shed(Contact,Vector3.one*.13f,16);
            }
            if(!chapter.IsNotebookOpen)observeTime-=Time.deltaTime;
        }
        void AnimateEcho(int index,float t)
        {
            if(index==1)
            {
                falling.localPosition=Vector3.Lerp(new(-.35f,.86f,0),new(.25f,.07f,-.5f),Mathf.Clamp01((t-4)*2));
                for(int j=0;j<3;j++)
                    figures[j].localPosition=new Vector3((j-1)*.82f,0,Mathf.Max(0,t-6.8f-j*.28f)*1.1f);
            }
            if(index==2)
            {
                figures[3].localPosition=new Vector3(-Mathf.Max(0,t-2)*.49f,0,-.08f);
                figures[3].localRotation=Quaternion.Euler(0,t>5?50:-90,0);
                paperPart.localPosition=new Vector3(-.25f+Mathf.Clamp01(t-4),1.23f,-.2f);
            }
        }
        public float SpanProgress => launched && !fading && span.Age<2.4f ? Mathf.Clamp01(span.Age/2.4f) : 0f;
        public string ReplyHint => InCamp && S.noraGlitchPending ?
            English ? "[E]  Say her name — Alice" : "[E]  Назвать имя — Элис" : null;

        void OnGUI()
        {
            if(!chapter || !InCamp || chapter.IsNotebookOpen || MainMenuSession.IsMenuBlockingGameplay)return;
            var old=GUI.matrix;int depth=GUI.depth;
            GUI.depth=-100;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2),Quaternion.identity,Vector3.one*scale);
            if(BoardOpen)DrawBoard();
            else if(active)
            {
                if(IsAnchor && elapsed>=hold)
                {
                    char c=Acting[0];
                    Fill(new Rect(56,300,210,126),new Color(.84f,.79f,.66f,.94f));
                    Fish(112,321,c=='C' && elapsed-hold<4?'A':c);
                    GUI.Label(new Rect(64,360,194,61),details[c-'A'],Text(17,Color.black));
                }
            }
            else if(observeTime>0 && !Speaking)
            {
                Fill(new Rect(245,92,790,88),new Color(.06f,.07f,.06f,.88f));
                GUI.Label(new Rect(255,98,770,76),observation,Text(21,Color.white));
            }
            GUI.matrix=old;GUI.depth=depth;
        }
    }
}
