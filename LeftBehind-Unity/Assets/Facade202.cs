using UnityEngine;
public sealed class Facade202:MonoBehaviour{
 public Transform actor; public GameObject glass; Camera view;
 public GameObject[] panels;
 void LateUpdate(){
 if(!actor)return;
 Vector3 p=actor.position-transform.position;
 bool inside=p.x>-4.3f&&p.x<9.5f&&p.z>-4.2f&&p.z<4.3f;
 if(!view)view=Camera.main;
 if(glass&&view){bool hide=inside&&transform.InverseTransformPoint(view.transform.position).z>3.4f;if(glass.activeSelf==hide)glass.SetActive(!hide);}
 for(int i=0;i<panels.Length;i++){
 bool show=!inside||p.y<i*3.2f-.4f||p.y>(i+1)*3.2f+.3f;
 if(panels[i]&&panels[i].activeSelf!=show)panels[i].SetActive(show);}
 }
}
