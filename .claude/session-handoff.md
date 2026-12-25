# Session handoff — Menu UI (Unity 6000.5, Sample_2D)

## Mục tiêu hiện tại

Hệ thống menu UI 4 tab (Bản đồ / Vật phẩm / Trang bị / Kĩ năng) cho game 2D, điều khiển được bằng chuột, bàn phím và tay cầm:

- Đổi tab bằng click hoặc LB/RB (Q/E).
- Menu nút Start (Tab) bật/tắt menu, B (Esc) thoát menu.
- Khóa điều khiển nhân vật khi menu đang mở.

Cả 4 tab đã được dựng. Việc gần nhất:

- Sửa lỗi menu không chọn được ô khi UI bị tắt lúc vào scene.
- Trả lời câu hỏi về việc bật menu bằng nút Menu của tay cầm. Câu trả lời: đã có sẵn, không đổi code.

## File đã thay đổi

Tất cả nằm trong `Assets/Resources/`.

**Runtime — `Scripts/UI/`**

| File | Vai trò |
|---|---|
| `SlotUI.cs` | Base cho mọi ô chọn được. Tự thêm `Selectable` trong `Awake`. Có event `Selected` (OnSelect), event `Submitted` (nút A / Enter / click trái), `SetNavigable` và tự cuộn vào khung nhìn trong `ScrollRect`. |
| `ITabContent.cs` | Interface cho nội dung tab: `GetFocusTarget()` và `HandleBack()`. |
| `TabMenuUI.cs` | Tab, LB/RB, đóng/mở menu. Event `OpenChanged`. Đồng bộ `IsOpen` khi `menuRoot` bị bật/tắt từ ngoài. Tự trả focus khi EventSystem mất ô đang chọn. |
| `TabButtonUI.cs` | Nút tab. Navigation đặt `None`. |
| `ItemTabUI.cs` | Tab Vật phẩm. Nhiệm vụ và vật phẩm chọn độc lập. Mô tả nhiệm vụ hiện ở text `MissionDetail`, tự tìm theo tên. |
| `ItemUI.cs`, `MissionUI.cs` | Ô vật phẩm và ô nhiệm vụ. User đã tự sửa `MissionUI` (thêm `icon`, `icon1`, `SetNativeSize`). |
| `ItemDetailUI.cs` | Ô Thông tin vật phẩm. Có nhánh riêng khi item là `Skill`. |
| `SkillUI.cs`, `SkillTabUI.cs`, `SkillDetailUI.cs` | Tab Kĩ năng. User đã sửa format màu trong `SkillDetailUI`. |
| `MapMarkerUI.cs`, `MapTabUI.cs` | Tab Bản đồ. |
| `EquipmentSlotUI.cs`, `EquipmentTabUI.cs` | Tab Trang bị. |

**Runtime — `Scripts/`**

- `Mission.cs`: kế thừa `Item`, thêm `completed`.
- `Skill.cs`: kế thừa `Item`. Có `type`, `mech`, `activation`, `cost`, `cooldown`, `application`, `notes`.
- `Item.cs`: user tự thêm `iconSelected`.
- `Player.cs`: `SetInputLocked`. Tắt action map Player ở cả `inputActions` lẫn `InputSystem.actions`, vì `Move` đọc từ project-wide actions.

**Editor — `Scripts/Editor/`**

| File | Menu |
|---|---|
| `MenuUISetup.cs` | **Tools > Menu UI > Setup Scene**. Gắn script vào hierarchy `UI` có sẵn và tạo panel tạm cho các tab. Lưu ý: ghi đè `MissionUI.normal`/`titleTexts`, nên tránh chạy lại sau khi user đã chỉnh tay. |
| `MenuUIDataImporter.cs` | **Download Sheet & Import** và **Import Data From CSV**. Có helper `AssetsInSheetOrder<T>` / `SkillsInSheetOrder`. |
| `SkillTabSetup.cs` | **Setup Skill Tab**. |
| `MapTabBuilder.cs` | **Build Map Tab**. Dựng lại `MapTab/MapView`. |
| `EquipmentTabBuilder.cs` | **Build Equipment Tab**. Dựng lại `EquipmentTab/EquipView`. |

**Dữ liệu — `Data/`**

- `ItemData.csv`: bản export của Google Sheet `1gPL2Jw5rvSOayCz85FHhEWNbPgjtEYn6orbdoPYUvuQ`.
- `Items/`: 4 asset.
- `Missions/`: 8 asset.
- `Equipment/`: 3 vũ khí kiểu `Item`, `location = "VŨ KHÍ"`.
- `Skills/`: 8 asset kiểu `Skill`.

## Quyết định đã chốt

- **Layout trong scene:**
  - Tab Vật phẩm và Kĩ năng do user tự dựng trong scene.
  - Tab Bản đồ và Trang bị được dựng bằng editor builder từ sprite trong `UI/1.BẢN ĐỒ` và `UI/3. TRANG BỊ`.
  - Toạ độ theo canvas tham chiếu **3840×2160**, quy đổi từ ảnh mẫu 2000px: `X = (sx-1000)*1.92`, `Y = -(sy-562.5)*1.92 + 116.15`.
