#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Tapasya.Combat;
using Tapasya.UI;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace Tapasya.Editor
{
    // Device events travel through PlayerInput, CombatInput and real HUD hit testing.
    // No attack, guard, dodge, jump or counter request is called by the recorder.
    [DefaultExecutionOrder(-1000)]
    public sealed class UnarmedInputRecording : MonoBehaviour
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const int PhaseFrames = 660;
        public string Folder { get; private set; }
        public int Frame => frame;
        ShastraCombatController player;
        EnemyAI enemy;
        ShastraMobileHUD hud;
        VisualElement root;
        Label caption;
        MediaEncoder encoder;
        RenderTexture target;
        Texture2D pixels;
        StreamWriter log;
        Camera cameraView;
        Vector3 origin, forward, right;
        Quaternion facing;
        int frame, phase = -1, parries, counters, blocks, chainStep, releaseAt = -1;
        string previousMove, action = "Ready", heldAction;
        bool running, parryPressed, sawAir;
        InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
        InputSettings.BackgroundBehavior oldBackground;
        readonly HashSet<string>[] moves = {new HashSet<string>(), new HashSet<string>()};
        readonly HashSet<string>[] proofs = {new HashSet<string>(), new HashSet<string>()};
        readonly int[] parryCounts = new int[2], counterCounts = new int[2];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBegin()
        {
            if(!SessionState.GetBool("UnarmedInput.Begin",false)) return;
            SessionState.SetBool("UnarmedInput.Begin",false);
            EditorApplication.delayCall += () => { if(Application.isPlaying) Begin(); };
        }

        public static string Begin()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter arena Play mode first.");
            var recording = new GameObject("Transient unarmed input recording").AddComponent<UnarmedInputRecording>();
            recording.Setup();
            return recording.Folder;
        }
        static void Set(object obj, string field, object value) => obj.GetType().GetField(field, Private).SetValue(obj,value);
        void Setup()
        {
            Folder = "Artifacts/UnarmedInputReview/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            Directory.CreateDirectory(Folder);
            File.WriteAllText("Artifacts/UnarmedInputReview/latest.txt", Path.GetFullPath(Folder));
            log = new StreamWriter(Folder + "/events.csv"); log.WriteLine("frame,path,event,move");
            player = FindFirstObjectByType<ShastraCombatController>();
            hud = FindFirstObjectByType<ShastraMobileHUD>();
            if (!player || !hud || !player.GetComponent<CombatInput>().enabled) throw new Exception("Live gameplay input and HUD required.");
            foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            var enemies = FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            enemy = enemies.First(e=>e.name.Contains("Swordsman"));
            foreach(var e in enemies) { e.enabled=false; e.gameObject.SetActive(e==enemy); }
            enemy.Health.maximum=10000; enemy.Health.RestoreFullHealth(); enemy.heavyAttackProbability=0;
            player.Interrupt(); player.Health.RestoreFullHealth();
            typeof(ShastraCombatController).GetMethod("SetWeaponMode",Private).Invoke(player,new object[]{true});
            player.Devotion.maximum=300;
            player.Devotion.Add(10000);
            origin=player.transform.position; facing=player.transform.rotation;
            forward=player.transform.forward; right=player.transform.right;
            PlaceEnemy(1.0f);
            oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            oldBackground=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground=true; Time.timeScale=1; Time.captureFramerate=30;
            var movementInput=player.GetComponent<StarterAssets.StarterAssetsInputs>();
            movementInput.cursorLocked=false; movementInput.cursorInputForLook=false;
            UnityEngine.Cursor.lockState=CursorLockMode.None; UnityEngine.Cursor.visible=true;
            cameraView=Camera.main;
            foreach(var b in cameraView.GetComponents<Behaviour>()) if(b!=cameraView && b.GetType().Name.Contains("CinemachineBrain")) b.enabled=false;
            cameraView.fieldOfView=40;
            root=hud.GetComponent<UIDocument>().rootVisualElement;
            caption=new Label(); caption.pickingMode=PickingMode.Ignore;
            caption.style.position=Position.Absolute; caption.style.top=70; caption.style.left=Length.Percent(23); caption.style.right=Length.Percent(23);
            caption.style.whiteSpace=WhiteSpace.Normal; caption.style.fontSize=20;
            caption.style.color=Color.white; caption.style.backgroundColor=new Color(.025f,.04f,.07f,.9f);
            caption.style.paddingLeft=14; caption.style.paddingRight=14; caption.style.paddingTop=9; caption.style.paddingBottom=9;
            caption.style.unityTextAlign=TextAnchor.MiddleCenter; root.Add(caption);
            target=new RenderTexture(1280,720,24); target.Create(); pixels=new Texture2D(1280,720,TextureFormat.RGBA32,false);
            encoder=new MediaEncoder(Path.GetFullPath(Folder+"/unarmed-both-input-paths.mp4"),new VideoTrackAttributes{width=1280,height=720,frameRate=new MediaRational(30),includeAlpha=false});
            player.onParry.AddListener(OnParry); player.onCounterStarted.AddListener(OnCounter); player.onBlock.AddListener(OnBlock);
            running=true; SessionState.SetString("UnarmedInput.Result","Recording");
            StartCoroutine(Capture());
        }
        void Mark(string message) { log.WriteLine($"{frame},{(phase==1?"HUD":"KeyboardMouse")},{message},{player.ActiveMoveName}"); log.Flush(); }
        void OnParry() { parries++; parryCounts[phase]++; Mark("PARRY from actual enemy hit"); releaseAt=frame+2; }
        void OnCounter() { counters++; counterCounts[phase]++; Mark("AUTOMATIC COUNTER"); }
        void OnBlock() { blocks++; Mark("BLOCK actual enemy hit"); }
        void PlaceEnemy(float distance)
        {
            var motor=enemy.GetComponent<CharacterController>(); motor.enabled=false;
            enemy.transform.SetPositionAndRotation(player.transform.position+forward*distance,Quaternion.LookRotation(-forward));
            motor.enabled=true; enemy.target=player;
            player.GetComponent<CombatTargeting>().FocusTarget(enemy.Health);
        }
        void ResetPhase()
        {
            enemy.enabled=false; enemy.Health.RestoreFullHealth(); player.Interrupt(); hud.ReleaseAll();
            var motor=player.GetComponent<CharacterController>(); motor.enabled=false;
            player.transform.SetPositionAndRotation(origin,facing); motor.enabled=true;
            player.Health.RestoreFullHealth(); PlaceEnemy(1);
            chainStep=0; parryPressed=false; sawAir=false; previousMove=null;
            Set(player,"parryReadyAt",0f); Set(player,"nextEnemyAttackAt",0f);
            Mark("START PATH");
        }
        Vector2 Point(string button)
        {
            if(phase==0) return new Vector2(Screen.width*.35f,Screen.height*.08f);
            var element=root.Q(button); var point=element.worldBound.center;
            if(element.resolvedStyle.display==DisplayStyle.None || root.panel.Pick(point)!=element) throw new Exception("HUD button not hittable: "+button);
            return new Vector2(point.x*Screen.width/root.worldBound.width,Screen.height-point.y*Screen.height/root.worldBound.height);
        }
        void Device(string name,bool down)
        {
            var mouse=Mouse.current; var keyboard=Keyboard.current;
            if(phase==1 || name=="lightButton" || name=="blockButton")
            {
                var state=new MouseState{position=Point(name)};
                if(down) state=state.WithButton(phase==0 && name=="blockButton"?MouseButton.Right:MouseButton.Left);
                InputSystem.QueueStateEvent(mouse,state);
            }
            else
            {
                var key=name=="heavyButton"?Key.E:name=="dodgeButton"?Key.LeftCtrl:Key.Space;
                using(StateEvent.From(keyboard,out var evt)) { keyboard[key].WriteValueIntoEvent(down?1f:0f,evt); InputSystem.QueueEvent(evt); }
            }
            Mark((down?"DOWN ":"UP ")+name);
        }
        void Press(string button,int hold=2)
        {
            if(heldAction!=null) throw new Exception("Overlapping input");
            Device(button,true); heldAction=button; releaseAt=frame+hold;
        }
        void Update()
        {
            DriveInputs();
            if(running) InputSystem.Update();
        }
        void DriveInputs()
        {
            if(!running) return;
            try
            {
                int nextPhase=frame/PhaseFrames;
                if(nextPhase>1) return;
                if(phase!=nextPhase) {phase=nextPhase; ResetPhase();}
                int f=frame%PhaseFrames;
                if(heldAction!=null && frame>=releaseAt) {Device(heldAction,false);heldAction=null;releaseAt=-1;}
                if(f<30) action="All unarmed moves | normal gameplay input";
                if(f==30) {action="Light combo: Light > Light > Light";Press("lightButton");chainStep=1;}
                if(chainStep==1 && player.ActiveMoveName=="FistHook" && player.ActionProgress>.2f && heldAction==null) {Press("lightButton");chainStep=2;}
                if(chainStep==2 && player.ActiveMoveName=="FistHookReturn" && player.ActionProgress>.2f && heldAction==null) {Press("lightButton");chainStep=3;}
                if(f==135) {action="Heavy: roundhouse kick";PlaceEnemy(1);Press("heavyButton");}
                if(f==210) {action="Guard: hold Block";Press("blockButton",40);}
                if(f==285) {action="Dodge roll";enemy.gameObject.SetActive(false);Press("dodgeButton");}
                if(f==390) {action="Jump";Press("jumpButton");}
                if(f==450)
                {
                    action="Timed Guard > parry > automatic counter kick";
                    enemy.gameObject.SetActive(true); PlaceEnemy(1.3f); enemy.ResetForSpawn(); enemy.target=player;
                    Set(player,"nextEnemyAttackAt",0f); Set(player,"parryReadyAt",0f); Set(player,"damageProtectedUntil",0f);
                }
                if(f>=450 && !parryPressed && enemy.CurrentState==EnemyAI.State.Attack && !player.IsBusy &&
                    enemy.animationBridge.TryReadProgress(out float progress,out _) && progress<enemy.hitTiming)
                {
                    var state=enemy.animationBridge.animator.GetCurrentAnimatorStateInfo(0);
                    var clips=enemy.animationBridge.animator.GetCurrentAnimatorClipInfo(0);
                    float duration=clips.Length>0?clips[0].clip.length/Mathf.Max(.01f,state.speed*state.speedMultiplier*enemy.animationBridge.animator.speed):1;
                    if((enemy.hitTiming-progress)*duration<=.20f) {Press("blockButton",18);parryPressed=true;}
                }
                if(f>580 && !player.IsBusy) enemy.enabled=false;
                if(f==625) ValidatePhase();
            }
            catch(Exception e) {Finish("FAIL: "+e);}
        }
        void LateUpdate()
        {
            if(!running) return;
            var focus=player.transform.position; focus.y=origin.y;
            cameraView.transform.position=focus-forward*1.2f+right*4.8f+Vector3.up*2.5f;
            cameraView.transform.LookAt(focus+forward*.65f+Vector3.up*1.05f);
            caption.text=$"UNARMED  |  {(phase==1?"HUD BUTTON CLICKS":"KEYBOARD + MOUSE")}\n{action}\n{(phase==1?"Clicking the visible HUD controls":"Light: mouse left  |  Heavy: E  |  Guard: mouse right  |  Dodge: Ctrl  |  Jump: Space")}";
            if(player.ActiveMoveName!=previousMove) {previousMove=player.ActiveMoveName;if(!string.IsNullOrEmpty(previousMove)){moves[phase].Add(previousMove);Mark("OBSERVED MOVE");}}
            if(player.IsBlocking) proofs[phase].Add("Guard");
            var motor=player.GetComponent<StarterAssets.ThirdPersonController>();
            if(frame%PhaseFrames>=390 && frame%PhaseFrames<450 && !motor.Grounded) sawAir=true;
            if(sawAir && motor.Grounded) proofs[phase].Add("Jump");
        }
        void ValidatePhase()
        {
            foreach(var move in new[]{"FistHook","FistHookReturn","FistKnee","FistRoundhouse","Dodge","CounterKick"})
                if(!moves[phase].Contains(move)) throw new Exception("Missing move on path "+phase+": "+move);
            if(!proofs[phase].Contains("Guard") || !proofs[phase].Contains("Jump") || parryCounts[phase]<1 || counterCounts[phase]<1)
                throw new Exception("Missing guard/jump/parry proof on path "+phase);
            Mark("PATH PASS");
        }
        IEnumerator Capture()
        {
            while(running)
            {
                yield return new WaitForEndOfFrame();
                if(!running) yield break;
                try
                {
                    var screen=ScreenCapture.CaptureScreenshotAsTexture(); Graphics.Blit(screen,target); Destroy(screen);
                    var old=RenderTexture.active; RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();RenderTexture.active=old;
                    if(!encoder.AddFrame(pixels)) throw new Exception("Encoder rejected frame");
                    if(frame==60 || frame==155 || frame==720 || frame==815 || player.IsCountering && frame%15==0)
                        File.WriteAllBytes(Folder+"/frame-"+frame.ToString("D4")+".png",pixels.EncodeToPNG());
                    if(++frame>=PhaseFrames*2) Finish("PASS: Both device-binding and HUD-pointer paths demonstrated LLL, heavy, guard, dodge, jump and a real enemy parry with automatic counter. 1320 frames at 30 FPS.");
                }
                catch(Exception e) {Finish("FAIL: "+e);}
            }
        }
        void Finish(string result)
        {
            running=false; InputSystem.onBeforeUpdate-=DriveInputs;
            encoder?.Dispose();encoder=null;log?.Dispose();log=null;
            Time.captureFramerate=0;
            InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput; InputSystem.settings.backgroundBehavior=oldBackground;
            File.WriteAllText(Folder+"/verification.txt",result);SessionState.SetString("UnarmedInput.Result",result);
            if(result.StartsWith("FAIL")) Debug.LogError(result); else Debug.Log(result);
            EditorApplication.isPlaying=false;
        }
        void OnDestroy()
        {
            InputSystem.onBeforeUpdate-=DriveInputs;
            encoder?.Dispose();log?.Dispose();Time.captureFramerate=0;
            if(player){player.onParry.RemoveListener(OnParry);player.onCounterStarted.RemoveListener(OnCounter);player.onBlock.RemoveListener(OnBlock);}
            if(target){target.Release();Destroy(target);}if(pixels)Destroy(pixels);
        }
    }
}
#endif
