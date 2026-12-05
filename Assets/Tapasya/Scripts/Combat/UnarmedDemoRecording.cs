#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace Tapasya.Editor
{
    [DefaultExecutionOrder(1000)]
    public sealed class UnarmedDemoRecording : MonoBehaviour
    {
        const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;
        ShastraCombatController player;
        EnemyAI enemy;
        MediaEncoder encoder;
        RenderTexture target;
        Texture2D pixels;
        StreamWriter events;
        int frame, parries, hits, checks, counters, counterHits;
        float counterHealth;
        bool recording;
        string previousMove;
        Vector3 start, forward;
        readonly HashSet<string> moves = new HashSet<string>();
        readonly HashSet<string> damagingMoves = new HashSet<string>();
        public static string LastResult => SessionState.GetString("Tapasya.UnarmedRunResult", "Not run");
        public static void Begin()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first");
            var recorder = new GameObject("Transient Unarmed Verification Recorder").AddComponent<UnarmedDemoRecording>();
            try { recorder.Setup(); } catch(Exception exception) { recorder.Fail(exception); }
        }
        static void Set(object component, string field, object value) => component.GetType().GetField(field, Flags).SetValue(component, value);
        void Check(bool value, string reason)
        {
            checks++;
            if (!value) throw new InvalidOperationException(reason);
        }
        void Mark(string message) { events.WriteLine(frame + "," + message); events.Flush(); }
        void Setup()
        {
            Directory.CreateDirectory("Artifacts/UnarmedReview");
            SessionState.SetString("Tapasya.UnarmedRunResult", "Recording");
            player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            foreach (var wave in UnityEngine.Object.FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
            var enemies = UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            Check(player && enemies.Length > 0, "Open the melee arena");
            enemy = Array.Find(enemies,e=>e.name.IndexOf("Swordsman",StringComparison.OrdinalIgnoreCase)>=0) ?? enemies[0];
            foreach (var e in enemies) { e.enabled = false; if (e != enemy) e.gameObject.SetActive(false); }
            enemy.gameObject.SetActive(true);
            player.Interrupt(); player.SetBlockHeld(false); player.Health.RestoreFullHealth();
            player.GetComponent<CombatInput>().enabled = false;
            Check(!player.IsUnarmed, "Fixture must start with axe drawn");
            Check(!player.GetComponent<StarterAssets.ThirdPersonController>().EnableJump, "Jump still enabled");
            start = player.transform.position; forward = player.transform.forward;
            PositionEnemy(.95f);
            player.GetComponent<CombatTargeting>().FocusTarget(enemy.Health);
            player.Devotion.maximum = 300; player.Devotion.Add(10000);
            enemy.Health.maximum = 1000; enemy.Health.RestoreFullHealth(); enemy.damage = 8;
            events = new StreamWriter("Artifacts/UnarmedReview/run-events.csv"); events.WriteLine("frame,event");
            player.onParry.AddListener(Parried); enemy.Health.onHealthChanged.AddListener(Hit);
            player.onCounterStarted.AddListener(CounterStarted);
            target = new RenderTexture(1280,720,24); target.Create();
            pixels = new Texture2D(1280,720,TextureFormat.RGBA32,false);
            encoder = new MediaEncoder(Path.GetFullPath("Artifacts/UnarmedReview/unarmed-combat-run.mp4"),
                new VideoTrackAttributes { width=1280,height=720,frameRate=new MediaRational(30),includeAlpha=false });
            var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            EditorWindow.GetWindow(gameView).Focus();
            Time.timeScale = 1; Time.captureFramerate = 30; recording = true;
            StartCoroutine(Capture());
        }
        void PositionEnemy(float distance)
        {
            var motor = enemy.GetComponent<CharacterController>(); motor.enabled = false;
            enemy.transform.SetPositionAndRotation(start + forward * distance,Quaternion.LookRotation(-forward));
            motor.enabled = true; enemy.target = player;
        }
        void Parried() { parries++; Mark("PARRY"); player.SetBlockHeld(false); }
        void CounterStarted() { counters++; counterHealth=enemy.Health.Current; Mark("SHORT_COUNTER"); }
        void Hit(float health) { hits++; if(counters>0&&player.IsParryCounterProtected) counterHits++; if(!string.IsNullOrEmpty(player.ActiveMoveName)) damagingMoves.Add(player.ActiveMoveName); Mark("DAMAGE " + player.ActiveMoveName + " remaining=" + health); }
        void Request(string action, Func<bool> request)
        { bool accepted = request(); Mark(action + " accepted=" + accepted); Check(accepted, "Rejected " + action + " at frame " + frame); }
        void Update()
        {
            if (!recording) return;
            try
            {
                if (frame == 24) Request("SHEATHE",player.RequestToggleWeapon);
                if (frame == 60)
                {
                    Check(player.IsUnarmed,"Sheathe did not enter fists mode");
                    Mark("UNARMED_IDLE style="+player.animationBridge.animator.GetFloat("CombatStyle")+" clips="+string.Join("/",Array.ConvertAll(player.animationBridge.animator.GetCurrentAnimatorClipInfo(0),c=>c.clip.name)));
                }
                if (frame == 80 || frame == 88 || frame == 101 || frame == 180 || frame == 188) Request("LIGHT",player.RequestLight);
                if (frame == 134 || frame == 201) Request("HEAVY",player.RequestHeavy);
                if (frame == 246)
                {
                    player.Interrupt(); player.SetBlockHeld(false); PositionEnemy(1.3f);
                    enemy.ResetForSpawn(); enemy.target = player;
                    Set(player,"nextEnemyAttackAt",0f); Set(player,"parryReadyAt",0f); Set(player,"damageProtectedUntil",0f);
                    Mark("LIVE_ENEMY_ATTACK_ENABLED");
                }
                if (frame >= 246 && parries == 0 && enemy.CurrentState == EnemyAI.State.Attack && !player.IsBusy && !player.IsBlocking &&
                    enemy.animationBridge.TryReadProgress(out float progress,out _))
                {
                    var state = enemy.animationBridge.animator.GetCurrentAnimatorStateInfo(0);
                    var clips = enemy.animationBridge.animator.GetCurrentAnimatorClipInfo(0);
                    float duration = clips.Length > 0 ? clips[0].clip.length / Mathf.Max(.01f,state.speed*state.speedMultiplier*enemy.animationBridge.animator.speed) : 1;
                    if ((enemy.hitTiming-progress)*duration <= .14f && progress < enemy.hitTiming)
                    { player.SetBlockHeld(true); Mark("TIMED_GUARD blocking="+player.IsBlocking+" grounded="+player.GetComponent<StarterAssets.ThirdPersonController>().Grounded+" broken="+player.IsGuardBroken+" hp="+player.Health.Current+" protected="+player.IsParryCounterProtected+" active="+player.ActiveMoveName+" blockHeld="+typeof(ShastraCombatController).GetField("blockHeld",Flags).GetValue(player)+" state="+player.animationBridge.blockState+" enemy="+enemy.name+" unblockable="+enemy.attack.unblockable); }
                }
                if (frame == 350)
                {
                    Check(parries == 1 && counters == 1 && counterHits == 1,"Live short-strike counter did not complete");
                    Check(Mathf.Approximately(counterHealth-enemy.Health.Current,player.unarmedStyle.counter.damage),"Counter damage did not match its move");
                    Check(!player.IsParryCounterProtected && !player.IsBusy,"Counter did not restore player controls");
                    Check(enemy.enabled && enemy.GetComponent<CharacterController>().enabled && enemy.GetComponent<EnemyDamageReceiver>().enabled,"Counter did not restore victim components");
                    enemy.enabled = false; player.SetBlockHeld(false);
                    Request("DRAW",player.RequestToggleWeapon);
                }
                if (frame == 387) Check(!player.IsUnarmed,"Draw did not restore axe mode");
                if (frame == 405) Request("AXE_LIGHT",player.RequestLight);
            }
            catch(Exception exception) { Fail(exception); }
        }
        void LateUpdate()
        {
            if (!recording) return;
            if (player.ActiveMoveName != previousMove)
            {
                previousMove = player.ActiveMoveName;
                if (!string.IsNullOrEmpty(previousMove)) moves.Add(previousMove);
                Mark("MOVE " + previousMove);
            }
            if(player.ActiveMoveName=="FistKnee" && frame%3==0) Mark("KNEE center="+player.hitbox.WorldCenter+" enemy="+enemy.transform.position+" progress="+player.ActionProgress);
        }
        IEnumerator Capture()
        {
            while (recording)
            {
                yield return new WaitForEndOfFrame();
                if (!recording) yield break;
                try
                {
                    var screen = ScreenCapture.CaptureScreenshotAsTexture();
                    Graphics.Blit(screen,target); UnityEngine.Object.Destroy(screen);
                    var old = RenderTexture.active; RenderTexture.active=target;
                    pixels.ReadPixels(new Rect(0,0,1280,720),0,0); pixels.Apply(); RenderTexture.active=old;
                    Check(encoder.AddFrame(pixels),"Video encoder rejected frame");
                    if (frame == 65 || frame == 90 || frame == 99 || frame == 150 || (counters>0 && frame%6 == 0 && player.IsBusy))
                        File.WriteAllBytes("Artifacts/UnarmedReview/run-"+frame.ToString("D4")+".png",pixels.EncodeToPNG());
                    if (++frame >= 450) Complete();
                }
                catch(Exception exception) { Fail(exception); }
            }
        }
        void Complete()
        {
            Check(moves.Contains("FistHook") && moves.Contains("FistKnee") && moves.Contains("FistHookReturn") && moves.Contains("FistRoundhouse"),"Required combo moves not played");
            Check(hits >= 5,"Short strikes did not deal real damage");
            foreach(var name in new[]{"FistHook","FistKnee","FistHookReturn","FistRoundhouse","Light1"}) Check(damagingMoves.Contains(name),name+" did not deal damage");
            Finish("PASS: "+checks+" checks; sheathe/draw, short LLL/LLH combos, heavy kick, real timed parry, short strike counter, axe attack and disabled jump. 450 gameplay frames at 30 FPS. Grapple is left for manual authoring.");
        }
        void Fail(Exception exception) { Debug.LogException(exception); Finish("FAIL at frame "+frame+": "+exception.Message); }
        void Finish(string result)
        {
            recording = false; encoder?.Dispose(); encoder=null; events?.Dispose(); events=null;
            SessionState.SetString("Tapasya.UnarmedRunResult",result); File.WriteAllText("Artifacts/UnarmedReview/verification.txt",result);
            Debug.Log(result); Time.captureFramerate=0; Time.timeScale=1; EditorApplication.isPlaying=false;
        }
        void OnDestroy()
        {
            encoder?.Dispose(); events?.Dispose(); Time.captureFramerate=0;
            if(player) player.onParry.RemoveListener(Parried); if(enemy) enemy.Health.onHealthChanged.RemoveListener(Hit);
            if(player) player.onCounterStarted.RemoveListener(CounterStarted);
            if(target) {target.Release(); Destroy(target);} if(pixels) Destroy(pixels);
        }
    }
}
#endif
