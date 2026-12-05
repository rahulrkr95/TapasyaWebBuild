var roots=new[]{"Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Spellcasting Animations", "Assets/Kevin Iglesias/Human Animations/Materials"};
int converted=0;
foreach(var guid in UnityEditor.AssetDatabase.FindAssets("t:Material",roots)) {
 var mat=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
 if(mat.shader && mat.shader.name.StartsWith("Universal Render Pipeline/"))continue;
 var name=mat.shader?mat.shader.name:"";bool particle=name.StartsWith("Particles/");
 var color=mat.HasProperty("_Color")?mat.GetColor("_Color"):UnityEngine.Color.white;
 var texture=mat.HasProperty("_MainTex")?mat.GetTexture("_MainTex"):null;
 var scale=mat.HasProperty("_MainTex")?mat.GetTextureScale("_MainTex"):UnityEngine.Vector2.one;
 var offset=mat.HasProperty("_MainTex")?mat.GetTextureOffset("_MainTex"):UnityEngine.Vector2.zero;
 float mode=mat.HasProperty("_Mode")?mat.GetFloat("_Mode"):0;
 mat.shader=UnityEngine.Shader.Find(particle?"Universal Render Pipeline/Particles/Unlit":"Universal Render Pipeline/Unlit");
 mat.SetColor("_BaseColor",color);mat.SetTexture("_BaseMap",texture);mat.SetTextureScale("_BaseMap",scale);mat.SetTextureOffset("_BaseMap",offset);
 if(particle) {
  bool additive=mode==4;
  mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",additive?2:0);mat.SetFloat("_ZWrite",0);mat.SetFloat("_Cull",0);
  mat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(float)(additive?UnityEngine.Rendering.BlendMode.One:UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
  mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.DisableKeyword("_ALPHATEST_ON");mat.DisableKeyword("_FADING_ON");mat.SetOverrideTag("RenderType","Transparent");mat.renderQueue=3000;
 }
 UnityEditor.EditorUtility.SetDirty(mat);converted++;
}
UnityEditor.AssetDatabase.SaveAssets();return new {converted};
