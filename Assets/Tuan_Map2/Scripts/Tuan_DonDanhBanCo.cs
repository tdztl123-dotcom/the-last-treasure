using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
public sealed class Tuan_DonDanhBanCo : MonoBehaviour
{
    public Tuan_nhanvat nguoiChoi;
    public AnimationClip donDanhCu;
    public Tuan_BanCoTruotTuan ban;
    public float HitTime => donDanhCu.length*nguoiChoi.tiLeTrungDon;
    PlayableGraph graph;
    float ketThuc;
    void OnEnable(){nguoiChoi.donDanhBanCo=this;}
    void OnDisable(){if(nguoiChoi && nguoiChoi.donDanhBanCo==this)nguoiChoi.donDanhBanCo=null;Dung();}
    public bool Phat(){
        if(!donDanhCu||!ban || (nguoiChoi.transform.position-ban.tamO[4].position).sqrMagnitude>36)return false;
        Dung();graph=PlayableGraph.Create("Don danh tren ban co");
        var clip=AnimationClipPlayable.Create(graph,donDanhCu);
        var output=AnimationPlayableOutput.Create(graph,"Tan cong",nguoiChoi.animator);output.SetSourcePlayable(clip);
        graph.Play();ketThuc=Time.time+donDanhCu.length;return true;
    }
    void LateUpdate(){if(graph.IsValid() && (Time.time>=ketThuc||nguoiChoi.DangKhoaDieuKhien))Dung();}
    void Dung(){if(graph.IsValid())graph.Destroy();}
}
