var terrain=UnityEngine.Terrain.activeTerrain;
var all=UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None);
var posts=all.Where(t=>t.name=="Split timber fence post").ToArray();
float postError=posts.Max(t=>UnityEngine.Mathf.Abs(t.position.y-t.lossyScale.y-terrain.SampleHeight(t.position)-terrain.transform.position.y));
int supportedMarkers=UnityEngine.Object.FindObjectsByType<Tapasya.NPC.NpcObjective>(UnityEngine.FindObjectsSortMode.None).Count(o=>o.GetComponent<UnityEngine.Renderer>()&&o.GetComponent<UnityEngine.Renderer>().sharedMaterial&&o.GetComponent<UnityEngine.Renderer>().sharedMaterial.shader.isSupported);
var beds=UnityEngine.Object.FindObjectsByType<UnityEngine.MeshCollider>(UnityEngine.FindObjectsSortMode.None).Where(c=>c.name=="Combined Cultivated dark earth").ToArray();
int bedHits=0;
foreach(float x in new[]{-27.5f,3f})for(int row=0;row<7;row++)
{
 float z=x<0?-42+row*2.5f:-44+row*(10f/6);
 if(UnityEngine.Physics.Raycast(new UnityEngine.Vector3(x,35,z),UnityEngine.Vector3.down,out var hit,20)&&hit.collider.name=="Combined Cultivated dark earth")bedHits++;
}
var controller=UnityEngine.GameObject.Find("PlayerArmature").GetComponent<UnityEngine.CharacterController>();
var before=controller.transform.position;
controller.enabled=false;controller.transform.position=new UnityEngine.Vector3(-28,30,-45);controller.enabled=true;
UnityEngine.Physics.SyncTransforms();controller.Move(UnityEngine.Vector3.down*10);
float lowest=100,highest=-100;
try
{
 for(int i=0;i<320;i++)
 {
  controller.Move(new UnityEngine.Vector3(0,-.04f,.05f));
  var p=controller.transform.position;
  if(UnityEngine.Physics.Raycast(p+UnityEngine.Vector3.up*2,UnityEngine.Vector3.down,out var hit,5,~(1<<controller.gameObject.layer)))
  {float gap=controller.bounds.min.y-hit.point.y;lowest=UnityEngine.Mathf.Min(lowest,gap);highest=UnityEngine.Mathf.Max(highest,gap);}
 }
}
finally{controller.enabled=false;controller.transform.position=before;controller.enabled=true;UnityEngine.Physics.SyncTransforms();}
var report=new {frame=UnityEngine.Time.frameCount,fencePosts=posts.Length,maxFenceBaseError=postError,bedColliders=beds.Length,bedRaycastHits=bedHits,expectedBedHits=14,supportedQuestMarkers=supportedMarkers,walkMinFootGap=lowest,walkMaxFootGap=highest};
System.IO.File.WriteAllText("Artifacts/Chapter1EnvironmentRepair/runtime-verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
Tapasya.Editor.ChapterOneEnvironmentRepair.Capture();
return report;
