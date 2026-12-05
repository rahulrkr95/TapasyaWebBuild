#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tapasya.Combat
{
    public sealed class ChapterOneRevisionValidation : MonoBehaviour
    {
        sealed class MemoryStorage : Tapasya.TechTree.ITechProgressionStorage { public string Read(string id)=>null; public void Write(string id,string json){} }
        readonly List<string> results=new List<string>();
        void Check(bool pass,string message){results.Add((pass?"PASS: ":"FAIL: ")+message);}
        IEnumerator Start()
        {
            var player=FindFirstObjectByType<ShastraCombatController>();
            var scene=player.gameObject.scene;
            var story=FindFirstObjectByType<Tapasya.NPC.ChildhoodStoryScene>();
            var movement=player.GetComponent<StarterAssets.ThirdPersonController>();
            bool movementEnabled=movement&&movement.enabled;
            var start=player.transform.position;
            var pointer=FindFirstObjectByType<Tapasya.NPC.ChapterOneMissionPointer>();
            yield return null;
            Check(pointer&&(!string.IsNullOrEmpty(pointer.Destination)||FindFirstObjectByType<Tapasya.NPC.ChapterOneQuests>().IsChapterComplete),"Current mission has a destination (or chapter is complete)");
            var interactor=player.GetComponent<Tapasya.NPC.NpcInteractor>();var savedJournal=interactor.journal;
            var journalObject=new GameObject("Temporary story validation");var journal=journalObject.AddComponent<Tapasya.NPC.ChapterOneQuests>();journal.Storage=new MemoryStorage();journal.Restore();interactor.journal=journal;
            Check(player.IsUnarmed&&!player.AstrasAvailable&&!player.AxeCombatAvailable&&!player.BowCombatAvailable,"Fresh Chapter 1 is unarmed with Astras, Parashu, and bow locked");
            Check(!player.Bow.BeginCharge()&&!player.RequestAstra(0)&&!player.Bow.RequestVolleyAstra(),"Chapter 1 rejects early bow and all Astra entry points");
            Check(player.RequestLight(),"Chapter 1 allows unarmed attacks");player.Interrupt();
            foreach(var objective in new[]{"meet-jamadagni","meet-renuka","meet-disciple","water-drawn","water","cows","meet-brother","brother-strike","brother-strike","jamadagni-unarmed","jamadagni-strike","training-route"})journal.RecordObjective(objective);
            Check(player.BowCombatAvailable&&!journal.IsComplete("training"),"Training bow is available before passing the trial");
            foreach(var target in new[]{"clay-a","clay-b","clay-c"}) journal.RecordObjective("clay-target",target);
            Check(player.BowCombatAvailable&&!player.AstrasAvailable&&!player.AxeCombatAvailable,"Completing brothers' training unlocks only the bow");
            Check(player.Bow.BeginCharge(),"Earned Chapter 1 bow can be drawn");player.Bow.Cancel();
            interactor.journal=savedJournal;Destroy(journalObject);
            if(story)story.enabled=false;
            // Keep gravity and ground detection advancing during animation tests.
            if(movement)movement.enabled=true;
            var inputs=player.GetComponent<StarterAssets.StarterAssetsInputs>();if(inputs)inputs.move=Vector2.zero;
            var validationScene=SceneManager.CreateScene("Temporary Astra validation");
            SceneManager.MoveGameObjectToScene(player.gameObject,validationScene);
            var source=new GameObject("Temporary damage source");
            try
            {
                for(int index=0;index<5;index++)
                {
                    player.Interrupt();player.Health.RestoreFullHealth();
                    player.SetParashuAway(index == SimpleCombatControls.BhookampIndex, silent: true);
                    yield return new WaitForSeconds(.3f);
                    float readyDeadline=Time.time+5;
                    while(!player.CanBeginRanged&&Time.time<readyDeadline)yield return null;
                    bool started=player.RequestRangedCombo(index);
                    Check(started,"Astra "+index+" starts");
                    if(!started)continue;
                    float health=player.Health.Current;
                    var hit=player.ReceiveDamage(new DamageInfo(source,player.transform.position+Vector3.forward,10,true));
                    Check(player.IsAstraProtected&&hit==DamageResult.Ignored&&player.Health.Current==health,"Astra "+index+" protects immediately against unblockable damage");
                    float deadline=Time.time+12;
                    while(player.IsAstraProtected&&Time.time<deadline)
                    {
                        player.ReceiveDamage(new DamageInfo(source,player.transform.position+Vector3.forward,10));
                        yield return null;
                    }
                    Check(!player.IsAstraProtected&&player.Health.Current==health,"Astra "+index+" remains protected through animation and then ends");
                    player.Interrupt();
                    hit=player.ReceiveDamage(new DamageInfo(source,player.transform.position+Vector3.forward,10));
                    Check(hit==DamageResult.Hit&&player.Health.Current<health,"Damage resumes after Astra "+index);
                    yield return new WaitForSeconds(.6f);
                }
                player.Interrupt();player.Health.RestoreFullHealth();
                var visuals=Resources.Load<AstraVisualLibrary>("AstraVisuals");
                var targets=new List<GameObject>();
                foreach(float offset in new[]{-1.2f,1.2f,6f})
                {
                    var victim=new GameObject("Temporary eruption target",typeof(CombatHealth),typeof(EnemyDamageReceiver),typeof(CapsuleCollider));
                    victim.transform.position=player.transform.position+Vector3.right*offset;victim.GetComponent<CapsuleCollider>().center=Vector3.up*.8f;
                    victim.AddComponent<BoxCollider>().center=Vector3.up;targets.Add(victim);
                }
                Physics.SyncTransforms();
                AstraGroundEffect.Pound(player,visuals,2,true);
                bool centered=false;
                int rocksAtEnemies=0;
                foreach(var effect in FindObjectsByType<AstraGroundEffect>(FindObjectsSortMode.None))
                    if(effect.name=="Parvata ground eruption")
                    {
                        var delta=effect.transform.position-player.transform.position;delta.y=0;
                        if(delta.sqrMagnitude<.01f&&effect.IsBurning)
                        {
                            centered=true;
                            foreach(Transform child in effect.transform)
                                if(child.name==visuals.boulder.name+"(Clone)")
                                {
                                    var point=child.position-player.transform.position;
                                    if(Mathf.Abs(Mathf.Abs(point.x)-1.2f)<.01f&&Mathf.Abs(point.z)<.01f)rocksAtEnemies++;
                                }
                        }
                    }
                Check(centered,"Bhookamp boulders and burning area are centered on the caster");
                Check(rocksAtEnemies==2,"Bhookamp places one boulder at each nearby enemy, excluding the distant enemy");
                foreach(var target in targets)Destroy(target);
                var arrowGo=new GameObject("Temporary range-test arrow");arrowGo.transform.position=new Vector3(0,1000,0);
                var arrow=arrowGo.AddComponent<ArrowProjectile>();arrow.Launch(source,100,10,false,maxDistance:2);
                yield return new WaitForSeconds(.1f);
                Check(!arrow.IsFlying&&arrow.transform.position.z<=2.001f,"Arrow expires at its configured maximum travel distance");
                Destroy(arrowGo);
                var archerPrefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Enemies/Archer.prefab");
                var archerObject=Instantiate(archerPrefab,start+Vector3.forward*6,Quaternion.LookRotation(Vector3.back));
                var archer=archerObject.GetComponent<EnemyAI>();archer.target=player;
                float aimDeadline=Time.time+5;
                while(archer.CurrentState!=EnemyAI.State.Attack&&Time.time<aimDeadline)yield return null;
                Check(archer.CurrentState==EnemyAI.State.Attack,"Archer begins aiming within range");
                var heading=archer.transform.rotation;
                player.transform.position=start+Vector3.right*4;
                yield return new WaitForSeconds(.2f);
                Check(Quaternion.Angle(heading,archer.transform.rotation)>1,"Archer rotates during its aiming animation as the player moves");
                Destroy(archerObject);player.transform.position=start;
            }
            finally
            {
                player.Interrupt();player.Health.RestoreFullHealth();
                SceneManager.MoveGameObjectToScene(player.gameObject,scene);
                player.transform.position=start;
                if(movement)movement.enabled=movementEnabled;
                if(story)story.enabled=true;
                Destroy(source);SceneManager.UnloadSceneAsync(validationScene);
                Directory.CreateDirectory("Artifacts/Chapter1Gameplay");
                File.WriteAllLines("Artifacts/Chapter1Gameplay/PlayModeValidation.txt",results);
                Debug.Log(string.Join("\n",results));
            }
        }
    }
}
#endif
