var p=UnityEngine.GameObject.Find("PlayerArmature");
return p.GetComponentsInChildren<UnityEngine.SkinnedMeshRenderer>(true).Select(r=>new {r.name,mesh=UnityEditor.AssetDatabase.GetAssetPath(r.sharedMesh),pos=r.transform.localPosition.ToString(),bounds=r.bounds.ToString(),bones=r.bones.Select(b=>b.name).ToArray()}).ToArray();
