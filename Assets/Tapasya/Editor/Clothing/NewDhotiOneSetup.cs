using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class NewDhotiOneSetup
    {
        const string Folder = "Assets/3DModels/SageDhoti/";
        const string Source = Folder + "SageDhoti.fbx";
        const string Prefab = "Assets/Tapasya/Prefabs/ShastraPlayer.prefab";
        const string MeshPath = Folder + "SageDhotiSkinned.asset";
        const string MaterialPath = Folder + "SageDhoti.mat";

        [MenuItem("Tools/Tapasya/Apply Current Dhoti Outfit")]
        public static void Apply()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            var source = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Source));
            var filter = source.GetComponentInChildren<MeshFilter>();
            var mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
            mesh.name = "SageDhotiSkinned";
            var vertices = mesh.vertices.Select(filter.transform.TransformPoint).ToArray();
            var bounds = new Bounds(vertices[0], Vector3.zero);
            foreach (var vertex in vertices) bounds.Encapsulate(vertex);
            var scale = Vector3.one * (old.bounds.size.y / bounds.size.y);
            // Uniform scaling preserves this model's authored width and depth.
            for (int i = 0; i < vertices.Length; i++) vertices[i] = Vector3.Scale(vertices[i] - bounds.center, scale) + old.bounds.center;
            float top = old.bounds.max.y;
            mesh.vertices = vertices;
            var weights = new BoneWeight[vertices.Length];
            // Keep the hanging central folds attached mostly to the pelvis instead of
            // stretching them evenly between two legs during lunges and raised knees.
            for (int i = 0; i < vertices.Length; i++)
            {
                var v = vertices[i];
                float center = Mathf.Exp(-Mathf.Pow((v.x - old.bounds.center.x) / .075f, 2));
                float leg = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(top - .08f, top - .34f, v.y)) * (1 - .78f * center);
                float left = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.07f, -.07f, v.x));
                float lower = Mathf.SmoothStep(0, .35f, Mathf.InverseLerp(.59f, .30f, v.y)) * (1 - center);
                var influence = new[] {1 - leg, leg * left * (1 - lower), leg * (1 - left) * (1 - lower), leg * left * lower, leg * (1 - left) * lower};
                var order = Enumerable.Range(0, 5).OrderByDescending(n => influence[n]).Take(4).ToArray();
                float sum = order.Sum(n => influence[n]);
                weights[i] = new BoneWeight {boneIndex0=order[0],weight0=influence[order[0]]/sum,boneIndex1=order[1],weight1=influence[order[1]]/sum,boneIndex2=order[2],weight2=influence[order[2]]/sum,boneIndex3=order[3],weight3=influence[order[3]]/sum};
            }
            mesh.boneWeights = weights;
            mesh.bindposes = old.bindposes;
            var normalMatrix = filter.transform.localToWorldMatrix.inverse.transpose;
            mesh.normals = filter.sharedMesh.normals.Select(n => { var normal = normalMatrix.MultiplyVector(n); return new Vector3(normal.x / scale.x, normal.y / scale.y, normal.z / scale.z).normalized; }).ToArray();
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            Save(mesh, MeshPath);
            UnityEngine.Object.DestroyImmediate(source);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, MaterialPath); }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "SageDhoti.png"));
            material.SetTexture("_MainTex", material.GetTexture("_BaseMap"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", .18f); material.SetFloat("_Metallic", 0); material.SetFloat("_Cull", 0);
            material.doubleSidedGI = true; EditorUtility.SetDirty(material);
            var prefab = PrefabUtility.LoadPrefabContents(Prefab);
            try { Replace(prefab); PrefabUtility.SaveAsPrefabAsset(prefab, Prefab); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (var animator in root.GetComponentsInChildren<Animator>(true))
                    if (animator.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.name == "SageDhoti")) Replace(animator.gameObject);
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        }

        static void Save(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) { EditorUtility.CopySerialized(mesh, existing); UnityEngine.Object.DestroyImmediate(mesh); }
            else AssetDatabase.CreateAsset(mesh, path);
        }

        static void Replace(GameObject player)
        {
            // Add the preserved saffron waistband, knot and central pleats to this garment.
            foreach (var r in player.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "KnottedWaistSash" || r.name == "SashKnot" || r.name.StartsWith("SashTail")))
            {
                r.enabled = true; r.gameObject.SetActive(true);
                var skin = r as SkinnedMeshRenderer;
                var originalSash = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/3DModels/SageAccessories/" + r.name + ".asset");
                if (skin && originalSash && r.name != "SashKnot")
                {
                    var fitted = UnityEngine.Object.Instantiate(originalSash);
                    fitted.name = r.name + "ForDhotiOne";
                    var points = fitted.vertices;
                    for (int i = 0; i < points.Length; i++)
                    {
                        var point = points[i];
                        if (r.name == "KnottedWaistSash") { point.x *= 1.08f; point.z *= 1.5f; point.y += .02f; }
                        else point.z -= .025f;
                        points[i] = point;
                    }
                    fitted.vertices = points; fitted.RecalculateNormals(); fitted.RecalculateBounds();
                    string fittedPath = Folder + fitted.name + ".asset";
                    Save(fitted, fittedPath); skin.sharedMesh = null; skin.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(fittedPath);
                }
                if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r.gameObject);
            }
            var all = player.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var existing = all.FirstOrDefault(r => r.name == "SageDhoti" || AssetDatabase.GetAssetPath(r.sharedMesh) == MeshPath);
            var replacement = existing ? existing.gameObject : new GameObject("SageDhoti");
            if (!existing) replacement.transform.SetParent(player.transform, false);
            replacement.name = "SageDhoti";
            var renderer = existing ? existing : replacement.AddComponent<SkinnedMeshRenderer>();
            var animator = player.GetComponentInChildren<Animator>();
            renderer.bones = new[] {HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg}.Select(animator.GetBoneTransform).ToArray();
            renderer.rootBone = player.transform;
            renderer.quality = SkinQuality.Bone4;
            var cloth = replacement.GetComponent<Cloth>();
            if (cloth) UnityEngine.Object.DestroyImmediate(cloth);
            renderer.sharedMesh = null;
            renderer.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            renderer.sharedMaterials = Enumerable.Repeat(AssetDatabase.LoadAssetAtPath<Material>(MaterialPath), renderer.sharedMesh.subMeshCount).ToArray();
            renderer.localBounds = new Bounds(renderer.sharedMesh.bounds.center, renderer.sharedMesh.bounds.size + Vector3.one * .6f);
            var collision = replacement.GetComponent<Tapasya.DhotiBodyCollision>();
            if (!collision) collision = replacement.AddComponent<Tapasya.DhotiBodyCollision>();
            collision.animator = animator; collision.enabled = true;
            FitBody(player, renderer.sharedMesh.bounds);


            replacement.SetActive(true);

        }

        static void FitBody(GameObject player, Bounds garment)
        {
            var body = player.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name == "Armature_Mesh");
            var original = AssetDatabase.LoadAllAssetsAtPath("Assets/Starter Assets/Runtime/ThirdPersonController/Character/Models/Armature.fbx").OfType<Mesh>().First();
            var baked = new Mesh(); body.BakeMesh(baked);
            var positions = baked.vertices.Select(v => player.transform.InverseTransformPoint(body.transform.TransformPoint(v))).ToArray();
            var masked = UnityEngine.Object.Instantiate(original); masked.name = "BodyForDhotiOne";
            Func<int, bool> covered = i => positions[i].y < garment.max.y - .005f && positions[i].y > garment.min.y + .08f && Mathf.Abs(positions[i].x) < garment.extents.x + .025f;
            for (int sub = 0; sub < masked.subMeshCount; sub++)
            {
                var triangles = masked.GetTriangles(sub); var kept = new System.Collections.Generic.List<int>();
                for (int i = 0; i < triangles.Length; i += 3)
                    if (!(covered(triangles[i]) && covered(triangles[i+1]) && covered(triangles[i+2]))) { kept.Add(triangles[i]); kept.Add(triangles[i+1]); kept.Add(triangles[i+2]); }
                masked.SetTriangles(kept, sub);
            }
            UnityEngine.Object.DestroyImmediate(baked);
            Save(masked, Folder + "BodyForDhotiOne.asset");
            body.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "BodyForDhotiOne.asset");
        }
    }
}








