#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.UI;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class NewDhotiRecordingMenu
    {
        static NewDhotiRecordingMenu()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("NewDhoti.Record", false)) return;
                SessionState.SetBool("NewDhoti.Record", false);
                new GameObject("Transient New Dhoti Recording").AddComponent<NewDhotiRecording>();
            };
        }
        public static void Record() { SessionState.SetBool("NewDhoti.Record", true); EditorApplication.isPlaying = true; }
        public static void RecordRear() { SessionState.SetBool("NewDhoti.RearReview", true); Record(); }
    }

    [DefaultExecutionOrder(15000)]
    public sealed class NewDhotiRecording : MonoBehaviour
    {
        string Folder = "Artifacts/NewDhotiReview";
        bool rearReview;
        ShastraCombatController player;
        StarterAssets.StarterAssetsInputs input;
        Camera capture;
        RenderTexture target;
        Texture2D pixels;
        MediaEncoder encoder;
        StreamWriter log;
        Text label;
        int frame, accepted, previousRate;
        bool complete;
        float previousScale;
        Vector3 front, right;

        void Start()
        {
            try
            {
                rearReview = SessionState.GetBool("NewDhoti.RearReview", false);
                SessionState.SetBool("NewDhoti.RearReview", false);
                if (rearReview) Folder = "Artifacts/NewDhotiRearReview";
                string reviewRoot = Folder;
                Folder += "/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
                Directory.CreateDirectory(Folder);
                File.WriteAllText(reviewRoot + "/latest.txt", Path.GetFullPath(Folder));
                player = FindFirstObjectByType<ShastraCombatController>();
                foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
                foreach (var enemy in FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
                foreach (var hud in FindObjectsByType<Tapasya.UI.ShastraMobileHUD>(FindObjectsSortMode.None)) hud.gameObject.SetActive(false);
                player.GetComponent<CombatInput>().enabled = false;
                input = player.GetComponent<StarterAssets.StarterAssetsInputs>();
                input.MoveInput(Vector2.zero); input.SprintInput(false);
                player.Interrupt(); player.SetBlockHeld(false);
                typeof(ShastraCombatController).GetMethod("SetWeaponMode", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player, new object[] {false});
                player.Devotion.maximum = 10000;
                player.Devotion.Add(10000);
                front = player.transform.forward; right = player.transform.right;
                capture = new GameObject("Dhoti Capture Camera").AddComponent<Camera>();
                capture.transform.SetParent(transform); capture.enabled = false; capture.fieldOfView = 36; capture.nearClipPlane = .1f; capture.farClipPlane = 160;
                target = new RenderTexture(1280, 720, 24); target.Create(); capture.targetTexture = target;
                pixels = new Texture2D(1280,720,TextureFormat.RGBA32,false);
                encoder = new MediaEncoder(Path.GetFullPath(Folder + "/new-dhoti-movement-attacks.mp4"), new VideoTrackAttributes {width=1280,height=720,frameRate=new MediaRational(30),includeAlpha=false});
                log = new StreamWriter(Folder + "/actions.csv"); log.WriteLine("frame,input,accepted,move");
                var canvas = new GameObject("Recording Caption").AddComponent<Canvas>(); canvas.transform.SetParent(transform); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = capture; canvas.planeDistance = .3f;
                var text = new GameObject("Caption",typeof(RectTransform)).AddComponent<Text>(); text.transform.SetParent(canvas.transform,false);
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize=26; text.color=Color.white; text.alignment=TextAnchor.UpperLeft;
                text.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(2,-2);
                var rect=text.rectTransform; rect.anchorMin=new Vector2(0,1); rect.anchorMax=new Vector2(1,1); rect.pivot=new Vector2(0,1); rect.anchoredPosition=new Vector2(28,-24); rect.sizeDelta=new Vector2(-56,85); label=text;
                previousRate=Time.captureFramerate; previousScale=Time.timeScale; Time.captureFramerate=30; Time.timeScale=1; Application.runInBackground=true;
            }
            catch(Exception e) { Fail(e); }
        }
        void Update()
        {
            if (encoder==null) return;
            input.MoveInput(frame>=30&&frame<90?Vector2.up:frame>=90&&frame<120?Vector2.right:Vector2.zero);
            if(frame<150)label.text="NEW DHOTI  |  Walk and turn";
            if(frame==150)Attack("Heavy + back",true,Vector2.down);
            if(frame==270)Attack("Light + back",false,Vector2.down);
            if(frame==390)Attack("Heavy + left",true,Vector2.left);
            if(frame==510)Attack("Light + right",false,Vector2.right);
            if(frame==630)Attack("Heavy + forward",true,Vector2.up);
            if(frame==750)Attack("Light + forward",false,Vector2.up);
            if(frame==870){label.text="NEW DHOTI  |  Jog"; input.SprintInput(true);}
            if(frame>=870&&frame<960)input.MoveInput(Vector2.up);
            if(frame==960){input.SprintInput(false);label.text="NEW DHOTI  |  Idle";}
        }
        void Attack(string title,bool heavy,Vector2 direction)
        {
            input.MoveInput(direction);
            bool ok=heavy?player.RequestHeavy():player.RequestLight();
            input.MoveInput(Vector2.zero);
            label.text="NEW DHOTI  |  "+title;
            if(ok)accepted++;
            log.WriteLine(frame+","+title+","+ok+","+player.ActiveMoveName); log.Flush();
        }
        void LateUpdate()
        {
            if(encoder==null)return;
            try
            {
                var center=player.transform.position+Vector3.up*.95f;
                var offset = front*3.5f+right*2.4f;
                if (rearReview) offset = frame < 390 ? -front*4.1f : frame < 630 ? right*4.1f : -front*3.5f-right*2.4f;
                capture.transform.position=center+offset+Vector3.up*.6f;
                capture.transform.LookAt(center); Canvas.ForceUpdateCanvases(); capture.Render();
                var old=RenderTexture.active; RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1280,720),0,0); pixels.Apply(); RenderTexture.active=old;
                if(!encoder.AddFrame(pixels))throw new InvalidOperationException("Frame encoding failed");
                if(frame==15||frame==180||frame==300||frame==420||frame==540||frame==660||frame==780||frame==930)File.WriteAllBytes(Folder+"/preview-"+frame+".png",pixels.EncodeToPNG());
                if(++frame>=1020)
                {
                    encoder.Dispose();encoder=null;log.Dispose();log=null;complete=true;
                    File.WriteAllText(Folder+"/verification.txt",(accepted==6?"PASS":"FAIL")+": "+frame+" advancing gameplay frames; "+accepted+"/6 attack inputs accepted. Movement, back heavy/light, side heavy/light, forward heavy/light, and jog captured.");
                    EditorApplication.isPlaying=false;
                }
            }
            catch(Exception e){Fail(e);}
        }
        void Fail(Exception e){Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/verification.txt","FAIL: "+e);Debug.LogException(e);EditorApplication.isPlaying=false;}
        void OnDestroy(){encoder?.Dispose();log?.Dispose();Time.captureFramerate=previousRate;Time.timeScale=previousScale;if(target){target.Release();Destroy(target);}if(pixels)Destroy(pixels);if(!complete)Debug.LogWarning("Dhoti recording did not complete.");}
    }
}

#endif

