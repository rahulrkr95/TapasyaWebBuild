using UnityEngine;
namespace Tapasya.NPC {
public sealed class NpcObjective : MonoBehaviour {
 public string questId, objectiveId, prompt="Gather herbs";
 public float range=2; public bool collect;
 public System.Func<bool> condition;
 public System.Action interaction;
 public string sourceId;
 string SourceId=>sourceId ?? questId+"/"+objectiveId+"/"+transform.position.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
 public bool Available(ChapterOneQuests q)=> (condition?.Invoke() ?? true) && (interaction != null || (!q.HasSource(SourceId)&&q.IsActive(questId)&&(objectiveId!="herbs"||q.Count("forest-request")>0)));
 public void Record(ChapterOneQuests q) { if(!Available(q)) return; if(interaction!=null) interaction(); else q.RecordObjective(objectiveId,SourceId); }
 void Start() { journal=FindFirstObjectByType<ChapterOneQuests>(); if(condition!=null) marker=GetComponent<Renderer>(); }
 Renderer marker;
 ChapterOneQuests journal;
 void Update() { if(marker&&journal) marker.enabled=Available(journal); if(collect&&journal) foreach(var r in GetComponentsInChildren<Renderer>()) r.enabled=!journal.HasSource(SourceId); }
}}
