# KẾ HOẠCH VIBE CODE CHI TIẾT — CHẾ ĐỘ CỐT TRUYỆN (21 MÀN), MỞ KHÓA, UI & BOSS

Tài liệu này là lộ trình kỹ thuật từng bước dành riêng cho codebase hiện tại (`2BallsImpact`), đã đồng bộ đủ **5 Elite + Boss Cuối 2 Phase** trong `COT_TRUYEN_STORY_MODE.md`, quy tắc **chỉ mở khóa 5 bộ Vũ khí & Skill của 5 Elite (giữ độc quyền toàn bộ Skill & trang bị Boss Cuối)**, quy tắc cân bằng đường cong sức mạnh, lời thoại thất bại, giao diện 2 nhánh Online/Offline, thiết lập nhân vật gọn đẹp và sân đấu Ngai Vàng biến hình `50m`.

---

## PHẦN 1: KIỂM TRA ĐẦU VÀO & BẢN ĐỒ KIẾN TRÚC FILE

### 1.1. Trạng thái đồng bộ dữ liệu trong `COT_TRUYEN_STORY_MODE.md`
Toàn bộ 5 Elite + Boss Cuối đã đầy đủ và đã được cân bằng lại đường cong sức mạnh tổng thể (trên hệ quy chiếu Player `1,000 HP`):
- **Elite 1 (Màn 4 — Đại Sư Huynh):** `1300 HP`, `scale 1.05x` — `WindTome` (*Sách Huyền Phong*) + `TempestWindCombo` (`145` dmg, `6.5s`, kết thúc không khóa Airborne) + `Ngự Phong Phi Hành` (`3.0s` / `7.0s`).
- **Elite 2 (Màn 8 — Thủ Lĩnh Huyết Nguyệt):** `1500 HP`, `scale 1.08x` — `BloodmoonKatana` (*Huyết Katana & Tứ Kiếm*) + `BloodmoonSwords` (`140` dmg, `7.0s`, 2 nhịp homing) + `Kết Giới Huyết Nguyệt` (`15%` né thường, rút `6%/6s`, trúng Boss hồi `2%` có cooldown `0.6s`) + `Bloodmoon Step` (`8.5s`).
- **Elite 3 (Màn 12 — Tổng Quản Lò Rèn):** `1700 HP`, `scale 1.20x` — `ForgeHammer` (*Cổ Chùy Dung Nham*) + `ForgeQuake` (`95` dmg + vùng dung nham `2.5s` / `60` dmg, `7.0s`) + `Giáp Tinh Kim Tôi Luyện` (`30%` lệch `40%` dmg vũ khí, hở nhiệt `2.5s`).
- **Elite 4 (Màn 16 — Thống Lĩnh Cận Vệ Cyber):** `1850 HP` (+ `200` Giáp Ảo), `scale 1.12x -> 1.22x` — `CyberLightblade` (*Quang Kiếm Cơ Giới*) + `CyberVanguard` (`165` dmg, `7.5s`, tầm `9m`, bỏ slow Pha 1) + `Skill Mimicry` (`8.0s`) & `Cyber Titan Morph` (`11.0s`).
- **Elite 5 (Màn 20 — Hộ Vệ Tinh Tú):** `1950 HP`, `scale 1.15x` — `CelestialRing` (*Thiên Luân*) + `WormholeShift` (`105` dmg, `7.0s` Player / `6.5s` & `4.5s` Boss, lỗ sâu `4.0s`) + `Trọng Lực Kép` (`9.0s`, bỏ khóa cứng Dash) + `Song Thể` (`<= 25% HP`) + `Chân Trời Sự Kiện` (`12.0s`, khóa `1.4s`) + `Nghi Lễ 4 Cột Đá` (`75 HP/cột`).
- **Boss Cuối (Màn 21 — Vị Vua Hắc Hóa):** `scale 1.45x -> 1.75x`, **2 Thanh Máu (`1850 + 2350 = 4200 HP`)** + **biến hình toàn bộ Map Ẩn 2 (`50m`)** — Phase 1 (`BossScepterBlade` + `ImperialSwordArray` + `Hoàng Lệnh Áp Chế`) & Phase 2 (`BossVoidScythe` có `Dư Ảnh Chém Trễ` + `VoidEclipseDomain` + `Hỗn Mang Tam Giới`).

### 1.2. Nguyên tắc tách file khi Vibe Code (Chống xung đột & vỡ code cũ)
Các file lõi hiện tại rất lớn (`ArenaBuilder.cs` ~4.500 dòng, `FightHUD.cs` ~3.600 dòng, `FighterController.cs` ~2.300 dòng). Áp dụng **File mới + `partial class`**:

