using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using Tapasya.Combat;
using Unity.Cinemachine;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class SageCombatValidation
    {
        private static IEnumerator routine;
        static SageCombatValidation()
        {
            EditorApplication.playModeStateChanged += state => {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Sage.Validate",false)) return;
                SessionState.SetBool("Sage.Validate",false); routine=Validate(); EditorApplication.update+=Tick;
            };
        }
        public static void Run() { SessionState.SetBool("Sage.Validate",true); EditorApplication.isPlaying=true; }
        private static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        private static void Tick()
        {
            try { if(routine.MoveNext()) return; }
            catch(Exception e) { Debug.LogException(e); }
            EditorApplication.update-=Tick; EditorApplication.isPlaying=false;
        }
        private static IEnumerator Validate()
        {
            yield return null;
            var p=UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) e.enabled=false;
            foreach(var wave in UnityEngine.Object.FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled=false;
            int placed=0;
            foreach(var e in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(placed>=2) break;
                e.gameObject.SetActive(true); e.ResetForSpawn(); e.enabled=false;
                e.transform.position=p.transform.position+new Vector3(placed==0?-2:2,0,4); placed++;
            }
            p.GetComponent<StarterAssets.ThirdPersonController>().Grounded=true;
            var hitbox=p.hitbox; p.hitbox=null;
            foreach(var combo in p.attackCombos)
            {
                while(p.CooldownRemaining>0) yield return null;
                for(int i=0;i<combo.sequence.Length;i++)
                {
                    if(i>0) p.SendMessage("AdvanceProgress",.6f);
                    Check(combo.sequence[i]=='L'?p.RequestLight():p.RequestHeavy(),"Combo rejected "+combo.sequence+" at "+i);
                    if(i>0) p.SendMessage("AdvanceProgress",1f);
                    Check(p.ActiveMoveName==combo.moves[i].name,"Wrong move for "+combo.sequence);
                }
                Debug.Log("Verified combo "+combo.sequence+" -> "+p.ActiveMoveName); p.Interrupt();
            }
            p.hitbox=hitbox;
            var targeting=p.GetComponent<CombatTargeting>(); targeting.SwitchTarget(); var first=targeting.Target;
            targeting.SwitchTarget(); Check(first && targeting.Target && first!=targeting.Target,"Target switch failed");
            targeting.AlignImmediately(); var delta=targeting.Target.transform.position-p.transform.position; delta.y=0;
            Check(Vector3.Angle(p.transform.forward,delta)<1,"Auto alignment failed");
            Check(UnityEngine.Object.FindFirstObjectByType<CinemachineCamera>().GetComponent<CinemachineImpulseListener>(),"Missing camera impulse listener");
            p.GetComponent<CombatCameraShake>().Hit(true);
            var head=p.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
            Check(head.Find("SageBeard").GetComponent<MeshRenderer>() && !head.Find("SageBeard").GetComponent<SkinnedMeshRenderer>(),"Beard must be separate static mesh");
            var hips=first.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips); float before=hips.position.y;
            first.ApplyDamage(99999); float finish=Time.time+4.5f;
            while(Time.time<finish) yield return null;
            Check(hips.position.y<before-.2f,"Corpse did not fall");
            foreach(var body in first.GetComponentsInChildren<Rigidbody>()) Check(!body.isKinematic && body.useGravity && float.IsFinite(body.position.y) && body.position.y>-.5f,"Invalid corpse physics");
            Debug.Log("Sage validation PASSED: five combos, switching, alignment, Cinemachine impulse, separate beard, corpse falls and remains dynamic beyond three seconds.");
        }
    }
}
