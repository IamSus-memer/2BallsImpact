# KẾ HOẠCH TÁI CẤU TRÚC MENU (PHƯƠNG ÁN A) & HỆ THỐNG MOD DEMO TÁCH BIỆT

**Dự án:** `2BallsImpact` (*Shadow Fight: Duel of Spheres* — Unity `6000.5.9f1`)  
**Mục tiêu:**
1. Tái cấu trúc Menu Chính về **2 Trụ Cân Đối** theo đúng trục kết nối (`CHƠI ONLINE` vs `CHƠI OFFLINE`), đặt **Boss Raid Solo 1P** vào trong Hub `OFFLINE` và **Co-op Boss Raid 4P (Steam/LAN)** vào trong Hub `ONLINE`.
2. Xây dựng hệ thống **Demo Mod / God Mode (`Assets/Scripts/DemoMod/`)** **hoàn toàn tách biệt với mã nguồn lõi của game**, chuyên dùng để thuyết trình/demo: mở toàn bộ 21 màn & Boss, bật bất tử ngắm hiệu ứng Elite/Boss + Phase 2, rồi bật One-Shot kết liễu để xem ngay cốt truyện hậu trận — đồng thời **khóa cứng 100% trong Online PvP 1v1** và **không phá file Save thật**.

---

## KIẾN TRÚC TÁCH BIỆT CHO DEMO MOD (`Assets/Scripts/DemoMod/`)

- **Thư mục độc lập:** Toàn bộ cấu hình, vòng lặp cập nhật phím tắt/tài nguyên vô hạn và giao diện Mod Menu (`[F2]`) nằm gọn trong `Assets/Scripts/DemoMod/`:
  - `DemoModConfig.cs`: Trạng thái công tắc Mod trong RAM, cổng an toàn `IsCombatModAllowed` (tự động tắt hoàn toàn khi vào Online PvP 1v1 / Online Client), cờ không ghi đè Save thật, và hàm tính sát thương One-Shot thông minh (tôn trọng chuyển Phase 1 → Phase 2 của Boss Cuối).
  - `DemoModRuntimeController.cs`: Component tự khởi tạo qua `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` — tự xử lý phím nóng (`[F2]` mở/đóng Mod Menu, `[F3]` bật/tắt One-Shot nhanh, `[F4]` ép chuyển Phase 2 / hủy 1 thanh máu Boss), duy trì vô hạn Mana/Stamina/CD 0s, chỉnh tốc độ `0.5x/1x/1.5x`, và tự vẽ bảng Mod Menu Modal (`GUI.depth = -50`) độc lập hoàn toàn với `FightHUD`.
- **Điểm móc tối thiểu vào lõi (chỉ 3 điểm 1 dòng, không phình to mã lõi):**
  1. `FighterController.TakeDamage(...)`: 1 dòng gọi `DemoModConfig.EvaluateIncomingDamage(...)` (God Mode giữ nguyên cảm giác Parry/VFX + One-Shot thông minh cho Boss 2 Phase).
  2. `AstralAncientPillar.ApplyStoryDamage` & `AstralTwinEntity.ApplyStoryDamage`: 1 dòng gọi `DemoModConfig.ModifyEntityDamage(...)` để One-Shot phá Cột Đá Cổ / Song Thể trong 1 đòn không kẹt cơ chế Elite 5.
  3. `FightHUD.cs`: 1 dòng chèn cờ `DemoModConfig.IsMenuOpen` vào `blockBackground` (chặn click xuyên xuống Menu/HUD) + 1 nút mở nhanh `[⚙️ MOD DEMO F2]` nhỏ gọn ở Menu Chính / Pause.

---

## LỘ TRÌNH TRIỂN KHAI (3 GIAI ĐOẠN — 5 BƯỚC)

### GIAI ĐOẠN 1: Tái Cấu Trúc Menu Theo Phương Án A
#### Bước 1 — Menu Chính 2 Trụ + Hub Offline (3 Tab) & Hub Online (2 Tab)
- [x] `FightHUD.cs`: Đưa `DrawMainMenuScreen()` về **2 thẻ lớn cân đối** (`CHƠI ONLINE` | `CHƠI OFFLINE`) với mô tả cập nhật đầy đủ cả PvP 1v1 & Co-op Boss Raid 4P / Boss Raid Solo 1P.
- [x] `FightHUD.cs`: Tạo thanh `DrawOnlineHubHeader(bool isRaidTab)` đặt đầu màn `OnlineSetup` và `BossRaidSetup` (khi vào từ Online): Tab 1 `ĐẤU PVP 1v1 (STEAM / LAN)` | Tab 2 `CO-OP BOSS RAID 4P (STEAM / LAN)`.
- [x] `FightHUD.StoryMode.cs`: Nâng cấp `DrawOfflineHubHeader(int activeOfflineTab)` lên **3 Tab cân đối** (`ĐẤU TỰ DO / BOT / LUYỆN TẬP` | `CỐT TRUYỆN (21 MÀN)` | `BOSS RAID SOLO (1P)`), giữ nguyên overload tương thích.
- [x] `FightHUD.BossRaid.cs`: Hỗ trợ vào theo ngữ cảnh `_raidEnteredFromOnlineHub`: từ Offline mở ngay **Solo 1P gọn gàng** (có nút chuyển nhanh sang Co-op Online); từ Online mở ngay **Co-op 4P Steam/LAN**; bảo đảm nút quay lại / thoát trận về đúng Hub.
- [x] Kiểm thử biên dịch (`dotnet build` `0 Warning / 0 Error`) + Kiểm toán 2 tầng (cân bằng IMGUI + hình học layout `1280×720 → 2560×1440` + 0 hồi quy).

