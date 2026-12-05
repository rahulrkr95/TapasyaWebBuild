using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
namespace Tapasya.Editor {
public static class HairPreview {
public static void Capture(GameObject source,string filename,Vector3 center,float size,Vector3 direction) {
var scene=EditorSceneManager.NewPreviewScene(); var clone=Object.Instantiate(source); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(clone,scene);
foreach(var b in clone.GetComponentsInChildren<MonoBehaviour>()) b.enabled=false;
var go=new GameObject("Preview Camera"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene); var c=go.AddComponent<Camera>(); c.scene=scene; c.clearFlags=CameraClearFlags.SolidColor; c.backgroundColor=new Color(.12f,.14f,.18f); c.orthographic=true;c.orthographicSize=size;c.nearClipPlane=.01f;c.farClipPlane=100;c.transform.position=center+direction.normalized*4;c.transform.LookAt(center);
var light=new GameObject("Key");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(light,scene);var l=light.AddComponent<Light>();l.type=LightType.Directional;l.intensity=2;l.transform.rotation=Quaternion.Euler(35,-35,0);
var fill=new GameObject("Fill");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(fill,scene);var f=fill.AddComponent<Light>();f.type=LightType.Directional;f.intensity=1;f.transform.rotation=Quaternion.Euler(20,140,0);
var rt=new RenderTexture(1000,1000,24);c.targetTexture=rt;c.Render();var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(1000,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1000,1000),0,0);tex.Apply();Directory.CreateDirectory("Screenshots");File.WriteAllBytes("Screenshots/"+filename+".png",tex.EncodeToPNG());RenderTexture.active=old;c.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);EditorSceneManager.ClosePreviewScene(scene);
}
}}
