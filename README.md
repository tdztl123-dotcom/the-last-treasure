# The Last Treasure — Game 3D phiêu lưu hải tặc (Unity)

Game 3D góc nhìn thứ ba về hành trình tìm kho báu qua 5 hòn đảo. Đây là đồ án nhóm 5 người, mỗi người phụ trách một map. Ở map 4, người chơi chọn đảo trên bản đồ hành trình (`TLT_MapHub`) rồi chuyển sang scene của đảo đó.

| Map | Tên đảo | Thư mục code |
|---|---|---|
| 1 | Bến Cảng | `Assets/Phanh_Map1` |
| 2 | Wind Land | `Assets/Scripts_Nhi` |
| 3 | Hang Động Cổ | `Assets/Tuan_Map2` |
| 4 | Tàn tích thị trấn (menu và bản đồ chung) | `Assets/PirateIslandRebuilt`, `Assets/Scripts` |
| 5 | Đảo Kho Báu | `Assets/PirateSurvival` |

Code ghép 5 map và thiết lập project nằm ở `Assets/_TheLastTreasure`.

## Công nghệ
- Unity 6000.3.25f1 (Unity 6.3 LTS), Universal Render Pipeline 17.3
- Input System, NavMesh (AI Navigation), Cinemachine, TextMeshPro
- C#: điều khiển nhân vật, camera, quái và combat, giải đố, nhiệm vụ, HUD, minimap, âm thanh, chuyển cảnh

## Hiện trạng repo
- Repo hiện có scene của map 4: `Assets/PirateIslandRebuilt/HAScenes.unity`, cùng code của cả 5 map. Scene của map 1, 2, 3 và 5 chưa có trong bản này.
- Các bộ asset trên Unity Asset Store **không được đưa vào repo**, vì giấy phép không cho phân phối lại file gốc:
  - POLYGON Pirates Pack (Synty Studios) → `Assets/PolygonPirates`
  - Fantasy Skybox FREE → `Assets/Fantasy Skybox FREE`
  - Dreamteck Splines → `Assets/Project/Assets/_Games/ThirdParty/Dreamteck`

## Mở project
1. Cài Unity 6000.3.25f1 qua Unity Hub.
2. Import các asset trên từ Asset Store vào đúng đường dẫn ở phần "Hiện trạng repo". Thiếu chúng thì scene vẫn mở được nhưng thiếu model và hình.
3. Trong Package Manager, cài **Cinemachine** (3.x) nếu Console báo thiếu `Unity.Cinemachine`.
4. Mở `Assets/PirateIslandRebuilt/HAScenes.unity` và bấm Play.
