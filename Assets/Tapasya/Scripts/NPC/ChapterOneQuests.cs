using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using Tapasya.TechTree;
namespace Tapasya.NPC {
// Central journal shared by NPCs, scene events and future chapter definitions.
public sealed class ChapterOneQuests : MonoBehaviour {
 [Serializable] class Entry { public string id; public int count; }
 [Serializable] class Progress { public int version=3; public string chapter; public List<Entry> counts=new List<Entry>(); public List<string> sources=new List<string>(); }
 public StoryChapterDefinition chapter;
 readonly HashSet<string> active=new HashSet<string>(), complete=new HashSet<string>(), sources=new HashSet<string>();
 readonly Dictionary<string,int> counts=new Dictionary<string,int>();
 public UnityEvent<string> questAccepted=new UnityEvent<string>(), questCompleted=new UnityEvent<string>();
 public UnityEvent<int> stageChanged=new UnityEvent<int>();
 public UnityEvent chapterCompleted=new UnityEvent();
 public event Action Changed;
 public int Stage {get;private set;}
 public string CurrentChapter=>chapter.id;
 public StoryQuest CurrentQuest=>chapter.quests.FirstOrDefault(q=>!q.optional&&!IsComplete(q.id));
 public bool IsChapterComplete=>CurrentQuest==null;
 public ITechProgressionStorage Storage {get;set;}=new LocalTechProgressionStorage();
 string playerId; bool writable=true;
 string SaveId=>"story.v1."+playerId+"."+chapter.id;
 void Awake() { if(!chapter) chapter=StoryChapterDefinition.Childhood(); Restore(); }
 void Update() { if(playerId!=TechProgression.ActivePlayerId) Restore(); }
 public void Restore() {
  playerId=TechProgression.ActivePlayerId; counts.Clear(); sources.Clear(); active.Clear(); complete.Clear(); writable=true;
  try {
   string json=Storage.Read(SaveId);
   if(!string.IsNullOrEmpty(json)) {
    var data=JsonUtility.FromJson<Progress>(json);
    if(data==null||(data.version<1||data.version>3)||data.chapter!=chapter.id||data.counts==null||data.sources==null) throw new InvalidOperationException("Invalid story record");
    foreach(var e in data.counts) { if(e==null||string.IsNullOrEmpty(e.id)||e.count<0) throw new InvalidOperationException("Invalid objective"); counts[e.id]=e.count; }
    foreach(var s in data.sources) sources.Add(s);
    if(data.version==1&&chapter.id=="childhood") {
     if(Count("water")>0) counts["water-drawn"]=1;
     if(Count("meet-brother")>0&&Count("training-route")>0) counts["clay-target"]=3;
     if(Count("return-herbs")>0) { counts["clearing-checkpoint"]=1; counts["guardian"]=1; }
     if(Count("summit")>0) { counts["bhargavastra-lesson"]=1; counts["bhargavastra-cast"]=1; counts["wind-crossing"]=1; }
     if(Count("ritual")>0) counts["ritual-wood"]=1;
    }
    if(data.version<3&&chapter.id=="childhood") {
     if(Count("training-route")>0) { counts["brother-strike"]=2; counts["jamadagni-unarmed"]=1; counts["jamadagni-strike"]=1; }
     if(Count("wind-crossing")>0||Count("summit")>0) {
      counts["kalastambhanastra-lesson"]=1; counts["kalastambhanastra-cast"]=1;
     }
    }
   }
  } catch(Exception e) { counts.Clear(); sources.Clear(); writable=false; Debug.LogError("Story save preserved; progression is read-only: "+e.Message,this); }
  Rebuild(false); Changed?.Invoke();
 }
 public bool IsActive(string id)=>!string.IsNullOrEmpty(id)&&active.Contains(id);
 public bool IsComplete(string id)=>!string.IsNullOrEmpty(id)&&complete.Contains(id);
 public int Count(string id)=>!string.IsNullOrEmpty(id)&&counts.TryGetValue(id,out int v)?v:0;
 public bool HasSource(string id)=>sources.Contains(id);
 public void SetStage(int value) { /* Derived from quest completion. */ }
 public void Accept(string id) { /* Prerequisites activate quests automatically. */ }
 public void Complete(string id) { Rebuild(true); }
 public void RecordObjective(string id)=>RecordObjective(id,null);
 public void RecordObjective(string id,string source) {
  if(!writable||string.IsNullOrEmpty(id)||(!string.IsNullOrEmpty(source)&&sources.Contains(source))) return;
  var objective=chapter.quests.Where(q=>IsActive(q.id)).SelectMany(q=>q.objectives).FirstOrDefault(o=>o.id==id&&Count(id)<o.requiredCount);
  if(objective==null) return;
  if(id=="return-herbs"&&Count("herbs")<3) return;
  if(chapter.id=="childhood") {
   if(id=="water-drawn"&&Count("meet-renuka")==0) return;
   if(id=="water"&&Count("water-drawn")==0) return;
   if(id=="cows"&&Count("water")==0) return;
   if(id=="brother-strike"&&Count("meet-brother")==0) return;
   if(id=="jamadagni-unarmed"&&Count("brother-strike")<2) return;
   if(id=="jamadagni-strike"&&Count("jamadagni-unarmed")==0) return;
   if(id=="training-route"&&Count("jamadagni-strike")==0) return;
   if(id=="clay-target"&&Count("training-route")==0) return;
   if(id=="clearing-checkpoint"&&Count("herbs")<2) return;
   if(id=="guardian"&&Count("clearing-checkpoint")==0) return;
   if(id=="bhargavastra-cast"&&Count("bhargavastra-lesson")==0) return;
   if(id=="kalastambhanastra-lesson"&&Count("bhargavastra-cast")==0) return;
   if(id=="kalastambhanastra-cast"&&Count("kalastambhanastra-lesson")==0) return;
   if(id=="wind-crossing"&&Count("kalastambhanastra-cast")==0) return;
   if(id=="summit"&&Count("wind-crossing")==0) return;
   if(id=="herbs"&&Count("herbs")>=2&&Count("guardian")==0) return;
   if(id=="return-herbs"&&Count("guardian")==0) return;
   if(id=="ritual"&&Count("ritual-wood")==0) return;
  }
  if(id=="herbs"&&Count("forest-request")==0) return;
  counts[id]=Count(id)+1; if(!string.IsNullOrEmpty(source)) sources.Add(source);
  Rebuild(true); Save(); Changed?.Invoke();
 }
 void Rebuild(bool notify) {
  bool finished=IsChapterComplete;
  foreach(var q in chapter.quests) {
   if(!q.prerequisites.All(IsComplete)) continue;
   if(q.objectives.All(o=>Count(o.id)>=o.requiredCount)) { active.Remove(q.id); if(complete.Add(q.id)&&notify) questCompleted.Invoke(q.id); }
   else if(!complete.Contains(q.id)&&active.Add(q.id)&&notify) questAccepted.Invoke(q.id);
  }
  int stage=chapter.quests.Count(q=>!q.optional&&IsComplete(q.id));
  if(Stage!=stage) {Stage=stage;if(notify) stageChanged.Invoke(stage);}
  if(notify&&!finished&&IsChapterComplete) chapterCompleted.Invoke();
 }
 public bool AreaUnlocked(string id)=>id=="hermitage"||id=="settlement"||chapter.quests.Any(q=>IsComplete(q.id)&&q.unlockAreas.Contains(id));
 public string ObjectiveText=>IsChapterComplete?chapter.title+"\nChapter complete":CurrentQuest.title+"\n"+string.Join("\n",CurrentQuest.objectives.Select(o=>o.description+" ("+Mathf.Min(Count(o.id),o.requiredCount)+"/"+o.requiredCount+")"));
 void Save() {
  var data=new Progress {chapter=chapter.id,sources=sources.ToList(),counts=counts.Select(p=>new Entry{id=p.Key,count=p.Value}).ToList()};
  try { Storage.Write(SaveId,JsonUtility.ToJson(data)); } catch(Exception e) { Debug.LogError("Story save failed: "+e.Message,this); }
 }
}}
