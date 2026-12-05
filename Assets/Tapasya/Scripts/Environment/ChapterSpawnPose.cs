using UnityEngine;

namespace Tapasya.Environment
{
    [DefaultExecutionOrder(1000)]
    public sealed class ChapterSpawnPose : MonoBehaviour
    {
        public Animator animator;
        void Start()
        {
            var position=transform.position;
            var rotation=transform.rotation;
            var controller=GetComponent<CharacterController>();
            bool controllerEnabled=controller&&controller.enabled;
            // Terrain sculpting can leave the authored spawn below the new surface.
            // Only lift a buried spawn; preserve intentionally elevated starts.
            foreach(var terrain in Terrain.activeTerrains)
            {
                if(terrain.gameObject.scene!=gameObject.scene) continue;
                var local=position-terrain.transform.position;
                var size=terrain.terrainData.size;
                if(local.x<0||local.z<0||local.x>size.x||local.z>size.z) continue;
                float ground=terrain.SampleHeight(position)+terrain.transform.position.y;
                float bottomOffset=controller
                    ?transform.TransformVector(controller.center).y-controller.height*Mathf.Abs(transform.lossyScale.y)*.5f:0;
                position.y=Mathf.Max(position.y,ground-bottomOffset+.05f);
            }
            if(controllerEnabled) controller.enabled=false;
            transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            if(animator)
            {
                animator.Rebind();
                animator.Update(0);
            }
            transform.SetPositionAndRotation(position,rotation);
            if(controllerEnabled) controller.enabled=true;
        }
    }
}
