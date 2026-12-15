using System;
using System.Collections.Generic;

public static class Tuan_NghiemSauHoa
{
    // Mỗi nghiệm lưu chỉ số ô (0–35) cho từng hàng.
    public static List<int[]> Tim(Tuan_OGiaiDoHoa[] o)
    {
        var ketQua = new List<int[]>();
        if (o == null || o.Length != 36) return ketQua;
        var chon = new int[6];
        void Thu(int hang, int cotDaDung, int vungDaDung)
        {
            if (hang == 6) { ketQua.Add((int[])chon.Clone()); return; }
            for (int cot = 0; cot < 6; cot++)
            {
                int i = 6 * hang + cot;
                if (!o[i] || o[i].maVungMau < 0 || o[i].maVungMau >= 6) continue;
                int c = 1 << cot, v = 1 << o[i].maVungMau;
                if ((cotDaDung & c) != 0 || (vungDaDung & v) != 0) continue;
                if (hang > 0 && Math.Abs(chon[hang - 1] % 6 - cot) <= 1) continue;
                chon[hang] = i;
                Thu(hang + 1, cotDaDung | c, vungDaDung | v);
            }
        }
        Thu(0, 0, 0);
        return ketQua;
    }
}