**Các file MỚI sẽ tạo:**
- `Assets/Scripts/Story/StoryData.cs` — Cấu trúc `StoryStageDef` (mở khóa Vũ khí & Skill của 5 Elite, `introDialogue[]`, `victoryDialogue[]`, `defeatTaunts[]`, `defeatTauntsPhase2[]`).
- `Assets/Scripts/Story/StoryDatabase.cs` — Bảng dữ liệu 21 màn (15 Creep có hội thoại manh mối + 5 Elite + 1 Boss Cuối + Bộ lời thoại thất bại).
- `Assets/Scripts/Story/StoryProgressManager.cs` — Lưu màn cao nhất, chương đã hoàn thành, danh sách **Vũ khí & Skill đã mở khóa (của 5 Elite; giữ độc quyền Skill & đồ Boss Cuối)** bằng `PlayerPrefs`, quy tắc lọc đồ cho 3 chế độ và `demoUnlockAll`.
- `Assets/Scripts/Story/BossMechanicController.cs` — Component riêng gắn lên AI Elite/Boss chạy các cơ chế đặc biệt (kể cả Song Thể + 4 Cột Đá Elite 5, Kết Giới Elite 2, Copy Skill Elite 4, Hoàng Lệnh & Hỗn Mang Tam Giới Boss Cuối).
- `Assets/Scripts/Story/StoryHealOrb.cs` — Cơ chế Hồi Máu Chủ Động cho người chơi (Ngọc Sinh Khí rơi tại vùng giao tranh khi đánh đủ ngưỡng sát thương hoặc phá cơ chế Boss).
- `Assets/Scripts/VFX/ShadowVFXManager.StoryVFX.cs` (`partial class ShadowVFXManager`) — Hệ thống hiệu ứng đặc biệt sắc nét cho cả 5 Elite, Boss Cuối 2 Phase và hồi máu chủ động.
- `Assets/Scripts/Arena/ArenaBuilder.StoryMaps.cs` (`partial class ArenaBuilder`) — Map ẩn 1 (`StoryPath` đổi 5 tông màu theo chương) và Map ẩn 2 (`ChaosThrone` rộng `50f`, 2 trạng thái Cung Điện Sa Hoa ↔ Hỗn Mang Đổ Vỡ).
- `Assets/Scripts/Fighters/FighterController.StoryBosses.cs` (`partial class FighterController`) — Skin độc quyền 5 Elite + 2 Phase Boss Cuối, đòn đánh của 7 vũ khí mới, 7 skill mới và Coroutine chuyển 2 Phase.
- `Assets/Scripts/Weapons/WeaponVisualRenderer.StoryWeapons.cs` (`partial class WeaponVisualRenderer`) — Dựng hình 2D procedural cho 7 vũ khí mới (Sách bay, Tứ kiếm sau lưng + Huyết Katana, Cổ Chùy tích nhiệt, Quang Kiếm biến hình, Thiên Luân đồng tâm, Vương Trượng, Đại Liêm).
- `Assets/Scripts/VFX/CustomGameIcons.StoryIcons.cs` (`partial class CustomGameIcons`) — Icon UI cho toàn bộ vũ khí & skill mở khóa mới.
- `Assets/Scripts/UI/FightHUD.StoryMode.cs` (`partial class FightHUD`) — Giao diện Cốt truyện (ẩn chương chưa tới, lộ manh mối qua Creep, mở tóm tắt sau khi thắng Elite, Modal Thua trận kèm lời chế nhạo, thanh máu Boss 2 Phase, bảng mở khóa phần thưởng).
- `Assets/Scripts/UI/FightHUD.LoadoutLayout.cs` (`partial class FightHUD`) — Giao diện Thiết lập Nhân vật mới gọn gàng, thẩm mỹ cho 9 vũ khí & 11 skill khả dụng của người chơi.

**Các file CŨ chỉ sửa tối thiểu (chỉ thêm điểm nối):**
- `Assets/Scripts/Core/CombatEnums.cs` — Thêm enum mới + các hàm helper.
- `Assets/Scripts/Weapons/WeaponDef.cs` & `Assets/Scripts/Skills/SkillDef.cs` — Thêm thông số cho 7 vũ khí và 7 skill mới.
- `Assets/Scripts/Arena/ArenaBuilder.cs` — Thêm `partial`, hook 2 map Story, nới `CameraFollow2D.maxZoom` lên `13.5f` cho `ChaosThrone`.
- `Assets/Scripts/Core/GameManager.cs` — Luồng 1 hiệp Story Mode + chặn chết khi Boss Cuối chuyển Phase 1 → Phase 2.
- `Assets/Scripts/UI/FightHUD.cs` — Thu gọn Menu chính còn **2 thẻ (CHƠI ONLINE / CHƠI OFFLINE)**, gọi sang `FightHUD.LoadoutLayout.cs` và `FightHUD.StoryMode.cs`.

---

## PHẦN 2: LỘ TRÌNH VIBE CODE TỪNG BƯỚC (BƯỚC 0 ĐẾN BƯỚC 15)

