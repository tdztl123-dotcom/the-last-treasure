using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Minimap tron goc tren ben phai (giao dien theo Figma "Minimap").
// Mot Camera Orthographic nhin thang xuong, ve vao Render Texture, hien bang RawImage trong mat na tron.
// Ban do giu huong Bac o tren (khong xoay theo Player); dau mui ten o giua xoay theo huong Player.
// Do cao camera lay theo tung khu vuc (Tuan_KhuVucHoiSinh.doCaoMinimap) de khong bi tran hang / mai nha che.
public sealed class Tuan_MinimapHUD : MonoBehaviour
{
    [Header("Doi tuong")]
    public Tuan_nhanvat nguoiChoi;
    [Tooltip("Camera rieng cua minimap (KHONG phai Main Camera)")]
    public Camera cameraMinimap;
    [Tooltip("Khung nhiem vu: lay vi tri muc tieu hien tai va dieu kien an HUD")]
    public Tuan_NhiemVuHUD nhiemVu;

    [Header("Giao dien")]
    public GameObject khung;
    [Tooltip("Vung ban do tron (RawImage) - dung kich thuoc de doi met sang diem anh")]
    public RectTransform vungBanDo;
    public RectTransform dauNguoiChoi;
    public RectTransform dauMucTieu;
    public Image anhMucTieu;
    public Sprite spriteMucTieu, spriteCong;
    public TMP_Text tenKhuVuc;

    [Header("Thong so")]
    [Tooltip("Ban kinh vung ban do hien thi quanh Player (met)")]
    [Min(1f)] public float banKinhHienThi = 6f;
    [Tooltip("Khoang nhin xuong duoi Player (met), vi du thay dung nham / nuoc ben duoi")]
    [Min(1f)] public float doSauNhin = 20f;

    void LateUpdate()
    {
        var kv = nguoiChoi ? Tuan_KhuVucHoiSinh.Tai(nguoiChoi.transform.position) : null;
        bool hien = kv && kv.doCaoMinimap > 0f && !(nhiemVu && nhiemVu.AnHUD);
        if (khung && khung.activeSelf != hien) khung.SetActive(hien);
        if (cameraMinimap && cameraMinimap.enabled != hien) cameraMinimap.enabled = hien; // an thi khong render (tiet kiem)
        if (!hien || !cameraMinimap) return;

        // Camera theo vi tri Player, huong Bac (+Z the gioi) o phia tren ban do
        Vector3 p = nguoiChoi.transform.position;
        float banKinh = kv.banKinhMinimap > 0f ? kv.banKinhMinimap : banKinhHienThi;
        cameraMinimap.orthographicSize = banKinh;
        cameraMinimap.nearClipPlane = .05f;
        cameraMinimap.farClipPlane = kv.doCaoMinimap + doSauNhin;
        cameraMinimap.transform.SetPositionAndRotation(new Vector3(p.x, p.y + kv.doCaoMinimap, p.z), Quaternion.Euler(90f, 0f, 0f));

        if (tenKhuVuc && tenKhuVuc.text != kv.tenKhuVuc) tenKhuVuc.text = kv.tenKhuVuc;
        if (dauNguoiChoi) dauNguoiChoi.localRotation = Quaternion.Euler(0f, 0f, -nguoiChoi.transform.eulerAngles.y);

        Transform mt = nhiemVu ? nhiemVu.MucTieu : null;
        if (dauMucTieu && dauMucTieu.gameObject.activeSelf != (mt != null)) dauMucTieu.gameObject.SetActive(mt != null);
        if (mt && dauMucTieu && vungBanDo)
        {
            float r = vungBanDo.rect.width * .5f;
            Vector3 d = mt.position - p;
            Vector2 v = new Vector2(d.x, d.z) / banKinh * r;
            float gioiHan = r - 14f; // muc tieu ngoai tam nhin: ghim o mep ban do
            if (v.magnitude > gioiHan) v = v.normalized * gioiHan;
            dauMucTieu.anchoredPosition = v;
            if (anhMucTieu) anhMucTieu.sprite = nhiemVu.MucTieuLaCong && spriteCong ? spriteCong : spriteMucTieu;
        }
    }
}
