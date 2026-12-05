#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Tapasya.Combat
{
    // Render the exact physics query volumes emitted by damage code, not weapon meshes.
    [DefaultExecutionOrder(-10000)]
    public sealed class CurrentMovesDamageOverlay : MonoBehaviour
    {
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        Material material;
        WeaponHitbox weapon;
        int used;
        public int ActiveLines => used;
        public int Samples { get; private set; }
        public int MeleeSamples { get; private set; }
        public int ProjectileSamples { get; private set; }
        public int AreaSamples { get; private set; }
        void Awake()
        {
            material = new Material(Shader.Find("Hidden/Internal-Colored"));
            material.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_Cull",0); material.SetInt("_ZWrite",0); material.SetInt("_ZTest",(int)UnityEngine.Rendering.CompareFunction.Always);
            weapon=FindFirstObjectByType<ShastraCombatController>().hitbox;
            weapon.DebugSampledVolume+=Melee;
            ArrowProjectile.DebugSweep+=Sweep;
            AstraSphere.DebugSweep+=Sweep;
            ParashuRecall.DebugSweep+=Sweep;
            SlashingWave.DebugVolume+=Wave;
            AstraGroundEffect.DebugDamageArea+=Area;
        }
        void Update() { foreach(var line in lines) line.enabled=false; used=0; }
        void Draw(Vector3[] points,Color color)
        {
            if(used>=512)return;
            if(used==lines.Count)
            {
                var go=new GameObject("Actual damage query"); go.transform.SetParent(transform,false);
                var line=go.AddComponent<LineRenderer>(); line.sharedMaterial=material; line.useWorldSpace=true;
                line.widthMultiplier=.025f; line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows=false; lines.Add(line);
            }
            var current=lines[used++]; current.enabled=true; current.startColor=current.endColor=color; current.positionCount=points.Length; current.SetPositions(points);
        }
        void Melee(Vector3 center,Quaternion rotation,Vector3 half) { MeleeSamples++; Box(center,rotation,half,Color.yellow); }
        void Wave(Vector3 center,Quaternion rotation,Vector3 half,float damage) { ProjectileSamples++; Box(center,rotation,half,Color.cyan); }
        void Box(Vector3 center,Quaternion rotation,Vector3 half,Color color)
        {
            Samples++; var corners=new Vector3[8];
            for(int i=0;i<8;i++)corners[i]=center+rotation*new Vector3((i&1)==0?-half.x:half.x,(i&2)==0?-half.y:half.y,(i&4)==0?-half.z:half.z);
            int[] order={0,1,3,2,0,4,5,1,5,7,3,7,6,2,6,4}; var points=new Vector3[order.Length];
            for(int i=0;i<order.Length;i++)points[i]=corners[order[i]]; Draw(points,color);
        }
        void Sweep(Vector3 a,Vector3 b,float radius,float damage)
        {
            Samples++; ProjectileSamples++;
            Rings(a,radius,Color.cyan); Rings(b,radius,Color.cyan);
            var direction=(b-a).normalized; var u=Vector3.Cross(direction,Vector3.up).normalized;
            if(u.sqrMagnitude<.01f)u=Vector3.right;
            var v=Vector3.Cross(direction,u).normalized;
            foreach(var offset in new[]{u*radius,-u*radius,v*radius,-v*radius})Draw(new[]{a+offset,b+offset},Color.cyan);
        }
        void Area(Vector3 center,float radius,float damage) { Samples++; AreaSamples++; Rings(center,radius,new Color(1,.25f,.25f)); }
        void Rings(Vector3 center,float radius,Color color)
        {
            for(int axis=0;axis<3;axis++)
            {
                var points=new Vector3[33];
                for(int i=0;i<=32;i++) { float a=i*Mathf.PI*2/32; float x=Mathf.Cos(a)*radius,y=Mathf.Sin(a)*radius; points[i]=center+(axis==0?new Vector3(x,y,0):axis==1?new Vector3(x,0,y):new Vector3(0,x,y)); }
                Draw(points,color);
            }
        }
        void OnDestroy()
        {
            if(weapon)weapon.DebugSampledVolume-=Melee;
            ArrowProjectile.DebugSweep-=Sweep; AstraSphere.DebugSweep-=Sweep; ParashuRecall.DebugSweep-=Sweep;
            SlashingWave.DebugVolume-=Wave; AstraGroundEffect.DebugDamageArea-=Area;
            if(material)Destroy(material);
        }
    }
}
#endif
