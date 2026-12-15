using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastTreasure.Phanh.CaiDat
{
    // [Claude] Tro giup khi nhap goi .unitypackage cua The Last Treasure vao mot project khac de ghep man.
    // - Tu THEM (khong xoa, khong sua tag san co) cac Tag ma code gameplay dung: MovingWood (buc/da di dong), Machine.
    // - Kiem tra va CANH BAO (khong tu doi) 2 thiet lap toan project ma game can:
    //     + Active Input Handling = Both: code dung ca Input cu (Input.GetAxisRaw, chuot) lan Input System (phim E, H, X).
    //     + Render Pipeline = URP: vat lieu, nuoc, hau ky deu la URP.
    //   Doi Active Input Handling chi khi nguoi dung chon menu Tools > The Last Treasure (Phanh).
    // - Khong vao Play Mode, khong mo / luu Scene.
    [InitializeOnLoad]
    static class Phanh_CaiDatGoiMap
    {
        static readonly string[] tagCanCo = { "MovingWood", "Machine" };
        const string khoaDaBao = "TheLastTreasure_Phanh_CaiDat_DaBao";

        static Phanh_CaiDatGoiMap()
        {
            EditorApplication.delayCall += KhiNapScript;
        }

        static void KhiNapScript()
        {
            ThemTagCanCo();
            if (SessionState.GetBool(khoaDaBao, false)) return;
            SessionState.SetBool(khoaDaBao, true);
            if (CheDoInput() != 2)
                Debug.LogWarning("[The Last Treasure - Map Phanh] Active Input Handling chưa là 'Both'. Game dùng cả Input cũ và Input System, " +
                                 "nếu không đặt 'Both' sẽ báo lỗi khi Play. Chọn menu Tools > The Last Treasure (Phanh) > Đặt Active Input Handling = Both " +
                                 "(hoặc Edit > Project Settings > Player > Other Settings > Active Input Handling).");
            if (!DangDungURP())
                Debug.LogWarning("[The Last Treasure - Map Phanh] Project chưa dùng URP (Edit > Project Settings > Graphics > Default Render Pipeline). " +
                                 "Vật liệu, nước biển và hậu kỳ của hai màn đều là URP.");
        }

        [MenuItem("Tools/The Last Treasure (Phanh)/Kiểm tra cài đặt project")]
        static void KiemTra()
        {
            ThemTagCanCo();
            int input = CheDoInput();
            string tenInput = input == 0 ? "Input Manager (Old)" : input == 1 ? "Input System Package (New)" : input == 2 ? "Both" : "không đọc được";
            Debug.Log($"[The Last Treasure - Map Phanh] Tag MovingWood, Machine: có. Active Input Handling: {tenInput} {(input == 2 ? "(đúng)" : "(cần 'Both')")}. " +
                      $"URP: {(DangDungURP() ? "đang dùng" : "CHƯA dùng")}.");
        }

        [MenuItem("Tools/The Last Treasure (Phanh)/Đặt Active Input Handling = Both")]
        static void DatInputBoth()
        {
            var so = PlayerSettingsSO();
            var p = so != null ? so.FindProperty("activeInputHandler") : null;
            if (p == null) { Debug.LogError("[The Last Treasure - Map Phanh] Không đọc được Player Settings. Hãy đặt tay: Edit > Project Settings > Player > Active Input Handling = Both."); return; }
            if (p.intValue == 2) { Debug.Log("[The Last Treasure - Map Phanh] Active Input Handling đã là Both."); return; }
            if (!EditorUtility.DisplayDialog("The Last Treasure", "Đặt Active Input Handling = Both? Unity cần khởi động lại để áp dụng.", "Đặt và khởi động lại", "Hủy")) return;
            p.intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            EditorApplication.OpenProject(Directory.GetCurrentDirectory());
        }

        static void ThemTagCanCo()
        {
            var tm = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tm == null || tm.Length == 0) return;
            var so = new SerializedObject(tm[0]);
            var tags = so.FindProperty("tags");
            if (tags == null) return;
            bool daThem = false;
            foreach (var t in tagCanCo)
            {
                bool co = false;
                for (int i = 0; i < tags.arraySize && !co; i++) co = tags.GetArrayElementAtIndex(i).stringValue == t;
                if (co) continue;
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = t;
                daThem = true;
                Debug.Log($"[The Last Treasure - Map Phanh] Đã thêm Tag '{t}' (code gameplay cần).");
            }
            if (!daThem) return;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(tm[0]);
        }

        static SerializedObject PlayerSettingsSO()
        {
            var o = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
            return o ? new SerializedObject(o) : null;
        }

        static int CheDoInput()
        {
            var so = PlayerSettingsSO();
            var p = so != null ? so.FindProperty("activeInputHandler") : null;
            return p != null ? p.intValue : -1;
        }

        static bool DangDungURP()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            return rp && rp.GetType().Name == "UniversalRenderPipelineAsset";
        }
    }
}
