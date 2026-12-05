using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Cinemachine;
using Tapasya.Combat;

namespace Tapasya.Editor
{
    public static class SageCombatSetup
    {
        [MenuItem("Tools/Tapasya/Apply Sage Combat Features")]
        public static void Apply()
        {
            foreach (var player in Object.FindObjectsByType<ShastraCombatController>(FindObjectsSortMode.None))
            {
                Undo.RecordObject(player, "Configure mixed combos");
                if (!player.GetComponent<CombatTargeting>()) Undo.AddComponent<CombatTargeting>(player.gameObject);
                if (!player.GetComponent<CombatCameraShake>()) Undo.AddComponent<CombatCameraShake>(player.gameObject);
                player.attackCombos = new[] {
                    Combo("Threefold strike", "LLL", player.lightCombo[0], player.lightCombo[1], player.lightCombo[2]),
                    Combo("Sage's judgment", "LLH", player.lightCombo[0], player.lightCombo[1], Finisher(player.heavy, "Judgment", 50)),
                    Combo("Rising wrath", "LHL", player.lightCombo[0], player.heavy, Finisher(player.lightCombo[2], "RisingWrath", 38)),
                    Combo("Thunder return", "HLL", player.heavy, player.lightCombo[1], Finisher(player.lightCombo[2], "ThunderReturn", 42)),
                    Combo("Mountain breaker", "HH", player.heavy, Finisher(player.heavy, "MountainBreaker", 60)) };
                Beard(player);
                EditorUtility.SetDirty(player);
            }
            foreach (var camera in Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
                if (!camera.GetComponent<CinemachineImpulseListener>()) Undo.AddComponent<CinemachineImpulseListener>(camera.gameObject);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log("Sage features installed: targeting, camera impulses, five combos, separate beard mesh.");
        }
        private static ShastraCombatController.AttackCombo Combo(string name, string sequence, params CombatMove[] moves) => new ShastraCombatController.AttackCombo { name = name, sequence = sequence, moves = moves };
        private static CombatMove Finisher(CombatMove source, string name, float damage)
        {
            string path = "Assets/Tapasya/Combat/" + name + ".asset";
            var move = AssetDatabase.LoadAssetAtPath<CombatMove>(path);
            if (!move) { move = Object.Instantiate(source); AssetDatabase.CreateAsset(move, path); }
            move.name = name; move.damage = damage; move.unblockable = true; move.cooldown = .3f;
            EditorUtility.SetDirty(move); return move;
        }
        private static void Beard(ShastraCombatController player)
        {
            var animator = player.GetComponentInChildren<Animator>();
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (!head || head.Find("SageBeard")) return;
            const string meshPath = "Assets/Tapasya/Combat/SageBeard.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (!mesh)
            {
                var vertices = new List<Vector3>(); var triangles = new List<int>();
                // Layered tapered locks: one static mesh, no skin weights or animation tracks.
                for (int lockIndex = 0; lockIndex < 17; lockIndex++)
                {
                    float lateral = (lockIndex - 8) / 8f;
                    float length = .29f - Mathf.Abs(lateral) * .12f;
                    int start = vertices.Count;
                    for (int ring = 0; ring < 7; ring++)
                    {
                        float t = ring / 6f;
                        float width = .025f * (1 - t) + .001f;
                        Vector3 center = new Vector3(lateral * .085f * (1-t*.55f), -.025f - t*length, .078f + Mathf.Sin(t*Mathf.PI)*.028f + .01f*Mathf.Cos(lockIndex*2));
                        for (int side = 0; side < 8; side++)
                        { float angle = side*Mathf.PI/4; vertices.Add(center + new Vector3(Mathf.Cos(angle)*width, 0, Mathf.Sin(angle)*width*.65f)); }
                    }
                    for (int ring=0; ring<6; ring++) for(int side=0; side<8; side++)
                    { int a=start+ring*8+side,b=start+ring*8+(side+1)%8,c=a+8,d=b+8; triangles.AddRange(new[]{a,b,c,b,d,c}); }
                }
                mesh = new Mesh { name = "SageBeard" }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh,meshPath);
            }
            const string materialPath="Assets/Tapasya/Combat/SageBeard.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(!material) { material=new Material(Shader.Find("Universal Render Pipeline/Lit")); material.SetColor("_BaseColor",new Color(.86f,.84f,.77f)); material.SetFloat("_Smoothness",.12f); AssetDatabase.CreateAsset(material,materialPath); }
            var beard=new GameObject("SageBeard",typeof(MeshFilter),typeof(MeshRenderer)); Undo.RegisterCreatedObjectUndo(beard,"Create sage beard");
            beard.transform.SetParent(head,false);
            // Convert meter dimensions into the avatar bone's scale.
            var scale=head.lossyScale; beard.transform.localScale=new Vector3(1/Mathf.Abs(scale.x),1/Mathf.Abs(scale.y),1/Mathf.Abs(scale.z));
            beard.GetComponent<MeshFilter>().sharedMesh=mesh; beard.GetComponent<MeshRenderer>().sharedMaterial=material;
        }
    }
}