### BƯỚC 0: Tạo nhánh Git an toàn
- Tạo nhánh `feature/story-mode` từ `main` (`b933b7b` đã có Steam Online + UI Menu + đủ spec 5 Elite + Boss Cuối).
- Kiểm tra Unity Console đang sạch 0 lỗi.

### BƯỚC 1: Mở rộng Enum & Thông số Vũ khí / Skill (5 Elite + 2 Bộ Boss Cuối)
- **File tác động:** `CombatEnums.cs`, `WeaponDef.cs`, `SkillDef.cs`.
- **Chi tiết kỹ thuật:**
  - Trong `CombatEnums.cs`:
    - `WeaponType`: `WindTome = 4`, `BloodmoonKatana = 5`, `ForgeHammer = 6`, `CyberLightblade = 7`, `CelestialRing = 8`, `BossScepterBlade = 9`, `BossVoidScythe = 10`.
    - `SkillId`: `TempestWindCombo = 6`, `BloodmoonSwords = 7`, `ForgeQuake = 8`, `CyberVanguard = 9`, `WormholeShift = 10`, `ImperialSwordArray = 11`, `VoidEclipseDomain = 12`.
    - `SkinType`: `BossBrother = 5`, `BossBloodLeader = 6`, `BossForgeMaster = 7`, `BossCyberCommander = 8`, `BossAstralGuardian = 9`, `BossEmperor = 10`, `BossVoidSovereign = 11`.
    - `ArenaType`: `StoryPath = 5`, `ChaosThrone = 6`.
    - Helper trên `FighterCustomization`: `IsDefaultWeapon`, `IsDefaultSkill`, `IsPlayablePvPWeapon` (mở 4 mặc định + 5 Elite; ẩn `BossScepterBlade`, `BossVoidScythe`), `IsPlayablePvPSkill` (mở 6 mặc định + 5 Elite; ẩn `ImperialSwordArray`, `VoidEclipseDomain`), `IsBossExclusiveSkin` (khóa toàn bộ `5..11`), `IsStoryOnlyArena` (ẩn `StoryPath` & `ChaosThrone` khỏi PvP).
  - Trong `WeaponDef.cs` & `SkillDef.cs`: Điền đủ thông số đã cân bằng của cả 7 vũ khí và 7 skill mới (5 bộ Elite dùng cho cả Boss lẫn Player mở khóa, còn 2 bộ của Boss Cuối giữ độc quyền cho Boss Màn 21).
- **Test Gate:** Unity compile 0 lỗi, PvP cũ chạy bình thường.

### BƯỚC 2: Dữ liệu 21 Màn, Hội thoại Creep, Lời Chế Nhạo & Mở khóa 5 Elite
- **File tạo mới:** `Assets/Scripts/Story/StoryData.cs`, `Assets/Scripts/Story/StoryDatabase.cs`, `Assets/Scripts/Story/StoryProgressManager.cs`.
- **Chi tiết kỹ thuật:**
  - `StoryStageDef`:
    - Có `hasUnlockReward`, `unlockWeapon`, `unlockSkill` cho 5 màn Elite (Boss Cuối Màn 21 có `hasUnlockReward = false` — chỉ đánh dấu hoàn thành cốt truyện, không mở khóa Skill/đồ Boss Cuối).
    - Đủ `introDialogue[]`, `victoryDialogue[]`, `defeatTaunts[]` (và `defeatTauntsPhase2[]` cho Boss Cuối) cho cả 21 màn theo `COT_TRUYEN_STORY_MODE.md`.
    - 15 màn Creep tăng tiến HP từ `750 HP` (Màn 1) → `1450 HP` (Màn 19), `damageMultiplier` `0.85x → 1.10x`, AI `Easy → Hard`.
  - `StoryProgressManager`:
    - Lưu `HighestUnlockedStage`, `CompletedChaptersBitmask`, `UnlockedWeapons`, `UnlockedSkills` trong `PlayerPrefs`.
    - Khi thắng màn Elite nào, hàm `CompleteStage(StoryStageDef stage)` tự động mở khóa Vũ khí & Skill của Elite đó và trả về thông tin phần thưởng để hiện lên UI.
    - Logic ẩn chương chưa chơi tới (`IsChapterVisible`) và ẩn tóm tắt cốt truyện chương cho đến khi thắng Elite chương đó (`IsChapterLoreUnlocked`).
    - Quy tắc 3 chế độ:
      - `Story Mode`: 4 vũ khí/6 skill mặc định + vũ khí/skill của các Elite đã đánh thắng.
      - `Offline Đấu Tự Do / Online PvP / Training`: Mở sẵn toàn bộ 9 vũ khí & 11 skill (4+5 Elite; khóa hoàn toàn Skill/đồ Boss Cuối và toàn bộ Skin Elite/Boss).
      - `Co-op Boss Raid`: Chỉ 4 vũ khí & 6 skill mặc định.
    - Cờ `demoUnlockAll` để mở khóa nhanh khi thuyết trình.