---

### GIAI ĐOẠN 2: Hệ Thống Demo Mod Tách Biệt (`Assets/Scripts/DemoMod/`)
#### Bước 2 — Lõi `DemoModConfig.cs` & 3 Điểm Móc Siêu Gọn
- [x] Tạo `Assets/Scripts/DemoMod/DemoModConfig.cs`:
  - Công tắc: `UnlockAllStoryAndBosses` (nối `StoryProgressManager.DemoUnlockAll`), `UnlockAllWeaponsAndSkills`, `GodModePlayer`, `InfiniteManaStaminaNoCd`, `OneShotBoss`, `OneShotSkipPhases` (tùy chọn tắt mặc định để Boss Cuối luôn chạy đủ biến hình Phase 2 trước khi chết!), `CombatTimeScale` (`0.5x / 1.0x / 1.5x`).
  - Cổng an toàn: `IsCombatModAllowed` tự khóa cứng khi ở Online PvP 1v1 hoặc Online Client.
  - Hàm tiện ích tức thì: `ForceBossNextPhaseOrBar()`, `InstantFinishBossForStory()`, `HealLocalPlayerFull()`.
- [x] Gắn đúng 3 điểm móc tối thiểu vào `FighterController.cs` (`TakeDamage`), `FighterController.StoryBosses.cs` (`AstralAncientPillar` / `AstralTwinEntity`), và `StoryProgressManager.cs` (khi `UnlockAllWeaponsAndSkills` bật trong Story/Offline).
- [x] Kiểm thử biên dịch + Kiểm toán 2 tầng xác nhận tách biệt kiến trúc & an toàn Boss 2 Phase / Online PvP.

#### Bước 3 — `DemoModRuntimeController.cs` (Giao Diện Mod Menu `[F2]`, Phím Nóng `[F3]/[F4]` & Thanh Báo Hiệu)
- [x] Tạo `Assets/Scripts/DemoMod/DemoModRuntimeController.cs` tự khởi tạo qua `[RuntimeInitializeOnLoadMethod]`:
  - Xử lý phím nóng `[F2]` (Mở/Đóng Mod Menu), `[F3]` (Bật/Tắt nhanh One-Shot), `[F4]` (Chuyển ngay Phase 2 / Hạ 1 tầng máu Boss).
  - Duy trì Vô hạn Mana/Stamina/Hồi chiêu 0s & `Time.timeScale` an toàn (không xung đột Pause / HitStop).
  - Vẽ Modal Mod Menu độc lập (tự động `GUI.depth = -60`) với các nút gạt công tắc màu neon rõ ràng + dải cảnh báo nhỏ `[MOD DEMO ĐANG BẬT]` ở góc màn hình.
- [x] Nối 1 dòng chặn click xuyên nền (`DemoMod.DemoModConfig.IsMenuOpen`) + 1 nút mở nhanh `[⚙️ MOD DEMO F2]` trong `FightHUD.cs`.
- [x] Kiểm thử biên dịch + Kiểm toán IMGUI & layout đa độ phân giải.

---

### GIAI ĐOẠN 3: Tổng Kiểm Thử Chốt Hạ & Xác Minh Hồi Quy
#### Bước 4 & Bước 5 — Unity Verifier & Kiểm Toán 2 Tầng Toàn Dự Án
- [x] Tạo `Assets/Scripts/Editor/DemoModAndMenuVerifier.cs` kiểm tra toàn bộ luồng Menu Phương án A, tách biệt `Assets/Scripts/DemoMod/`, One-Shot Boss Cuối giữ trọn Phase 1 → Phase 2 → Cutscene Cốt Truyện, và khóa cứng Online PvP 1v1.
- [x] Chạy `dotnet build` (`0 Warning(s), 0 Error(s)`) + Toàn bộ bộ kiểm toán 2 tầng (Menu/Mod + toàn bộ hồi quy Boss Raid Step 1..8, PvP 1v1, Story 21 màn, Training).
