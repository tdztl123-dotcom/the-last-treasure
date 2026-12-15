using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public sealed class Tuan_BanCoTruotTuan : MonoBehaviour
{
    // Chín vị trí logic, chỉ bảy vị trí có đá. Trục phải là +X, trục trước là +Z của bàn.
    public Transform[] tamO;
    public Tuan_QuanTruotTuan[] quan;
    public int oDo;
    public float giayMoiO=.38f;
    public UnityEvent khiHoanThanhBanCo;
    public bool DaThang {get; private set;}
    public bool DangTruot {get; private set;}
    public int Dich(int dau,int dx,int dz,int[] state)
    {
        int k=dau;
        while(true){
            int x=k%3+dx,z=k/3+dz,n=z*3+x;
            if(x<0||z<0||x>=3||z>=3||!tamO[n]||System.Array.IndexOf(state,n)>=0)return k;
            k=n;
        }
    }
    public bool ThuDanh(Transform player,Vector3 tam,Collider[] hits,int n,float ganNhat,float tamDanh)
    {
        Tuan_QuanTruotTuan chon=null;
        for(int i=0;i<n;i++){
            var col=hits[i];var q=col.GetComponentInParent<Tuan_QuanTruotTuan>();if(!q||q.ban!=this)continue;
            var v=Vector3.ProjectOnPlane(q.diemDanh-tam,Vector3.up);
            if(Vector3.Dot(player.forward,v.normalized)<.72f)continue;
            var p=col.ClosestPoint(tam);float d=(p-tam).sqrMagnitude;if(d>=ganNhat)continue;
            if(BiChe(tam,p,col)){
                // Mép đá thấp có thể che chân tượng. Thử đường vung ở tầm vai, vẫn kiểm tra vật cản.
                Vector3 vai=tam+Vector3.up*.105f;
                Vector3 diemCao=col.ClosestPoint(vai+Vector3.up*.075f);
                if((diemCao-vai).sqrMagnitude>tamDanh*tamDanh || BiChe(vai,diemCao,col))continue;
            }
            chon=q;ganNhat=d;
        }
        if(!chon)return false;Danh(chon,tam);return true;
    }
    static bool BiChe(Vector3 tu,Vector3 dich,Collider muc)
    {
        return Physics.Linecast(tu,dich+(dich-tu).normalized*.012f,out var hit,~0,QueryTriggerInteraction.Ignore) && hit.collider!=muc;
    }
    public void Danh(Tuan_QuanTruotTuan q,Vector3 tu)
    {
        if(DaThang||DangTruot||!isActiveAndEnabled)return;
        Vector3 v=Vector3.ProjectOnPlane(q.diemDanh-tu,Vector3.up);
        if(v.sqrMagnitude<.0004f)return;
        float x=Vector3.Dot(v,transform.right),z=Vector3.Dot(v,transform.forward);
        int dx=0,dz=0;
        if(Mathf.Abs(x)>=Mathf.Abs(z))dx=x>0?1:-1;else dz=z>0?1:-1;
        var state=System.Array.ConvertAll(quan,p=>p.oHienTai);
        int dich=Dich(q.oHienTai,dx,dz,state);
        if(dich!=q.oHienTai)StartCoroutine(Truot(q,dich,dx+3*dz));
    }
    Tuan_QuanTruotTuan dangDi;
    Vector3 viTriCu;
    IEnumerator Truot(Tuan_QuanTruotTuan q,int dich,int buoc)
    {
        DangTruot=true;q.than.isTrigger=true;dangDi=q;viTriCu=q.transform.position;
        var cacDiem=new List<Vector3>{viTriCu};
        for(int i=q.oHienTai;i!=dich;){i+=buoc;cacDiem.Add(tamO[i].position+q.lechChan);}
        int n=cacDiem.Count-1;float t=0;
        while(t<1){t=Mathf.Min(1,t+Time.deltaTime/(Mathf.Max(.05f,giayMoiO)*n));
            float s=Mathf.SmoothStep(0,1,t)*n;int i=Mathf.Min(n-1,(int)s);
            q.transform.position=Vector3.Lerp(cacDiem[i],cacDiem[i+1],s-i);yield return null;}
        q.transform.position=cacDiem[n];q.oHienTai=dich;q.than.isTrigger=false;dangDi=null;DangTruot=false;
        if(q!=quan[0]||dich!=oDo)yield break;
        DaThang=true;Debug.Log("Chúc mừng! Bạn đã hoàn thành câu đố bàn cờ cuối cùng.");khiHoanThanhBanCo?.Invoke();
    }
    void OnDisable(){if(dangDi){StopAllCoroutines();dangDi.transform.position=viTriCu;dangDi.than.isTrigger=false;dangDi=null;}DangTruot=false;}
}
