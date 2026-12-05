var d=UnityEngine.Object.FindFirstObjectByType<Tapasya.DhotiBodyCollision>();
if(UnityEditor.EditorApplication.isPlaying)throw new System.Exception("Exit Play first");
d.enabled=false;
var m=d.sourceMesh;
var weights=m.boneWeights;
for(int i=0;i<weights.Length;i++)
{
    var w=weights[i];
    int b=UnityEngine.Mathf.RoundToInt(w.weight1*16f);
    int c=UnityEngine.Mathf.RoundToInt(w.weight2*16f);
    int e=UnityEngine.Mathf.RoundToInt(w.weight3*16f);
    w.weight0=(16-b-c-e)/16f; w.weight1=b/16f;w.weight2=c/16f;w.weight3=e/16f;
    var indices=new[]{w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};
    var values=new[]{w.weight0,w.weight1,w.weight2,w.weight3};
    var order=Enumerable.Range(0,4).OrderByDescending(n=>values[n]).ToArray();
    weights[i]=new UnityEngine.BoneWeight {boneIndex0=indices[order[0]],weight0=values[order[0]],boneIndex1=indices[order[1]],weight1=values[order[1]],boneIndex2=indices[order[2]],weight2=values[order[2]],boneIndex3=indices[order[3]],weight3=values[order[3]]};
}
m.boneWeights=weights;
UnityEditor.EditorUtility.SetDirty(m);
d.enabled=true;
d.GetComponent<UnityEngine.SkinnedMeshRenderer>().sharedMesh=m;
UnityEditor.EditorUtility.SetDirty(d);
UnityEditor.AssetDatabase.SaveAssets();
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(d.gameObject.scene);
d.enabled=false;d.enabled=true;
return new {groups=weights.Distinct().Count(),vertices=m.vertexCount};
