using System;
using UnityEngine;
namespace Tapasya.NPC {
[Serializable] public class StoryObjective { public string id, description; public int requiredCount = 1; }
[Serializable] public class StoryQuest {
 public string id, title; public bool optional;
 public string[] prerequisites = new string[0], unlockAreas = new string[0];
 public StoryObjective[] objectives = new StoryObjective[0];
}
[CreateAssetMenu(menuName="Tapasya/Story/Chapter")]
public class StoryChapterDefinition : ScriptableObject {
 public string id, title; public StoryQuest[] quests;
 public static StoryChapterDefinition Childhood() {
  var c = CreateInstance<StoryChapterDefinition>(); c.id="childhood"; c.title="Chapter 1: Jamadagni's Ashram";
  c.quests=new[] {
   Q("introduction","Meet your family and settlement","","","meet-jamadagni","Speak with Jamadagni","meet-renuka","Speak with Renuka","meet-disciple","Meet the settlement disciple","water-drawn","Draw water for Renuka","water","Bring the water to Renuka"),
   Q("chores","Help the household","introduction","","cows","Bring the calf home"),
   Q("training","Train with your brothers","chores","forest","meet-brother","Speak with an elder brother","brother-strike","Land two unarmed light strikes","jamadagni-unarmed","Speak with Jamadagni about timing","jamadagni-strike","Land a heavy unarmed strike","training-route","Run the bridge route","clay-target","Break three clay targets"),
   Q("gathering","Jamadagni's forest request","training","mountain","forest-request","Ask Jamadagni for his forest request","herbs","Collect three sacred herb bundles","clearing-checkpoint","Enter the clearing","guardian","Defeat the forest guardian","return-herbs","Return to Jamadagni"),
   Q("ascent","Ascend the sacred mountain","gathering","havan","bhargavastra-lesson","Learn Bhargavastra from Jamadagni","bhargavastra-cast","Cast Bhargavastra at the practice range","kalastambhanastra-lesson","Learn Kālastambhanāstra from Jamadagni","kalastambhanastra-cast","Stop the moving practice target","wind-crossing","Cross the exposed mountain path","summit","Reach the summit"),
   Q("ritual","Complete the Havan Kund ritual","ascent","","ritual-wood","Place wood at the Havan Kund","ritual","Remain still and hold Cast at the Havan Kund"),
   Q("exploration","Explore the forest (optional)","training","","forest-clearing","Discover the waterfall overlook"),
   Q("meditation","Mountain reflection (optional)","gathering","","rest","Visit the resting point") };
  c.quests[2].objectives[1].requiredCount=2; c.quests[2].objectives[5].requiredCount=3; c.quests[3].objectives[1].requiredCount=3; c.quests[6].optional=c.quests[7].optional=true; return c;
 }
 static StoryQuest Q(string id,string title,string prerequisite,string area,params string[] pairs) {
  var q=new StoryQuest { id=id,title=title,prerequisites=prerequisite==""?new string[0]:new[]{prerequisite},unlockAreas=area==""?new string[0]:new[]{area}, objectives=new StoryObjective[pairs.Length/2] };
  for(int i=0;i<q.objectives.Length;i++) q.objectives[i]=new StoryObjective {id=pairs[i*2],description=pairs[i*2+1]}; return q;
 }
}}