- **Chọn ô:**
  - Ô trống không khóa vẫn chọn được, khi đó ô thông tin để trống. Ô khóa thì không chọn được.
  - Ở tab Vật phẩm và Trang bị, hai nhóm ô được chọn độc lập.
- **Tab Kĩ năng:**
  - A ở ô Đang sử dụng: tháo kĩ năng xuống kho rồi chuyển sang chế độ chọn.
  - A ở kĩ năng trong kho:
    - Nếu đang ở chế độ chọn: lắp vào ô vừa tháo.
    - Nếu không: lắp vào ô trống đầu tiên.
  - B: hủy chế độ chọn, không đóng menu.
  - Chặn lắp trùng kĩ năng.
  - User đã comment dòng gán skill trong `RenderStorage`, nên kho hiển thị cố định mọi kĩ năng. Giữ nguyên quyết định này.
- **Tab Trang bị:**
  - A ở thiết bị: lắp vào ô "Đang trang bị" trống đầu tiên, không trùng.
  - A ở ô "Đang trang bị": tháo ra.
  - Phần này do Claude tự thiết kế vì ảnh mẫu không nói rõ.
- **Màu nhãn:** `#19FEFE`, theo cách user tô màu trong `SkillDetailUI`.
- **Đóng/mở menu:** muốn vào game với menu đóng thì giữ object `UI` bật và bỏ chọn `startOpen`, hoặc tắt `Content`. Không tắt object `UI`, vì `TabMenuUI` cần chạy để nhận nút Menu.
- **Enemy (Big mouse, 2026-12-16):**
  - Nguồn sprite: Google Sheet `1XCQQEHLA528Og0P7tj_U2OE27sl6FuYUts_kZaRSziU`, tab `Big mouse`, cột SPRITE; nhịp frame theo cột note.
  - Take Damage dùng lại `Enemy_Hurt` (sprite trong sheet trùng `hurt.png`), không tạo clip riêng.
  - Attack 1 / Attack 2 chọn ngẫu nhiên 50/50 (`RandomSelector`), dùng chung vùng đánh `EnemyAttack` và `AttackCooldown`.
  - Trong cây hành vi, Take Damage là nhánh ưu tiên cao nhất, cắt ngang mọi nhánh khác.
  - Attack 3 (2026-12-24): đứng im bắn đạn cầu vồng, tầm hai phía, đường bay bị chắn thì không bắn (user chốt). Thay cho ý "lunge" trong sheet. Hình đang tạm; có sprite thật thì sửa `Attack3Frames` trong `EnemyAnimatorBuilder`.
- **Ánh sáng nhân vật Scene02 (2026-12-23):** đèn từ phía trong hắt ra, nhân vật ngược sáng, không đổ bóng lên tường (`CharacterLit` 0.35). Cập nhật package `Assets/FunkyCode` thì phải làm lại 2 chỗ sửa có ghi chú `Sample_2D` (`LightColliderTransform.cs`, `SpriteTransform.cs`).
- **Ảnh mẫu UI trên Drive:** thiết kế theo 1920×1080, vào game nhân đôi cả kích cỡ lẫn cỡ chữ (user chốt). Note cỡ chữ nằm trong comment của file trên Drive, mở trang xem file là đọc được, không cần đăng nhập.
- **Đang bật Scene01 (2026-12-25).** Muốn quay lại Scene02: tắt `Scene01`, bật `Scene02`, `Lighting Manager 2D`, `SmallEnemy`; `CM Player Camera` > Confiner trỏ về `Scene02/CameraBounds`; bật lại `LightCollider2D` trên `player`; dời `NPCs` xuống sàn y = -7.9. Không để `LightCollider2D` nào bật khi dùng Scene01 (kể cả trên 2 Enemy): Smart Lighting tự sinh `Lighting Manager 2D` và che đen nền.
- **`Assets/Resources` chỉ chứa thứ game cần** (user chốt 2026-12-25), vì Unity đóng gói cả thư mục này. File gốc, ảnh mẫu, hình chưa dùng để ở `Assets/Art` hoặc ngoài dự án.
- **Thoại NPC (2026-12-25):** có NPC thật thì gắn `NpcTalk` lên (gốc ở chân) hoặc thả hình vào `NPCs/NPC_…`; câu thoại sửa ở ô `Lines`. NPC đặt ở root `NPCs`, không đặt trong `Scene02` vì dựng lại map sẽ xóa. Còn chờ bên thiết kế: font và cỡ chữ đúng (comment trong video: "font chữ trong demo e đang để nhầm"; đang dùng Cascadia Code 52), lời thoại của Thợ chế vũ khí (đang để câu tạm), hình nút A.
- **Popup nhặt vật phẩm (2026-12-24):** bên thiết kế báo icon "sẽ có vfx update sau" (comment trên Drive); đang thử hiệu ứng `ItemRevealFX` (bật/tắt bằng ô `Play Reveal` của `ItemPickupPopup`), chờ user chốt; hình lấy từ `Phong Design`, gán ở Inspector của `UI/ItemPopup`. Bố cục theo ảnh mẫu `UI UX-08.png`, hình ở `Sprites/UI/PICKUP`; cảnh phía sau mờ bằng `BackdropBlur` (ảnh chụp đứng yên, chỉ dùng khi game dừng). Tiêu đề "VẬT PHẨM NHIỆM VỤ" là chữ nằm sẵn trong hình nên hiện cho mọi món; mô tả kĩ năng dài hơn khung (hiện chưa nhặt được kĩ năng).
- **SmallEnemy (2026-12-24):**
  - Nguồn sprite: cùng Google Sheet, tab small mouse, cột SPRITE; nhịp frame theo cột note, pivot theo video cột FINAL.
  - Cùng cây hành vi với Enemy, Attack / Attack 2 ngẫu nhiên 50/50; đòn cuối chạy `SmallEnemy_Death` rồi biến mất.
  - Attack 2 diễn tại chỗ, không nhảy tới như video.
  - Chưa có hình idle và hurt. Có hình hurt thì tạo clip, gán vào state `SmallEnemy_Hurt` (đang dùng tạm clip Idle).

