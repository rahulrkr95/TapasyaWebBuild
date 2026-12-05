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

namespace Tapasya.Editor
{
    [DefaultExecutionOrder(-1000)]
    public sealed class CombatMovesInputRecording : MonoBehaviour
    {
        sealed class Entry
        {
            public string title, kind, sequence;
            public Vector2 direction;
            public CombatMove[] moves;
            public bool unarmed;
        }
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const int Width=1280, Height=720;
        public string Folder { get; private set; }
        public int Frame => frame;
        ShastraCombatController player;
        EnemyAI enemy;
        ShastraMobileHUD hud;
        VisualElement root;
        Label caption;
        Camera view;
        MediaEncoder encoder;
        RenderTexture target;
        Texture2D pixels;
        StreamWriter events;
        Touchscreen joystickDevice;
        Vector2 joystickPoint;
        Vector3 origin, forward, right, cameraPosition;
        Quaternion facing, cameraRotation;
        CombatStyle originalStyle, counterStyle;
        CombatMove originalAdditionalCounter;
        RuntimeAnimatorController originalController, recordingController;
        UnityEditor.Animations.AnimatorController recordingBase;
        readonly List<Entry> entries=new List<Entry>();
        readonly HashSet<string> observed=new HashSet<string>();
        readonly List<string> proofs=new List<string>();
        int mode, path, index=-1, frame, videoFrame, entryStart, nextAt=-1, chainStep, releaseAt=-1, actionFrame, parries, counters;
        int previousUnlocks, previousCaptureRate;
        float previousScale, maxCameraAngle;
        bool running, started, sawGuard, sawAir, parryPressed, joystickHeld, touchButtonHeld;
        string heldButton, previousMove;
        InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        InputSettings.BackgroundBehavior previousBackground;
        Entry Current => index>=0 && index<entries.Count?entries[index]:null;
        string Mode => mode==0?"UNARMED":"ARMED";
        string PathName => path==0?"KEYBOARD + MOUSE":"HUD BUTTONS";

