if(UnityEditor.EditorApplication.isPlaying)throw new System.Exception("Stop play first");
var map=UnityEngine.Object.FindFirstObjectByType<Tapasya.UI.LevelMinimap>();UnityEditor.Undo.RecordObject(map,"Update summit minimap");map.worldCenter=UnityEngine.Vector2.zero;map.worldSize=90;
var shrine=UnityEngine.GameObject.Find("Shiva shrine - Himalayan summit");if(!shrine.GetComponent<Tapasya.UI.LevelMapMarker>()){var marker=UnityEditor.Undo.AddComponent<Tapasya.UI.LevelMapMarker>(shrine);marker.label="Shiva shrine";}
var start=UnityEngine.GameObject.Find("Starting point");if(start){UnityEditor.Undo.RecordObject(start.transform,"Update summit start marker");start.transform.position=UnityEngine.GameObject.Find("PlayerArmature").transform.position;}
var type=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Tapasya.Editor.LevelMinimapSetup")).First(t=>t!=null);type.GetMethod("BakeCurrent").Invoke(null,null);
var view=UnityEditor.SceneView.lastActiveSceneView;if(view)view.LookAt(new UnityEngine.Vector3(-16,30,7),UnityEngine.Quaternion.Euler(23,-25,0),28);
UnityEditor.Selection.activeGameObject=shrine;return new {mapSize=map.worldSize,shrine=shrine.name,playing=UnityEditor.EditorApplication.isPlaying};
