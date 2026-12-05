using System;
using Tapasya.NPC;
using Tapasya.TechTree;
using UnityEditor;
using UnityEngine;
namespace Tapasya.Editor {
public static class StoryProgressionValidation {
 class Memory : ITechProgressionStorage { public string json=""; public string Read(string id)=>json; public void Write(string id,string value)=>json=value; }
 static void Require(bool condition,string message) {if(!condition) throw new Exception(message);}
 [MenuItem("Tools/Tapasya/Chapter 1/Validate Story Progression")]
 public static void Run() {
  var go=new GameObject("Story validation");
  try {
   var q=go.AddComponent<ChapterOneQuests>(); q.chapter=StoryChapterDefinition.Childhood(); q.Storage=new Memory(); q.Restore();
   Require(q.Stage==0&&!q.AreaUnlocked("forest")&&q.AreaUnlocked("settlement"),"Initial access");
   q.RecordObjective("herbs"); q.Complete("training"); Require(q.Count("herbs")==0&&q.Stage==0,"No skipping");
   foreach(var id in new[]{"meet-jamadagni","meet-renuka","meet-disciple","water-drawn","water","cows","meet-brother"}) q.RecordObjective(id);
   q.RecordObjective("training-route"); Require(q.Count("training-route")==0,"Unarmed training gates the bridge route");
   foreach(var id in new[]{"brother-strike","brother-strike","jamadagni-unarmed","jamadagni-strike","training-route"}) q.RecordObjective(id);
   Require(!q.AreaUnlocked("forest"),"Clay trial gates forest access");
   foreach(var target in new[]{"clay-a","clay-b","clay-c"}) q.RecordObjective("clay-target",target);
   Require(q.Stage==3&&q.AreaUnlocked("forest")&&!q.AreaUnlocked("mountain"),"Forest access");
   q.RecordObjective("herbs","a"); Require(q.Count("herbs")==0,"Request required");
   q.RecordObjective("forest-request"); q.RecordObjective("herbs","a"); q.RecordObjective("herbs","a"); q.Restore();
   Require(q.Count("herbs")==1&&q.HasSource("a"),"Persistent unique pickups");
   q.RecordObjective("return-herbs"); Require(!q.AreaUnlocked("mountain"),"Require all herbs");
   q.RecordObjective("herbs","b"); q.RecordObjective("herbs","c");
   Require(q.Count("herbs")==2,"Final herb requires guardian victory");
   q.RecordObjective("clearing-checkpoint"); q.Restore();
   Require(q.Count("clearing-checkpoint")==1&&q.Count("guardian")==0,"Checkpoint persists without victory");
   q.RecordObjective("guardian"); q.RecordObjective("herbs","c"); q.RecordObjective("return-herbs");
   Require(q.AreaUnlocked("mountain")&&!q.AreaUnlocked("havan"),"Mountain access");
   q.RecordObjective("bhargavastra-cast"); Require(q.Count("bhargavastra-cast")==0,"Lesson requires Jamadagni");
   q.RecordObjective("bhargavastra-lesson"); q.RecordObjective("bhargavastra-cast");
   q.RecordObjective("wind-crossing"); Require(q.Count("wind-crossing")==0,"Both bow lessons precede the ascent");
   q.RecordObjective("kalastambhanastra-lesson"); q.RecordObjective("kalastambhanastra-cast");
   q.RecordObjective("wind-crossing"); q.RecordObjective("summit"); int endings=0; q.chapterCompleted.AddListener(()=>endings++);
   q.RecordObjective("ritual"); Require(!q.IsChapterComplete,"Ritual wood required");
   q.RecordObjective("ritual-wood"); q.RecordObjective("ritual"); q.RecordObjective("ritual"); q.Restore();
   Require(q.IsChapterComplete&&endings==1&&!q.IsComplete("exploration"),"Ending once; side quests optional; completed save restores");
   foreach (int legacyCount in new[]{5,10,12})
   {
    var legacy = new[]{"meet-jamadagni","meet-renuka","meet-disciple","water","cows","meet-brother","training-route","forest-request","herbs","return-herbs","summit","ritual"};
    var entries = System.Linq.Enumerable.Select(System.Linq.Enumerable.Take(legacy,legacyCount), id => "{\"id\":\""+id+"\",\"count\":"+(id=="herbs"?3:1)+"}");
    q.Storage = new Memory { json = "{\"version\":1,\"chapter\":\"childhood\",\"counts\":["+string.Join(",",entries)+"],\"sources\":[]}" };
    q.Restore();
    if (legacyCount == 5)
     Require(q.IsActive("training")&&q.Count("water-drawn")==1&&q.Count("cows")==1&&q.Count("clay-target")==0,"Legacy save before training keeps completed chores");
    else
     Require(q.Count("clay-target")==3&&q.Count("guardian")==1&&q.AreaUnlocked("mountain")&&q.IsChapterComplete==(legacyCount==12),"Version-one save migration");
   }
   Debug.Log("STORY_PROGRESSION_VALIDATION_PASS");
  } finally {UnityEngine.Object.DestroyImmediate(go);}
 }
}}
