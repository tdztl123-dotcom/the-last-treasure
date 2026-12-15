using UnityEngine;
public sealed class Tuan_QuanTruotTuan : MonoBehaviour
{
    public Tuan_BanCoTruotTuan ban;
    public int oHienTai;
    public Collider than;
    public Vector3 lechChan;
    public Vector3 diemDanh => than.bounds.center;
}
