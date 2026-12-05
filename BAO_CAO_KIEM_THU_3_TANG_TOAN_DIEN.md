# BÁO CÁO KIỂM THỬ TOÀN DIỆN 3 TẦNG — DỰ ÁN 2BALLSIMPACT (SHADOW FIGHT: DUEL OF SPHERES)

**Ngày kiểm thử:** `2026-12-05`  
**Môi trường Engine:** `Unity 6000.5.9f1` (Batchmode thực tế + Mirror IL Weaver + Roslyn `dotnet build`)  
**Phạm vi:** Toàn bộ 53 file C# (`41` Runtime + `12` Editor), toàn bộ Giao diện (Menu Phương Án A, Story, PvP, Training, Boss Raid, Demo Mod), Hệ thống chiến đấu, 11 Vũ khí, 15 Chiêu thức, 12 Skin, 21 Màn Cốt truyện (15 Creep + 5 Elite + Boss Cuối 2 Phase), 8 Đấu trường & 39 Bục nhảy, Mạng LAN/Steam 4P, 28 SFX / 10 BGM và Hệ thống Demo Mod tách biệt.

---

## 1. TỔNG QUAN KẾT QUẢ KIỂM THỬ 3 TẦNG

| Tầng kiểm thử | Phương pháp thực hiện | Kết quả | Trạng thái |
| :--- | :--- | :---: | :---: |
| **Tầng 1 — Kiểm tra Mã Nguồn** | Quét tĩnh toàn bộ 53 file C#, biên dịch Roslyn `Assembly-CSharp` & `Assembly-CSharp-Editor`, kiểm tra bất biến Collider/Scale, API Unity `6000.5.9f1`, cân bằng IMGUI, vòng đời `Texture2D/RenderTexture`, tách biệt module | **0 Error / 0 Warning**<br>**12 / 12 nhóm bất biến PASS** | **ĐẠT 100%** |
| **Tầng 2 — Kiểm tra Thuật Toán** | Mô phỏng toán học & kiểm toán dữ liệu: 21 màn Story, 11 Vũ khí, 15 Chiêu thức, BFS động học tầm nhảy 39 bục trên 8 Map, ma trận UI trên 5 độ phân giải (`1024×768 → 2560×1440`), ma trận Boss Raid 6 Boss × 1P/2P/3P, hồi quy 9 bộ script | **251 / 251 PASS (9 bộ hồi quy)**<br>**34 / 34 PASS (Bộ tổng QA)** | **ĐẠT 100%** |
| **Tầng 3 — Chạy Thực Tế Trên Unity `6000.5.9f1`** | Chạy trực tiếp 10 trình Verifier trong Unity Engine `6000.5.9f1` (`-batchmode -nographics -quit`), kích hoạt **Mirror IL Weaver** nhị phân thật, dựng thực thể 8 Map / 21 Màn / 11 Vũ khí / 15 Skill / 12 Skin / Boss Raid 3P / Proxy / DemoMod | **413 / 413 PASS — 0 FAIL**<br>**0 Compiler / Weaver / Runtime Exception** | **ĐẠT 100%** |

### Lỗi thực tế đã bắt được & khắc phục dứt điểm trong phiên QA này
1. **[Đã sửa — Mức độ Trung bình] Lỗi định dạng dấu phẩy theo Locale Windows tại `FightHUD.FormatRaidTime()`:**
   - **Phát hiện bởi:** Unity `6000.5.9f1` (`BossRaidStep7Verifier`) trên Windows thiết lập vùng `vi-VN` — hàm trả về `"02:05,4"` thay vì `"02:05.4"`.
   - **Khắc phục:** Chuyển sang `CultureInfo.InvariantCulture` trong `Assets/Scripts/UI/FightHUD.BossRaid.cs` → chạy lại Unity đạt **21 / 21 PASS**.
