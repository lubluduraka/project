using System.Collections.Generic;
using UnityEngine;
using MistAndEcho.Core;
using MistAndEcho.UI;
using MistAndEcho.Evidence;
using MistAndEcho.Puzzles;
using MistAndEcho.Localization;

namespace MistAndEcho.Narrative
{
    public sealed partial class CampChapter
    {
        static readonly Dictionary<string,string> words = new()
        {
            ["boardA"]="Начинаем эвакуацию. В автобус только тех, кого отметили.",
            ["boardC"]="А с нижней половиной? К старому укрытию!",
            ["go"]="Линд, проходи. Нора уже там.",
            ["t0"]="Перепиши, пожалуйста, кто в первую колонну не попал. У меня тут всё потекло.",
            ["t1"]="Да этот я уже читал. Дай нижнюю часть.",
            ["t2"]="Вода на ступеньках уже. Смотри, у нас два разных списка.",
            ["t3"]="К южному укрытию пошли трое. Почтальон с мальчиком. И девочка их ведёт.",
            ["t4"]="Девочка, а тебя записали?",
            ["call"]="Дан?",
            ["gather"]="Сюда, держитесь вместе.",
            ["hand"]="Миккель, дай ей руку.",
            ["run"]="Дан, беги за Норой. Я знаю путь.",
            ["alice"]="Если меня не найдут, пусть хотя бы напишут имя.",
            ["wood"]="Помнишь, как мы боялись тут ходить в темноте?",
            ["bird"]="Ага. А он мне с другого дерева ответил.",
            ["whistle"]="Погоди… Я вспомнила, как она нам свистела.",
            ["right"]="А справа? Там что-нибудь есть?",
            ["rode"]="Значит, я на нём уехала.",
            ["seat"]="Я даже помню, где сидела. Над колесом.",
            ["compass"]="Я думала, я его потеряла на автобусе.",
            ["thirteen"]="Тебе было тринадцать. Ты не должен был спасать всех.",
            ["number"]="Дань, нашла Вейл в окружной базе. Вот он, архивный номер, сорок…",
            ["gone"]="Строчка пропала. Я же прямо на неё смотрела.",
            ["forgot"]="Даниэль, я... я забыла, зачем ты там.",
            ["sister"]="Элис. Твоя сестра.",
            ["write"]="Я запишу.",
            ["wind"]="Ты говорила, это ветер.",
            ["home"]="Элис тогда первая вышла к дому. Мы ещё плутали.",
            ["hope"]="Может, и в ту ночь выбралась.",
            ["kids"]="Детей собирали здесь. А взрослых сразу по автобусам.",
            ["berg"]="Линд, Даниэль… Берг, Нора. Четырнадцать лет.",
            ["check"]="Галочка. Вверху написано «Сели».",
            ["yes"]="Угу.",
            ["fish"]="Рыбку кто-то нарисовал. Прямо на списке.",
            ["fallen"]="Что у него упало?",
            ["m"]="Эм. Миккель.",
            ["token"]="Я его так сжал… Край в ладонь впился.",
            ["left"]="Я уехал. Она осталась.",
            ["handle"]="Здесь ручка была.",
            ["channel"]="От станции идёт канал. Прямо к мысу.",
            ["name"]="Элис.",
            ["empty"]="Здесь отмечали тех, кто сел. А остальные?",
            ["one"]="Где ещё я видел этот лист?",
            ["two"]="По двум кускам я не пойму, куда их повели.",
            ["missingM"]="Под скамейкой что-то звякнуло.",
            ["ABC"]="Кого именно велели сажать?",
            ["BAC"]="А как лист опять стал целым?",
            ["BCA"]="У неё уже был оторванный кусок.",
            ["CAB"]="Он спросил про нижнюю половину. Ему кто-то ответил.",
            ["CBA"]="Погоди. У неё же за обедом рыба была с хвостом.",
            ["AC.U"]="Он даже глаз на нас не поднял. Палец по списку — от галочки к галочке.",
            ["AC.R"]="Кого-то ведь посадили сразу.",
            ["CB.K"]="У этих двоих клетки пустые.",
            ["CB.R"]="Они пошли пешком. Я слышу шаги.",
            ["L19"]="Тут ещё что-то было. Закрасили.",
            ["L20"]="Смешно. В детстве я думал, до того берега день плыть.",
            ["L21"]="Про мыс дописали от руки.",
            ["L22"]="Миккель Холм.",
            ["L23"]="Нор, тут твой компас.",
            ["L24"]="На дне нацарапано «М. Вест».",
            ["alt17"]="М. Холм. Это он просил забрать свистульку.",
            ["alt12"]="Вест, Мара. Как в списке адресов.",
            ["alt09"]="Мара… Ей ещё про чай писали.",
            ["r21"]="На схеме тот самый мыс, который просили проверить.",
            ["r22"]="У Миккеля была нижняя койка.",
            ["r23"]="Постучишь по стеклу, а стрелка всё равно стоит.",
            ["r24"]="Она держала его за руку.",
            ["boardA1"]="Начинаем эвакуацию. В автобус только тех…",
            ["boardA2"]="…кого отметили.",
            ["boardC1"]="А с нижней половиной…",
            ["boardC2"]="…к старому укрытию!",
        };
        static readonly Dictionary<string,string> english = new()
        {
            ["boardA"]="Evacuation begins now. Only those marked off may board.",
            ["boardC"]="What about the bottom half? To the old shelter!",
            ["go"]="Lind, get on. Nora's already there.",
            ["t0"]="Please copy the names of everyone who missed the first convoy. The ink's running.",
            ["t1"]="I've read that one. Give me the bottom half.",
            ["t2"]="Water's up to the steps. Look, we have two different lists.",
            ["t3"]="Three people headed to the south shelter. The mail carrier with a boy. A girl is leading them.",
            ["t4"]="Hey, did they write your name down?",
            ["call"]="Dan?",
            ["gather"]="Over here, stay together.",
            ["hand"]="Mikkel, take her hand.",
            ["run"]="Dan, run after Nora. I know the way.",
            ["alice"]="If they can't find me, at least let them write down my name.",
            ["wood"]="Remember how scared we were to walk here after dark?",
            ["bird"]="Yeah. Then it answered from another tree.",
            ["whistle"]="Wait… I remember how she used to whistle for us.",
            ["right"]="And on the right? Anything there?",
            ["rode"]="So that's the bus I left on.",
            ["seat"]="I even remember my seat. Over the wheel.",
            ["compass"]="I thought I lost it on the bus.",
            ["thirteen"]="You were thirteen. You weren't supposed to save everyone.",
            ["number"]="Dan, I found Veil in the district database. The archive number is forty…",
            ["gone"]="The row disappeared. I was looking right at it.",
            ["forgot"]="Daniel, I… I forgot why you're there.",
            ["sister"]="Alice. Your sister.",
            ["write"]="I'll write it down.",
            ["wind"]="You said it was the wind.",
            ["home"]="Alice got home first. We were still lost.",
            ["hope"]="Maybe she got out that night, too.",
            ["kids"]="They gathered the kids here. Adults went straight to the buses.",
            ["berg"]="Lind, Daniel… Berg, Nora. Fourteen.",
            ["check"]="A check mark. It says \"Boarded\" at the top.",
            ["yes"]="Yeah.",
            ["fish"]="Someone drew a fish on the list.",
            ["fallen"]="What did he drop?",
            ["m"]="M. Mikkel.",
            ["token"]="I held it so tight… The edge dug into my palm.",
            ["left"]="I left. She stayed.",
            ["handle"]="There used to be a handle here.",
            ["channel"]="A canal runs from the station. Right to the cape.",
            ["name"]="Alice.",
            ["empty"]="They checked off everyone who boarded. What about the others?",
            ["one"]="Where else did I see this sheet?",
            ["two"]="Two pieces won't tell me where they took them.",
            ["missingM"]="Something clinked under the bench.",
            ["ABC"]="Who exactly was allowed on?",
            ["BAC"]="How did the sheet become whole again?",
            ["BCA"]="She already had the torn piece.",
            ["CAB"]="He asked about the bottom half. Someone answered.",
            ["CBA"]="Wait. The fish still had its tail at lunch.",
            ["AC.U"]="He never even looked up at us. His finger went from check to check.",
            ["AC.R"]="Some people boarded right away.",
            ["CB.K"]="Those two have empty boxes.",
            ["CB.R"]="They walked. I can hear their footsteps.",
            ["L19"]="There was something else here. Painted over.",
            ["L20"]="Funny. As a kid I thought it took a whole day to swim across.",
            ["L21"]="They added the cape in pencil.",
            ["L22"]="Mikkel Holm.",
            ["L23"]="Nora, here's your compass.",
            ["L24"]="M. West scratched on the bottom.",
            ["alt17"]="M. Holm. He asked for his whistle.",
            ["alt12"]="West, Mara. Like the address list.",
            ["alt09"]="Mara… Someone wrote to her about tea.",
            ["r21"]="The same cape they wanted checked.",
            ["r22"]="Mikkel had the lower bunk.",
            ["r23"]="Tap the glass and the needle still sticks.",
            ["r24"]="She held his hand.",
            ["boardA1"]="Evacuation begins now. Only those…",
            ["boardA2"]="…marked off may board.",
            ["boardC1"]="What about the bottom half…",
            ["boardC2"]="…to the old shelter!",
        };
        static bool English=>LocalizationService.CurrentLanguage=="en";
        static string LineText(string id)=>LocalizationService.GetText("camp.voice."+id,(English?english:words).TryGetValue(id,out var t)?t:"");
        readonly Dictionary<string,AudioClip> clips=new();
        readonly HashSet<string> pending=new();
        AudioSource voice,fx,noise,splice;
        bool muted,started,transmitting,tapeOpen;
        float remaining,waited;
        int lastVoiceFrame,voiceTicket,spliceTicket;
        public bool Speaking=>!string.IsNullOrEmpty(S.campRadioScene);

