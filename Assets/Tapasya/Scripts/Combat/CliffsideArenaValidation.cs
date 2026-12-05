#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace Tapasya.Combat
{
    // Explicitly attached by the editor verification command; never present in the saved level.
    public sealed class CliffsideArenaValidation : MonoBehaviour
    {
        IEnumerator Start()
        {
            var waves = FindFirstObjectByType<EnemyWaveController>();
            waves.enabled = false;
            foreach (var current in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
                current.gameObject.SetActive(false);
            EnemyAI prefab = null;
            foreach (var wave in waves.waves)
                if (wave.PrefabAt(0)) { prefab = wave.PrefabAt(0); break; }
            if (!prefab) throw new System.InvalidOperationException("No wave enemy prefab to verify.");
            var edge = Instantiate(prefab,new Vector3(0,22.2f,-28.7f),Quaternion.identity);
            var control = Instantiate(prefab,new Vector3(0,22.2f,-18),Quaternion.identity);
            edge.name = "Cliff knockback validation";control.name = "Safe ground knockback control";
            edge.target = control.target = null;
            edge.gameObject.AddComponent<CliffsideCombatant>();control.gameObject.AddComponent<CliffsideCombatant>();
            yield return new WaitForSeconds(.3f);
            var edgeMotor = edge.GetComponent<CharacterController>();
            edgeMotor.Move(Vector3.down*.5f);
            var controlMotor=control.GetComponent<CharacterController>();controlMotor.Move(Vector3.down*.5f);
            float initialY=edge.transform.position.y;
            bool walkingBlocked=edge.GetComponent<CliffsideCombatant>().KeepWalkingOnLedge(Vector3.back)==Vector3.zero;
            var attacker=GameObject.Find("PlayerArmature");
            edge.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(attacker,
                edge.transform.position+Vector3.forward*2,1,false,3,.35f,1.5f,true,0,false));
            control.GetComponent<EnemyDamageReceiver>().ReceiveDamage(new DamageInfo(attacker,
                control.transform.position+Vector3.forward*2,1,false,3,.35f,1.5f,true,0,false));
            yield return new WaitForSeconds(3);
            var path=new NavMeshPath();
            bool sampled=NavMesh.SamplePosition(new Vector3(0,22,-24),out var start,2,NavMesh.AllAreas)
                & NavMesh.SamplePosition(new Vector3(-3,43,21),out var end,2,NavMesh.AllAreas);
            bool complete=sampled&&NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)
                &&path.status==NavMeshPathStatus.PathComplete;
            var report=new Report {
                frame=Time.frameCount,navigationConnectsAllTerraces=complete,pathCorners=path.corners.Length,
                attackKnockbackDefeatedEnemy=edge.Health.IsDead,
                cliffFallDetected=edge.GetComponent<CliffsideCombatant>().FellFromCliff,
                enemyDrop=initialY-edge.transform.position.y,
                sameAttackOnSafeGroundSurvives=!control.Health.IsDead,
                edgeWalkingIsBlocked=walkingBlocked
            };
            Directory.CreateDirectory("Artifacts/CliffsideArena");
            File.WriteAllText("Artifacts/CliffsideArena/playmode-verification.json",JsonUtility.ToJson(report,true));
            Debug.Log("CLIFFSIDE_VALIDATION "+JsonUtility.ToJson(report));
            Destroy(edge.gameObject);Destroy(control.gameObject);Destroy(gameObject);
        }
        [System.Serializable] class Report
        {
            public int frame,pathCorners;
            public bool navigationConnectsAllTerraces,attackKnockbackDefeatedEnemy,cliffFallDetected,
                sameAttackOnSafeGroundSurvives,edgeWalkingIsBlocked;
            public float enemyDrop;
        }
    }
}
#endif