- **Test Gate:** Kiểm tra đủ 21 màn hợp lệ, kiểm tra thắng Màn 4/8/12/16/20 mở đúng vũ khí & skill của 5 Elite, thắng Màn 21 hoàn thành cốt truyện mà không lọt Skill Boss.

### BƯỚC 3: Xây dựng 2 Map Ẩn (`ArenaBuilder.StoryMaps.cs`)
- **File tác động:** `ArenaBuilder.cs` (`partial` + nới `CameraFollow2D.maxZoom` lên `13.5f` cho `ChaosThrone`), `ArenaBuilder.StoryMaps.cs`.
- **Chi tiết kỹ thuật:**
  - `StoryPath` (`34f`): Đổi 5 tông màu theo Chương 1 → 5.
  - `ChaosThrone` (**rộng `50f`**, nhiều chi tiết hoành tráng ở hậu cảnh `sortingOrder <= -5`):
    - `_palaceIntactGroup` (Phase 1 — Cung Điện Vàng Sa Hoa): sàn cẩm thạch vàng-trắng, 6 cột rồng vàng, rèm đỏ tía, đèn hoàng kim, Ngai Vàng nguyên vẹn.
    - `_palaceRuinedGroup` (Phase 2 — Ngai Vàng Đổ Vỡ Hỗn Mang): bầu trời nứt tinh vân & sét tím-đỏ, cột gãy lộ lõi Cyber cháy sém, sàn nứt dung nham tím-đỏ, Ngai Vàng chẻ đôi trôi mảnh vỡ.
    - Hàm `TriggerChaosThroneMorph()` chuyển cảnh mượt + bắn mảnh vỡ đá vàng.
- **Test Gate:** Test dựng cả 2 map và gọi thử `TriggerChaosThroneMorph()` trong Unity.

### BƯỚC 4: Tái Cấu Trúc Menu Chính (Online / Offline), Giao Diện Thiết Lập Nhân Vật & Story UI
- **File tác động:** `FightHUD.cs`, tạo mới `FightHUD.LoadoutLayout.cs` và `FightHUD.StoryMode.cs`.
- **Chi tiết kỹ thuật:**
  1. **Menu Chính còn 2 thẻ lớn:** **CHƠI ONLINE** và **CHƠI OFFLINE** (bên trong Offline có 2 tab chuyển nhanh: *Đấu Tự Do / Bot / Luyện Tập* và *Chế Độ Cốt Truyện 21 Màn*).
  2. **Làm lại Khung Thiết Lập Nhân Vật (`FightHUD.LoadoutLayout.cs`):**
     - Thay lưới 1×4 vũ khí & 2×3 skill cũ bằng **lưới động nhiều hàng có phân nhóm (`Mặc Định` / `Di Sản Elite`) + `ScrollView` gọn gàng**, không tràn màn hình với 9 vũ khí & 11 skill.
     - Thẻ thông tin ngắn gọn, lọc bỏ Skin Elite/Boss, Skill/Vũ khí Boss Cuối và 2 Map Story khỏi danh sách chọn PvP.
  3. **Story UI (`FightHUD.StoryMode.cs`):**
     - Ẩn chương chưa tới (`???`), chỉ mở tóm tắt cốt truyện chương sau khi thắng Elite chương đó.
     - Chọn 4 màn trong chương, chọn vũ khí/skill đã mở khóa (báo rõ màn cần vượt nếu còn khóa).
     - Modal Hội thoại Trước trận, Sau trận Thắng (kèm **Popup Mở Khóa Vũ Khí & Skill Mới** khi thắng Elite), và **Modal Thất Bại kèm câu chế nhạo ngẫu nhiên** từ `defeatTaunts[]`.
     - Nút **Mở Khóa Demo** ở góc màn Story.
- **Test Gate:** Kiểm tra toàn bộ giao diện trên `1280x720` và `1920x1080` gọn đẹp, không mất nút.

### BƯỚC 5: Nối Luồng Đấu 1 Hiệp Story Mode
- **File tác động:** `GameManager.cs`, `FightHUD.StoryMode.cs`.
- **Chi tiết kỹ thuật:** Đấu 1 hiệp thắng luôn cho Story Mode, nạp thông số màn Story (`StoryStageDef`) lên `player2`, xử lý thắng/thua gọi modal hội thoại tương ứng và lưu mở khóa.
- **Test Gate:** Đánh thông suốt Màn 1.1 → 1.2 → 1.3 (Creep), thử cả thắng lẫn thua để kiểm tra lời thoại manh mối & lời chế nhạo.

