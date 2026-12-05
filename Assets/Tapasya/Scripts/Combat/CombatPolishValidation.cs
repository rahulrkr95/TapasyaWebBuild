#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;
namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public sealed class CombatPolishValidation : MonoBehaviour
    {
        static CombatPolishValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("CombatPolish.Run",false))
                { SessionState.SetBool("CombatPolish.Run",false); Begin(); }
            };
        }
        public static void RunFromEditor()
        { Application.runInBackground=true; SessionState.SetBool("CombatPolish.Run",true); EditorApplication.isPlaying=true; }
        readonly List<string> results=new List<string>();
        ShastraCombatController player;
        EnemyAI animal;
        void Check(bool pass,string text) { if(!pass) throw new InvalidOperationException(text); results.Add("PASS: "+text); }
        public static void Begin()
        {
            if(!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first");
            new GameObject("Transient combat polish validation").AddComponent<CombatPolishValidation>();
        }
        IEnumerator Start()
        {
            var run=Run(); Exception error=null;
            while(true)
            {
                object next=null; bool more=false;
                try { more=run.MoveNext(); if(more) next=run.Current; } catch(Exception e) { error=e; }
                if(error!=null || !more) break;
                yield return next;
            }
            if(animal) Destroy(animal.gameObject);
            Directory.CreateDirectory("Artifacts/CombatPolish");
            results.Add(error==null?"PASS: combat polish runtime validation":"FAIL: "+error);
            File.WriteAllLines("Artifacts/CombatPolish/verification.txt",results);
            if(error!=null) Debug.LogException(error);
            EditorApplication.isPlaying=false;
        }
        IEnumerator Run()
        {
            player=FindFirstObjectByType<ShastraCombatController>();
            player.GetComponent<CombatInput>().enabled=false;
            foreach(var w in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) w.enabled=false;
            foreach(var e in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) e.gameObject.SetActive(false);
            player.Health.maximum=10000; player.Health.RestoreFullHealth();
            yield return new WaitForSeconds(.7f);
            var movement=player.GetComponent<StarterAssets.ThirdPersonController>();
            Check(player.RequestJump(),"First jump accepted");
            yield return new WaitForSeconds(.18f);
            float firstY=player.transform.position.y;
            Check(player.IsAirborne && player.RequestJump(),"Second press in air produces double jump");
            Check(FindObjectsByType<JumpPlatform>(FindObjectsSortMode.None).Length==1,"Exactly one temporary platform appears");
            Check(!player.RequestJump(),"Third jump is rejected");
            yield return new WaitForSeconds(.25f);
            Check(player.transform.position.y>firstY+.35f,"Double jump gains height");
            yield return new WaitForSeconds(2.5f);
            Check(movement.Grounded,"Player lands after double jump");
            Check(FindObjectsByType<JumpPlatform>(FindObjectsSortMode.None).Length==0,"Platform cleans up");
            Check(player.RequestJump(),"Landing restores jump availability");
            yield return new WaitForSeconds(.18f);
            Check(player.RequestJump(),"Landing restores second jump");
            yield return new WaitForSeconds(3);
            movement.BeginCombatRise(7,null);
            yield return new WaitForSeconds(.52f);
            float apex=player.transform.position.y;
            yield return new WaitForSeconds(.3f);
            Check(Mathf.Abs(player.transform.position.y-apex)<.06f,"Player stays suspended at launch apex");
            yield return new WaitForSeconds(2);
            foreach(string species in new[]{"Boar","Bear"})
            {
                animal=Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/DeluxeAnimals/"+species+".prefab")).GetComponent<EnemyAI>();
                var motor=animal.GetComponent<CharacterController>(); motor.enabled=false;
                animal.transform.position=player.transform.position+player.transform.forward*4; motor.enabled=true;
                animal.target=player; animal.attack=null;
                yield return new WaitForSeconds(.7f);
                var animator=animal.GetComponent<Animator>();
                Check(animator.GetFloat("Speed")>.1f && Mathf.Abs(animator.GetFloat("MotionSpeed")-1)<.01f,species+" uses measured locomotion with natural cadence");
                CaptureAnimal(species+"-Walk-runtime");
                var skeleton=animal.GetComponentsInChildren<Transform>().First(t=>t.name.EndsWith("_ROOTSHJnt"));
                var standing=skeleton.localRotation;
                animal.Health.ApplyDamage(10000);
                yield return new WaitForSeconds(.3f);
                Check(animator.enabled && animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Combat.Death"),species+" plays imported death clip");
                yield return new WaitForSeconds(1.6f);
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Combat.Death"),species+" remains in death pose");
                Check(Quaternion.Angle(standing,skeleton.localRotation)>20,species+" death clip visibly deforms the skeleton");
                CaptureAnimal(species+"-Die-runtime");
                animal.gameObject.SetActive(false); animal.ResetForSpawn(); animal.gameObject.SetActive(true);
                yield return null;
                Check(!animal.Health.IsDead && animal.CurrentState!=EnemyAI.State.Dead && animator.enabled,species+" resets from pooled death");
                Destroy(animal.gameObject); animal=null;
            }
            animal=Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/Archer.prefab")).GetComponent<EnemyAI>();
            var archerMotor=animal.GetComponent<CharacterController>(); archerMotor.enabled=false;
            animal.transform.position=player.transform.position+player.transform.forward*5;
            animal.transform.LookAt(player.transform.position); archerMotor.enabled=true; animal.target=player;
            float before=player.Health.Current;
            yield return new WaitForSeconds(5);
            Check(player.Health.Current<before,"Weak archer releases an actual arrow that damages the player");
            Destroy(animal.gameObject); animal=null;
            player.Interrupt();
            Check(player.RequestBasicSpell(),"Basic cast accepted");
            float until=Time.time+2;
            while(Time.time<until && !FindObjectsByType<TrailRenderer>(FindObjectsSortMode.None).Any(t=>t.gameObject.name=="Basic magic shot")) yield return null;
            Check(FindObjectsByType<TrailRenderer>(FindObjectsSortMode.None).Any(t=>t.gameObject.name=="Basic magic shot"),"Basic cast releases distinct projectile trail");
            yield return new WaitForSeconds(4);
            Check(FindObjectsByType<MysticCastVfx>(FindObjectsSortMode.None).Length==0,"Cast rings clean up");
        }
        void CaptureAnimal(string name)
        {
            Directory.CreateDirectory("Artifacts/CombatPolish");
            var renderers=animal.GetComponentsInChildren<SkinnedMeshRenderer>();
            var bounds=renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
            var go=new GameObject("Transient animal review camera"); var camera=go.AddComponent<Camera>(); camera.enabled=false; camera.fieldOfView=38;
            camera.transform.position=bounds.center+new Vector3(1.4f,.7f,1.6f)*Mathf.Max(1,bounds.extents.magnitude); camera.transform.LookAt(bounds.center);
            var rt=RenderTexture.GetTemporary(960,540,24); var old=RenderTexture.active;
            camera.targetTexture=rt; camera.Render(); RenderTexture.active=rt;
            var pixels=new Texture2D(960,540,TextureFormat.RGB24,false);
            pixels.ReadPixels(new Rect(0,0,960,540),0,0); pixels.Apply(); File.WriteAllBytes("Artifacts/CombatPolish/"+name+".png",pixels.EncodeToPNG());
            RenderTexture.active=old; camera.targetTexture=null; RenderTexture.ReleaseTemporary(rt); Destroy(pixels); Destroy(go);
        }
    }
}
#endif
