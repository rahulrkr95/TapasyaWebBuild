using System;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class BowModelSetup
    {
        [MenuItem("Tools/Tapasya/Use Package Bow And Arrow Models")]
        public static string Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            const string folder = "Assets/Tapasya/Resources/Archery/";
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FlexUnit/MedievalWeaponPack/Prefabs/Bow.prefab");
            var original = source.GetComponentInChildren<Renderer>().sharedMaterial;
            var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "WeaponAtlasURP.mat");
            if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, folder + "WeaponAtlasURP.mat"); }
            material.SetTexture("_BaseMap", original.mainTexture); material.SetColor("_BaseColor", original.color);
            material.SetFloat("_Smoothness", .3f); material.SetFloat("_Metallic", .15f); EditorUtility.SetDirty(material);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "EmberGlow.asset");
            if (!texture)
            {
                texture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "EmberGlow", wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    float radius = new Vector2((x - 15.5f) / 15.5f, (y - 15.5f) / 15.5f).magnitude;
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - radius), 2)));
                }
                texture.Apply(); AssetDatabase.CreateAsset(texture, folder + "EmberGlow.asset");
            }
            var embers = AssetDatabase.LoadAssetAtPath<Material>(folder + "ArrowEmbers.mat");
            if (!embers) { embers = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(embers, folder + "ArrowEmbers.mat"); }
            embers.SetTexture("_BaseMap", texture); embers.SetColor("_BaseColor", Color.white);
            embers.SetFloat("_Surface", 1); embers.SetFloat("_Blend", 2); embers.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); embers.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            embers.SetFloat("_ZWrite", 0); embers.SetFloat("_Cull", 0); embers.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            embers.SetOverrideTag("RenderType", "Transparent"); embers.renderQueue = 3000; EditorUtility.SetDirty(embers);
            var bow = UnityEngine.Object.Instantiate(source);
            try
            {
                bow.name = "EquippedBow";
                foreach (var animator in bow.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(animator);
                foreach (var collider in bow.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
                foreach (var renderer in bow.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;
                bow.transform.localScale = Vector3.one * 1.2f;
                PrefabUtility.SaveAsPrefabAsset(bow, folder + "EquippedBow.prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(bow); }
            var arrow = new GameObject("ArrowVisual");
            try
            {
                var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FlexUnit/MedievalWeaponPack/Prefabs/Arrow.prefab"), arrow.transform);
                model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.Euler(0, 90, 0); model.transform.localScale = Vector3.one * 1.9f;
                foreach (var collider in model.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;
                PrefabUtility.SaveAsPrefabAsset(arrow, folder + "ArrowVisual.prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(arrow); }
            var player = PrefabUtility.LoadPrefabContents("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
            try
            {
                var combat = player.GetComponent<Tapasya.Combat.BowCombat>();
                if (!combat) combat = player.AddComponent<Tapasya.Combat.BowCombat>();
                combat.bowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "EquippedBow.prefab");
                PrefabUtility.SaveAsPrefabAsset(player, "Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
            AssetDatabase.SaveAssets(); return "Package bow and arrow configured with URP materials; bow has no Animator or Avatar.";
        }
    }
}
