#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace Tapasya.Editor
{
    using Tapasya.Combat;

    // Opt-in Play mode regression fixture; never saves the scene or modifies move assets.
    [DefaultExecutionOrder(2000)]
    public sealed class CombatRecoveryValidation : MonoBehaviour
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const string Folder = "Artifacts/CombatRecoveryRevision";
        ShastraCombatController player;
        StarterAssets.StarterAssetsInputs input;
        readonly List<string> results = new List<string>();
        CombatMove[] moves;
        Camera camera;
        RenderTexture target;
        Texture2D pixels;
        MediaEncoder encoder;
        Vector3 origin;
        Quaternion facing;
        int index = -1, frame, pause, requestedAt;
        float requestedTime;
        bool requested, finished;

        public static void Run()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            new GameObject("Transient combat recovery review").AddComponent<CombatRecoveryValidation>();
        }
        void Check(bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException(message);
            results.Add("PASS: " + message);
        }
        void Set(object obj, string name, object value) => obj.GetType().GetField(name, Private).SetValue(obj, value);
        void Invoke(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, Private).Invoke(obj, args);
        void Mode(bool unarmed) => Invoke(player, "SetWeaponMode", unarmed);
        void Start()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                player = FindFirstObjectByType<ShastraCombatController>();
                origin = player.transform.position; facing = player.transform.rotation;
                foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
                foreach (var enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
                foreach (var hud in FindObjectsByType<Tapasya.UI.ShastraMobileHUD>(FindObjectsSortMode.None)) hud.gameObject.SetActive(false);
                player.GetComponent<CombatInput>().enabled = false;
                input = player.GetComponent<StarterAssets.StarterAssetsInputs>();
                input.MoveInput(Vector2.zero); input.LookInput(Vector2.zero); input.JumpInput(false);
                player.Devotion.maximum = 10000;
                player.Devotion.Add(10000);
                moves = new[] { player.weaponStyle.lightCombo[0], player.weaponStyle.heavy, player.unarmedStyle.lightCombo[0], player.unarmedStyle.heavy };
                MultiStrikeWindowValidation.Run(player);
                results.Add("PASS: existing gap, late-target, deduplication and skipped-frame checks.");
                VerifyContacts();
                HeavyImpact.Release();
                VerifyMovementCancel();
                camera = new GameObject("Transient recovery camera").AddComponent<Camera>();
                camera.enabled = false; camera.fieldOfView = 40;
                var center = origin + Vector3.up * 1.1f;
                camera.transform.position = center + facing * new Vector3(4, 1, 5.5f);
                camera.transform.LookAt(center);
                target = new RenderTexture(1280,720,24); target.Create(); camera.targetTexture = target;
                pixels = new Texture2D(1280,720,TextureFormat.RGBA32,false);
                var attrs = new VideoTrackEncoderAttributes(new H264EncoderAttributes {gopSize=30,profile=VideoEncodingProfile.H264High});
                attrs.width=1280; attrs.height=720; attrs.frameRate=new MediaRational(30); attrs.targetBitRate=20000000; attrs.bitRateMode=VideoBitrateMode.High;
                encoder = new MediaEncoder(Path.GetFullPath(Folder+"/combat-recovery-after.mp4"),attrs);
                Time.captureFramerate=30;
                Next();
            }
            catch(Exception e) { Finish(e); }
        }
        void Pose(CombatMove move, float progress)
        {
            player.animationBridge.animator.Play(move.stateName, 0, progress);
            player.animationBridge.animator.Update(0);
            Invoke(player.GetComponent<HandWeaponMount>(), "LateUpdate");
            Physics.SyncTransforms();
        }
        void VerifyContacts()
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name="Transient contact and near-miss receiver";
            obj.transform.localScale=Vector3.one*.05f;
            var health=obj.AddComponent<CombatHealth>(); obj.AddComponent<EnemyDamageReceiver>();
            try
            {
                foreach(var move in moves.Skip(1))
                {
                    bool unarmed=move.useBodyHitbox;
                    float mid=(move.hitStart+move.hitEnd)*.5f;
                    var probes=new[]{(mid,Vector3.zero,true,"contact"),
                        (move.hitStart-.06f,Vector3.zero,false,"anticipation"),
                        (move.LastDamageTime+.08f,Vector3.zero,false,"recovery")};
                    foreach(var probe in probes) Probe(move,probe.Item1,probe.Item2,probe.Item3,probe.Item4,health);
                    if(unarmed)
                    {
                        foreach(var axis in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back})
                        {
                            var half=move.bodyHitHalfExtents;
                            var offset=Vector3.Scale(axis,half+Vector3.one*.05f);
                            Probe(move,mid,offset,false,"near miss "+axis,health);
                        }
                    }
                    else
                    {
                        Probe(move,.30f,Vector3.zero,false,"overhead windup",health);
                        Probe(move,.60f,Vector3.zero,false,"second-strike preparation",health);
                        var window=move.additionalDamageWindows[0];
                        Probe(move,(window.start+window.end)*.5f,Vector3.zero,true,"second strike",health);
                        Probe(move,mid,Vector3.right*(player.hitbox.halfExtents.x+.05f),false,"blade-edge near miss",health);
                    }
                }
            }
            finally { player.Interrupt(); DestroyImmediate(obj); }
        }
        void Probe(CombatMove move,float p,Vector3 localOffset,bool expectHit,string label,CombatHealth health)
        {
            player.Interrupt(); Mode(move.useBodyHitbox);
            Invoke(player,"StartMove",move,-1,false,0f,false,1f,0f,null);
            Pose(move,p);
            Transform root=move.useBodyHitbox ? player.animationBridge.animator.GetBoneTransform(move.hitBone) : player.hitbox.volumeRoot;
            health.transform.position=player.hitbox.WorldCenter+root.rotation*localOffset;
            health.RestoreFullHealth(); Physics.SyncTransforms(); player.hitbox.TrackPose();
            Set(player,"progress",p-.001f);
            Invoke(player,"AdvanceProgress",p);
            Check((health.Current<health.maximum)==expectHit,move.name+" / "+label+" at "+p.ToString("F3"));
            if(expectHit)
            {
                float first=health.Current;
                Invoke(player,"AdvanceProgress",p+.001f);
                Check(Mathf.Approximately(health.Current,first),move.name+" / repeated contact deduplicated");
            }
        }
        void VerifyMovementCancel()
        {
            var move=moves[0]; player.Interrupt(); Mode(false);
            Invoke(player,"StartMove",move,-1,false,0f,false,1f,0f,null);
            input.MoveInput(Vector2.up);
            Set(player,"progress",.05f); Invoke(player,"AdvanceProgress",.06f);
            Check(player.IsBusy,"Movement cannot cancel attack anticipation");
            Set(player,"progress",move.RecoveryProgress); Invoke(player,"AdvanceProgress",move.RecoveryProgress+.001f);
            Check(!player.IsBusy&&!player.LocksMovement,"Movement cancels armed recovery after final contact");
            input.MoveInput(Vector2.zero);
        }
        void Next()
        {
            player.Interrupt(); input.MoveInput(Vector2.zero);
            var motor=player.GetComponent<CharacterController>(); motor.enabled=false;
            player.transform.SetPositionAndRotation(origin,facing); motor.enabled=true;
            if(++index>=moves.Length) { Finish(null); return; }
            Mode(index>=2); requested=false; pause=0;
            results.Add("VIDEO: "+moves[index].name+" section starts at "+(frame/30f).ToString("F2")+"s");
        }
        void Update()
        {
            if(finished||!camera) return;
            try
            {
                if(!requested)
                {
                    if(++pause<18) return;
                    Check(moves[index].heavyAttack ? player.RequestHeavy() : player.RequestLight(),moves[index].name+" accepted through gameplay input");
                    requested=true; requestedAt=Time.frameCount; requestedTime=Time.time;
                }
                else if(!player.IsBusy&&Time.frameCount>requestedAt+2)
                {
                    if(pause==18)
                    {
                        float seconds=Time.time-requestedTime;
                        Check(player.ActionProgress>=moves[index].CompletionProgress-.01f,moves[index].name+" completed through its final damage window");
                        results.Add("DURATION: "+moves[index].name+" = "+seconds.ToString("F3")+"s; final progress="+player.ActionProgress.ToString("F3"));
                        Check(player.animationBridge.animator.speed==1,moves[index].name+" restored normal animator speed");
                        File.WriteAllBytes(Folder+"/recovery-"+index+".png",pixels.EncodeToPNG());
                    }
                    if(++pause>=42) Next();
                }
                if(Time.time-requestedTime>8&&requested) throw new Exception("Attack did not complete: "+moves[index].name);
            }
            catch(Exception e) { Finish(e); }
        }
        void LateUpdate()
        {
            if(finished||!camera) return;
            try
            {
                camera.Render(); var old=RenderTexture.active; RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1280,720),0,0); pixels.Apply(); RenderTexture.active=old;
                if(!encoder.AddFrame(pixels)) throw new Exception("Recording encoder rejected frame");
                if(frame%30==0) File.WriteAllText(Folder+"/progress.txt",frame+" frames; move "+index+" / "+player.ActiveMoveName);
                frame++;
            }
            catch(Exception e) { Finish(e); }
        }
        void Finish(Exception error)
        {
            if(finished) return; finished=true; encoder?.Dispose(); encoder=null;
            Directory.CreateDirectory(Folder);
            File.WriteAllLines(Folder+"/verification.txt",results.Concat(new[]{error==null?"PASS: all contact, near-miss, cancel and playback checks; "+frame+" video frames.":"FAIL: "+error}));
            if(error!=null) Debug.LogException(error);
            Time.captureFramerate=0; EditorApplication.isPlaying=false;
        }
        void OnDestroy()
        {
            encoder?.Dispose(); Time.captureFramerate=0;
            if(camera) Destroy(camera.gameObject);
            if(target) { target.Release(); Destroy(target); }
            if(pixels) Destroy(pixels);
        }
    }
}
#endif
