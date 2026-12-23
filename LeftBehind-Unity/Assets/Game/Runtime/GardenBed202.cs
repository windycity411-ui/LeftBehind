using UnityEngine;
using LeftBehind.Farming;

namespace LeftBehind.Runtime
{
    [RequireComponent(typeof(CropPlotAdapter))]
    public sealed class GardenBed202 : MonoBehaviour
    {
        public int number;
        public Transform lane;
        public GameObject vegetable, rice, ripeGrain, selection, poles, fruit;
        public CropPlotAdapter adapter;
        public string Label => "텃밭 " + number + "번";
        public bool InReach()
        {
            if (!adapter || !adapter.session || adapter.Plot == null) return false;
            var p = adapter.session.Player.Position;
            Vector3 v = new Vector3(p.x,p.y,p.z);
            Vector3 local = lane.InverseTransformPoint(v);
            var d = v - transform.position;
            return local.x > 13.05f && local.x < 24.95f && local.z > -13.4f && local.z < -1.21f
                && Mathf.Abs(d.y)<1.45f && Mathf.Abs(d.x)<1.62f && Mathf.Abs(d.z)<2.78f;
        }
        static void Show(GameObject obj,bool show)
        {
            if(obj.activeSelf != show) obj.SetActive(show);
        }
        public void Sync()
        {
            if (!adapter || adapter.Plot == null) return;
            var s = adapter.Plot.State;
            Show(vegetable,s.planted && !s.isRice);
            if(poles) Show(poles,s.planted&&!s.isRice);
            if(fruit) Show(fruit,s.planted&&!s.isRice&&s.growth>=1f);
            Show(rice,s.planted && s.isRice);
            Show(ripeGrain,s.planted && s.isRice && s.growth>=1f);
            if(s.planted)
            {
                var sprout = s.isRice ? rice : vegetable;
                sprout.transform.localScale = new Vector3(1f,Mathf.Lerp(.14f,1f,s.growth),1f);
            }
            bool active=InReach() && adapter.session.Interaction.FindBestTarget("player",adapter.session.Player.Position)==(LeftBehind.Player.IInteractableTarget)adapter;
            Show(selection,active);
        }
        void LateUpdate() => Sync();
    }
}
