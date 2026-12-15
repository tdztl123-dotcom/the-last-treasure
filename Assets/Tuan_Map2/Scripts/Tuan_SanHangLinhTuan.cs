using UnityEngine;
public sealed class Tuan_SanHangLinhTuan : MonoBehaviour
{
    public Transform hang;
    public float chenhCaoToiDa=.13f;
    [Range(0,1)] public float doDocChoPhep=.60f;
    readonly RaycastHit[] ketQua=new RaycastHit[24];
    public bool LayMat(Vector3 diem,float yCu,out float y)
    {
        y=yCu;
        int n=Physics.RaycastNonAlloc(new Vector3(diem.x,yCu+chenhCaoToiDa+.015f,diem.z),Vector3.down,ketQua,2*chenhCaoToiDa+.03f,~0,QueryTriggerInteraction.Ignore);
        float gan=float.PositiveInfinity;
        for(int i=0;i<n;i++){
            var h=ketQua[i];if(h.normal.y<doDocChoPhep||!h.transform.IsChildOf(hang)||h.distance>=gan)continue;
            y=h.point.y;gan=h.distance;
        }
        return gan<float.PositiveInfinity;
    }
}
