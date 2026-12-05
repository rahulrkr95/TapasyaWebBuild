using System;
using System.Reflection;
using Tapasya.Combat;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class CounterCameraValidation
    {
        static CounterCameraValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Tapasya.CounterCameraSmoke", false)) return;
                SessionState.SetBool("Tapasya.CounterCameraSmoke", false);
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        foreach (var wave in UnityEngine.Object.FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
                        foreach (var enemy in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
                        Run();
                    }
                    catch (Exception error)
                    {
                        System.IO.Directory.CreateDirectory("Artifacts/CounterCamera");
                        System.IO.File.WriteAllText("Artifacts/CounterCamera/verification.txt", "FAIL: " + error);
                        Debug.LogException(error);
                    }
                    finally { EditorApplication.isPlaying = false; }
                };
            };
        }
        [MenuItem("Tools/Tapasya/Run Counter Camera Smoke Check")]
        public static void Automatic()
        {
            if (EditorApplication.isPlaying) throw new Exception("Exit Play mode first");
            SessionState.SetBool("Tapasya.CounterCameraSmoke", true);
            EditorApplication.isPlaying = true;
        }
        static CounterCameraShift shift;
        static CinemachineThirdPersonFollow follow;
        static Vector3 shoulder;
        static float side, distance;
        static int counters, checks;
        static void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
        static void Tick(float delta) => typeof(CounterCameraShift).GetMethod("Tick",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(shift,new object[]{delta});
        public static string LastResult { get; private set; }

        [MenuItem("Tools/Tapasya/Validate Counter Camera And Capture")]
        public static void Run()
        {
            if(!Application.isPlaying) throw new Exception("Enter Play mode first");
            shift=UnityEngine.Object.FindFirstObjectByType<CounterCameraShift>();
            Check(shift,"Missing counter camera");
            follow=shift.GetComponent<CinemachineThirdPersonFollow>();
            shoulder=follow.ShoulderOffset; side=follow.CameraSide; distance=follow.CameraDistance;
            checks=counters=0;
            shift.combat.Interrupt();
            Capture("normal");
            shift.combat.onCounterStarted.AddListener(CounterStarted);
            try
            {
                ParryProtectionValidation.Run();
                Check(counters==2,"Both counter variants did not trigger camera");
                Tick(1);
                Check(!shift.IsShifting && shift.Weight==0,"Camera did not finish returning");
                Check(follow.ShoulderOffset==shoulder && follow.CameraSide==side && follow.CameraDistance==distance,"Camera baseline drifted");
                Capture("restored");
                // Confirm disabling the component restores the original rig immediately.
                typeof(ShastraCombatController).GetMethod("BeginParryProtection",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(shift.combat,null);
                shift.combat.onCounterStarted.Invoke(); Tick(.07f);
                shift.enabled=false;
                Check(follow.ShoulderOffset==shoulder && follow.CameraSide==side && follow.CameraDistance==distance,"Disable left camera displaced");
                shift.enabled=true; shift.combat.Interrupt();
                LastResult="PASS: "+checks+" counter camera checks; both actual counter events, alternating sides, paused time, smooth return, exact rig restoration and disable cleanup. "+ParryProtectionValidation.LastResult;
                System.IO.File.WriteAllText("Artifacts/CounterCamera/verification.txt",LastResult);
                Debug.Log(LastResult);
            }
            finally { shift.combat.onCounterStarted.RemoveListener(CounterStarted); shift.combat.Interrupt(); Tick(1); }
        }
        static void CounterStarted()
        {
            counters++;
            if(counters>2) return;
            Check(shift.IsShifting,"Counter did not activate camera");
            Tick(shift.blendIn*.5f);
            float middle=shift.Weight;
            Check(middle>0 && middle<1,"Camera snapped instead of blending");
            Tick(0); Check(shift.Weight==middle,"Camera advanced while paused");
            Tick(shift.blendIn*.5f);
            Check(shift.Weight>.99f,"Camera did not reach side framing");
            Check(follow.CameraSide==side && follow.ShoulderOffset==shoulder,"Counter modified authored framing");
            Check(follow.CameraDistance==distance,"Counter modified authored distance");
            shift.combat.animationBridge.animator.Update(.16f);
            Capture(counters==1?"counter-right":"counter-left");
            // Complete the return between deterministic counter trials.
            Tick(1); Tick(1);
        }
        static void Capture(string name)
        {
            var cam=Camera.main;
            var virtualCam=follow.GetComponent<CinemachineCamera>();
            virtualCam.PreviousStateIsValid=false;
            // Each deterministic capture occurs in one Editor frame; bypass the once-per-frame cache.
            virtualCam.InternalUpdateCameraState(Vector3.up,-1);
            if(name.StartsWith("counter-"))
            {
                Vector3 shotDirection=virtualCam.State.GetFinalPosition()-shift.combat.transform.position;
                shotDirection.y=0;
                Check(Vector3.Angle(-shift.combat.transform.forward,shotDirection)>55,"Counter shot did not reach the side view");
            }
            var oldPosition=cam.transform.position; var oldRotation=cam.transform.rotation;
            cam.transform.SetPositionAndRotation(virtualCam.State.GetFinalPosition(),virtualCam.State.GetFinalOrientation());
            var hidden=new System.Collections.Generic.List<Renderer>();
            // Isolate the counter pair from the test's second attacker behind the player.
            foreach(var enemy in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
                if(Vector3.Dot(enemy.transform.position-shift.combat.transform.position,shift.combat.transform.forward)<0)
                    foreach(var renderer in enemy.GetComponentsInChildren<Renderer>())
                        if(renderer.enabled) { hidden.Add(renderer); renderer.enabled=false; }
            var rt=new RenderTexture(1280,720,24);
            var previous=cam.targetTexture; var active=RenderTexture.active;
            Texture2D texture=null;
            try
            {
                cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt;
                texture=new Texture2D(1280,720,TextureFormat.RGB24,false);
                texture.ReadPixels(new Rect(0,0,1280,720),0,0); texture.Apply();
                System.IO.Directory.CreateDirectory("Artifacts/CounterCamera");
                System.IO.File.WriteAllBytes("Artifacts/CounterCamera/"+name+".png",texture.EncodeToPNG());
            }
            finally { cam.targetTexture=previous; RenderTexture.active=active; cam.transform.SetPositionAndRotation(oldPosition,oldRotation); foreach(var renderer in hidden) if(renderer) renderer.enabled=true; if(texture) UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(rt); }
        }
    }
}
