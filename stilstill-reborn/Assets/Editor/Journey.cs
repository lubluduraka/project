using UnityEngine;
using Unity.Profiling;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Linq;
using UnityEditor.Animations;
using System.Collections.Generic;
using MistAndEcho.Player;
using MistAndEcho.Narrative;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;
using MistAndEcho.UI;
using System.IO;
public static partial class RebornChecks {
 public static void Route()
 {
     void StartRoute()
     {
         UnityEditor.SessionState.SetBool("Reborn.Camp",true);
         UnityEditor.SessionState.SetBool("Reborn.Route",true);
         if (Application.isBatchMode) { VeilPlay(); return; }
         Veil();
         UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
         UnityEditor.SessionState.SetBool(Flag,true);
         Debug.Log("ROUTE requesting Play Mode");
         UnityEditor.EditorApplication.isPlaying = true;
     }
     if (Application.isBatchMode) { StartRoute(); return; }
     double ready=UnityEditor.EditorApplication.timeSinceStartup + 4;
     void StartAfterImport()
     {
         if (UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating ||
             UnityEditor.EditorApplication.timeSinceStartup < ready) return;
         UnityEditor.EditorApplication.update -= StartAfterImport;
         StartRoute();
     }
     UnityEditor.EditorApplication.update += StartAfterImport;
 }
 static IEnumerator Journey(){
 Check(!string.IsNullOrEmpty(CheckpointSaveProbe.TestSavePath) && Path.GetFileName(CheckpointSaveProbe.TestSavePath) != CheckpointSaveProbe.DefaultSaveFileName, "No disposable slot");
 while(Time.frameCount<4 || !Application.isPlaying)yield return null;
 MainMenuSession.SkipMenuOnNextLoad=true;
 Application.runInBackground=true;
 var scene=SceneManager.LoadSceneAsync(Chapter01Builder.ScenePath);
 while(!scene.isDone||Time.timeSinceLevelLoad<.5f)yield return null;
 var c=Object.FindAnyObjectByType<ChapterOneController>();
 var cam=Camera.main.GetComponent<SimpleFollowCamera>();
 var player=c.mover.transform;
 var s=c.state;
 var camp=c.camp;
 cam.lockCursorInPlay=false;
 Cursor.lockState=CursorLockMode.None;
 Cursor.visible=true;
 Time.captureFramerate=24; System.IO.Directory.CreateDirectory("Logs/Camp");
 
 using var allocation = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
 void Frame(string id){
 if(id is "ArrivalCamp" or "DiningRoom" or "Pier" or "Fire" or "Shed" or "Desk" or "Glitch")
     Debug.Log($"PERF {id} drawCalls {UnityEditor.UnityStats.drawCalls} static {UnityEditor.UnityStats.staticBatches} dynamic {UnityEditor.UnityStats.dynamicBatches} alloc {allocation.LastValue}");
 if(Application.isBatchMode) CampShot(id);
 else ScreenCapture.CaptureScreenshot(Path.GetFullPath("Logs/Camp/"+id+".png"));
 }
 Check(c.mover.WalkSpeed == 2f && c.mover.SprintSpeed == 4.2f, "wrong serialized pace");
 Check(GameObject.Find("PolyHaven_Dressings"), "lost live dressing");
 Check(Physics.Raycast(new Vector3(230,2.4f,183),Vector3.down,out var hearth,.55f,~0,QueryTriggerInteraction.Ignore) && hearth.point.y >= 2.03f, "unprotected hearth");
 for(float z=139;z<=143;z+=.2f)
 Check(Physics.Raycast(new Vector3(232,2.1f,z),Vector3.down,.5f,~0,QueryTriggerInteraction.Ignore),"hole at dock "+z);
 Debug.Log("COLOR "+QualitySettings.activeColorSpace+" "+RenderSettings.ambientMode+" AA "+QualitySettings.antiAliasing+" lights "+QualitySettings.pixelLightCount);
 var actor=player.GetComponentInChildren<AshfallAnimation>();
 var animator=actor.GetComponent<Animator>();
 var controller=(AnimatorController)animator.runtimeAnimatorController;
 var tree=controller.layers[0].stateMachine.defaultState.motion as BlendTree;
 Check(tree && tree.blendParameter=="Speed" && tree.children.Select(child=>child.threshold).SequenceEqual(new[]{0f,2f,4.2f}),"locomotion");
 foreach(var child in tree.children){
     var events=UnityEditor.AnimationUtility.GetAnimationEvents((AnimationClip)child.motion);
     var boots=events.Where(e=>e.functionName=="BootContact").ToArray();
     Check(child.threshold==0 ? boots.Length==0 : boots.Length==2 && boots[0].intParameter!=boots[1].intParameter,"boot cycle "+child.motion.name);
 }
 var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
 var properties=new MaterialPropertyBlock();
 Check(actor.GetComponent<AshfallBlink>().enabled,"eye atlas not bound");
 var leftBoot=player.Find("Boot L").GetComponent<AudioSource>();
 var rightBoot=player.Find("Boot R").GetComponent<AudioSource>();
 var banks=new HashSet<string>();
 var contacts=new HashSet<AudioSource>();
 var footfalls=player.GetComponent<FootstepFoley>();
 var tip=actor.GetComponentsInChildren<Transform>().First(b=>b.name=="middle.tip.R");
 int pickups=0; bool cancelled=false;
 c.sensor.ReachCancelled+=()=>cancelled=true;
 c.sensor.Interacted+=(target,root)=>{
     if(target is not MistAndEcho.Evidence.EvidencePickupInteractable && target is not SchoolPoint {clue:SchoolClue.FallenToken})return;
     float height=tip.position.y-actor.transform.position.y;
     Debug.Log($"ROUTE Pickup {root.name} fingers {height:F3}m");
     Check(height<.24f,"pickup committed before hand contact: "+height);
     pickups++;
 };
 bool strideTest=false, suppressTest=false; int consecutive=0; float cycle=-1; AudioSource previousFoot=null;
 int upShifts=0, downShifts=0;
 int steps=0;
 var speeds=new HashSet<string>();
 float lastImpact=-1;
 void Portrait(string id,float side,float front,float height,float targetHeight){
     if(!Application.isBatchMode)return;
     var lens=Camera.main.transform;
     var start=lens.position;var rot=lens.rotation;
     var aim=player.position+Vector3.up*targetHeight;
     var offset=player.forward*front+player.right*side+Vector3.up*(height-targetHeight);
     if(Physics.Linecast(aim,aim+offset,~0,QueryTriggerInteraction.Ignore)) offset-=2*side*player.right;
     if(Physics.Linecast(aim,aim+offset,out var hit,~0,QueryTriggerInteraction.Ignore)) offset=offset.normalized*Mathf.Max(.45f, hit.distance-.15f);
     lens.position=aim+offset;
     lens.LookAt(aim);
     try { Frame(id); } finally { lens.SetPositionAndRotation(start,rot); }
 }
 bool sawBlink=false;
 foreach(string bank in new[]{"Dirt","Grass","Gravel","Stone","Wood","Water"})
 {
     var clips=Resources.LoadAll<AudioClip>("Footsteps/"+bank);
     Check(clips.Length>=5, "Foley bank: "+bank);
     foreach(var clip in clips) banks.Add(UnityEditor.AssetDatabase.GetAssetPath(clip));
 }
 var surfaces=new HashSet<string>();
 void TrackFoot(AudioSource source)
 {
     Check(!suppressTest && c.mover.IsGrounded && c.mover.CurrentHorizontalSpeed>=.2f,"airborne or idle contact");
     Check(source.clip && (source==leftBoot || source==rightBoot),"missing foot source");
     contacts.Add(source);
     if(strideTest){
         var phase=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
         if(previousFoot){
             Check(previousFoot!=source,"non-alternating contact during blend");
             Check(phase-cycle is >.22f and <.79f,"phase gap "+(phase-cycle));
         }
         previousFoot=source;cycle=phase;consecutive++;
     }
     var path=UnityEditor.AssetDatabase.GetAssetPath(source.clip);
     Check(source.spatialBlend>.5f && source.outputAudioMixerGroup && source.outputAudioMixerGroup.name=="SFX" && banks.Contains(path), "Foley routing: "+path);
     var surface=path.Split('/')[4];
     if(surfaces.Add(surface)) Debug.Log("FOLEY "+surface+" "+player.position+" "+source.name+" "+source.clip.name);
     if(Time.time-lastImpact<.095f)throw new System.InvalidOperationException("double footfall: "+source.name);
     lastImpact=Time.time;
     steps++;
 }
 footfalls.Footfall+=TrackFoot;
 var previous=player.position;
 float metres=0, largest=0;
 int frame=Time.frameCount;
 void Trace(){
 if(Time.frameCount==frame)return;

 if(!sawBlink){
     skin.GetPropertyBlock(properties);
     if(properties.GetTexture("_MainTex")?.name=="Blink"){
         sawBlink=true;
         Portrait("Lids",.14f,1.14f,1.56f,1.47f);
     }
 }
 float speed=animator.GetFloat("Speed");
 if(speed>.4f && speed<1.6f && speeds.Add("Start"))Portrait("Start",2.45f,.85f,.95f,.95f);
 if(speed>4 && speeds.Add("Jog"))Portrait("Jog",2.5f,.22f,.75f,.82f);
 if(player.position.z > -145 && speed>1.92f && speed<2.08f && !c.mover.IsSprinting && speeds.Add("Walk"))Portrait("Walk",2.45f,.9f,.76f,.89f);
 if(player.position.z > -145 && speed<.08f && speeds.Contains("Jog") && speeds.Add("Brake"))Portrait("Brake",2.45f,.8f,.94f,.94f);
 if(c.mover.IsTurningInPlace && speeds.Add("Turn"))Portrait("Turn",2.35f,.86f,1.2f,.96f);
 if(player.position.x is >28 and <30 && speeds.Add("Bridge"))Frame("Bridge");
 if(player.position.x is >44 and <46 && speeds.Add("Hill"))Frame("Hill");
 if(player.position.x is >240 and <242 && speeds.Add("Span"))Frame("Span");
 float step=Vector3.Distance(previous,player.position);
 Check(step<.42f+.18f*(Time.frameCount-frame) && c.mover.enabled && player.GetComponent<CharacterController>().enabled, "Discontinuity "+previous+" -> "+player.position);
 largest=Mathf.Max(largest,step/(Time.frameCount-frame));metres+=step;previous=player.position;frame=Time.frameCount;
 }
 bool Has(string key)=>s.HasStoryFlag(key);
 IEnumerator Wait(float sec){float end=Time.time+sec;while(Time.time<end){if(player) Trace();yield return null;}}
 IEnumerator Press(Key key){Keys(key);yield return Wait(.12f);Keys();yield return Wait(.15f);}
 IEnumerator Walk(params float[] path){
 for(int i=0;i<path.Length;i+=2){
 var point=new Vector2(path[i],path[i+1]);
 Vector2 Delta()=>point-new Vector2(player.position.x,player.position.z);
 var end=Time.time+Delta().magnitude+3;
 while(Delta().magnitude>.18f){
 Trace();Check(Time.time<end,"BLOCK "+player.position+" to "+point+" goal "+c.currentObjective);
 cam.yaw=Mathf.Atan2(Delta().x,Delta().y)*Mathf.Rad2Deg;
 if(Delta().magnitude<.8f)Keys(Key.W);else Keys(Key.W,Key.LeftShift);
 yield return null;
 }
 }
 Keys();yield return Wait(.35f);
 Debug.Log("WALK "+player.position+" "+c.currentObjective);
 }
 IEnumerator Use(float yaw,float hold=0,bool q=false,string shot=null){
 cam.yaw=yaw;Keys(q?new[]{Key.Q}:new Key[0]);yield return Wait(.38f);
 Debug.Log("USE "+player.position+" "+c.sensor.CurrentTarget+" "+c.sensor.CurrentTarget?.GetPromptText());
 if(shot!=null)Frame(shot);
 Keys(q?new[]{Key.Q,Key.E}:new[]{Key.E});yield return Wait(.13f);
 while(c.sensor.IsApproaching){Trace();yield return null;}
 if(hold>0){yield return Wait(.45f);if(shot!=null)Frame(shot+"Hold");
 if(shot=="Shed"){
     var lens=Camera.main;
     var grip=lens.WorldToViewportPoint(camp.handle.position);
     var torso=lens.WorldToViewportPoint(player.position+Vector3.up*1.14f);
     Debug.Log($"ROUTE handle {grip} torso {torso}");
     var lever=camp.handle.Find("EchoLever");
     Check(lever && lever.gameObject.activeInHierarchy && lever.GetComponentInChildren<Renderer>().enabled,"inactive handle");
     Check(grip.y is >.1f and <.9f && grip.z>0 && grip.x is >.1f and <.9f && Mathf.Abs(grip.x-torso.x)>.075f,"locker handle obstructed");
 }
 yield return Wait(Mathf.Max(0,hold-.45f));}
 Keys();yield return Wait(.42f);
 }
 var remote=c.school.GetComponentInChildren<SchoolPoint>();
 Check(remote && !c.sensor.WithinReach(remote.GetComponent<Collider>(),remote.transform),"out of range school contact");
 var host=Object.FindAnyObjectByType<MistAndEcho.UI.MainMenuController>();
 const string longLine="Три дня назад пришло письмо. От кого? Я ведь знаю этот почерк. Папа здесь всегда глушил мотор. Дальше мы катились молча. В детстве я думал, до того берега день плыть.";
 void VerifyHud(bool hidden=false,bool requirePair=false){
    Check(host && host.Root!=null && host.Root.Query<VisualElement>("chapter-hud").ToList().Count==1,"HUD");
    var hud=host.Root.Q("chapter-hud");
    Check((hud.resolvedStyle.display==DisplayStyle.None)==hidden,"HUD menu state");
    if(hidden)return;
    Check(hud.Q("notebook-badge")!=null,"no independent notebook badge");
    foreach(var label in hud.Query<Label>().ToList()){
        if(label.resolvedStyle.display==DisplayStyle.None || label.resolvedStyle.opacity<=0 || label.worldBound.width<1)continue;
        var b=label.worldBound;var screen=hud.worldBound;
        Check(b.xMin>=screen.xMin-1 && b.xMax<=screen.xMax+1 && b.yMin>=screen.yMin-1 && b.yMax<=screen.yMax+1,"HUD bounds: "+label.name+" "+b);
    }
    var hint=hud.Q("prompt");var sub=hud.Q("subtitle");
    bool pair=hint!=null && sub!=null && hint.resolvedStyle.display!=DisplayStyle.None && sub.resolvedStyle.display!=DisplayStyle.None && hint.resolvedStyle.opacity>.05f && sub.resolvedStyle.opacity>.05f;
    if(requirePair) Check(pair && sub is Label line && line.text.Contains(longLine) && sub.worldBound.height>50 && hint.worldBound.width>10,"missing wrapped subtitle or prompt");
    if(pair) Check(!hint.worldBound.Overlaps(sub.worldBound),"prompt overlaps subtitle");
 }
 VerifyHud();
 if(Application.isBatchMode){
 var lens=Camera.main.transform;
 var start=lens.position;var rot=lens.rotation;
 lens.position=player.position+player.forward*1.52f+Vector3.up*1.56f;
 lens.LookAt(player.position+Vector3.up*1.48f);
 Frame("Daniel");
 Portrait("Profile",1.38f,.34f,1.57f,1.45f);
 lens.SetPositionAndRotation(start,rot);
 }
 void Detail(string id,Vector3 position,Vector3 look){
     if(!Application.isBatchMode)return;
     var camera=Camera.main.transform;
     var pos=camera.position;var rot=camera.rotation;
     try { camera.position=position;camera.LookAt(look); Frame(id); }
     finally { camera.SetPositionAndRotation(pos,rot); }
 }
 Frame("LastBus");
 yield return Walk(-1.5f,-156.3f);
 VerifyHud();
 if(Application.isBatchMode){
 var hudRenderer=host.GetComponent<PanelRenderer>();
 Check(hudRenderer && hudRenderer.panelSettings,"missing panel");
 var panel=hudRenderer.panelSettings;
 var oldTarget=panel.targetTexture;
 foreach(int h in new[]{720,1080,1440}){
 int w=h*16/9;
 var rt=RenderTexture.GetTemporary(w,h,24);
 try {
 panel.targetTexture=rt;
 cam.yaw=-90;
 Check(c.dialogueManager.ShowTransientSubtitle(longLine,"Даниэль",2f),"test line rejected");
 yield return Wait(.34f);
 VerifyHud(requirePair:true);
 host.ShowPauseMenu();
 int after=Time.frameCount+4;while(Time.frameCount<after)yield return null;
 VerifyHud(true);host.HideMenu();yield return Wait(.34f);VerifyHud(requirePair:true);
 // This overlay normally draws over the game. Remove the pause frame left in the detached target.
 var active=RenderTexture.active;RenderTexture.active=rt;
 GL.Clear(true,true,Color.clear);RenderTexture.active=active;
 host.Root.MarkDirtyRepaint();yield return null;yield return null;
 Debug.Log($"HUD {w}x{h} {host.Root.Q("chapter-hud").worldBound} pause PASS");
 var old=RenderTexture.active;RenderTexture.active=rt;
 var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);
 tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
 System.IO.File.WriteAllBytes("Logs/Camp/Hud"+h+".png",tex.EncodeToPNG());
 Object.Destroy(tex);RenderTexture.active=old;
 } finally { panel.targetTexture=oldTarget;RenderTexture.ReleaseTemporary(rt); }
 }
 }
 yield return Use(-90,0,false,"Arrival");
 Check(c.IsNoteOpen && Has("LetterRead"),"Letter");Frame("Letter");yield return Wait(.4f);Portrait("Reading",-1.22f,.52f,1.54f,1.25f);yield return Press(Key.Escape);
 yield return Walk(0,-155,0,-151);
 suppressTest=true;actor.BootContact(1);actor.BootContact(0);yield return Wait(.18f);suppressTest=false;
 cam.yaw=12;Keys(Key.W);yield return Wait(.65f);
 strideTest=true;
 for(int lap=0;lap<2;lap++){
     Check(animator.GetFloat("Speed") is >1.87f and <2.16f,"not walking");
     Keys(Key.W,Key.LeftShift);yield return Wait(1.05f);
     Check(animator.GetFloat("Speed")>4,"did not enter jog");upShifts++;
     Keys(Key.W);yield return Wait(.98f);
     Check(animator.GetFloat("Speed") is >1.87f and <2.16f,"did not return to walk");downShifts++;
 }
 strideTest=false;Keys();
 Check(consecutive>=12,"insufficient continuous contacts");
 Debug.Log($"ROUTE contacts {consecutive} alternating across {upShifts} up/{downShifts} down transitions");
 yield return Walk(4,-136,7,-130,11,-120,13,-110);
 Frame("Road");
 yield return Walk(10,-100,1,-86,-8,-73,-11,-63,-8,-53,-2,-42,0,-30,1,-17,4,-4,1,18,1,29);
 Frame("Square"); Check(Has("RoadMemory"),"road memory");
 yield return Walk(1,33,6,42,6,46,5.5f,48,5.5f,51,4.5f,51.83f);
 yield return Use(0,.35f,true,"Nursery");
 Check(c.echoCabinet.isOpened,"drawer");
 yield return Walk(4.75f,51.83f);
 cam.yaw=0;yield return Wait(.38f);Keys(Key.E);yield return Wait(.12f);
 float reachEnd=Time.time+3;
 while(!animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Pickup") && Time.time<reachEnd)yield return Wait(.042f);
 Check(c.sensor.IsApproaching,"pickup not started");
 cancelled=false;Keys(Key.S);yield return Wait(.12f);Keys();yield return Wait(.42f);
 Check(cancelled && pickups==0 && !c.sensor.IsApproaching && !c.inventory.HasItem(c.batteryItem) && !c.inventory.HasItem("alice_drawing") && !animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Pickup"),"pickup cancel");
 yield return Walk(4.75f,51.83f);yield return Use(0);yield return Walk(4.15f,51.83f);yield return Use(0);
 Check(c.inventory.HasItem("alice_drawing")&&c.inventory.HasItem(c.batteryItem),"pickups");
 yield return Walk(5.5f,51,5.5f,48.5f,7.5f,48.5f,7.5f,46.9f);
 yield return Use(90,0,false,"Radio");
 Check(c.radio.isPowered,"radio");
 yield return Wait(3); Frame("Call");
 var pilot=c.radio.transform.Find("PilotLight");
 Check(pilot && pilot.gameObject.activeInHierarchy,"radio pilot missing");
 Detail("RadioDetail", pilot.position-c.radio.transform.forward*.49f+Vector3.up*.18f+c.radio.transform.right*.24f,c.radio.transform.position);
 Detail("DrawingDetail",new(3.55f,1.58f,48.26f),new(3.55f,1.58f,49.67f));Portrait("Listening",-1.42f,1.05f,1.65f,1.37f);yield return Wait(29);
 yield return Walk(7.5f,48.5f,5.55f,48.5f,5.72f,45.7f,5.72f,42.1f,6,38,10,33,13,30,19,29,25.8f,29);
 Check(Has("Chapter1Complete"),"Chapter I");
 cam.yaw=90;Keys(Key.Q);yield return Wait(.25f);Keys();yield return Wait(5.85f);Frame("Crossing");
 yield return Walk(34.15f,29,42,29,45,29,57,29,61,30,67,31.9f,71,35,71,41.55f,62,41.5f,61.91f,42.38f);
 yield return Use(0,2.1f,true,"Drawing");
 Check(Has("SchoolSignature"),"drawing");
 yield return Walk(62,41.6f,66.3f,41.6f,66.3f,44.82f,64.16f,44.82f,64.16f,49.75f);
 cam.yaw=-90;yield return Wait(.3f);Frame("Desk");
 Keys(Key.Q,Key.E);yield return Wait(.78f);Frame("DeskHold");
 float deskLimit=Time.time+5;
 while(!Has("SchoolDrawerOpened") && Time.time<deskLimit){
 Check(c.school.ActionProgress<1f,"premature full hold");Trace();yield return null;}
 Keys();yield return Wait(.6f);
 Check(Has("SchoolDrawerOpened"),"desk");
 yield return Use(-120);Check(Has("SchoolTokenRecovered"),"token");
 yield return Use(-90,2.5f,true);Check(Has("SchoolSurname"),"surname");
 yield return Walk(64.15f,49.75f,64.15f,54.89f,62.49f,55.25f);
 yield return Use(0,2.1f,true);Check(Has("SchoolClass"),"class");
 yield return Walk(62.49f,54.77f,71,54.71f,71,50.23f,77.18f,50.23f,77.18f,51.58f);
 yield return Use(0,2.2f,true,"Register");Check(Has("AliceConfirmed"),"register");
 yield return Wait(27);
 yield return Walk(77.18f,50.18f,71,50.2f,71,60.46f,66.83f,60.46f,66.83f,58.74f);
 yield return Use(180,1.5f,true);Check(Has("SchoolSwallow"),"swallow");
 yield return Walk(66.83f,61,72.09f,63.4f);
 yield return Use(0,2.2f,true,"Gate");Check(Has("SchoolGateOpen"),"gate");
 yield return Walk(71,67,71,72,75,77,87,79,96,87,107,90); Frame("Ravine");
 cam.yaw=90; yield return Wait(.4f);Frame("LakeSign");
 yield return Walk(96,87,107,90);
 yield return Walk(118,87,129,91,134,91);Frame("CampSign"); Check(Has("RavineMemory"),"trail memory");
 yield return Walk(143,91,150,91,162,103,166,117,181,128,184,130,203,144,217,154,221,155,221,156.7f);
 yield return Use(0,0,false,"ArrivalCamp");Detail("RollDetail",new(220.45f,3.14f,157.35f),new(220.45f,3.15f,158.5f));
 yield return Wait(30);Check(Has("CampBoardRead"),"list");
 yield return Walk(216,155,202,166,190,175,190,181.6f);
 yield return Use(0,9,true,"Dining");Check(camp.Count==1,"A");
 cam.yaw=180;yield return Wait(.35f);Frame("DiningRoom");
 Detail("DiningDetail",new(190.9f,3.37f,181.4f),new(193,2.77f,187));
 Detail("CabinDetail",new(214,3.45f,158),new(221,3.6f,168));
 yield return Walk(190,176,204,163,216,154,227,150,232,146,232.2f,138.65f);
 yield return Use(180,11,true,"Pier");Check(camp.Count==2,"C");
 yield return Walk(232,146,232,170,233,181);
 yield return Use(0,12,true,"Fire");Check(camp.Count==3,"B");
 yield return Use(0,1);Check(Has("MikkelWhistleRecovered"),"M");
 yield return Walk(233,175,232,160,226,155,221,155,221,156.7f);
 yield return Use(0);Check(camp.BoardOpen,"board");Frame("Board");yield return Wait(.4f);
         IEnumerator Move(int count)
        {
            for(int i=0;i<Mathf.Abs(count);i++)yield return Press(count<0?Key.A:Key.D);
        }
        for(int i=0;i<3;i++)
        {
            if(i!=0)yield return Move(-2);
            yield return Press(Key.E);yield return Move(3);yield return Press(Key.E);
        }
        yield return Move(1);yield return Press(Key.E);
        yield return Move(1);yield return Press(Key.E);yield return Press(Key.E);yield return Move(1);

        yield return Wait(.3f);
        Check(s.campBoardSlots=="ACB" && s.campBoardLinks=="KU","Board input "+s.campBoardSlots+" "+s.campBoardLinks);
        Frame("BoardSolved");
        Keys(Key.Q,Key.E);yield return Wait(1);Keys();
 // The montage starts after asynchronous prefetch. Verify both ordering and minimum duration.
 float montageStart=Time.time, loadDeadline=Time.realtimeSinceStartup+14;
 yield return Wait(11.5f);
 Check(!Has("CampSequenceSolved") && !Has("DockUnlocked"), "Q6 skipped part of the montage");
 while(!Has("CampSequenceSolved") && Time.realtimeSinceStartup<loadDeadline && Time.time-montageStart<30)
 {
     Check(camp.BoardOpen && !Has("DockUnlocked"), "Q6 left the board out of order");
     Trace(); yield return null;
 }
 Debug.Log($"ROUTE montage + prefetch {Time.time-montageStart:F2}s");
 Check(Has("CampSequenceSolved") && !Has("DockUnlocked") && s.campRadioScene=="memory", "Q6 must finish before the memory");
 var memoryEnd=Time.time+40;
 while(!Has("DockUnlocked") && Time.time<memoryEnd)yield return Wait(.1f);
 Check(Has("DockUnlocked") && Has("CampNotAbandonedHeard"),"Q6 memory");
 yield return Walk(221,155,227,150,232,146,232,139,233.22f,138.12f);
 Detail("BankDetail",new(232,1.74f,136),new(229.6f,1.05f,134));
 yield return Use(75,4.2f,true);Check(!camp.stops.activeSelf,"span");
 yield return Walk(241,138,249.4f,138,251,138,253.5f,141.12f);
 yield return Use(0,2.3f,true,"Shed");Check(Has("CampLockerOpen"),"lock");
 Frame("OpenLocker"); Detail("BoatDetail",new(249.8f,3.8f,138.9f),new(253.5f,2.2f,136));
 yield return Walk(252.79f,141.25f);yield return Use(0,.9f);Check(Has("StationRouteOpen"),"map");
 yield return Walk(253.48f,141.28f);yield return Use(0,1);Check(Has("TapeRecovered"),"tape");
 yield return Walk(256.5f,142.3f,256.5f,147,263,171);
 var tapeEnd=Time.time+70;
 while(!s.noraGlitchPending && Time.time<tapeEnd)yield return Wait(.1f);
 Check(Has("CampTapeHeard") && s.noraGlitchPending,"glitch");Frame("Glitch");yield return Wait(.35f);
 yield return Press(Key.E);yield return Wait(15);Check(Has("NoraNameRestored"),"answer");
 yield return Walk(267,182);Check(Has("Chapter5Ready"),"end");Frame("Departure");
 yield return Wait(.4f);
 Debug.Log("ROUTE animations: "+string.Join(", ",speeds)+" blink="+sawBlink);
 Check(sawBlink && speeds.Contains("Walk") && speeds.Contains("Jog") && speeds.Contains("Brake"),"locomotion samples");
 Check(pickups==3,"missing pickups: "+pickups);
 footfalls.Footfall-=TrackFoot;
 Debug.Log($"FOLEY {steps} contacts: {string.Join(", ",surfaces)}");
 Check(steps>350 && contacts.Count==2 && surfaces.Count==6, "No alternating foley across terrain");
 Debug.Log($"I-IV WALK PASS {metres:F1} m max {largest:F3} m/frame");
 // The uninterrupted route ends here; exercise overlays and a reload separately.
 yield return Press(Key.Tab);Check(c.IsNotebookOpen,"notebook did not open");
 yield return Wait(1.1f);
 yield return Press(Key.Home);yield return Wait(.7f);Check(s.notebookPlace=="Arrival","Home");
 yield return Press(Key.N);yield return Wait(.7f);Check(s.notebookPlace!="Arrival","next unread");
 yield return Press(Key.End);yield return Wait(.7f);Check(s.notebookPlace=="Boathouse","End");
 // Wait on the same clock as the page curl, not the accelerated walk clock.
 IEnumerator SettlePage(){
     float until = Time.unscaledTime + .8f;
     while (Time.unscaledTime < until) yield return null;
     yield return null;
 }
 yield return Press(Key.A);yield return SettlePage();
 Check(s.notebookPlace=="CampCase","evacuation spread");Frame("Journal");yield return Wait(.33f);
 yield return Press(Key.D);yield return SettlePage();Frame("BoatNotes");yield return Wait(.25f);
 yield return Press(Key.Tab);Check(!c.IsNotebookOpen,"notebook did not close");VerifyHud();
 for(int i=0;i<2;i++){
    host.ShowPauseMenu();int until=Time.frameCount+6;while(Time.frameCount<until)yield return null;
    VerifyHud(true);if(i==0){Frame("Pause");yield return null;yield return null;}
    host.HideMenu();yield return Wait(.35f);VerifyHud();
 }
 yield return Press(Key.F5);Frame("Saved");yield return Wait(.4f);
 Keys(Key.F9);var limit=Time.realtimeSinceStartup+15f;
 while(c){Check(Time.realtimeSinceStartup<limit,"F9 failed");yield return null;}
 Keys();while(Time.timeSinceLevelLoad<.7f)yield return null;
 c=Object.FindAnyObjectByType<ChapterOneController>();host=Object.FindAnyObjectByType<MainMenuController>();
 Check(c && c.state.HasStoryFlag("Chapter5Ready") && c.state.HasStoryFlag("NoraNameRestored"),"F9 lost Chapter V");
 VerifyHud(); Debug.Log("HUD reload and spreads PASS");
 MainMenuSession.SkipMenuOnNextLoad=false;
 var menuScene=SceneManager.LoadSceneAsync(Chapter01Builder.ScenePath);
 while(!menuScene.isDone || Time.timeSinceLevelLoad<1.2f)yield return null;
 host=Object.FindAnyObjectByType<MainMenuController>();
 if(Application.isBatchMode)host.ShowMainMenu();
 yield return Wait(.7f);Check(host.IsOpen && !host.IsPauseMode,"menu not open");
 Check(Vector3.Distance(Camera.main.transform.position,new Vector3(3.55f,1.42f,-162.85f))<.5f,"menu camera");
 Frame("Menu");yield return Wait(.4f);
 }
}