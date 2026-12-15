using UnityEngine;

namespace PirateSurvival
{
    /// <summary>
    /// Cân hàng câu 1: hai cần cẩu (model SM_Prop_Crane_01) đặt sẵn trong scene, mỗi cần treo một pallet (đĩa cân
    /// = mechanisms[0..1] của câu đố). Dây treo luôn nối từ móc cần cẩu xuống 4 góc pallet — cả trong Editor,
    /// nên kéo cần cẩu hay pallet đi đâu thì dây đi theo. Hộp khóa dưới chân bật nắp khi cân thăng bằng.
    /// </summary>
    [ExecuteAlways]
    public class BalanceRig : MonoBehaviour
    {
        public IslandPuzzle puzzle;
        [Tooltip("Hai cần cẩu: trái, phải.")] public Transform[] cranes = new Transform[2];
        [Tooltip("Vị trí móc treo trong không gian của model cần cẩu.")] public Vector3 hookLocal = new Vector3(.97f, 4.58f, 0);
        [Tooltip("Hai pallet (đĩa cân). Để trống thì lấy mechanisms của câu đố.")] public Transform[] pans = new Transform[2];
        [Tooltip("Nửa kích thước pallet để nối dây vào 4 góc.")] public Vector2 panHalfSize = new Vector2(.8f, .8f);
        [Tooltip("8 dây treo (LineRenderer).")] public LineRenderer[] ropes = new LineRenderer[8];
        [Tooltip("Nắp hộp khóa, bật lên khi cân thăng bằng.")] public Transform lid;
        Quaternion lidHome; float lidOpen;

        void Awake() { if (lid != null) lidHome = lid.localRotation; }

        void LateUpdate()
        {
            if (cranes == null || ropes == null) return;
            for (int k = 0; k < 2; k++)
            {
                var pan = pans != null && k < pans.Length && pans[k] != null ? pans[k] : puzzle != null && puzzle.mechanisms != null && k < puzzle.mechanisms.Length ? puzzle.mechanisms[k] : null;
                if (pan == null || k >= cranes.Length || cranes[k] == null) continue;
                var hook = cranes[k].TransformPoint(hookLocal);
                for (int j = 0; j < 4; j++)
                {
                    var l = k * 4 + j < ropes.Length ? ropes[k * 4 + j] : null; if (l == null) continue;
                    var corner = pan.TransformPoint(new Vector3(j < 2 ? -panHalfSize.x : panHalfSize.x, 0, j % 2 == 0 ? -panHalfSize.y : panHalfSize.y));
                    l.useWorldSpace = true; l.positionCount = 2; l.SetPosition(0, hook); l.SetPosition(1, corner);
                }
            }
            if (!Application.isPlaying || lid == null) return;
            bool solved = puzzle != null && puzzle.Solved; lidOpen = Mathf.MoveTowards(lidOpen, solved ? 1 : 0, Time.deltaTime * .8f);
            lid.localRotation = Quaternion.Euler(-105 * lidOpen, 0, 0) * lidHome;
        }
    }
}
