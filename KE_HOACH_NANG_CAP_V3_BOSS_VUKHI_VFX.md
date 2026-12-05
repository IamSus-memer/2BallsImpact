# KẾ HOẠCH NÂNG CẤP V3 — TỐI ƯU SKIN LÕI BOSS/ELITE, VŨ KHÍ NGUYÊN KHỐI, TIẾT CHẾ AURA, NÂNG CHẤT LƯỢNG SKILL VFX & BỔ SUNG ĐỦ TRANH

**Dự án:** `2BallsImpact` (*Shadow Fight: Duel of Spheres* — `Unity 6000.5.9f1`)  
**Thời điểm triển khai:** Đợi xem chỉnh sửa của nhóm & khi quota tạo ảnh hồi lại (dự kiến tối nay).  
**Đã xử lý ngay trước khi push:** Đã sửa triệt để lỗi Chương 1 hiển thị nhầm chân dung Đại Sư Huynh cho Lính (`FightHUD.StoryMode.cs` — tách riêng `portrait_creep_ch1..5` cho Lính, độc quyền `portrait_elite1..5` cho 5 Elite và `portrait_boss_p1/p2` cho Boss Cuối).

---

## 6 HẠNG MỤC TRỌNG TÂM CỦA ĐỢT NÂNG CẤP V3

### 1. Thu gọn & Tiết chế Vầng Hào Quang Elite/Boss (`BossVisualOverhaulRig.cs`)
- **Vấn đề thực tế:** Vòng aura hiện tại của 5 Elite quá to (`2.65x–3.10x`), làm trận đấu trông như "nhân vật đánh nhau với vòng hào quang" thay vì tập trung vào thân Boss, vũ khí và đòn đánh.
- **Hướng xử lý:**
  - Thu gọn vòng aura 5 Elite xuống **`1.35x–1.65x`** (giảm ~50% kích thước) và hạ độ trong suốt xuống **`0.24–0.36`** để aura chỉ làm nền tôn dáng, không nuốt hình Boss và vũ khí.
  - Chỉ giữ hào quang uy lực cỡ vừa-lớn (`2.0x–2.35x`, alpha `0.38–0.46`) cho Boss Cuối Phase 2 để tạo khác biệt đẳng cấp rõ rệt.

### 2. Đại tu TOÀN DIỆN Skin Lõi Bên Trong của 7 Boss & Elite (`Assets/Resources/Art/Bosses/` + `FighterController.StoryBosses.cs`)
- **Vấn đề thực tế:** Phần thân/skin gốc bên trong của Boss & Elite hiện quá sơ sài (nhìn còn thua skin mặc định của NVC) vì dựa vào khối tròn đơn giản cũ.
- **Hướng xử lý:**
  - **Không đắp thêm aura để che khuyết điểm**, mà thay hẳn phần lõi bên trong bằng **7 bộ Sprite Nhân Vật Boss/Elite độ phân giải cao** (tách nền trong suốt sạch bằng `ArtTexturePostprocessor`, đồng bộ phong cách Thủy Mặc Bóng Đêm như `portrait_hero` & `portrait_elite1`) kết hợp tài nguyên 2D mở (CC0/MIT) để giáp trụ, cầu vai, mũ/vương miện/nón lá, mặt nạ và áo choàng sắc nét, hầm hố và áp đảo hoàn toàn skin mặc định của NVC!

### 3. Thiết kế lại TOÀN BỘ Vũ Khí của 5 Elite & Boss Cuối (`WeaponVisualRenderer.StoryWeapons.cs` + `Assets/Resources/Art/Weapons/`)
- **Vấn đề thực tế:** 7 vũ khí đặc trưng (`WindTome`, `BloodmoonKatana`, `ForgeHammer`, `CyberLightblade`, `CelestialRing`, `BossScepterBlade`, `BossVoidScythe`) hiện ghép từ các mảnh chữ nhật thô nên nhìn rất rời rạc, mất thẩm mỹ.
- **Hướng xử lý:**
  - Tận dụng gói vũ khí 2D CC0/MIT & bộ Sprite Vũ Khí PNG nguyên khối độ phân giải cao (tách nền trong suốt, lưỡi kiếm/lưỡi hái/búa chiến có ánh kim & chạm khắc liền lạc 1 khối) gắn qua `ArtAssetLoader.LoadWeaponSprite(WeaponType)`.
  - Phủ nhẹ lớp viền phát sáng HDR & vệt chém `TrailRenderer` bám đúng sống lưỡi vũ khí để mỗi đòn vung vũ khí trông sắc bén, có trọng lượng và nổi bật rõ giữa trận.

