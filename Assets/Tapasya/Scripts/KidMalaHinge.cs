using UnityEngine;
namespace Tapasya {
// Child-only, bounded spring hinge: rear beads stay attached; front strand lifts outward.
[DefaultExecutionOrder(11100)]
public sealed class KidMalaHinge : MonoBehaviour {
 public Transform pivot, characterRoot;
 [Range(0,30)] public float maximumSwing=14;
 Quaternion rest;Vector3 lastPosition,velocity;float angle,speed;bool ready;
 public float CurrentSwing => angle;
 void OnEnable(){if(!Application.isPlaying||!pivot||!characterRoot)return;rest=pivot.localRotation;lastPosition=characterRoot.position;velocity=Vector3.zero;angle=speed=0;ready=true;}
 void LateUpdate(){if(!ready)return;float dt=Mathf.Min(Time.deltaTime,.033f);if(dt<.00001f)return;var delta=characterRoot.position-lastPosition;lastPosition=characterRoot.position;if(delta.sqrMagnitude>1){velocity=Vector3.zero;angle=speed=0;pivot.localRotation=rest;return;}var next=delta/dt;var acceleration=(next-velocity)/dt;velocity=Vector3.Lerp(velocity,next,.35f);float impulse=Mathf.Abs(Vector3.Dot(acceleration,characterRoot.forward))*.035f+Mathf.Abs(acceleration.y)*.025f;float target=-Mathf.Min(maximumSwing,impulse);speed+=((target-angle)*65f-speed*14f)*dt;angle=Mathf.Clamp(angle+speed*dt,-maximumSwing,0);if(angle==0&&speed>0)speed=0;pivot.localRotation=rest*Quaternion.AngleAxis(angle,Vector3.right);}
 void OnDisable(){if(ready&&pivot)pivot.localRotation=rest;ready=false;}
}
}