2. **[Đã kiểm chứng — Không phải lỗi] Phân biệt Scale hợp lệ của sàn/tường PvP cũ so với Bất biến #1:**
   - 5 đấu trường PvP nguyên bản (`CyberCity`..`CosmicGalaxy`) đặt chủ đích `localScale = (arenaWidth, 1.4, 1)` kết hợp `BoxCollider2D.size = (1, 1)` nên kích thước collider thực tế trong thế giới vẫn chuẩn xác `34m × 1.4m` (không bị nhân đôi). Toàn bộ Map mới (`StoryPath`, `ChaosThrone`, `RaidArena`) tách hoàn toàn Visual ra GameObject con để `localScale == (1,1,1)`. Kiểm chứng thực tế trong Unity xác nhận **0 trường hợp double-scaling** trên toàn bộ 8 đấu trường.

---

## 2. CHI TIẾT TẦNG 1 — KIỂM TRA MÃ NGUỒN (53 FILE C#)

- **Biên dịch sạch tuyệt đối (`dotnet build`):**
  - `Assembly-CSharp.csproj`: **`0 Warning(s), 0 Error(s)`**.
  - `Assembly-CSharp-Editor.csproj`: **`0 Warning(s), 0 Error(s)`**.
- **Bất biến Vật lý #1 (`BoxCollider2D` vs `SetWorldSize`):** Quét toàn bộ 41 file Runtime — **0 vi phạm**.
- **Tuân thủ API Unity `6000.5.9f1`:** **0** lời gọi `Object.GetInstanceID()` (đã chuyển chuẩn `GetEntityId().GetHashCode()`), **0** `FindObjectOfType`, **0** `FindObjectsSortMode` lỗi thời.
- **Cân bằng tuyệt đối IMGUI (`GUILayout.Begin* == End*`):**
  - `FightHUD.cs`: `BeginArea(4==4)`, `BeginHorizontal(4==4)`, `BeginVertical(0==0)`, `BeginScrollView(3==3)`.
  - `FightHUD.StoryMode.cs`: `BeginArea(3==3)`, `BeginScrollView(3==3)`.
  - `FightHUD.BossRaid.cs`: `BeginArea(3==3)`, `BeginHorizontal(8==8)`, `BeginVertical(1==1)`, `BeginScrollView(1==1)`.
  - `DemoModRuntimeController.cs`: Dùng tọa độ `Rect` trực tiếp — **0 rủi ro lệch stack IMGUI**.
- **Vòng đời bộ nhớ & Dọn tài nguyên:** Toàn bộ `MonoBehaviour` cấp phát `Texture2D` / `RenderTexture` (`FightHUD`, `DemoModRuntimeController`) đều hủy giải phóng đầy đủ trong `OnDestroy()`. `BossRaidManager.CleanupRaid()` hủy sạch extra players, vòng Aggro, vòng Hồi sinh, mảnh vỡ chiến trường và toàn bộ Client Visual Proxies (`ActiveClientProxyCount == 0`).
- **Tách biệt kiến trúc `DemoMod`:** Toàn bộ hệ thống God Mode / Demo Mod nằm độc lập trong `Assets/Scripts/DemoMod/` (`namespace ShadowFight2D.DemoMod`), tự khởi tạo qua `[RuntimeInitializeOnLoadMethod]`, không làm phình mã lõi, khóa cứng khi `ShadowNetworkManager.IsNetworkActive || IsNetworkClientMode`.
- **Client Visual Proxies (`BossRaidNetworkBridge.cs`):** **0 `Collider2D`**, **0 `Rigidbody2D`** — thuần đồ họa, Host giữ toàn quyền tính va chạm/sát thương.

---

## 3. CHI TIẾT TẦNG 2 — KIỂM TRA THUẬT TOÁN & MÔ PHỎNG HỆ THỐNG

### 3.1. Hệ thống 11 Vũ Khí (`WeaponDef.cs` & `WeaponVisualRenderer`)
Tất cả **11/11 vũ khí** đều có đầy đủ chỉ số, đồ họa vẽ động, hoạt ảnh đánh thường/đánh mạnh và icon riêng:

