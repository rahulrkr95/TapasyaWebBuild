UnityEditor.AssetDatabase.Refresh();
var path="Assets/Tapasya/Environment/DivineHimalayan/DivineHimalayanDawn.png";
var importer=(UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
importer.textureType=UnityEditor.TextureImporterType.Default;
importer.sRGBTexture=true; importer.mipmapEnabled=true; importer.wrapModeU=UnityEngine.TextureWrapMode.Repeat; importer.wrapModeV=UnityEngine.TextureWrapMode.Clamp; importer.maxTextureSize=4096; importer.textureCompression=UnityEditor.TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
var texture=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(path);
var mat=new UnityEngine.Material(UnityEngine.Shader.Find("Skybox/Panoramic"));
mat.SetTexture("_MainTex",texture); mat.SetFloat("_Exposure",1); mat.SetFloat("_Mapping",1); mat.SetFloat("_ImageType",0); mat.SetColor("_Tint",new UnityEngine.Color(.5f,.5f,.5f,1));
UnityEditor.AssetDatabase.CreateAsset(mat,"Assets/Tapasya/Environment/DivineHimalayan/DivineHimalayanDawn.mat");
UnityEditor.AssetDatabase.SaveAssets();
System.IO.Directory.CreateDirectory("Artifacts/DivineHimalayan");
var original=UnityEngine.RenderSettings.skybox;
var go=new UnityEngine.GameObject("Skybox QA temporary camera");
var camera=go.AddComponent<UnityEngine.Camera>();
camera.clearFlags=UnityEngine.CameraClearFlags.Skybox; camera.cullingMask=0; camera.fieldOfView=85;
var rt=new UnityEngine.RenderTexture(1200,800,24);
var image=new UnityEngine.Texture2D(1200,800,UnityEngine.TextureFormat.RGB24,false);
var active=UnityEngine.RenderTexture.active;
try {
UnityEngine.RenderSettings.skybox=mat;
camera.targetTexture=rt;
for(int i=0;i<6;i++){
camera.transform.rotation=UnityEngine.Quaternion.Euler(i==4?-85:i==5?85:0,i<4?i*90:0,0);
camera.Render(); UnityEngine.RenderTexture.active=rt;
image.ReadPixels(new UnityEngine.Rect(0,0,1200,800),0,0);image.Apply();
System.IO.File.WriteAllBytes("Artifacts/DivineHimalayan/view-"+i+".png",image.EncodeToPNG());
}
} finally {UnityEngine.RenderSettings.skybox=original;UnityEngine.RenderTexture.active=active;UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);}
return new {width=texture.width,height=texture.height,shader=mat.shader.name,supported=mat.shader.isSupported};