### 4. Nâng cấp CHẤT LƯỢNG TỪNG HIỆU ỨNG CHIÊU THỨC (Thay lõi thô — KHÔNG chồng thêm hiệu ứng rối mắt!)
- **Vấn đề thực tế:** Các chiêu thức hiện vẫn giữ hình khối thô gốc (`GetSolidSquare` tia laser/vết rạch, `GetCircle` cầu/nhật thực) rồi chồng thêm lớp Kenney bên ngoài, khiến hiệu ứng chưa sắc nét và thiếu điểm nhấn.
- **Hướng xử lý trong `ShadowVFXManager.cs` & `ShadowVFXManager.StoryVFX.cs`:**
  - **Thay trực tiếp lõi của từng hiệu ứng** (bỏ hoàn toàn khối chữ nhật cứng & vòng tròn phẳng):
    - **Chùm tia & Vết rạch (`ImperialJudgmentBeam`, `ChaosRiftSlashLine`, `CyberScanBeam`, `CyberLaserGridBlast`, `SpaceCrackPulse`):** Dùng texture chùm tia/sét có lõi sáng mịn + viền tản quang mềm (feathered glow beam / `LineRenderer` cuộn UV) thay cho `GetSolidSquare`.
    - **Đòn chém (`SpawnSlashArc`, `SpawnCrossSlash`, `SpawnTriRealmWeaponSlash`):** Thay hẳn bằng lưỡi chém liềm độ phân giải cao (từ bộ 2D VFX CC0), sắc và gọn, không chồng nhiều lớp mờ đục.
    - **Chiêu đặc trưng từng Elite/Boss (`WindTornado`, `BloodmoonSmokeSwirl`, `ForgeLavaBurst`, `VoidEclipseHalo`, `ChaosVoidExplosion`):** Tinh lọc lại bố cục ít lớp hơn nhưng sắc nét, tương phản rõ, để đòn đánh nổi bật hơn hẳn vòng aura đứng yên của Boss!

### 5. Hoàn thiện Đủ Toàn Bộ Tranh Minh Họa Còn Thiếu (`Assets/Resources/Art/`)
- **Cutscenes (4 tranh còn thiếu):** `cutscene_prologue_1`, `cutscene_prologue_3`, `cutscene_prologue_4`, `cutscene_ending`.
- **Chân dung tách biệt (11 tranh còn thiếu):**
  - **5 Lính (Creep) riêng từng chương:** `portrait_creep_ch1..5` (tuyệt đối tách biệt khỏi Elite!).
  - **4 Elite còn lại:** `portrait_elite2..5`.
  - **2 Boss Cuối:** `portrait_boss_p1`, `portrait_boss_p2`.
- **7 Skin Boss/Elite PNG (`Bosses/`) + 7 Vũ Khí PNG (`Weapons/`) + 7 Nền Map 16:9 (`Arenas/`).**

### 6. Giấu Tuyệt Đối Phase 2 Boss Cuối — Tạo Cú Twist Bất Ngờ (Zero-Spoiler Design)
- **Vấn đề thực tế:** Hiện giao diện, mô tả màn chơi, sổ tay, Boss Raid và thanh HUD đang ghi lộ rõ `"2 PHASE"`, `"PHASE 1 / 2"`, `"Chúa Tể Hỗn Mang"`, `"Cung Điện Đổ Vỡ"` ngay từ trước khi người chơi hạ xong Phase 1, làm mất hoàn toàn yếu tố bất ngờ!
- **Toàn bộ vị trí đã rà soát cần ẩn/sửa sạch spoiler:**
  1. **`StoryDatabase.cs` (Màn 21):** Ẩn toàn bộ từ khóa `"2 Phase"`, `"Chúa Tể Hỗn Mang"`, `"Đổ Vỡ"`, `"Hỗn Mang Tam Giới"` trong tiêu đề phụ, mô tả màn & tóm tắt trước trận — chỉ giới thiệu Màn 21 là trận quyết đấu tại **Đại Điện Hoàng Kim** với **Hoàng Đế Phán Quyết**.
  2. **`FightHUD.StoryMode.cs`:**
     - Huy hiệu góc trên: đổi `"👑 BOSS CUỐI — 2 PHASE"` thành **`"👑 BOSS CUỐI — HOÀNG ĐẾ"`**.
     - Thanh banner Phase 1 trong trận: đổi `"👑 PHASE 1 / 2 — HOÀNG ĐẾ PHÁN QUYẾT (CUNG ĐIỆN SA HOA)"` thành **`"👑 HOÀNG ĐẾ PHÁN QUYẾT — ĐẠI ĐIỆN HOÀNG KIM"`** (KHÔNG hiện `1 / 2`!). Chỉ khi Boss thực sự biến hình sang Phase 2 mới vỡ tung hiển thị **`"👑 CHÚA TỂ HỖN MANG — NGAI VÀNG ĐỔ VỠ"`**.
  3. **`FightHUD.cs`:** Xóa chữ `"2 Phase"` khỏi giới thiệu Sổ Tay / Menu chính và thanh trạng thái Phase 1 trong trận.
  4. **`BossRaidTypes.cs` & `FightHUD.BossRaid.cs`:** Đổi tiêu đề Boss Cuối ở sảnh Boss Raid thành **`"BOSS CUỐI — HOÀNG ĐẾ PHÁN QUYẾT"`** và tên đấu trường thành **`"Đại Điện Hoàng Kim 50m"`** (bỏ `"/ CHÚA TỂ HỖN MANG"` và `"(2 Phase)"`); trong trận Phase 1 không hiện chữ `"PHASE 1/2"` (chỉ đổi sang danh hiệu Chúa Tể Hỗn Mang sau cú nổ chuyển Phase!).
  5. **`CombatEnums.cs` (`ChaosThrone`):** Xóa mô tả lộ cảnh cung điện sụp đổ sang Phase 2.
  6. **Cập nhật đồng bộ bộ kiểm thử (nếu có test kiểm tra chuỗi text cũ)** để giữ 100% `425/425 PASS` trên Unity `6000.5.9f1`.