| Nhóm | Vũ khí | Tầm đánh | Combo (DMG) | Đòn mạnh (DMG) | Phân quyền |
| :--- | :--- | :---: | :---: | :---: | :--- |
| Mặc định (4) | `Unarmed` (Quyền Giáp) | `1.5m` | `28 / 36 / 56` | `85` | Mở sẵn mọi chế độ |
| Mặc định | `Katana` (Hắc Kiếm) | `3.2m` | `32 / 42 / 66` | `95` | Mở sẵn mọi chế độ |
| Mặc định | `Spear` (Long Thương) | `4.8m` | `42 / 58` | `98` | Mở sẵn mọi chế độ |
| Mặc định | `Ranged` (Phi Tiêu & Hắc Cung) | `10.0m` | `15 / 20` | `40` | Mở sẵn mọi chế độ |
| Elite (5) | `WindTome` (Sách Huyền Phong) | `6.5m` | `24 / 30 / 42` | `74` | Mở khi hạ Elite 1 (Story) / Mở sẵn PvP & Raid |
| Elite | `BloodmoonKatana` (Tứ Kiếm Huyết) | `3.2m` | `28 / 36 / 52` | `84` | Mở khi hạ Elite 2 (Story) / Mở sẵn PvP & Raid |
| Elite | `ForgeHammer` (Cổ Chùy Dung Nham) | `3.6m` | `30 / 38 / 54` | `86` | Mở khi hạ Elite 3 (Story) / Mở sẵn PvP & Raid |
| Elite | `CyberLightblade` (Quang Kiếm 4-hit) | `3.8m` | `22 / 26 / 32 / 46` | `88` | Mở khi hạ Elite 4 (Story) / Mở sẵn PvP & Raid |
| Elite | `CelestialRing` (Thiên Luân) | `4.2m` | `28 / 36 / 52` | `88` | Mở khi hạ Elite 5 (Story) / Mở sẵn PvP & Raid |
| Boss Cuối (2) | `BossScepterBlade` (Vương Trượng) | `3.8m` | `34 / 44 / 62` | `> 62` | **Khóa cứng** (chỉ Boss Phase 1) |
| Boss Cuối | `BossVoidScythe` (Lưỡi Hái Hư Không) | Rộng | Dư chấn trễ | Rất cao | **Khóa cứng** (chỉ Boss Phase 2) |

### 3.2. Hệ thống 15 Chiêu Thức (`SkillDef.cs` & `FighterController`)
Tất cả **15/15 chiêu thức** (`6` Mặc định: `ShadowStep`, `DarkSurge`, `CycloneSpin`, `MeteorSlam`, `ShadowCounter`, `ExecutionLaser`; `5` Elite: `TempestWindCombo`, `BloodmoonSwords`, `ForgeQuake`, `CyberVanguard`, `WormholeShift`; `4` Boss Cuối: `ImperialSwordArray`, `SovereignJudgmentBeam`, `VoidEclipseDomain`, `ChaosRiftCataclysm`) đều có `manaCost ∈ [30..55]`, `cooldown ∈ [4.0s..7.5s]`, nhánh thực thi riêng và icon đầy đủ.

