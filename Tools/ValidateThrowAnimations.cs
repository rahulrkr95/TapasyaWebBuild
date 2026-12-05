using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Tapasya.Combat;
public static class ValidateThrowAnimations
{
    static readonly List<string> results = new List<string>();
    static void Check(bool pass, string message) { results.Add((pass ? "PASS: " : "FAIL: ") + message); File.WriteAllLines("Artifacts/ThrowAnimationIntegration/validation.txt", results); }
    public static string Main()
    {
        if(!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first"); var player = UnityEngine.Object.FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None).First(p=>p.GetComponent<UnityEngine.InputSystem.PlayerInput>());
        foreach(var wave in UnityEngine.Object.FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled=false;
        foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) e.gameObject.SetActive(false);
        if(!player.GetComponent<ParashuRecall>()) player.gameObject.AddComponent<ParashuRecall>(); player.GetComponent<CombatInput>().enabled=false; player.GetComponent<ParashuRecall>().enabled=false; player.GetComponent<ParashuRecall>().enabled=true; player.StartCoroutine(Run(player)); return "Throw animation validation started";
    }
    static void Capture(ShastraCombatController player,string name) { var cam=new GameObject("Transient throw review camera").AddComponent<Camera>(); cam.enabled=false; cam.fieldOfView=38; var center=player.transform.position+Vector3.up*1.05f; cam.transform.position=center+player.transform.forward*4+player.transform.right*3; cam.transform.LookAt(center); var rt=new RenderTexture(800,600,24); cam.targetTexture=rt; var pixels=new Texture2D(800,600,TextureFormat.RGB24,false); cam.Render(); var old=RenderTexture.active; RenderTexture.active=rt; pixels.ReadPixels(new Rect(0,0,800,600),0,0); pixels.Apply(); RenderTexture.active=old; File.WriteAllBytes("Artifacts/ThrowAnimationIntegration/live-"+name+".png",pixels.EncodeToPNG()); UnityEngine.Object.Destroy(cam.gameObject); rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(pixels); } static IEnumerator Run(ShastraCombatController player)
    {
        Application.runInBackground=true; Time.timeScale=1;
        player.Interrupt(); player.Health.RestoreFullHealth(); player.SetBlockHeld(false); player.SetParashuAway(false);
        var recall=player.GetComponent<ParashuRecall>(); var mount=player.GetComponent<HandWeaponMount>(); var animator=player.animationBridge.animator;
        int frame=Time.frameCount; yield return new WaitForSeconds(.3f);
        Check(Time.frameCount>frame,"Play mode frames advance");
        Check(!player.IsUnarmed && !player.IsBusy && !player.Health.IsDead && !recall.IsAway && !recall.IsAnimating,"Initial weapon state ready"); var target=GameObject.CreatePrimitive(PrimitiveType.Capsule); target.name="Transient throw impact target"; target.transform.position=player.transform.position+Vector3.up*1.5f+(Camera.main ? Camera.main.transform.forward : player.transform.forward)*3; target.transform.localScale=Vector3.one*1.5f; var health=target.AddComponent<CombatHealth>(); target.AddComponent<EnemyDamageReceiver>(); int impactBefore=HeavyImpact.ImpactCount, feedbackBefore=player.GetComponent<CombatCameraShake>().HitFeedbackCount; Physics.SyncTransforms(); Check(recall.Throw(),"Parashu throw accepted");
        Check(!recall.IsAway && recall.IsAnimating,"Axe remains held during windup");
        Check(!recall.Throw() && !player.RequestLight(),"Duplicate throw and melee rejected during windup");
        yield return new WaitForSeconds(.15f);
        Check(!recall.IsAway,"No instant axe release"); Capture(player,"windup");
        yield return new WaitForSeconds(.65f);
        Check(recall.IsAway && !mount.WeaponDrawn,"Axe released by throw clip and held mesh hidden"); Capture(player,"release"); Check(health.Current==76 && recall.IsEmbedded,"Axe connects once for 24 damage and embeds"); Check(HeavyImpact.ImpactCount>impactBefore && player.GetComponent<CombatCameraShake>().HitFeedbackCount>feedbackBefore,"Confirmed impact triggers hit pause and camera feedback");
        Check(animator.GetCurrentAnimatorClipInfo(animator.GetLayerIndex(ParashuRecall.AnimationLayer)).Any(c=>c.clip.name.Contains("ThrowWeapon")),"Imported weapon throw clip is playing");
        yield return new WaitForSeconds(1.2f);
        Check(!recall.IsAnimating,"Throw layer finishes");
        recall.Recall(); Check(recall.IsAnimating && !recall.IsReturning,"Recall gesture precedes return flight");
        yield return new WaitForSeconds(.1f);
        Check(!recall.IsReturning,"Recall does not pull instantly");
        yield return new WaitForSeconds(.6f);
        Check(recall.IsReturning || !recall.IsAway,"Recall motion starts return flight");
        yield return new WaitForSeconds(2);
        Check(!recall.IsAway && mount.WeaponDrawn,"Catch restores axe to hand");
        Check(!recall.IsAnimating,"Catch animation completes"); Check(health.Current==52,"Recall deals a separate 24 damage hit"); UnityEngine.Object.Destroy(target);
        Check(recall.Throw(),"Throw accepted after catch");
        player.onHit.Invoke(); yield return new WaitForSeconds(.8f);
        Check(!recall.IsAway && !recall.IsAnimating && mount.WeaponDrawn,"Hit interruption cancels windup without releasing axe");
        player.SetParashuAway(true); yield return new WaitForSeconds(.3f);
        var prop=LightThrowable.Available.FirstOrDefault(p=>p && p.CanPickup);
        Check(prop,"Throwable prop available");
        if(prop) {
            prop.transform.position=player.transform.position+player.transform.forward*.7f+Vector3.up*.8f;
            Physics.SyncTransforms();
            Check(player.Props.Interact(),"Object pickup accepted");
            Check(player.Props.BeginAim(),"Object aim accepted");
            yield return new WaitForSeconds(.4f);
            int layer=animator.GetLayerIndex(PlayerPropInteraction.AnimationLayer);
            Check(player.Props.IsAiming && animator.GetCurrentAnimatorClipInfo(layer).Any(c=>c.clip.name.Contains("Hold")),"Object aim uses dedicated hold clip");
            player.Props.CancelAim(); Check(player.Props.Held && !player.Props.IsAiming,"Cancel aim retains held object");
            Check(player.Props.RequestThrow(),"Object throw accepted");
            yield return new WaitForSeconds(.3f);
            Check(player.Props.Held,"Object stays in hand through windup");
            float finishBy=Time.time+4; while(player.Props.IsThrowing && Time.time<finishBy) yield return null;
            Check(!player.Props.Held && !player.Props.IsThrowing,"Object throw releases and completes");
        }
        File.WriteAllLines("Artifacts/ThrowAnimationIntegration/validation.txt", results);
        Debug.Log(string.Join("\n",results));
    }
}