        // Cache misses too: missing takes stay subtitle-only. A load never starts playback.
        void QueueLine(string key)
        {
            if(string.IsNullOrEmpty(key) || clips.ContainsKey(key))return;
            // Revised captions and unrecorded optional lore must not play stale takes.
            if(key is "CBA" or "AC.U" or "L20" || key.StartsWith("L") || key.StartsWith("alt") ||
                key is "r21" or "r22" or "r23" or "r24") { clips[key]=null; return; }
            if(pending.Add(key))StartCoroutine(LoadLine(key));
        }
        System.Collections.IEnumerator LoadLine(string key)
        {
            float deadline=Time.realtimeSinceStartup+12f;
            var request=Resources.LoadAsync<AudioClip>("CampAudio/ru/"+key);
            while(!request.isDone && Time.realtimeSinceStartup<deadline)yield return null;
            var clip=request.isDone ? request.asset as AudioClip : null;
            while(clip && clip.loadState==AudioDataLoadState.Loading && Time.realtimeSinceStartup<deadline)yield return null;
            if(!request.isDone || (clip && clip.loadState==AudioDataLoadState.Loading))
            {
                // Release the subtitle clock now; late completion only warms the cache.
                clips[key]=null;
                pending.Remove(key);
                Debug.LogWarning("Camp voice timed out, using subtitles: "+key);
                if(!request.isDone)yield return request;
                clip=request.asset as AudioClip;
                while(clip && clip.loadState==AudioDataLoadState.Loading)yield return null;
            }
            if(clip && clip.loadState!=AudioDataLoadState.Loaded)clip=null;
            if(!clip)Debug.LogWarning("Camp voice unavailable, using subtitles: "+key);
            clips[key]=clip;
            pending.Remove(key);
        }
        void QueuePair((string,float)[] rows,int step)
        {
            for(int i=step,count=0;i<rows.Length && count<2;i++)
            {
                string key=rows[i].Item1;
                if(key.Length==0)continue;
                QueueLine(key);
                count++;
            }
        }
        void SetupAudio()
        {
            AudioSource Source()
            {
                var go=new GameObject("Camp audio");
                go.transform.SetParent(transform,false);
                var source=go.AddComponent<AudioSource>();source.playOnAwake=false;
                source.minDistance=2;source.maxDistance=20;return source;
            }
            voice=Source();fx=Source();noise=Source();splice=Source();
            VeilAudio.Route(voice,"Voice");
            VeilAudio.Route(fx,"SFX");
            VeilAudio.Route(noise,"Ambience");
            VeilAudio.Route(splice,"Voice");
            noise.loop=true;
        }
        void PauseSound(bool pause)
        {
            float level=SettingsManager.Current.sfxVolume;
            voice.volume=splice.volume=level*.91f;
            noise.volume=level*.12f;
            if(pause==muted)return;
            muted=pause;
            foreach(var source in new[]{voice,fx,noise,splice})
                if(pause)source.Pause();else source.UnPause();
        }
        void Fx(string key,float gain=.45f)
        {
            var clip=key switch {
                "Coat"=>VeilAudio.Gear,
                "Static"=>Resources.Load<AudioClip>("Chapter01/StaticShort") ?? Resources.Load<AudioClip>("Chapter01/RadioClick"),
                _=>Resources.Load<AudioClip>(key.StartsWith("Footsteps/") ? key : "Chapter01/"+key)};
            if(clip) fx.PlayOneShot(clip,gain*SettingsManager.Current.sfxVolume);
        }
        void Play(AudioSource source,AudioClip clip,Vector3? at=null)
        {
            source.Stop();
            source.clip=clip;
            source.spatialBlend=at.HasValue?1:0;
            if(at.HasValue)source.transform.position=at.Value;
            source.volume=SettingsManager.Current.sfxVolume*(source==noise?.12f:.91f);
            if(clip) source.Play();
        }
        void Speak(string key,Vector3? pos=null)
        {
            voice.Stop();
            QueueLine(key);
            StartCoroutine(WhenReady(key,++voiceTicket,false,pos));
        }
        void Splice(string key)
        {
            voiceTicket++;voice.Stop();splice.Stop();
            QueueLine(key);
            StartCoroutine(WhenReady(key,++spliceTicket,true,null));
        }
        System.Collections.IEnumerator WhenReady(string key,int ticket,bool board,Vector3? pos)
        {
            var anchor=pos.HasValue ? active : null;
            bool onBoard=BoardOpen;
            while(pending.Contains(key) || muted)yield return null;
            if(!isActiveAndEnabled || onBoard!=BoardOpen)yield break;
            if(board)
            {
                if(ticket==spliceTicket && BoardOpen)Play(splice,clips[key]);
            }
            else if(ticket==voiceTicket && !Speaking && (!pos.HasValue || (anchor && anchor==active)))
                StartLine(key,pos);
        }
        float StartLine(string key,Vector3? pos=null,float textSeconds=4.4f)
        {
            string who=key switch {
                "wood" or "bird" or "whistle" or "right" or "rode" or "seat" or "compass" or "thirteen" or "number" or "gone" or "forgot" or "sister" or "write"=>"Нора · рация",
                "call" or "gather" or "hand" or "run" or "alice"=>"Элис",
                "boardA1" or "boardA2" or "boardC1" or "boardC2" or "go"=>"У сходней",
                "t0" or "t1" or "t2" or "t3" or "t4"=>"Дежурный",
                _=>"Даниэль"};
            bool tapeLine=S.campRadioScene is "tape" or "replay";
            transmitting=who=="Нора · рация";
            VeilAudio.Receiver(voice,transmitting || tapeLine);
            if(transmitting) VeilAudio.PushToTalk(fx);
            Play(voice,clips[key],pos);
            float seconds=voice.clip ? voice.clip.length : textSeconds;
            if(English)who=who switch {"Нора · рация"=>"Nora · radio","Элис"=>"Alice","Дежурный"=>"Duty officer","У сходней"=>"Pier",_=>"Daniel"};
            chapter.dialogueManager.ShowTransientSubtitle(LineText(key),who,seconds);
            return seconds;
        }
        static readonly Dictionary<string,(string,float)[]> episodes=new()
        {
            ["trail"]=new[]{("wood",4f),("wind",4f),("bird",7f),("home",6f),("hope",5f),("whistle",4f)},
            ["list"]=new[]{("kids",4f),("berg",4f),("right",3f),("check",3f),("",.7f),("rode",3f),("yes",1f),("seat",3f)},
            ["compass"]=new[]{("L23",2.5f),("compass",3.3f)},
            // Step 2 is a footfall marker; only step 3 owns the breath. Keep both save indices.
            ["memory"]=new[]{("",.55f),("run",3f),("",0f),("",.85f),("left",4f),("",.85f),("thirteen",6f),("",.7f)},
            ["tape"]=new[]{("",.7f),("t0",6f),("t1",5f),("t2",5f),("t3",7f),("t4",3f),("",.55f),("alice",5f),("",.7f)},
            ["glitch"]=new[]{("number",5f),("",.55f),("gone",4f),("",.45f),("forgot",5f)},
            ["answer"]=new[]{("name",1f),("",.45f),("sister",3f),("",.55f),("write",2f)}
        };
        void Begin(string scene)
        {
            EndVoice();
            S.campRadioScene=scene;
            if(scene=="tape") S.campTapeStep=0;
            if(episodes.TryGetValue(scene=="replay"?"tape":scene,out var rows))QueuePair(rows,0);
            if(scene is "trail" or "glitch" or "compass") chapter.Score("Call");
            if(scene is "memory" or "tape") chapter.Score("Discovery");
            if(scene=="answer" || scene=="glitch")Save();
        }
        void EndVoice()
        {
            S.campRadioScene="";S.campRadioStep=0;
            voiceTicket++;
            tapeOpen=false;transmitting=false;started=false;remaining=0;voice.Stop();noise.Stop();
            if(visions.Length>3)visions[3].SetActive(false);
        }
        void TickVoice()
        {
            if (S.noraGlitchPending)
            {
                waited+=Time.deltaTime;
                if(!S.noraRustlePlayed && waited>=12){Fx("Static",.12f);S.noraRustlePlayed=true;Save();}
                if(chapter.mover.InteractDown && Time.frameCount!=lastVoiceFrame &&
                   UIOverlayGate.GetLastReleaseFrame(chapter.overlay)!=Time.frameCount)
                {
                    S.noraGlitchPending=false;Begin("answer");
                }
                return;
            }
            if(!Speaking)return;
            var scene=S.campRadioScene;
            var key=scene=="replay"?"tape":scene;
            if(!episodes.TryGetValue(key,out var rows)){EndVoice();return;}
            int step=Mathf.Max(0,scene=="tape"?S.campTapeStep:S.campRadioStep);
            if(step>=rows.Length)
            {
                EndVoice();
                switch(scene)
                {
                    case "list":Set("CampBoardRead");Save(NotebookSpread.Camp);BoardHint();break;
                    case "memory":Set("CampNotAbandonedHeard");Set("DockUnlocked");Fx("Wood");Save(NotebookSpread.Boathouse);break;
                    case "tape":Set("CampTapeHeard");Save(NotebookSpread.Boathouse);break;
                    case "glitch":S.noraGlitchPending=true;lastVoiceFrame=Time.frameCount;Save();break;
                    case "answer":Set("NoraNameRestored");Save();break;
                }
                return;
            }
            if(!started)
            {
                // Also covers restoration directly into an episode without Begin().
                QueuePair(rows,step);
                var (line,secs)=rows[step];
                if(pending.Contains(line) || chapter.school && chapter.school.Speaking)return;
                started=true;
                if(key=="tape")
                {
                    if(step<8 && !tapeOpen)
                    {
                        tapeOpen=true;
                        VeilAudio.PushToTalk(fx);
                        Play(noise,Resources.Load<AudioClip>("Chapter01/Static"));
                    }
                    if(step==6){Fx("Coat");Fx("Footsteps/Wood/1");} // Alice answers through the open doorway while leaving.
                    if(step==8){noise.Stop();VeilAudio.PushToTalk(fx,true);}
                }
                if(key=="memory")
                {
                    visions[3].SetActive(step<3);
                    if(step==2)Fx("Footsteps/Wood/1");
                }
                if(key=="glitch" && step==3)Fx("Static",.17f);
                // Keep all saved indices. Explicit silent rows replace the normal pause.
                bool gap=step+1<rows.Length && rows[step+1].Item1.Length==0;
                remaining=line=="" ? secs : StartLine(line,textSeconds:secs)+(gap ? 0 : .48f);
            }
            remaining-=Time.deltaTime;
            if(transmitting && !voice.isPlaying){VeilAudio.PushToTalk(fx,true);transmitting=false;}
            // An explicit gap owns its full duration; don't charge it the previous take's tail again.
            if(remaining>0 || (rows[step].Item1.Length!=0 && voice.isPlaying && remaining>-.5f))return;
            started=false;
            S.campRadioStep=step+1;
            if(scene=="tape")S.campTapeStep=step+1;
            if(scene is "tape" or "memory" or "answer" or "glitch" or "list") Save();
        }
        static readonly string[][] anchorLines={
            new[]{"call","boardA1"},
            new[]{"boardC2","gather","hand"},
            new[]{"boardA2","go","boardC1"}
        };
        bool SequenceReady(string[] keys)
        {
            foreach(var key in keys)if(!clips.ContainsKey(key))return false;
            return true;
        }
        void AnchorScene(int i,float t,ref int phase)
        {
            Vector3 pos=active.transform.position;
            if(i==0)
            {
                if(phase==0){Speak("call",pos);phase++;}
                if(phase==1 && t>=2.6f){Fx("RadioClick");Speak("boardA1",pos);phase++;}
            }
            if(i==1)
            {
                if(phase==0){Speak("boardC2",pos);phase++;}
                if(phase==1 && t>=2.45f){Speak("gather",pos);phase++;}
                if(phase==2 && t>=4.4f){Fx("Pickup");phase++;}
                if(phase==3 && t>=4.7f){Fx("Pickup",.26f);phase++;}
                if(phase==4 && t>=6){Speak("hand",pos);phase++;}
                if(phase==5 && t>=8.4f){Fx("Footsteps/Dirt/Boot1");phase++;}
            }
            if(i==2)
            {
                if(phase==0){Speak("boardA2",pos);phase++;}
                if(phase==1 && t>=2){Speak("go",pos);phase++;}
                if(phase==2 && t>=5){Fx("Coat");Fx("Horn",.2f);phase++;}
                if(phase==3 && t>=6.5f){Speak("boardC1",pos);Fx("Horn",.18f);phase++;}
            }
            AnimateEcho(i,t);
        }
        const float MontageDuration=12;
        float secondAt, thirdAt, montageEnd;
        string MontageText="";
        int segment=-1;
        string[] track;
        void StopMontage(){spliceTicket++;splice.Stop();segment=-1;MontageText="";}
        void Listen(char c)
        {
            if(preview>0)return;
            Splice(c=='A'?"boardA1":c=='B'?"boardC2":"boardC1");
            lastError=c=='A'?"boardA1":c=='B'?"boardC2":"boardC1";
        }
        void Montage(string order,string links)
        {
            StopMontage();
            voiceTicket++;voice.Stop();
            track=new string[3];
            for(int i=0;i<3;i++)
            {
                char c=order[i];
                bool ac=i<2 && order.Substring(i,2)=="AC";
                bool cb=i<2 && order.Substring(i,2)=="CB";
                track[i]=ac?"boardA":cb?"boardC":c=='A'?"boardA1":c=='B'?"boardC2":"boardC1";
            }
            // The joined CB recording already includes the shout from the fire.
            for(int i=1;i<track.Length;i++) if(track[i-1]=="boardC")track[i]="gather";
            foreach(var key in track)QueueLine(key);
            if(SequenceReady(track))TickMontage();
        }
        void TickMontage()
        {
            // Preserve the twelve-second scene but divide its pauses between the
            // actual takes. Wrong orders can put the longest recording last.
            if(segment<0)
            {
                float Length(int i) => clips[track[i]] ? clips[track[i]].length : 2f;
                float a=Length(0), b=Length(1), c=Length(2);
                float gap=Mathf.Max(.08f,(MontageDuration-a-b-c)/3);
                secondAt=a+gap;
                thirdAt=secondAt+b+gap;
                montageEnd=thirdAt+c+gap;
            }
            int next=preview<secondAt?0:preview<thirdAt?1:2;
            if(next==segment)return;
            segment=next;
            if(next>0)
            {
                string pair=S.campBoardSlots.Substring(next-1,2);
                if((pair!="AC" || S.campBoardLinks[next-1]!='K') && (pair!="CB" || S.campBoardLinks[next-1]!='U'))Fx("Static",.19f);
            }
            string key=track[next];
            Splice(key);
            MontageText=LineText(key);
        }
    }
}