### 3.3. Cốt Truyện 21 Màn — Creep, 5 Elite & Boss Cuối 2 Phase (`StoryDatabase.cs`)
- **Cấu trúc chuẩn:** Đúng **21 màn** liên tiếp = **15 Creep** (3 màn/chương × 5 chương, đấu trường `StoryPath` 34m đổi bảng màu theo từng chương) + **5 Boss Elite** (Màn 4, 8, 12, 16, 20) + **1 Boss Cuối 2 Phase** (Màn 21 trên `ChaosThrone` 50m).
- **Lộ trình HP & Cơ chế Boss đã kiểm chứng:**
  - **Elite 1 (Màn 4 — Đại Sư Huynh):** `1300 HP`, scale `1.05x`, cơ chế `Elite1_WindFlight` (bay trên không + lốc xoáy Bích Thủy + mở khóa `WindTome` & `TempestWindCombo`).
  - **Elite 2 (Màn 8 — Thủ Lĩnh Huyết Nguyệt):** `1500 HP`, scale `1.08x`, cơ chế `Elite2_BloodmoonDomain` (viền sương máu, khóa trần `80%` Max HP + hút máu + mở khóa `BloodmoonKatana` & `BloodmoonSwords`).
  - **Elite 3 (Màn 12 — Tổng Quản Lò Rèn):** `1700 HP`, scale `1.20x`, cơ chế `Elite3_TemperedArmor` (siêu giáp, vùng dung nham `ForgeLavaZone`, quá nhiệt + mở khóa `ForgeHammer` & `ForgeQuake`).
  - **Elite 4 (Màn 16 — Thống Lĩnh Cận Vệ Cyber):** `1850 HP`, scale `1.12x`, cơ chế `Elite4_CyberMimicTitan` (biến hình Titan, Giáp Ảo `200 HP`, tia quét & lưới Laser + mở khóa `CyberLightblade` & `CyberVanguard`).
  - **Elite 5 (Màn 20 — Hộ Vệ Tinh Tú):** `1950 HP`, scale `1.15x`, cơ chế `Elite5_AstralAnomaly` (trọng lực Zero-G/Super-G, Cổng Lỗ Sâu, Song Thể `AstralTwinEntity`, Nghi lễ Nứt Không Gian & **4 Cột Đá Cổ** `AstralAncientPillar` + mở khóa `CelestialRing` & `WormholeShift`).
  - **Boss Cuối (Màn 21 — Vị Vua Hắc Hóa → Chúa Tể Hỗn Mang):** Phase 1 `1850 HP` @ `1.45x` (*Cung Điện Sa Hoa*, Hoàng Lệnh Cấm Không / Phá Thủ, Kiếm Trời, Long Uy) → chuyển cảnh `TriggerChaosThroneMorph()` sang Phase 2 @ `1.75x` (*Ngai Vàng Đổ Vỡ*, Hỗn Mang Tam Giới, Tường Laser Cyber, Nhật Thực Hư Không, Đoạn Giới Trảm). Không mở khóa vũ khí Boss Cuối cho người chơi.
- **Active Healing:** Hồi máu chủ động hoàn toàn qua Parry (`+25 HP`), Phá cơ chế (`+40 HP`), Ngọc Sinh Khí (`+75 HP` mỗi `450 DMG`) và Chuyển Phase (`+150 HP`).

### 3.4. Kiểm Toán Hình Học & Động Học Vật Lý 8 Đấu Trường + 39 Bục Nhảy
Với thông số vật lý thực của `FighterController` (`jumpForce = 15.5`, `gravityScale = 3.6`, `g_eff = 35.316 m/s²`, `maxJumps = 2`, `moveSpeed = 8.5`):
- Tầm nhảy đơn: $H_1 = \frac{15.5^2}{2 \times 35.316} \approx 3.40\text{m}$; tầm nhảy kép an toàn: $H_2 \approx 6.53\text{m}$.
- **Kết quả thuật toán BFS kiểm tra toàn bộ 8 Đấu trường (`39` bục nhảy) & tường biên:**

| Đấu trường | Chiều rộng | Số bục nhảy | Chạm/lọt tường | Khả năng nhảy tới (BFS) | Đánh giá |
| :--- | :---: | :---: | :---: | :---: | :---: |
| `CyberCity` (PvP) | `34m` (`±17m`) | 6 | `0` | `6 / 6` tới được | Đạt |
| `AncientTemple` (PvP) | `34m` (`±17m`) | 5 | `0` | `5 / 5` tới được | Đạt |
| `MysticWaterfall` (PvP) | `34m` (`±17m`) | 6 | `0` | `6 / 6` tới được | Đạt |
| `VolcanicCanyon` (PvP) | `34m` (`±17m`) | 7 | `0` | `7 / 7` tới được | Đạt |
| `CosmicGalaxy` (PvP) | `34m` (`±17m`) | 6 | `0` | `6 / 6` tới được | Đạt |
| `StoryPath` (Story Creep) | `34m` (`±17m`) | 3 | `0` | `3 / 3` tới được | Đạt |
| `ChaosThrone` (Final Boss) | `50m` (`±25m`) | 2 | `0` | `2 / 2` tới được | Đạt |
| `RaidArena` (Boss Raid) | `50m` (`±25m`) | 4 | `0` | `4 / 4` tới được | Đạt |

