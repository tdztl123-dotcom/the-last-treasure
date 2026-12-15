using UnityEngine;
using UnityEngine.UI;

public sealed class Tuan_HuongDanSauHoa : MonoBehaviour
{
    RectTransform nhom;
    Text tienDo, goiY, thongBao;
    float anLuc;
    Font font;
    bool daVe, modeCu;
    int demCu;
    string goiCu;
    static RectTransform O(Transform cha,string ten,Vector2 neo,Vector2 tam,Vector2 size,Vector2 vitri)
    {
        var rt=new GameObject(ten,typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(cha,false); rt.anchorMin=rt.anchorMax=neo; rt.pivot=tam;
        rt.sizeDelta=size; rt.anchoredPosition=vitri; return rt;
    }
    Text Chu(Transform cha,string ten,string value,int co,Vector2 size,Vector2 pos,Vector2 neo)
    {
        var t=O(cha,ten,neo,new Vector2(.5f,.5f),size,pos).gameObject.AddComponent<Text>();
        t.font=font;t.fontSize=co;t.text=value;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;
        var vien=t.gameObject.AddComponent<Outline>();vien.effectColor=new Color(.04f,.055f,.05f,.96f);
        vien.effectDistance=new Vector2(1.6f,-1.6f);return t;
    }
    static void Hinh(Transform cha,Vector2 pos,Vector2 size,Color mau,float goc=0)
    {
        var o=O(cha,"Minh hoa",Vector2.one*.5f,Vector2.one*.5f,size,pos);
        var im=o.gameObject.AddComponent<Image>();im.color=mau;im.raycastTarget=false;
        o.localRotation=Quaternion.Euler(0,0,goc);
    }
    void Awake()
    {
        var cv=gameObject.AddComponent<Canvas>();cv.renderMode=RenderMode.ScreenSpaceOverlay;cv.sortingOrder=125;
        var sc=gameObject.AddComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution=new Vector2(1280,720);sc.matchWidthOrHeight=1f;
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var top=new Vector2(.5f,1); var bottom=new Vector2(.5f,0);
        nhom=O(transform,"Ba luat",top,top,new Vector2(900,95),new Vector2(0,-8));
        var nen=nhom.gameObject.AddComponent<Image>();nen.color=new Color(.035f,.09f,.085f,.9f);nen.raycastTarget=false;
        string[] luat={"1 hoa mỗi vùng màu","1 hoa mỗi hàng và cột","Các hoa không được nằm sát nhau,\nkể cả đường chéo"};
        for(int k=0;k<3;k++){
            float x=(k-1)*294;var khung=O(nhom,"Luat "+(k+1),Vector2.one*.5f,Vector2.one*.5f,new Vector2(52,52),new Vector2(x-99,0));
            for(int i=0;i<9;i++){int dx=i%3-1,dy=i/3-1;var p=new Vector2(dx*16,dy*16);
                Hinh(khung,p,new Vector2(14,14),k==0&&i!=2&&i!=8?new Color(.32f,.59f,.41f):new Color(.22f,.30f,.33f));
                if(i!=4 && (k==2||k==1&&(dx==0||dy==0))){Hinh(khung,p,new Vector2(9,1.7f),Color.gray,45);Hinh(khung,p,new Vector2(9,1.7f),Color.gray,-45);}
            }
            for(int j=0;j<5;j++){float a=j*Mathf.PI*2/5;Hinh(khung,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*4,new Vector2(6,5),new Color(1,.93f,.7f),a*Mathf.Rad2Deg);}
            Hinh(khung,Vector2.zero,new Vector2(4,4),Color.yellow,45);
            Chu(nhom,"Loi giai thich",luat[k],15,new Vector2(226,78),new Vector2(x+32,0),Vector2.one*.5f);
        }
        tienDo=Chu(transform,"Tien do","",21,new Vector2(900,36),new Vector2(0,68),bottom);
        goiY=Chu(transform,"Thao tac","",19,new Vector2(1050,38),new Vector2(0,33),bottom);
        thongBao=Chu(transform,"Thong bao","",22,new Vector2(960,55),new Vector2(0,116),bottom);
        CapNhat(false,0,"");
    }
    public void CapNhat(bool choi,int dung,string goi,Transform vat=null){
        // [Claude] Loi nhac phim E ngoai che do giai do (mo ruong, bat dau giai do...) hien tren bang tuong tac E chung
        // cua HUD (giao dien Figma) thay vi dong chu rieng o day, de chi co mot bang tuong tac tren man hinh.
        // vat: vat dang duoc nhac (nap ruong, cua vao ban) de bang hien canh vat do.
        if(!choi && !string.IsNullOrEmpty(goi) && Tuan_BangTuongTacE.HienTai){Tuan_BangTuongTacE.YeuCau(goi,vat);goi="";}
        if(daVe && modeCu==choi && demCu==dung && goiCu==goi)return;
        daVe=true;modeCu=choi;demCu=dung;goiCu=goi;
        nhom.gameObject.SetActive(choi);tienDo.text=choi?"Hoa đã đặt: "+dung+"/6":"";
        goiY.text=choi?"WASD – Di chuyển   |   H – Đặt hoa   |   X – Đánh dấu/Xóa dấu   |   E – Thoát":goi;
    }
    public void Bao(string noiDung){thongBao.text=noiDung;anLuc=Time.unscaledTime+3.2f;}
    void Update(){var c=Color.white;c.a=Mathf.Clamp01(anLuc-Time.unscaledTime);thongBao.color=c;if(c.a==0)thongBao.text="";}
}