### BƯỚC 6: Hạ Tầng Boss Mechanic, Hiệu Ứng Riêng & Hồi Máu Chủ Động
- **File tạo mới:** `BossMechanicController.cs`, `StoryHealOrb.cs`, `ShadowVFXManager.StoryVFX.cs`, `FighterController.StoryBosses.cs`, `WeaponVisualRenderer.StoryWeapons.cs`, `CustomGameIcons.StoryIcons.cs`.
- **Chi tiết kỹ thuật:**
  - Bộ hook sự kiện cho Elite/Boss.
  - **Hồi Máu Chủ Động (chỉ trong màn Elite/Boss, không hồi thụ động):**
    - Perfect Parry: **`+25 HP`** (`cooldown 1.5s`).
    - Phá cơ chế Boss: **`+40 HP`** (`cooldown 3.0s`).
    - Rơi Ngọc Sinh Khí (`StoryHealOrb.cs`): mỗi **`450` sát thương** tích lũy rơi ra 1 viên tồn tại `5.0s` gần Boss → nhặt hồi **`+75 HP`**.
    - Chuyển Phase Boss Cuối: hồi **`+150 HP`**.
- **Test Gate:** Compile sạch, test Parry và Ngọc Sinh Khí hoạt động chuẩn xác.

### BƯỚC 7: Triển khai Elite 1 — Đại Sư Huynh (Màn 4, Bích Thủy Thác)
- Skin `BossBrother` + `WindTome` (sách lơ lửng bắn lưỡi gió) + `TempestWindCombo` (3 nhịp Yasuo `145` dmg, `6.5s`, kết thúc dập xuống đất không khóa Airborne thêm) + `Ngự Phong Phi Hành` (`gravityScale = 0f`, bay `3.0s`, hồi `7.0s`) + VFX gió/lá trúc + Icon UI.
- **Test Gate:** Thắng Màn 4 mở khóa `WindTome` & `TempestWindCombo`, cầm thử sang Màn 5.

### BƯỚC 8: Triển khai Elite 2 — Thủ Lĩnh Huyết Nguyệt (Màn 8, Cổ Đền Huyết Nguyệt)
- Skin `BossBloodLeader` (`smoky swirl` đỏ `#8A0303` + mặt nạ quỷ + 4 kiếm lơ lửng sau lưng) + `BloodmoonKatana` + `BloodmoonSwords` (4 kiếm truy đuổi tối đa 2 nhịp `turnRate 150f`, cooldown `7.0s`, `140` dmg) + Cutscene dừng thời gian tại `< 50% HP` mở **Kết Giới Huyết Nguyệt** (sương đỏ 4 góc, giới hạn 80% MaxHP, rút `6%` máu mỗi `6s`, `15%` né đòn thường, đánh trúng hồi `2%` máu + stun `0.3s` có miễn nhiễm `5s`) + `Bloodmoon Step` (`8.5s`) + Icon UI.
- **Test Gate:** Thắng Màn 8 mở khóa `BloodmoonKatana` & `BloodmoonSwords`, test cầm Tứ Kiếm hoạt động mượt.

### BƯỚC 9: Triển khai Elite 3 — Tổng Quản Lò Rèn (Màn 12, Cổ Nham Sơn Địa)
- Skin `BossForgeMaster` (`1700 HP`, `scale 1.20x`, nóng dần dưới 50% HP) + `ForgeHammer` (3 tầng nhiệt luyện + nổ Lava + Burn) + `ForgeQuake` (`95` burst + tối đa 1 vùng dung nham `2.5s` tổng `60` dmg, cooldown `7.0s`) + `Giáp Tinh Kim Tôi Luyện` (`30%` lệch `40%` dmg vũ khí, hở nhiệt `2.5s` sau Skill) + Icon UI.
- **Test Gate:** Thắng Màn 12 mở khóa `ForgeHammer` & `ForgeQuake`.

### BƯỚC 10: Triển khai Elite 4 — Thống Lĩnh Cận Vệ Cyber (Màn 16, Đô Thị Công Nghệ)
- Skin `BossCyberCommander` + `CyberLightblade` (biến hình 4 nhịp + Heavy sóng kiếm nổ trễ) + `CyberVanguard` (tầm tối đa `9m`, 2 Drone gọng kìm bỏ slow Pha 1 + nổ lưới laser, `7.5s`, `165` dmg) + `Skill Mimicry` (`8.0s`) & `Cyber Titan Morph` (Giáp Ảo `200`, Super Armor, Armor Break Quá Nhiệt `2.5s`) + Icon UI.
- **Test Gate:** Thắng Màn 16 mở khóa `CyberLightblade` & `CyberVanguard`.

### BƯỚC 11: Triển khai Elite 5 — Hộ Vệ Tinh Tú (Màn 20, Vũ Trụ Vô Tận)
- Skin `BossAstralGuardian` (khối cầu sao trôi + vòng Thiên Luân đa lớp) + `CelestialRing` + `WormholeShift` (cặp Lỗ Sâu tồn tại `4.0s` cho cả 2 phe xuyên qua, mỗi người tối đa 1 cặp, cooldown `7.0s` Player / `6.5s` & `4.5s` Boss, `105` dmg) + `Trọng Lực Kép` (`9.0s`, Không Trọng Lực / Siêu Trọng Lực giảm `50%` tốc độ) + `Song Thể` (`<= 25% HP`) + `Chân Trời Sự Kiện` (`12.0s`, khóa `1.4s` + phong ấn 1 chiêu `6s`) + `Nghi Lễ 4 Cột Đá Cổ` (`75 HP/cột`, vết nứt `+12%` mỗi `2s`) + Icon UI.
- **Test Gate:** Thắng Màn 20 phá hết 4 cột đá, mở khóa `CelestialRing` & `WormholeShift` và mở Chung Kết Màn 21.

