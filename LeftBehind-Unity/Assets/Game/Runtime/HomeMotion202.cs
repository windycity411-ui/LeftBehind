using UnityEngine;
using LeftBehind.Player;
namespace LeftBehind.Runtime {
 public sealed class HomeMotion202:MonoBehaviour {
  public Transform home;
  public bool includeLane;
  readonly RaycastHit[] hits=new RaycastHit[64];
  public bool Near(Vec3 p) => home && Mathf.Abs(p.x-home.position.x)<(includeLane?42:17) && Mathf.Abs(p.z-home.position.z)<(includeLane?37:19);
  public void Sweep(PlayerStateService state, Vec3 from,float offset){
   if(!Near(from))return;
   Vector3 pos=new Vector3(from.x,from.y-offset,from.z);
   Vector3 delta=new Vector3(state.Position.x-from.x,0,state.Position.z-from.z);
   for(int pass=0;pass<3 && delta.sqrMagnitude>1e-10f;pass++){
    float dist=delta.magnitude;
    var dir=delta/dist;
    int n=Physics.CapsuleCastNonAlloc(pos+Vector3.up*.31f,pos+Vector3.up*1.49f,.29f,dir,hits,dist+.012f,~0,QueryTriggerInteraction.Ignore);
    float best=dist+.012f; Vector3 normal=Vector3.zero;
    for(int i=0;i<n;i++){
     var h=hits[i];
     if(h.distance>=best||!h.collider.TryGetComponent<HomeSolid202>(out _)||Vector3.Dot(h.normal,dir)>=-.0001f)continue;
     best=h.distance;normal=h.normal;normal.y=0;normal.Normalize();
    }
    var move=dir*Mathf.Clamp(best-.012f,0,dist);
    pos+=move;
    delta=Vector3.ProjectOnPlane(delta-move,normal);
   }
   state.ResolveHorizontal(pos.x,pos.z);
  }
 }
}