        public static string Begin()
        {
            if(!Application.isPlaying) throw new InvalidOperationException("Enter the melee arena first.");
            var r=new GameObject("Transient separate combat input videos").AddComponent<CombatMovesInputRecording>();
            try {r.Setup();} catch(Exception e){r.Fail(e);throw;}
            return r.Folder;
        }
        static void Set(object obj,string field,object value)=>obj.GetType().GetField(field,Private).SetValue(obj,value);
        void Setup()
        {
            Folder="Artifacts/SeparateCombatVideos/"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            mode=SessionState.GetInt("SeparateCombatVideos.StartMode",0);path=SessionState.GetInt("SeparateCombatVideos.StartPath",0);
            SessionState.SetInt("SeparateCombatVideos.StartMode",0);SessionState.SetInt("SeparateCombatVideos.StartPath",0);
            Directory.CreateDirectory(Folder);File.WriteAllText("Artifacts/SeparateCombatVideos/latest.txt",System.IO.Path.GetFullPath(Folder));
            events=new StreamWriter(Folder+"/events.csv");events.WriteLine("frame,videoFrame,mode,path,entry,event,move");
            player=FindFirstObjectByType<ShastraCombatController>();hud=FindFirstObjectByType<ShastraMobileHUD>();
            if(!player || !hud || !player.GetComponent<CombatInput>().enabled)throw new Exception("Real input handler and HUD required.");
            foreach(var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None))wave.enabled=false;
            var enemies=FindObjectsByType<EnemyAI>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            enemy=enemies.First(e=>e.name.Contains("Swordsman"));
            foreach(var e in enemies){e.enabled=false;e.gameObject.SetActive(e==enemy);}
            enemy.Health.maximum=10000;enemy.Health.RestoreFullHealth();enemy.heavyAttackProbability=0;
            player.Interrupt();player.Health.RestoreFullHealth();
            player.animationBridge.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var animator=player.animationBridge.animator;
            originalController=animator.runtimeAnimatorController;
            var originalOverrides=originalController as AnimatorOverrideController;
            var source=(UnityEditor.Animations.AnimatorController)(originalOverrides?originalOverrides.runtimeAnimatorController:originalController);
            recordingBase=Instantiate(source);recordingBase.layers=source.layers;
            if(originalOverrides)
            {
                var overrides=new List<KeyValuePair<AnimationClip,AnimationClip>>();originalOverrides.GetOverrides(overrides);
                var fresh=new AnimatorOverrideController(recordingBase);fresh.ApplyOverrides(overrides);recordingController=fresh;
            }
            else recordingController=recordingBase;
            animator.runtimeAnimatorController=recordingController;animator.Rebind();animator.Update(0);
            typeof(ShastraCombatController).GetMethod("SetWeaponMode",Private).Invoke(player,new object[]{false});
            player.Devotion.maximum=300;
            player.Devotion.Add(10000);
            origin=player.transform.position;facing=player.transform.rotation;forward=player.transform.forward;right=player.transform.right;
            previousUnlocks=PlayerPrefs.GetInt("Tapasya.ComboUnlocks.v1",0);PlayerPrefs.SetInt("Tapasya.ComboUnlocks.v1",100);
            previousEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;previousBackground=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            previousCaptureRate=Time.captureFramerate;previousScale=Time.timeScale;Time.captureFramerate=30;Time.timeScale=1;Application.runInBackground=true;
            var movement=player.GetComponent<StarterAssets.StarterAssetsInputs>();movement.cursorLocked=false;movement.cursorInputForLook=false;
            UnityEngine.Cursor.lockState=CursorLockMode.None;UnityEngine.Cursor.visible=true;
            view=Camera.main;
            foreach(var b in view.GetComponents<Behaviour>())if(b!=view && b.GetType().Name.Contains("CinemachineBrain"))b.enabled=false;
            cameraPosition=origin+forward*6.2f+right*3.6f+Vector3.up*3.1f;
            cameraRotation=Quaternion.LookRotation(origin+forward*.8f+Vector3.up*1.05f-cameraPosition);
            view.fieldOfView=43;
            root=hud.GetComponent<UIDocument>().rootVisualElement;
            caption=new Label{pickingMode=PickingMode.Ignore};caption.style.position=Position.Absolute;
            caption.style.top=65;caption.style.left=Length.Percent(23);caption.style.right=Length.Percent(23);
            caption.style.whiteSpace=WhiteSpace.Normal;caption.style.fontSize=20;caption.style.color=Color.white;
            caption.style.backgroundColor=new Color(.025f,.04f,.07f,.9f);caption.style.paddingTop=8;caption.style.paddingBottom=8;
            caption.style.paddingLeft=12;caption.style.paddingRight=12;caption.style.unityTextAlign=TextAnchor.MiddleCenter;root.Add(caption);
            joystickDevice=InputSystem.AddDevice<Touchscreen>("RecordingJoystickTouch");
            target=new RenderTexture(Width,Height,24);target.Create();pixels=new Texture2D(Width,Height,TextureFormat.RGBA32,false);
            player.onParry.AddListener(OnParry);player.onCounterStarted.AddListener(OnCounter);
            running=true;SessionState.SetString("SeparateCombatVideos.Result","Recording unarmed");
            OpenVideo();BuildEntries();
            string resume=SessionState.GetString("SeparateCombatVideos.ResumeTitle","");SessionState.SetString("SeparateCombatVideos.ResumeTitle","");
            if(!string.IsNullOrEmpty(resume))
            {
                int first=entries.FindIndex(e=>e.title.StartsWith(resume,StringComparison.Ordinal));
                if(first<0)throw new Exception("Resume entry not found: "+resume);index=first-1;
            }
            Next();StartCoroutine(Capture());
        }
        void OpenVideo()
        {
            videoFrame=0;
            encoder=new MediaEncoder(System.IO.Path.GetFullPath(Folder+(mode==0?"/unarmed-all-moves.mp4":"/armed-all-moves.mp4")),new VideoTrackAttributes{width=Width,height=Height,frameRate=new MediaRational(30),includeAlpha=false});
        }
        void BuildEntries()
        {
            entries.Clear();
            void Add(string title,string kind,string sequence=null,Vector2 direction=default,params CombatMove[] moves)=>entries.Add(new Entry{title=title,kind=kind,sequence=sequence,direction=direction,moves=moves,unarmed=mode==0});
            if(mode==0)
            {
                if(!player.IsUnarmed)Add("Sheathe axe / enter unarmed stance","toggle",moves:player.sheathe);
                Add("Unarmed stance","idle");
                Add("Light > Light > Light | punch > punch > knee","attack","LLL",moves:player.unarmedStyle.lightCombo);
                Add("Heavy | roundhouse kick","attack","H",moves:player.unarmedStyle.heavy);
                Add("Hold Guard","guard");Add("Dodge roll","dodge",moves:player.dodge);Add("Jump","jump");
                Add("Timed Guard > automatic counter kick","counter",moves:player.unarmedStyle.counter);
            }
            else
            {
                if(player.IsUnarmed)Add("Draw axe / enter armed stance","toggle",moves:player.unsheathe);
                Add("Armed stance","idle");
                Add("Light > Light > Light","attack","LLL",moves:player.weaponStyle.lightCombo);
                Add("Forward + Light","attack","L",Vector2.up,player.forwardLight);
                Add("Backward + Light","attack","L",Vector2.down,player.backwardLight);
                Add("Left + Light","attack","L",Vector2.left,player.leftLight);
                Add("Right + Light","attack","L",Vector2.right,player.rightLight);
                Add("Heavy","attack","H",moves:player.weaponStyle.heavy);
                Add("Forward + Heavy","attack","H",Vector2.up,player.forwardHeavy);
                Add("Backward + Heavy","attack","H",Vector2.down,player.backwardHeavy);
                Add("Left + Heavy","attack","H",Vector2.left,player.leftHeavy);
                Add("Right + Heavy","attack","H",Vector2.right,player.rightHeavy);
                foreach(var combo in player.weaponStyle.attackCombos)Add(combo.name+" | "+string.Join(" > ",combo.sequence.ToCharArray()),"attack",combo.sequence,moves:combo.moves);
                Add("Hold Guard","guard");Add("Dodge roll","dodge",moves:player.dodge);
                Add("Timed Guard > axe jab counter","counter",moves:player.weaponStyle.counter);
                Add("Sheathe axe","toggle",moves:player.sheathe);
            }
            index=-1;
        }
        void Mark(string message)
        {
            events.WriteLine($"{frame},{videoFrame},{Mode},{PathName},{index},{message.Replace(',',';')},{player.ActiveMoveName}");events.Flush();
        }
        void OnParry(){parries++;Mark("REAL ENEMY PARRY");releaseAt=frame+2;}
        void OnCounter(){counters++;Mark("AUTOMATIC COUNTER");}
        void RestoreCounter()
        {
            if(!counterStyle)return;
            if(mode==0)player.unarmedStyle=originalStyle;else player.weaponStyle=originalStyle;
            Set(player,"additionalAxeCounter",originalAdditionalCounter);Destroy(counterStyle);counterStyle=null;
        }
        void ResetTrainingTarget()
        {
            RestoreCounter();player.Interrupt();hud.ReleaseAll();
            var motor=player.GetComponent<CharacterController>();motor.enabled=false;player.transform.SetPositionAndRotation(origin,facing);motor.enabled=true;
            enemy.gameObject.SetActive(true);enemy.ResetForSpawn();enemy.enabled=false;enemy.Health.RestoreFullHealth();player.Health.RestoreFullHealth();
            var enemyMotor=enemy.GetComponent<CharacterController>();enemyMotor.enabled=false;
            enemy.transform.SetPositionAndRotation(origin+forward*(mode==0?1.05f:1.5f),Quaternion.LookRotation(-forward));enemyMotor.enabled=true;
            enemy.target=player;player.GetComponent<CombatTargeting>().FocusTarget(enemy.Health);
            Set(player,"nextEnemyAttackAt",0f);Set(player,"parryReadyAt",0f);Set(player,"damageProtectedUntil",0f);
        }
        void Next()
        {
            if(Current!=null && frame>0)
            {
                string proof=Mode+" / "+PathName+" / "+Current.title;proofs.Add(proof);Mark("ENTRY PASS");
                File.AppendAllText(Folder+(mode==0?"/unarmed-chapters.tsv":"/armed-chapters.tsv"),entryStart/30f+"\t"+proof+System.Environment.NewLine);
            }
            if(++index>=entries.Count)
            {
                RestoreCounter();
                if(path==0){path=1;BuildEntries();index=0;}
                else if(mode==0)
                {
                    encoder.Dispose();encoder=null;File.WriteAllText(Folder+"/unarmed-verification.txt","PASS: All unarmed entries through keyboard/mouse and HUD. Frames="+videoFrame+"; camera orbit=0 degrees.");
                    mode=1;path=0;OpenVideo();BuildEntries();index=0;SessionState.SetString("SeparateCombatVideos.Result","Recording armed");
                }
                else {Complete();return;}
            }
            ResetTrainingTarget();observed.Clear();previousMove=null;entryStart=videoFrame;
            actionFrame=frame+18;nextAt=-1;started=false;sawGuard=sawAir=parryPressed=false;chainStep=parries=counters=0;
            Mark("BEGIN "+Current.title);
        }
        Vector2 ScreenPoint(string name)
        {
            if(path==0)return new Vector2(Screen.width*.35f,Screen.height*.08f);
            var e=root.Q(name);var p=e.worldBound.center;
            if(e.resolvedStyle.display==DisplayStyle.None)throw new Exception("HUD control unavailable: "+name);
            return new Vector2(p.x*Screen.width/root.worldBound.width,Screen.height-p.y*Screen.height/root.worldBound.height);
        }
        void Button(string name,bool down)
        {
            if(path==1)
            {
                InputSystem.QueueStateEvent(joystickDevice,new TouchState{touchId=2,position=ScreenPoint(name),phase=down?UnityEngine.InputSystem.TouchPhase.Began:UnityEngine.InputSystem.TouchPhase.Ended,pressure=down?1:0});
                touchButtonHeld=down;
            }
            else if(path==1 || name=="lightButton" || name=="blockButton")
            {
                var state=new MouseState{position=ScreenPoint(name)};
                if(down)state=state.WithButton(path==0 && name=="blockButton"?UnityEngine.InputSystem.LowLevel.MouseButton.Right:UnityEngine.InputSystem.LowLevel.MouseButton.Left);
                InputSystem.QueueStateEvent(Mouse.current,state);
            }
            else
            {
                Key key=name=="heavyButton"?Key.E:name=="dodgeButton"?Key.LeftCtrl:name=="weaponButton"?Key.R:Key.Space;
                using(StateEvent.From(Keyboard.current,out var evt)){Keyboard.current[key].WriteValueIntoEvent(down?1f:0f,evt);InputSystem.QueueEvent(evt);}
            }
            Mark((down?"DOWN ":"UP ")+name);
        }
        void Press(string button,int frames=2)
        {
            if(heldButton!=null)throw new Exception("Input overlap");Button(button,true);heldButton=button;releaseAt=frame+frames;
        }
        void Direction(Vector2 direction,bool down,bool move=false)
        {
            if(path==0)
            {
                Key key=direction.x<0?Key.A:direction.x>0?Key.D:direction.y<0?Key.S:Key.W;
                using(StateEvent.From(Keyboard.current,out var evt)){Keyboard.current[key].WriteValueIntoEvent(down?1f:0f,evt);InputSystem.QueueEvent(evt);}
            }
            else
            {
                var pad=root.Q("movePad");var point=pad.worldBound.center;
                var center=new Vector2(point.x*Screen.width/root.worldBound.width,Screen.height-point.y*Screen.height/root.worldBound.height);
                if(move)joystickPoint=center+direction*55f*Screen.width/root.worldBound.width;
                else if(down)joystickPoint=center;
                InputSystem.QueueStateEvent(joystickDevice,new TouchState{touchId=1,position=joystickPoint,phase=down?(move?UnityEngine.InputSystem.TouchPhase.Moved:UnityEngine.InputSystem.TouchPhase.Began):UnityEngine.InputSystem.TouchPhase.Ended,pressure=down?1:0});
                joystickHeld=down;
            }
            Mark((down?"DIRECTION ":"DIRECTION RELEASE ")+direction);
        }
        void StartAction()
        {
            started=true;
            if(Current.kind=="attack"){Press(Current.sequence[0]=='L'?"lightButton":"heavyButton");chainStep=1;}
            if(Current.kind=="toggle")Press("weaponButton");
            if(Current.kind=="guard")Press("blockButton",36);
            if(Current.kind=="dodge")Press("dodgeButton");
            if(Current.kind=="jump")Press("jumpButton");
            if(Current.kind=="counter")
            {
                originalStyle=mode==0?player.unarmedStyle:player.weaponStyle;
                counterStyle=Instantiate(originalStyle);counterStyle.counter=Current.moves[0];counterStyle.counterAlternative=null;
                if(mode==0)player.unarmedStyle=counterStyle;else player.weaponStyle=counterStyle;
                originalAdditionalCounter=(CombatMove)typeof(ShastraCombatController).GetField("additionalAxeCounter",Private).GetValue(player);
                Set(player,"additionalAxeCounter",null);enemy.ResetForSpawn();enemy.target=player;
            }
        }
        void Update()
        {
            if(!running)return;
            try
            {
                if(heldButton!=null && frame>=releaseAt){Button(heldButton,false);heldButton=null;}
                if(nextAt>=0){if(frame>=nextAt)Next();if(running)InputSystem.Update();return;}
                if(Current.direction!=Vector2.zero)
                {
                    if(frame==actionFrame-4)Direction(Current.direction,true);
                    if(frame==actionFrame-3 && path==1)Direction(Current.direction,true,true);
                    if(frame==actionFrame+4)Direction(Current.direction,false);
                }
                if(!started && frame>=actionFrame)StartAction();
                if(started && Current.kind=="attack" && chainStep<Current.sequence.Length &&
                    player.ActiveMoveName==Current.moves[chainStep-1].name && player.ActionProgress>.2f && heldButton==null)
                {Press(Current.sequence[chainStep]=='L'?"lightButton":"heavyButton");chainStep++;}
                if(started && Current.kind=="counter" && !parryPressed && enemy.CurrentState==EnemyAI.State.Attack && !player.IsBusy &&
                    enemy.animationBridge.TryReadProgress(out float progress,out _) && progress<enemy.hitTiming)
                {
                    var state=enemy.animationBridge.animator.GetCurrentAnimatorStateInfo(0);var clips=enemy.animationBridge.animator.GetCurrentAnimatorClipInfo(0);
                    float duration=clips.Length>0?clips[0].clip.length/Mathf.Max(.01f,state.speed*state.speedMultiplier*enemy.animationBridge.animator.speed):1;
                    if((enemy.hitTiming-progress)*duration<=.20f){Press("blockButton",18);parryPressed=true;}
                }
                if(frame-actionFrame>600)throw new Exception("Timed out: "+Mode+" "+PathName+" "+Current.title+" observed="+string.Join("/",observed));
                InputSystem.Update();
            }
            catch(Exception e){Fail(e);}
        }
        void LateUpdate()
        {
            if(!running)return;
            try
            {
                view.transform.SetPositionAndRotation(cameraPosition,cameraRotation);
                maxCameraAngle=Mathf.Max(maxCameraAngle,Quaternion.Angle(view.transform.rotation,cameraRotation));
                caption.text=Mode+"  |  "+PathName+"\n"+Current.title+"\nFixed camera | no orbit";
                var expected=Current.moves?.FirstOrDefault(m=>m.name==player.ActiveMoveName);
                int animationLayer=expected && expected.stateName.StartsWith("Equipment Upper Body.")?player.animationBridge.animator.GetLayerIndex("Equipment Upper Body"):0;
                bool clipPlaying=expected && animationLayer>=0 && player.animationBridge.animator.GetCurrentAnimatorClipInfoCount(animationLayer)>0 &&
                    player.animationBridge.animator.GetCurrentAnimatorStateInfo(animationLayer).fullPathHash==Animator.StringToHash(expected.stateName);
                if(clipPlaying && !observed.Contains(player.ActiveMoveName))
                {
                    previousMove=player.ActiveMoveName;observed.Add(previousMove);Mark("OBSERVED PLAYING CLIP");
                }
                if(player.ActiveMoveName=="FistKnee")
                {
                    var animation=player.animationBridge.animator;var state=animation.GetCurrentAnimatorStateInfo(0);
                    Mark("KNEE PLAYBACK progress="+player.ActionProgress+" normalized="+state.normalizedTime+" state="+state.shortNameHash+" clips="+animation.GetCurrentAnimatorClipInfoCount(0));
                }
                if(player.IsBlocking)sawGuard=true;
                var motor=player.GetComponent<StarterAssets.ThirdPersonController>();if(Current.kind=="jump"&&!motor.Grounded)sawAir=true;
                bool done=false;
                if(started && frame>actionFrame+12)
                {
                    if(Current.kind=="attack"||Current.kind=="dodge"||Current.kind=="toggle")done=Current.moves.All(m=>observed.Contains(m.name))&&!player.IsBusy;
                    if(Current.kind=="guard")done=sawGuard&&heldButton==null&&!player.IsBlocking;
                    if(Current.kind=="jump")done=sawAir&&motor.Grounded;
                    if(Current.kind=="idle")done=frame>=actionFrame+30;
                    if(Current.kind=="counter")done=parries>0&&counters>0&&observed.Contains(Current.moves[0].name)&&!player.IsBusy;
                }
                if(done&&nextAt<0){enemy.enabled=false;nextAt=frame+15;Mark("VERIFIED");}
            }
            catch(Exception e){Fail(e);}
        }
        IEnumerator Capture()
        {
            while(running)
            {
                yield return new WaitForEndOfFrame();if(!running)yield break;
                try
                {
                    var screen=ScreenCapture.CaptureScreenshotAsTexture();Graphics.Blit(screen,target);Destroy(screen);
                    var old=RenderTexture.active;RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,Width,Height),0,0);pixels.Apply();RenderTexture.active=old;
                    if(!encoder.AddFrame(pixels))throw new Exception("Encoder rejected frame");
                    if(videoFrame%300==60 || player.IsCountering&&videoFrame%15==0)File.WriteAllBytes(Folder+"/"+Mode.ToLowerInvariant()+"-"+videoFrame.ToString("D5")+".png",pixels.EncodeToPNG());
                    frame++;videoFrame++;
                }
                catch(Exception e){Fail(e);}
            }
        }
        void Complete()
        {
            if(maxCameraAngle>30)throw new Exception("Camera exceeded 30 degrees");
            File.WriteAllText(Folder+"/armed-verification.txt","PASS: All scheduled armed entries verified. Frames="+videoFrame+"; camera orbit="+maxCameraAngle+" degrees.");
            File.WriteAllLines(Folder+"/completed-entries.txt",proofs);
            Finish("PASS: Separate unarmed and armed videos; "+proofs.Count+" verified input-driven entries; fixed camera orbit="+maxCameraAngle+" degrees.");
        }
        void Fail(Exception e){Debug.LogException(e);if(Folder!=null)Finish("FAIL at frame "+frame+": "+e.Message);}
        void Finish(string result)
        {
            running=false;encoder?.Dispose();encoder=null;events?.Dispose();events=null;
            RestoreCounter();PlayerPrefs.SetInt("Tapasya.ComboUnlocks.v1",previousUnlocks);
            Time.captureFramerate=previousCaptureRate;Time.timeScale=previousScale;
            InputSystem.settings.editorInputBehaviorInPlayMode=previousEditorInput;InputSystem.settings.backgroundBehavior=previousBackground;
            File.WriteAllText(Folder+"/verification.txt",result);SessionState.SetString("SeparateCombatVideos.Result",result);
            EditorApplication.isPlaying=false;
        }
        void OnDestroy()
        {
            encoder?.Dispose();events?.Dispose();if(joystickDevice!=null&&joystickDevice.added)InputSystem.RemoveDevice(joystickDevice);
            if(player){player.onParry.RemoveListener(OnParry);player.onCounterStarted.RemoveListener(OnCounter);RestoreCounter();}
            if(player && originalController)player.animationBridge.animator.runtimeAnimatorController=originalController;
            if(recordingController && recordingController!=recordingBase)Destroy(recordingController);if(recordingBase)Destroy(recordingBase);
            PlayerPrefs.SetInt("Tapasya.ComboUnlocks.v1",previousUnlocks);Time.captureFramerate=previousCaptureRate;
            if(target){target.Release();Destroy(target);}if(pixels)Destroy(pixels);
        }
    }
}
#endif
