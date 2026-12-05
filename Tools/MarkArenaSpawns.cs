if (EditorApplication.isPlaying) throw new Exception("Exit Play mode first.");
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (scene.path != "Assets/Tapasya/Scenes/ForestArena.unity") {
    if (scene.isDirty) throw new Exception("Current scene has unsaved changes.");
    scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/ForestArena.unity");
}
var controller = UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.EnemyWaveController>();
var points = controller.waves.SelectMany(w => w.positions).Distinct().OrderBy(p => p.z).ThenBy(p => p.x).ToArray();
var old = GameObject.Find("Enemy spawn markers (Editor Only)");
if (old) UnityEngine.Object.DestroyImmediate(old);
var root = new GameObject("Enemy spawn markers (Editor Only)");
root.tag = "EditorOnly";
Undo.RegisterCreatedObjectUndo(root, "Mark arena spawn points");
System.IO.Directory.CreateDirectory("Assets/Tapasya/Materials/SpawnMarkers");
var colors = new[] {new Color(1,.3f,.2f), new Color(.1f,.8f,1), new Color(1,.8f,.1f), new Color(.6f,.4f,1)};
var mats = new Material[4];
for (int i=0;i<4;i++) {
    string path = "Assets/Tapasya/Materials/SpawnMarkers/Spawn"+i+".mat";
    mats[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
    if (!mats[i]) {mats[i]=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(mats[i],path);}
    mats[i].color=colors[i];
}
for (int i=0;i<points.Length;i++) {
    var p=points[i]; int side=p.z < -5 ? 0 : p.z > 5 ? 1 : p.x < 0 ? 2 : 3;
    string sideName = new[]{"SOUTH", "NORTH", "WEST", "EAST"}[side];
    var marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
    marker.name=(i+1)+" - "+sideName+" "+p;
    marker.tag="EditorOnly";marker.transform.SetParent(root.transform);
    marker.transform.position=p+Vector3.up*.12f;marker.transform.localScale=new Vector3(.8f,.06f,.8f);
    UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
    marker.GetComponent<Renderer>().sharedMaterial=mats[side];
    var label=new GameObject("Spawn "+(i+1));label.tag="EditorOnly";label.transform.SetParent(marker.transform,false);
    label.transform.position=p+Vector3.up*2;
    label.transform.rotation=Quaternion.Euler(90,0,0);
    label.transform.localScale=Vector3.one;
    var text=label.AddComponent<TextMesh>();text.text=(i+1).ToString();text.anchor=TextAnchor.MiddleCenter;
    text.fontSize=64;text.characterSize=.3f;text.color=colors[side];
}
AssetDatabase.SaveAssets();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
var cameraObject=new GameObject("Spawn overview capture camera");
var camera=cameraObject.AddComponent<Camera>();camera.transform.position=new Vector3(0,65,0);
camera.transform.rotation=Quaternion.Euler(90,0,0);camera.orthographic=true;camera.orthographicSize=17;
camera.farClipPlane=160;camera.clearFlags=CameraClearFlags.Skybox;
var rt=new RenderTexture(1600,1200,24);var tex=new Texture2D(1600,1200,TextureFormat.RGB24,false);
var previous=RenderTexture.active;
try {
    camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
    tex.ReadPixels(new Rect(0,0,1600,1200),0,0);tex.Apply();
    System.IO.Directory.CreateDirectory("Screenshots");
    System.IO.File.WriteAllBytes("Screenshots/ArenaSpawnPoints.png",tex.EncodeToPNG());
} finally {RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(cameraObject);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
Selection.activeGameObject=root;
if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(new Vector3(0,25.12f,0),Quaternion.Euler(90,0,0),20,true);
Debug.Log("Marked "+points.Length+" spawn points; screenshot saved to Screenshots/ArenaSpawnPoints.png");
