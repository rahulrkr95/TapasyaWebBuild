if (UnityEngine.Application.isPlaying) throw new System.Exception("Edit mode required.");
var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity");
var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<UnityEngine.Transform>(true)).ToArray();
var player=all.Single(t=>t.name=="PlayerArmature");
var terrain=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<UnityEngine.Terrain>()).Single();
System.IO.Directory.CreateDirectory("Artifacts/Chapter1TraversalSafety");
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,"Artifacts/Chapter1TraversalSafety/Before.unity",true);
UnityEditor.Undo.RecordObject(player,"Lift Chapter 1 spawn above terrain");
var spawn=new UnityEngine.Vector3(-3,0,-9);
spawn.y=terrain.SampleHeight(spawn)+terrain.transform.position.y+.1f;
player.SetPositionAndRotation(spawn,UnityEngine.Quaternion.Euler(0,30,0));
UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(player);
var exclusions=all.Where(t=>t.name.StartsWith("River exclusion ")).Select(t=>t.GetComponent<UnityEngine.BoxCollider>()).Where(c=>c).ToArray();
if(exclusions.Length==0) throw new System.Exception("Expected authored river exclusion volumes.");
float bottom=terrain.transform.position.y-20,top=terrain.transform.position.y+terrain.terrainData.size.y+20;
foreach(var box in exclusions)
{
    UnityEditor.Undo.RecordObjects(new UnityEngine.Object[]{box,box.transform},"Make Chapter 1 river inaccessible");
    var position=box.transform.position;position.y=(bottom+top)*.5f;box.transform.position=position;
    box.center=UnityEngine.Vector3.zero;
    var size=box.size;size.x=13;size.y=top-bottom;box.size=size;
    box.enabled=true;box.isTrigger=false;
    UnityEditor.EditorUtility.SetDirty(box);
}
var planks=all.Where(t=>t.name=="Bridge deck plank").Select(t=>t.GetComponent<UnityEngine.Collider>()).Where(c=>c).ToArray();
if(planks.Length==0)throw new System.Exception("Bridge deck missing.");
var bridgeBounds=planks[0].bounds;foreach(var plank in planks)bridgeBounds.Encapsulate(plank.bounds);
var group=all.FirstOrDefault(t=>t.name=="Bridge-only river crossing barriers");
if(!group){group=new UnityEngine.GameObject("Bridge-only river crossing barriers").transform;UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(group.gameObject,scene);UnityEditor.Undo.RegisterCreatedObjectUndo(group.gameObject,"Add bridge safety rails");}
foreach(int side in new[]{-1,1})
{
    string name=side<0?"South bridge river barrier":"North bridge river barrier";
    var child=group.Find(name);
    if(!child){child=new UnityEngine.GameObject(name).transform;child.SetParent(group,false);}
    var collider=child.GetComponent<UnityEngine.BoxCollider>();if(!collider)collider=child.gameObject.AddComponent<UnityEngine.BoxCollider>();
    child.position=new UnityEngine.Vector3(bridgeBounds.center.x,(top+bottom)*.5f,side<0?bridgeBounds.min.z:bridgeBounds.max.z);
    collider.size=new UnityEngine.Vector3(bridgeBounds.size.x+.4f,top-bottom,.16f);
    collider.isTrigger=false;collider.enabled=true;
}
UnityEngine.Physics.SyncTransforms();
UnityEditor.EditorUtility.SetDirty(player);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return new {spawn=player.position.ToString("F4"),riverVolumes=exclusions.Length,barrierTop=top,bridgeBounds=bridgeBounds.ToString(),bridgeSideBarriers=2};
