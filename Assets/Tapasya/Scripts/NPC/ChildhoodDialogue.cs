namespace Tapasya.NPC {
public static class ChildhoodDialogue {
 static string Role(NpcDialogue n)=>n.displayName.Contains("Jamadagni")?"father":n.displayName.Contains("Renuka")?"mother":n.displayName.Contains("Brother")?"brother":n.displayName.Contains("Disciple")?"disciple":"other";
 public static string Read(NpcDialogue n,ChapterOneQuests q) {
  switch(Role(n)) {
   case "father": return q.IsActive("introduction")?"Rama, I am Jamadagni, your father. Learn patience and kindness here. Meet your mother Renuka and our settlement disciple.":q.IsActive("gathering")?(q.Count("herbs")>=3?"These herbs will serve our ritual. Speak with me again before you ascend. I have two bow lessons for you.":"Look along the forest trail, behind the lower waterfall, and beyond the clearing. Bring the three herbs back to me."):q.IsActive("training")&&q.Count("brother-strike")>=2&&q.Count("jamadagni-strike")==0?"A quick strike opens a guard. A committed strike needs timing. Set your feet and hold Unarmed Attack to land a heavy strike on the marked post.":q.IsActive("ascent")?BowLesson(q):"Strength begins with service, patience, and care for others.";
   case "mother": return q.IsActive("introduction")?(q.Count("water-drawn")>0?"Thank you for bringing the water, Rama. I think the calf got out again.":"My son, fetch water from beside our hut. The settlement disciple can show you the way."):q.IsActive("chores")?"The calf slipped out. Start at the cattle gate and follow its tracks toward the river.":"Thank you for helping our household, Rama.";
   case "brother": return q.IsComplete("training")?"Your training is complete, little brother. Take this bow for the forest journey ahead.":"Come, little brother. Start with two quick unarmed strikes on the practice post. Then speak with Father. When he is satisfied, cross the bridge for the bow trial.";
   case "disciple": return "Welcome, Parshuram. This is our settlement beside your father's hermitage. Speak with your family; use Interact to help and explore.";
   default: return n.introduction;
  }
 }
 static string BowLesson(ChapterOneQuests q) {
  if(q.Count("bhargavastra-cast")==0)
   return "Rama, Bhargavastra begins with a single arrow. Send it high and let the volley fall on the practice ground. The usual sequence is two unarmed attacks, then Shoot. For this lesson, use the marked firing line.";
  if(q.Count("kalastambhanastra-cast")==0)
   return "Now learn Kālastambhanāstra. Two quick Shoot taps while airborne release an arrow that stops what it strikes and slows enemies nearby. At our practice line, use Interact and watch the moving target.";
  return "Follow the mountain path, Rama. At the summit, prepare yourself for the sacred fire.";
 }
 public static void Commit(NpcDialogue n,ChapterOneQuests q) {
  switch(Role(n)) {
   case "father": if(q.IsActive("training")) { q.RecordObjective("jamadagni-unarmed"); break; } if(q.IsActive("ascent")) { q.RecordObjective(q.Count("bhargavastra-cast")==0?"bhargavastra-lesson":"kalastambhanastra-lesson"); break; } q.RecordObjective("meet-jamadagni"); if(q.Count("herbs")>=3) q.RecordObjective("return-herbs"); else q.RecordObjective("forest-request"); break;
   case "mother": q.RecordObjective("meet-renuka"); q.RecordObjective("water"); break;
   case "brother": q.RecordObjective("meet-brother"); break;
   case "disciple": q.RecordObjective("meet-disciple"); break;
  }
 }
}}
