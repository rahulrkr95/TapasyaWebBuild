using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace Tapasya.Editor
{
    public static class ArmatureMaterialRepair
    {
        const string Root="Assets/Starter Assets/Runtime/ThirdPersonController/Character/";
        const string Textures="Assets/Tapasya/Art/Armature/Textures/";
        static void Folder(string path)
        { if(AssetDatabase.IsValidFolder(path))return;int i=path.LastIndexOf('/');Folder(path.Substring(0,i));AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1)); }
        [MenuItem("Tools/Tapasya/Repair Armature URP Materials")]
        public static string Apply()
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader)throw new Exception("URP/Lit shader missing");
            Folder(Textures.TrimEnd('/'));
            foreach(var name in new[]{"Arms","Body","Legs"})
            {
                foreach(var suffix in new[]{"AlbedoTransparency","MetallicSmoothness","Normal"})
                {
                    string file="Armature_"+name+"_"+suffix+".tif",path=Textures+file;
                    string backup="Temp/ArmatureRestore/"+file;
                    if(!File.Exists(backup)&&!File.Exists(path))throw new Exception("Original texture backup missing: "+backup);
                    if(File.Exists(backup))
                    {
                        byte[] bytes=File.ReadAllBytes(backup);
                        if(!File.Exists(path)||!File.ReadAllBytes(path).SequenceEqual(bytes))File.WriteAllBytes(path,bytes);
                    }
                    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType=suffix=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
                    importer.sRGBTexture=suffix=="AlbedoTransparency";importer.alphaSource=TextureImporterAlphaSource.FromInput;
                    importer.SaveAndReimport();
                }
                var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/M_Armature_"+name+".mat");
                Directory.CreateDirectory("Artifacts/BrawlerReview");
                if(!File.Exists("Artifacts/BrawlerReview/material-before-"+name+".json"))File.WriteAllText("Artifacts/BrawlerReview/material-before-"+name+".json",EditorJsonUtility.ToJson(material,true));
                material.shader=shader;material.shaderKeywords=Array.Empty<string>();
                material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Textures+"Armature_"+name+"_AlbedoTransparency.tif"));
                material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Textures+"Armature_"+name+"_MetallicSmoothness.tif"));
                material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Textures+"Armature_"+name+"_Normal.tif"));
                material.SetColor("_BaseColor",Color.white);material.SetFloat("_Smoothness",1);material.SetFloat("_Metallic",0);material.SetFloat("_BumpScale",1);
                material.SetFloat("_Surface",0);material.SetFloat("_AlphaClip",0);material.SetFloat("_SrcBlend",1);material.SetFloat("_DstBlend",0);material.SetFloat("_ZWrite",1);
                material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetOverrideTag("RenderType","Opaque");material.renderQueue=-1;EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();SceneView.RepaintAll();
            return "Armature Arms, Body and Legs restored to URP/Lit with original textures";
        }
    }
}
