if(!UnityEngine.Application.isPlaying)throw new System.Exception("Play mode required.");
var player=UnityEngine.GameObject.Find("PlayerArmature");
var source=player.GetComponent<UnityEngine.CharacterController>();
var probe=new UnityEngine.GameObject("Temporary Chapter 1 traversal probe");
probe.layer=player.layer;
var controller=probe.AddComponent<UnityEngine.CharacterController>();
controller.height=source.height;controller.radius=source.radius;controller.center=source.center;
controller.skinWidth=source.skinWidth;controller.stepOffset=source.stepOffset;controller.slopeLimit=source.slopeLimit;
int bankChecks=0,bridgeChecks=0;float maxCrossingError=0;
void Place(UnityEngine.Vector3 p){controller.enabled=false;probe.transform.position=p;controller.enabled=true;UnityEngine.Physics.SyncTransforms();}
try
{
    // Try crossing the river from both banks at ground and jump heights.
    foreach(float z in new[]{-160f,-100f,-40f,0f,30f,60f,90f,120f,150f})
    foreach(int side in new[]{-1,1})foreach(float y in new[]{27f,34f,50f,80f})
    {
        float x=31+10*UnityEngine.Mathf.Sin(z*.034f);
        Place(new UnityEngine.Vector3(x+side*10,y,z));
        for(int i=0;i<100;i++)controller.Move(new UnityEngine.Vector3(-side*.2f,0,0));
        if((probe.transform.position.x-x)*side<5.5f)throw new System.Exception("River entry allowed at z="+z+" y="+y);
        bankChecks++;
    }
    foreach(int side in new[]{-1,1})
    {
        float x=31+10*UnityEngine.Mathf.Sin(12*.034f);
        Place(new UnityEngine.Vector3(x+side*10,26.4f,12));
        for(int i=0;i<200;i++)controller.Move(new UnityEngine.Vector3(-side*.1f,-.03f,0));
        float error=UnityEngine.Mathf.Abs(probe.transform.position.x-(x-side*10));
        maxCrossingError=UnityEngine.Mathf.Max(maxCrossingError,error);
        if(error>.5f)throw new System.Exception("Bridge crossing blocked: "+error);
        bridgeChecks++;
        Place(new UnityEngine.Vector3(x,28,12));
        for(int i=0;i<60;i++)controller.Move(new UnityEngine.Vector3(0,0,side*.1f));
        if(UnityEngine.Mathf.Abs(probe.transform.position.z-12)>1.8f)throw new System.Exception("Can jump sideways off bridge.");
    }
    var terrain=UnityEngine.Terrain.activeTerrain;
    float ground=terrain.SampleHeight(player.transform.position)+terrain.transform.position.y;
    if(player.transform.position.y<ground-.1f)throw new System.Exception("Player below terrain.");
    var report=new {frame=UnityEngine.Time.frameCount,time=UnityEngine.Time.time,player=player.transform.position.ToString("F4"),ground,grounded=source.isGrounded,bankChecks,bridgeChecks,maxCrossingError};
    System.IO.File.WriteAllText("Artifacts/Chapter1TraversalSafety/Verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
    return report;
}
finally{UnityEngine.Object.DestroyImmediate(probe);}