### BƯỚC 12: Triển khai Boss Cuối 2 Phase (Màn 21, Map Ẩn 2 — Độc Quyền Trùm Cuối)
- **Thành phần cần làm:**
  1. Hệ thống **2 Thanh Máu** (`1850 HP` Phase 1 + `2350 HP` Phase 2), chặn chết khi HP Phase 1 về `<= 0`.
  2. **Phase 1 (`Hoàng Đế Phán Quyết`):** Scale `1.45x`, Skin `BossEmperor`, `BossScepterBlade`, `ImperialSwordArray` (5 kiếm ánh sáng cắm sàn `2.0s`), `Hoàng Lệnh Áp Chế` (Cấm Không / Phá Thủ + Tàn Khí Đỏ Sẫm) trên **Cung Điện Sa Hoa**.
  3. **Chuyển Phase (`2.6s`):** Hồi `+150 HP` cho Player, đẩy lùi an toàn, gọi `ArenaBuilder.Instance.TriggerChaosThroneMorph()` làm sập Cung Điện Vàng thành Ngai Vàng Đổ Vỡ, phóng to Boss lên `1.75x`, đổi sang `BossVoidSovereign` + `BossVoidScythe`.
  4. **Phase 2 (`Chúa Tể Hỗn Mang`):** `BossVoidScythe` kèm nội tại **Dư Ảnh Chém Trễ**, `VoidEclipseDomain` (combo 3 nhịp Nhật Thực + 5 Thiên Thạch + 2 Laser Cyber), `Hỗn Mang Tam Giới` (đảo trọng lực + 2 tường Laser thu hẹp sân `50m`, kết thúc Phản Phệ `1.4s` rơi Ngọc Sinh Khí).
  5. **Hoàn thành Story Mode:** Hiện màn hình chiến thắng cốt truyện, mở khóa toàn bộ tóm tắt cốt truyện, **KHÔNG mở khóa Skill hay trang bị độc quyền của Boss Cuối** cho người chơi.
- **Test Gate:** Đánh trọn vẹn Màn 21 qua 2 Phase, kiểm tra thắng trận hoàn tất Story Mode sạch sẽ.

### BƯỚC 13: Tinh Chỉnh Hiệu Ứng Đỉnh Cao & Cân Bằng Thực Chiến Toàn Game (Balance Pass)
- Đánh bóng bộ VFX/SFX riêng cho cả 5 Elite & Boss Cuối trong `ShadowVFXManager.StoryVFX.cs` (rực rỡ, uy lực nhưng không che mất vòng telegraph né đòn).
- Playtest toàn bộ đường cong độ khó **15 Creep → Elite 1..5 → Boss Cuối** xem có con nào quá dễ hoặc quá ức chế khi cầm đồ mặc định/mở khóa, tinh chỉnh nhẹ cooldown/sát thương nếu cần.

### BƯỚC 14: Đồng Bộ Bộ Sưu Tập, PvP, Steam Online & Đóng Gói Build Demo
- Kiểm tra tab **VŨ KHÍ & CHIÊU THỨC** (nút góc trên) hiển thị đủ thông tin cả 4 vũ khí/6 skill gốc + 5 bộ Elite (không hiện đồ Boss Cuối).
- Kiểm tra **Offline Đấu Tự Do** và **Online Steam/LAN** chọn được đầy đủ 9 vũ khí & 11 skill, khóa toàn bộ Skin Elite/Boss, Skill/Vũ khí Boss Cuối và ẩn 2 Map Story.
- Build file `.exe` độc lập test toàn bộ kịch bản thuyết trình 3 phút.

### BƯỚC 15 (Mở rộng sau khi Story Mode chạy hoàn hảo): Multiplayer Co-op Đánh Boss
- Thêm chế độ Co-op Boss Raid trong nhánh **CHƠI ONLINE**: chuyển mục tiêu `opponent` sang duyệt danh sách Team (`Player Team` vs `Boss Team`), cho 2–3 người dùng đồ mặc định vào cùng đánh 5 Elite hoặc Boss Cuối 2 Phase.

---

## PHẦN 3: BỘ PROMPT MẪU ĐỂ COPY GIAO VIỆC CHO AI THEO TỪNG BƯỚC

*(Làm tuần tự từng bước, mỗi bước xong mở Unity check Console 0 lỗi và test đúng Tiêu chí qua bước rồi mới sang prompt tiếp theo.)*

