using System.IO;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ParashuSetup
    {
        private const string Folder = "Assets/Tapasya/Weapons/Parashu/";
        private static Material Material(string name, Color color, float metallic)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + name + ".mat");
            if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.name = name;
            material.SetColor("_BaseColor", color); material.SetFloat("_Metallic", metallic); material.SetFloat("_Smoothness", .3f);
            AssetDatabase.CreateAsset(material, Folder + name + ".mat"); return material;
        }
        private static Mesh Blade()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "ParashuBlade.asset");
            if (existing) return existing;
            Vector2[] outline = { new Vector2(-.06f, .43f), new Vector2(.12f, .43f), new Vector2(.34f, .34f), new Vector2(.43f, .60f), new Vector2(.31f, .79f), new Vector2(-.06f, .68f) };
            int n = outline.Length; var vertices = new Vector3[n * 2];
            for (int i = 0; i < n; i++) { vertices[i] = new Vector3(outline[i].x, outline[i].y, .035f); vertices[i + n] = new Vector3(outline[i].x, outline[i].y, -.035f); }
            var triangles = new System.Collections.Generic.List<int>();
            for (int i = 1; i < n - 1; i++) { triangles.AddRange(new[] { 0, i, i + 1, n, n + i + 1, n + i }); }
            for (int i = 0; i < n; i++) { int next = (i + 1) % n; triangles.AddRange(new[] { i, i + n, next + n, i, next + n, next }); }
            var mesh = new Mesh { name = "ParashuBlade", vertices = vertices, triangles = triangles.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, Folder + "ParashuBlade.asset"); return mesh;
        }
        private static GameObject Weapon()
        {
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            string path = Folder + "ParashuPrototype.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (existing) return existing;
            var wood = Material("ParashuWood", new Color(.24f, .10f, .035f), 0);
            var steel = Material("ParashuSteel", new Color(.48f, .53f, .56f), .8f);
            var brass = Material("ParashuBrass", new Color(.59f, .36f, .10f), .6f);
            var root = new GameObject("Parashu Prototype");
            try
            {
                Part(root, "Wooden handle", PrimitiveType.Cylinder, new Vector3(0, .19f, 0), new Vector3(.028f, .43f, .028f), wood);
                Part(root, "Head collar", PrimitiveType.Cube, new Vector3(0, .58f, 0), new Vector3(.10f, .16f, .10f), steel);
                Part(root, "Grip collar", PrimitiveType.Cylinder, new Vector3(0, -.10f, 0), new Vector3(.034f, .02f, .034f), brass);
                var blade = new GameObject("Axe blade", typeof(MeshFilter), typeof(MeshRenderer)); blade.transform.SetParent(root.transform, false);
                blade.GetComponent<MeshFilter>().sharedMesh = Blade(); blade.GetComponent<MeshRenderer>().sharedMaterial = steel;
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }
        private static void Part(GameObject root, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type); part.name = name; part.transform.SetParent(root.transform, false);
            part.transform.localPosition = position; part.transform.localScale = scale;
            Object.DestroyImmediate(part.GetComponent<Collider>()); part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
        public static void Equip(GameObject player)
        {
            var animator = player.GetComponent<Animator>();
            if (!animator || !animator.isHuman) throw new System.InvalidOperationException("Parashu requires the Humanoid player.");
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (!hand) throw new System.InvalidOperationException("Right-hand bone is missing.");
            var weapon = Weapon(); var mount = player.GetComponent<HandWeaponMount>();
            if (!mount) mount = Undo.AddComponent<HandWeaponMount>(player);
            Undo.RecordObject(mount, "Equip Parashu"); mount.weaponPrefab = weapon;
            if (!mount.grip)
            {
                var grip = new GameObject("ParashuGrip"); Undo.RegisterCreatedObjectUndo(grip, "Create axe grip");
                grip.transform.SetParent(hand, false); mount.grip = grip.transform;
            }
            // Center the shaft inside the palm, across the curled fingers toward the thumb.
            mount.localPosition = new Vector3(.035f, -.085f, 0);
            mount.localEulerAngles = new Vector3(90, 180, 0);
            Undo.RecordObject(mount.grip, "Set axe grip"); mount.grip.localPosition = mount.localPosition; mount.grip.localRotation = Quaternion.Euler(mount.localEulerAngles);
            if (mount.grip.childCount == 0)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(weapon, mount.grip);
                visual.transform.localPosition = Vector3.zero; visual.transform.localRotation = Quaternion.identity;
                Undo.RegisterCreatedObjectUndo(visual, "Equip prototype axe");
            }
            EditorUtility.SetDirty(mount); PrefabUtility.RecordPrefabInstancePropertyModifications(mount);
            EditorSceneManager.MarkSceneDirty(player.scene);
        }
        [MenuItem("Tools/Tapasya/Equip Parashu on Selected Player")]
        private static void EquipSelected() { Equip(Selection.activeGameObject); }
    }
}