- **Tường an toàn (`SafetyWallLeft/Right`, `SafetyCeiling`, `SafetyFloorBackup`):** Bao kín khít vượt quá sàn và trần, ngăn hoàn toàn tình trạng bị hất văng xuyên map khi dính đòn mạnh hay Dash.

### 3.5. Hệ thống Âm thanh, VFX, Mạng 4P Boss Raid, Giao diện & Demo Mod
- **Âm thanh (`ProceduralAudio.cs`):** Tổng hợp đủ **28/28 `SoundType`** và **10/10 `BgmTheme`**; trong Boss Raid Online phát sóng SFX sang Client trước khi kiểm tra mute cục bộ của Host.
- **Mạng & Đồng bộ Boss Raid:** Phòng thống nhất **4 người** cả LAN (`KcpTransport`) & Steam (`FizzySteamworks`), tối đa **3 đánh chính + Khán giả**, **0 AI Ally Bot**, đồng bộ 30Hz nhân vật, 15Hz trạng thái Boss, 10Hz cho **10 loại thực thể Boss** (Client Visual Proxy 0 collider) và **25 loại VFX** (chống gửi lặp bằng `VfxBroadcastScope` zero-allocation).
- **Giao diện (5 độ phân giải `1024×768 → 2560×1440`):** Menu Chính 2 Trụ (`ONLINE` 2 Tab \| `OFFLINE` 3 Tab), HUD Boss Raid nhiều tầng màu (`×3/×2/×1`), Khán giả ẩn Action Dock + xoay camera `[TAB]/[0..4]`, Bảng thành tích cuối trận MVP, và Modal Mod Demo `[F2]` đều **0 chồng lấn, 0 tràn viền**.
- **Demo Mod (`Assets/Scripts/DemoMod/`):** Khóa cứng 100% ở Online PvP/Client; bảo vệ File Save thật (`PlayerPrefs`) nhưng vẫn phát đủ Cutscene Hậu trận & Kết thúc; Smart One-Shot giữ trọn chuyển cảnh Phase 1 → Phase 2 mặc định (có nút `[F4]` ép chuyển Phase và `[F3]` bật/tắt nhanh trong trận).

---

## 4. CHI TIẾT TẦNG 3 — KẾT QUẢ CHẠY THỰC TẾ TRÊN UNITY `6000.5.9f1`

Toàn bộ **10 / 10 trình kiểm thử Unity Engine** đã chạy thực tế bằng `Unity.exe 6000.5.9f1` (`-batchmode -nographics -quit`) và đạt **413 / 413 PASS, 0 FAIL, 0 Warning, 0 Runtime Exception**:

