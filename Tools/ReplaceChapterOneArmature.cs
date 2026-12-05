// Execute in the connected Editor through Tools/ChapterUnity.ps1.
if (UnityEditor.EditorApplication.isPlaying) throw new System.Exception("Edit mode required");
var p = UnityEngine.GameObject.Find("PlayerArmature");
var scene = p.scene;
if (!scene.path.EndsWith("Chapter1JamadagnisAshram.unity")) throw new System.Exception("Chapter 1 required");
if (p.transform.Find("Skeleton")) throw new System.Exception("Replacement already present");
System.IO.Directory.CreateDirectory("Artifacts/Chapter1Armature");
System.IO.File.Copy(scene.path, "Artifacts/Chapter1Armature/Chapter1.before.unity", false);
var animator = p.GetComponent<UnityEngine.Animator>();
var oldTransforms = p.GetComponentsInChildren<UnityEngine.Transform>(true);
var oldBody = p.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).Single(r => r.name == "Chapter1_parsuram_Body");
var oldBones = oldBody.bones;
var oldAvatar = animator.avatar;
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/PlayerArmature.prefab");
var instance = UnityEngine.Object.Instantiate(prefab);
instance.transform.SetPositionAndRotation(p.transform.position, p.transform.rotation);
var newAnimator = instance.GetComponent<UnityEngine.Animator>();
var newTransforms = instance.GetComponentsInChildren<UnityEngine.Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
var oldHuman = oldAvatar.humanDescription.human.ToDictionary(h => h.humanName, h => h.boneName);
var newHuman = newAnimator.avatar.humanDescription.human.ToDictionary(h => h.humanName, h => h.boneName);
var map = new System.Collections.Generic.Dictionary<UnityEngine.Object,UnityEngine.Object>();
foreach (var h in oldHuman.Keys.Where(newHuman.ContainsKey)) {
    var bone = oldTransforms.FirstOrDefault(t => t.name == oldHuman[h]);
    if (bone && newTransforms.ContainsKey(newHuman[h])) map[bone] = newTransforms[newHuman[h]];
}
UnityEditor.Undo.RegisterFullObjectHierarchyUndo(p, "Replace Chapter 1 character with Starter Assets Armature");
// Transfer only the vendor visual and rig; retain the existing gameplay components.
var vendorRenderer = instance.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).Single(r => r.name == "Armature_Mesh");
foreach (var name in new[] { "Skeleton", "Geometry" }) {
    var child = instance.transform.Find(name);
    if (!child) throw new System.Exception("Missing vendor child " + name);
    child.SetParent(p.transform, false);
}
animator.avatar = newAnimator.avatar;
UnityEngine.Object.DestroyImmediate(instance);
// Refit a skinned accessory from its old bind space into the replacement rig.
var folder = "Assets/Tapasya/Combat/Chapter1/ArmatureAccessories";
if (!UnityEditor.AssetDatabase.IsValidFolder(folder)) UnityEditor.AssetDatabase.CreateFolder("Assets/Tapasya/Combat/Chapter1", "ArmatureAccessories");
System.Action<UnityEngine.SkinnedMeshRenderer,UnityEngine.SkinnedMeshRenderer,float> fit = (target, source, ratio) => {
    var mesh = UnityEngine.Object.Instantiate(source.sharedMesh);
    var vertices = mesh.vertices;
    var weights = mesh.boneWeights;
    var binds = mesh.bindposes;
    var mapped = source.bones.Select(b => map.ContainsKey(b) ? (UnityEngine.Transform)map[b] : newTransforms.ContainsKey(b.name) ? newTransforms[b.name] : null).ToArray();
    if (mapped.Any(b => !b)) throw new System.Exception("Unmapped accessory bone: " + source.name);
    for (int i=0;i<vertices.Length;i++) {
        var w=weights[i]; var v=vertices[i]; var result=UnityEngine.Vector3.zero;
        var indices=new[]{w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};
        var values=new[]{w.weight0,w.weight1,w.weight2,w.weight3};
        for(int j=0;j<4;j++) if(values[j]>0) result += p.transform.InverseTransformPoint(mapped[indices[j]].TransformPoint(binds[indices[j]].MultiplyPoint3x4(v)*ratio))*values[j];
        vertices[i]=result;
    }
    target.transform.SetParent(p.transform,false);
    target.transform.localPosition=UnityEngine.Vector3.zero;
    target.transform.localRotation=UnityEngine.Quaternion.identity;
    target.transform.localScale=UnityEngine.Vector3.one;
    mesh.vertices=vertices;
    mesh.bindposes=mapped.Select(b=>b.worldToLocalMatrix*p.transform.localToWorldMatrix).ToArray();
    mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.RecalculateTangents();
    mesh.name="Chapter1Armature_"+target.name;
    UnityEditor.AssetDatabase.CreateAsset(mesh,folder+"/"+mesh.name+".asset");
    target.sharedMesh=mesh;target.bones=mapped;target.rootBone=p.transform;
    target.sharedMaterials=source.sharedMaterials;
    target.localBounds=new UnityEngine.Bounds(mesh.bounds.center,mesh.bounds.size+UnityEngine.Vector3.one*.15f);
};
foreach (var sash in p.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).Where(r=>r.name.Contains("Sash")).ToArray()) fit(sash,sash,1.35f);
// The previous model's dhoti and beads were fused into its body mesh. Retain
// that source intact and use the project's separate equivalent outfit meshes.
var outfit=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Tapasya/Prefabs/ShastraPlayer.prefab");
var outfitAvatar=outfit.GetComponent<UnityEngine.Animator>().avatar;
var outfitBones=outfit.GetComponentsInChildren<UnityEngine.Transform>(true);
foreach(var h in outfitAvatar.humanDescription.human) if(newHuman.ContainsKey(h.humanName)) {
    var bone=outfitBones.FirstOrDefault(t=>t.name==h.boneName);
    if(bone) map[bone]=newTransforms[newHuman[h.humanName]];
}
foreach(var name in new[]{"SageDhoti","RudrakshaJewelry","Janeyu"}) {
    var source=outfit.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).Single(r=>r.name==name);
    var obj=new UnityEngine.GameObject(name);var target=obj.AddComponent<UnityEngine.SkinnedMeshRenderer>();
    fit(target,source,1f);
}
var hair=p.GetComponentInChildren<Tapasya.SageHairPhysics>(true);
var oldHead=hair.head;var newHead=(UnityEngine.Transform)map[oldHead];
var hairPosition=newHead.position+(hair.transform.position-oldHead.position)*1.35f;
var hairRotation=hair.transform.rotation;var hairScale=hair.transform.lossyScale*1.35f;
hair.transform.SetParent(newHead,true);hair.transform.SetPositionAndRotation(hairPosition,hairRotation);
hair.transform.localScale=new UnityEngine.Vector3(hairScale.x/newHead.lossyScale.x,hairScale.y/newHead.lossyScale.y,hairScale.z/newHead.lossyScale.z);
// Rewrite serialized bone references in gameplay, weapon and hair components.
foreach(var c in p.GetComponentsInChildren<UnityEngine.Component>(true).Where(c=>c && !(c is UnityEngine.Transform) && !(c is UnityEngine.SkinnedMeshRenderer))) {
    var so=new UnityEditor.SerializedObject(c);var it=so.GetIterator();bool changed=false;
    while(it.Next(true)) if(it.propertyType==UnityEditor.SerializedPropertyType.ObjectReference && it.objectReferenceValue && map.TryGetValue(it.objectReferenceValue,out var replacement)) {it.objectReferenceValue=replacement;changed=true;}
    if(changed) so.ApplyModifiedPropertiesWithoutUndo();
}
// Archive the original geometry and skeleton without deleting their contents.
oldBody.gameObject.SetActive(false);
var oldRig=oldBones.First(b=>b.name=="mixamorig:Hips");
while(oldRig.parent && oldRig.parent!=p.transform) oldRig=oldRig.parent;
oldRig.gameObject.SetActive(false);
p.transform.localScale=UnityEngine.Vector3.one*.9f;
var capsule=p.GetComponent<UnityEngine.CharacterController>();
capsule.height=1.8f;capsule.center=new UnityEngine.Vector3(0,.9f,0);capsule.radius=.28f;capsule.stepOffset=.25f;
var movement=p.GetComponent<StarterAssets.ThirdPersonController>();movement.GroundedRadius=.28f;movement.GroundedOffset=-.08f;
p.transform.Find("PlayerCameraRoot").localPosition=new UnityEngine.Vector3(0,1.5f,0);
UnityEditor.EditorUtility.SetDirty(p);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "Replaced and saved Chapter 1 Armature at uniform 0.9; retained hair and sash, fitted separate dhoti, rudraksha and janeyu; original source archived in scene.";