### Prompt Bước 1 (Enum & Thông số Vũ khí / Skill)
> "Đọc `COT_TRUYEN_STORY_MODE.md`, `Assets/Scripts/Core/CombatEnums.cs`, `Assets/Scripts/Weapons/WeaponDef.cs` và `Assets/Scripts/Skills/SkillDef.cs`. Thực hiện Bước 1 trong `KE_HOACH_VIBE_CODE_STORY_MODE.md`: mở rộng `WeaponType`, `SkillId`, `SkinType`, `ArenaType` cho đủ 5 Elite, Boss Cuối 2 Phase và 2 Map ẩn; thêm helper phân biệt đồ mặc định, đồ PvP mở khóa, skin độc quyền Boss/Elite và map Story-only; điền đầy đủ `WeaponData` và `SkillData` theo đúng thông số đã cân bằng trong `COT_TRUYEN_STORY_MODE.md`. Chưa sửa UI hay mạng."

### Prompt Bước 2 (Dữ liệu 21 Màn, Hội thoại Creep, Lời Chế Nhạo & Mở khóa 5 Elite)
> "Đọc `COT_TRUYEN_STORY_MODE.md` (gồm cả Phần 11 Lời Thoại Thất Bại) và Bước 2 trong `KE_HOACH_VIBE_CODE_STORY_MODE.md`. Tạo 3 file trong `Assets/Scripts/Story/`: `StoryData.cs`, `StoryDatabase.cs`, `StoryProgressManager.cs`. Thiết lập đủ 21 màn chơi, trong đó 15 màn Creep có hội thoại trước/sau trận hé lộ manh mối, cả 21 màn có mảng `defeatTaunts` khi thua, tóm tắt chương chỉ mở sau khi thắng Elite chương đó, và **thắng mỗi Elite (Màn 4, 8, 12, 16, 20) sẽ mở khóa Vũ khí & Skill của Elite đó** (Màn 21 Boss Cuối không mở khóa Skill/đồ Boss). Cài đặt ẩn chương chưa tới, lưu `PlayerPrefs`, lọc đồ 3 chế độ và `demoUnlockAll`."

### Prompt Bước 3 (2 Map Ẩn & Cung Điện Biến Hình 2 Trạng Thái)
> "Đọc `Assets/Scripts/Arena/ArenaBuilder.cs` (`CameraFollow2D`, `RebuildArena`) và Bước 3 trong `KE_HOACH_VIBE_CODE_STORY_MODE.md`. Chuyển `ArenaBuilder` sang `partial class` và tạo `Assets/Scripts/Arena/ArenaBuilder.StoryMaps.cs` dựng 2 Map ẩn: `StoryPath` (34m, đổi 5 tông màu theo chương) và `ChaosThrone` (rộng `50f`, nhiều chi tiết hậu cảnh tách 2 nhóm `_palaceIntactGroup` Cung Điện Vàng Sa Hoa và `_palaceRuinedGroup` Ngai Vàng Đổ Vỡ Hỗn Mang kèm `TriggerChaosThroneMorph()`). Cập nhật `CameraFollow2D` hỗ trợ `ChaosThrone` rộng hơn."

### Prompt Bước 4 (Menu 2 Nhánh Online/Offline, Loadout Gọn Đẹp & Story UI)
> "Đọc `Assets/Scripts/UI/FightHUD.cs` (`DrawMainMenuScreen`, `DrawOfflineSetupScreen`, `DrawStoryModeSetupScreen`, dòng 2014–2228) và Bước 4 trong `KE_HOACH_VIBE_CODE_STORY_MODE.md`. Tạo `FightHUD.LoadoutLayout.cs` và `FightHUD.StoryMode.cs` (`partial class FightHUD`):
> 1) Thu gọn Menu chính còn **2 thẻ: CHƠI ONLINE** và **CHƠI OFFLINE** (bên trong Offline có tab chuyển *Đấu Tự Do/Bot/Luyện Tập* và *Chế Độ Cốt Truyện*).
> 2) Thiết kế lại khung Chọn Vũ Khí & Chiêu Thức dạng lưới nhiều hàng gọn đẹp, không tràn khung khi chứa 9 vũ khí & 11 skill; ẩn Skin Elite/Boss, Skill/đồ Boss Cuối và 2 Map Story khỏi PvP.
> 3) Hoàn thiện Story UI: ẩn chương chưa tới (`???`), ẩn tóm tắt cốt truyện khi chưa xong Elite, chọn 4 màn/chương, Modal hội thoại trước/sau trận, Modal Thất Bại kèm câu chế nhạo ngẫu nhiên, popup thông báo mở khóa vũ khí/skill mới, và nút `Mở khóa Demo`."

