using UnityEngine;

public sealed class Tuan_OGiaiDoHoa : MonoBehaviour
{
    [Range(1,6)] public int hang, cot;
    public int maVungMau;
    public Transform diemDatVatPham;
    [System.NonSerialized] public GameObject hoaDung, dauLau, hoaSai;
    public Vector3 Tam => diemDatVatPham.position;
}