| # | Trình kiểm thử Unity `6000.5.9f1` | Kết quả | Nội dung kiểm chứng thực tế trong Engine |
| :---: | :--- | :---: | :--- |
| 1 | `BossRaidStep1Verifier` | **175 / 175 PASS** | Catalog 6 Boss, Scale 1P = 100% Story gốc, 0 Bot, Map `RaidArena` 50m, Sanitize vũ khí/skill/skin |
| 2 | `BossRaidStep2Verifier` | **86 / 86 PASS** | Co-op 1–3P, IgnoreCollision, Friendly Fire OFF, Aggro 2.8s, Hồi sinh 3.0s/3 lượt, Multi-Bar HP & Enrage |
| 3 | `BossRaidStep3Verifier` | **33 / 33 PASS** | **Mirror IL Weaver** đóng gói/giải mã nhị phân, phòng 4P LAN/Steam, đổi vai Đánh chính ↔ Khán giả, từ chối người thứ 5 |
| 4 | `BossRaidStep4Verifier` | **12 / 12 PASS** | Lobby 3 màn hình real-time, RenderTexture 3 nhân vật, đồng bộ trang bị 9W/11S |
| 5 | `BossRaidStep5Verifier` | **16 / 16 PASS** | Đồng bộ 30Hz nhân vật, 15Hz Boss, kích hoạt đồng loạt `TriggerChaosThroneMorph()` trên Client |
| 6 | `BossRaidStep6Verifier` | **19 / 19 PASS** | Spawn sống 8 thực thể Boss → wire Mirror → dựng 8 Visual Proxy (0 Collider2D), thanh HP Cột Đá co đúng 50%, replay đủ 25 VFX |
| 7 | `BossRaidStep7Verifier` | **21 / 21 PASS** | Màu thanh máu xếp lớp, tự đổi tên `CHÚA TỂ HỖN MANG (PHASE 2)`, định dạng thời gian chuẩn Invariant, xoay camera Khán giả, Scoreboard & dọn tài nguyên |
| 8 | `BossRaidStep8MasterVerifier` | **16 / 16 PASS** | Hồi quy 21 màn Story, 5 Map PvP 34m, `RaidArena` 50m, khôi phục sạch P1/P2 khi thoát Boss Raid |
| 9 | `DemoModAndMenuVerifier` | **14 / 14 PASS** | Điều hướng Menu Phương Án A, Mở khóa Demo không phá Save thật, God Mode 0 DMG, Smart One-Shot giữ trọn Phase 1→2, khóa cứng Online Client |
| 10 | `FullProjectTier3UnityVerifier` | **21 / 21 PASS** | Dựng sống đủ **8/8 Đấu trường** (0 double-scale collider, 0 bục lọt tường, morph ChaosThrone), nạp sống **11/11 Vũ khí**, **15/15 Chiêu**, **12/12 Skin**, **21/21 Màn Story** |
| | **TỔNG CỘNG UNITY ENGINE** | **413 / 413 PASS** | **0 FAIL • 0 Compiler Warning • 0 Weaver Error • 0 Runtime Exception** |

---

## 5. KẾT LUẬN & KHUYẾN NGHỊ PLAYTEST THỰC TẾ

**Kết luận QA:** Dự án `2BallsImpact` đạt chất lượng **Ổn định — Sẵn sàng Build & Demo / Playtest** trên cả 3 tầng kiểm thử (Mã nguồn, Thuật toán và Unity Engine `6000.5.9f1`).

**3 kịch bản khuyến nghị kiểm tra bằng mắt khi mở Unity Play Mode (cảm giác tay & trải nghiệm hình ảnh):**
1. **Demo Cốt Truyện bằng Mod `[F2]`:** Bật `Mở 21 Màn` + `Người Chơi Bất Tử` → vào Màn 21 (Boss Cuối) → ngắm trọn bộ chiêu Phase 1 → bấm `[F4]` (hoặc `[F3]` + đánh 1 đòn) để xem biến hình **Ngai Vàng Đổ Vỡ → Chúa Tể Hỗn Mang Phase 2** → ngắm xong đánh 1 đòn nữa để xem Cutscene Kết Thúc → tắt Mod và kiểm tra tiến độ Save thật vẫn nguyên vẹn.
2. **Test LAN 2–4 Máy / 2 Cửa Sổ ParrelSync / Build:** Vào `CHƠI ONLINE → CO-OP BOSS RAID 4P` → thử đổi skin/vũ khí real-time ở 3 slot, đổi vai Khán giả, vào trận kiểm tra Client thấy đủ Telegraph, Cột Đá Cổ (Elite 5), Tường Laser & Mảnh vỡ.
3. **Test Hồi Quy Nhanh:** Chạy 1 trận `OFFLINE → ĐẤU TỰ DO (Bot)` trên `CyberCity` (34m) và 1 trận `TRAINING` để cảm nhận độ nhạy Parry, Dash và Action Dock.
