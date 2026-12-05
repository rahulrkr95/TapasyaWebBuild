var player=UnityEngine.Object.FindFirstObjectByType<Tapasya.Combat.ShastraCombatController>();
foreach(var enemy in UnityEngine.Object.FindObjectsByType<Tapasya.Combat.EnemyAI>(UnityEngine.FindObjectsSortMode.None))enemy.enabled=false;
foreach(var wave in UnityEngine.Object.FindObjectsByType<Tapasya.Combat.EnemyWaveController>(UnityEngine.FindObjectsSortMode.None))wave.enabled=false;
UnityEngine.Time.captureFramerate=30;UnityEngine.Application.runInBackground=true;
var bow=player.Bow;var report=new System.IO.StreamWriter("Artifacts/AllMovesHitAreas/bow-probe.txt"){AutoFlush=true};
int frame=UnityEngine.Time.frameCount,last=-1,count=0,sweeps=0;string previous="";
System.Action<UnityEngine.Vector3,UnityEngine.Vector3,float,float> observe=(a,b,r,d)=>{sweeps++;};Tapasya.Combat.ArrowProjectile.DebugSweep+=observe;
UnityEditor.EditorApplication.CallbackFunction tick=null;
tick=()=>{
if(UnityEngine.Time.frameCount==last)return;last=UnityEngine.Time.frameCount;count++;
if(!bow){UnityEditor.EditorApplication.update-=tick;report.Dispose();return;}
var fired=typeof(Tapasya.Combat.BowCombat).GetField("fired",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(bow);
string status=bow.CurrentPhase+" fired="+fired+" arrows="+bow.ProjectilePool.ActiveCount+" sweeps="+sweeps;
if(status!=previous){report.WriteLine(count+" "+status+" progress="+bow.AnimationProgress);previous=status;}
if(bow.CurrentPhase==Tapasya.Combat.BowCombat.Phase.Aiming)bow.RequestShoot();
if(count>300 || count>15&&!bow.IsActive){report.WriteLine("END");UnityEditor.EditorApplication.update-=tick;Tapasya.Combat.ArrowProjectile.DebugSweep-=observe;UnityEngine.Time.captureFramerate=0;report.Dispose();}
};
UnityEditor.EditorApplication.update+=tick;
return new {accepted=bow.BeginDraw()};