### Prompt Bước 5 (Nối Luồng Đấu 1 Hiệp Story Mode)
> "Đọc `Assets/Scripts/Core/GameManager.cs`, `Assets/Scripts/UI/FightHUD.cs` (`StartDuel`) và Bước 5 trong `KE_HOACH_VIBE_CODE_STORY_MODE.md`. Nối luồng nạp thông số màn Story lên `player2` (gồm tông màu chương của `StoryPath`), đặt luật đấu 1 hiệp thắng luôn cho Story Mode, gọi modal thắng/thua & mở khóa vũ khí/skill khi hoàn thành màn, không làm ảnh hưởng PvP/Steam."

### Prompt Bước 6 (Hạ tầng Boss Mechanic, VFX & Hồi Máu Chủ Động)
> "Đọc `Assets/Scripts/Fighters/FighterController.cs`, `WeaponVisualRenderer.cs`, `CustomGameIcons.cs`, `ShadowVFXManager.cs` và Bước 6 trong `KE_HOACH_VIBE_CODE_STORY_MODE.md`. Chuyển các class này sang `partial class` và tạo `BossMechanicController.cs`, `StoryHealOrb.cs`, `ShadowVFXManager.StoryVFX.cs`, `FighterController.StoryBosses.cs`, `WeaponVisualRenderer.StoryWeapons.cs`, `CustomGameIcons.StoryIcons.cs`. Cài đặt hệ thống Hồi Máu Chủ Động khi đánh Elite/Boss (Perfect Parry `+25 HP`, phá cơ chế Boss `+40 HP`, rơi Ngọc Sinh Khí `+75 HP` gần Boss sau mỗi `450` sát thương, không hồi thụ động)."

### Prompt Bước 7 → 11 (Làm từng Elite một, thay [Số Elite])
> "Đọc spec của **Elite [Số Elite]** trong `COT_TRUYEN_STORY_MODE.md` và Bước tương ứng trong `KE_HOACH_VIBE_CODE_STORY_MODE.md`. Triển khai hoàn chỉnh Elite [Số Elite] vào `FighterController.StoryBosses.cs`, `WeaponVisualRenderer.StoryWeapons.cs`, `CustomGameIcons.StoryIcons.cs`, `ShadowVFXManager.StoryVFX.cs` và `BossMechanicController.cs` (Skin độc quyền, tạo hình + đòn đánh/Heavy của vũ khí mới, 1 Skill duy nhất, cơ chế riêng kèm telegraph/khắc chế, bộ VFX/SFX xuất sắc, icon UI). Không sửa code các Elite khác hay PvP/Steam."

### Prompt Bước 12 (Boss Cuối 2 Phase & Sập Cung Điện)
> "Đọc spec **Boss Cuối 2 Phase — Vị Vua Hắc Hóa** trong `COT_TRUYEN_STORY_MODE.md` (Phần 10 & 11) và Bước 12 trong `KE_HOACH_VIBE_CODE_STORY_MODE.md`. Triển khai hoàn chỉnh Boss Màn 21: hệ thống 2 thanh máu (`1850 + 2350 HP`), chặn chết ở Phase 1, Coroutine chuyển Phase `2.6s` (hồi `+150 HP` cho người chơi, đẩy lùi an toàn, đổi Skin/Vũ khí, phóng to `1.45x -> 1.75x`, gọi `ArenaBuilder.Instance.TriggerChaosThroneMorph()`), toàn bộ Phase 1 & Phase 2, lời chế nhạo riêng từng Phase khi thua, thanh máu Boss 2 Phase trên `FightHUD.StoryMode.cs`, và màn hình hoàn thành Story Mode (không mở khóa Skill hay trang bị độc quyền của Boss Cuối)."

### Prompt Bước 13 (Tinh chỉnh Hiệu ứng & Balance Pass)
> "Đọc lại toàn bộ thông số 21 màn trong `StoryDatabase.cs`, `WeaponDef.cs`, `SkillDef.cs`, `BossMechanicController.cs` và Bước 13 trong `KE_HOACH_VIBE_CODE_STORY_MODE.md`. Đánh bóng VFX/SFX của cả 5 Elite & Boss Cuối trong `ShadowVFXManager.StoryVFX.cs`, đồng thời rà soát cân bằng thực chiến để nhịp độ nhanh, không con nào quá OP hoặc gây ức chế."

### Prompt Bước 14 (Đồng bộ PvP, Training & Bộ Sưu Tập)
> "Đọc `Assets/Scripts/UI/FightHUD.cs` (`OfflineSetup`, `OnlineSetup`, `DrawGuidebookModal`) và Bước 14 trong `KE_HOACH_VIBE_CODE_STORY_MODE.md`. Đảm bảo người chơi chọn được đầy đủ 9 vũ khí & 11 skill (4/6 gốc + 5 bộ Elite) trong Đấu Tự Do, Online PvP, Training và xem đủ trong mục Vũ Khí & Chiêu Thức; khóa hoàn toàn Skin Elite/Boss, Skill/đồ Boss Cuối và ẩn 2 Map Story khỏi danh sách PvP."