- **Âm thanh (2026-12-24):**
  - Tên file trong `Resources/Audio` = tên state Animator; thay âm thanh thì thay file cùng tên. State đi/đánh của enemy có file là tự phát; sự kiện mới của Player hoặc UI phải thêm lời gọi `GameAudio.Play`.
  - Chưa có file: đạn Attack 3 của Enemy lớn (`Enemy_Attack_3`, `Enemy_Projectile_Hit`, code đã nối sẵn); Player chạy, đáp đất, trúng đòn, chết; Enemy lớn đi; tiếng chết riêng của enemy; toàn bộ UI, nhặt đồ; nhạc nền, môi trường (`Music`, `AmbientVolume` chưa điều khiển gì).

## Test đang lỗi

Project không có test tự động. Kiểm tra bằng cách biên dịch toàn bộ `Assets/Resources/Scripts` với Roslyn có sẵn trong Unity. Lần biên dịch cuối: **0 lỗi**.

- Compiler: `D:\Unity\6000.5.0f1\Editor\Data\DotNetSdk\dotnet.exe` chạy `...\DotNetSdk\sdk\8.0.318\Roslyn\bincore\csc.dll`.
- Danh sách reference lấy từ HintPath trong `Assembly-CSharp*.csproj`, đã loại trùng theo tên file.
- Phải chạy từ `D:\Sample_2D`, vì đường dẫn reference là tương đối.

Các thay đổi gần nhất **đã được user xác nhận chạy đúng trong Play mode (2026-11-03)**:

- Đồng bộ `IsOpen` khi UI bật lại.
- Tự trả focus về tab.
- `GetFocusTarget` an toàn khi gặp null.

## Nguyên nhân gốc (lỗi gần nhất)

Khi `Content` (`menuRoot`) bị tắt lúc vào scene, `TabMenuUI.Start` gọi `SelectTab` rồi `FocusTabContent`. Lúc đó tab chưa hiển thị, nên `Awake` của nó chưa chạy và mảng ô vẫn là null. `ItemTabUI.GetFocusTarget` duyệt mảng null và ném `NullReferenceException`.

Hệ quả:

- `Start` dừng trước `Open()`, nên `IsOpen` kẹt ở `false`.
- Khi bật UI lại, không có ô nào được chọn, LB/RB và B bị bỏ qua.

Lỗi "viền đỏ không di chuyển" ở tab Trang bị trước đó nhiều khả năng cùng nguyên nhân.

Cách sửa:

- `Update` đồng bộ `IsOpen` với `menuRoot.activeInHierarchy`.
- `FocusTabContent` bỏ qua tab chưa hiển thị.
- Cả 4 `GetFocusTarget` trả về `null` nếu chưa `Awake`.
- `Start` giữ trạng thái đóng nếu `menuRoot` đang tắt sẵn.

## Bước tiếp theo

1. ~~Xác nhận Play mode~~: xong, user báo chạy đúng.
   - Lưu ý biên dịch: phải thêm `Assets/InputSystem_Actions.cs` vào nguồn, và bỏ 3 shim `netstandard/System.Reflection.Emit*` bị trùng.
2. Nếu user muốn nút Menu chạy được cả khi object `UI` bị tắt hẳn: tách phần nhận phím toggle ra một component riêng trên object luôn bật.
3. Việc còn lại:
   - Bản đồ: 3 marker "!" đỏ chưa có sprite. Nút Y "Dịch chuyển" chưa có chức năng.
   - Trang bị: nhóm THIẾT BỊ trong sheet đang trống. Thiếu ảnh vũ khí. Nút "NÂNG CẤP: 20Đ" chỉ là hình.
   - Thanh gợi ý nút (A/B/Điều hướng) chưa được dựng.
4. Lưu ý về Skill.cs: Claude từng ghi đè file `Skill.cs` do user tạo mà không đọc trước, và không khôi phục được bản gốc. Luôn đọc file trước khi ghi. User thường tự sửa file giữa các lượt, nên phải đọc lại trước khi sửa.
