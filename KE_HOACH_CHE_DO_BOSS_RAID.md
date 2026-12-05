# PHÂN TÍCH & KẾ HOẠCH TRIỂN KHAI CHẾ ĐỘ CO-OP BOSS RAID (1–3 NGƯỜI CHƠI + KHÁN GIẢ)

**Dự án:** `2BallsImpact` (*Shadow Fight: Duel of Spheres*)  
**Trạng thái:** Đã chốt thiết kế — Chờ triển khai theo 4 Cột Mốc (8 Bước)  
**Nguyên tắc cốt lõi:** Tách lớp độc lập — **0% ảnh hưởng** đến PvP 1v1 (Offline/Online), Chế độ Cốt Truyện 21 Màn và Chế độ Luyện Tập.

---

# PHẦN I: PHÂN TÍCH Ý TƯỞNG & KHẢO SÁT KỸ THUẬT MÃ NGUỒN

## 1. Thực Trạng Kiến Trúc Mã Nguồn Hiện Tại
Trước khi chốt phương án thiết kế, hệ thống đã được quét định lượng độ gắn kết (coupling) của kiến trúc 1v1 sẵn có:

| Thành phần mã nguồn | Hiện trạng gắn kết 1v1 | Ý nghĩa thiết kế cho Boss Raid |
| :--- | :--- | :--- |
| Biến đơn `opponent` | **156 tham chiếu** (`102` trong `FighterController.StoryBosses.cs`, `50` trong `FighterController.cs`, `2` trong `FighterAI.cs`, `2` trong `GameManager.cs`) | Không nên đập bỏ toàn bộ 156 chỗ thành `List` rời rạc; thay vào đó dùng **Dynamic Aggro Target** (`opponent` là mục tiêu Boss đang nhắm) kết hợp helper chung `GetActiveHostileTargets()` cho ~18 điểm gây sát thương Melee/AoE/Projectile. |
| Biến `player1` / `player2` & `p1ConnectionId` / `p2ConnectionId` | **137 tham chiếu** trên `11` tệp (`76` trong `ShadowNetworkManager.cs`, `34` trong `GameManager.cs`, `6` trong `ArenaBuilder.cs`, `6` trong `FightHUD.cs`...) | Cần tách riêng lớp mạng & giao diện Raid (`ShadowNetworkManager.BossRaid.cs`, `RaidNetworkMessages.cs`, `FightHUD.BossRaid.cs`) để không làm vỡ hệ thống PvP 1v1 đang ổn định. |
| Đồng bộ mạng Mirror (`OnClientReceiveCombatAction`) | Hiện Client chỉ nhận vị trí/HP/state nhân vật (`FighterSyncMsg`) + âm thanh/tia lửa cơ bản (`CombatActionMsg`); **chưa đồng bộ Telegraph, tia Laser, Kiếm Trời, Vũng Dung Nham, Tường Laser, 4 Cột Đá Cổ, Song Thể** | Bắt buộc bổ sung lớp `BossRaidNetworkBridge` (Host-Authoritative) để Client P2, P3 và Khán giả nhìn thấy 100% chiêu thức/thực thể Boss theo thời gian thực, tránh lỗi dính đòn vô hình. |
| 5 Bản đồ PvP / Elite (`ArenaBuilder.cs` — 4,607 dòng) | Hàng trăm chi tiết nền, thác nước, cột đền, bệ nhảy & vùng buff hardcode tọa độ theo `arenaWidth = 34f` | Tuyệt đối không kéo giãn 5 map cũ; tạo đấu trường `ArenaType.RaidArena` `50m` tách riêng (`ArenaBuilder.BossRaid.cs`) và tái sử dụng `ChaosThrone` `50m` cho Boss Cuối. |

---

## 2. Đánh Giá Chi Tiết Từng Ý Tưởng & Các Điều Chỉnh Đã Thống Nhất

### ① Phòng 4 Người (Tối đa 3 Người Đánh Chính + Khán Giả; Không Bot Đồng Đội)
- **Ý tưởng gốc:** Phòng tối đa 4 người (tối đa 3 đánh chính + người còn lại làm Khán giả); LAN tối đa 2 người, Steam tối đa 4 người.
- **Phân tích & Chốt điều chỉnh:**
  - Chốt **tối đa 3 người đánh chính + người còn lại làm Khán giả** là cực kỳ hợp lý cho game đối kháng 2D.
  - **Thống nhất cả LAN (`KcpTransport`) và Steam (`FizzySteamworks`) đều mở phòng tối đa 4 người (1–3 đánh chính + Khán giả)** vì cả 2 đều chạy chung lõi `ShadowNetworkManager` — tránh chia nhánh thừa dễ sinh bug.
  - **Không có Bot đồng đội (AI Ally):** 100% người chơi thật (chơi Solo 1P hoặc Co-op 2P/3P cùng bạn bè) để giữ trọn niềm vui phối hợp thật sự.
  - **Camera Raid chống loạn:** Camera trên mỗi máy chỉ bám theo khung hình **(Local Player + Boss)** thay vì cố gom cả 3 người chơi rải khắp map `50m`; nếu đang là Khán giả hoặc đang Gục Ngã thì bám theo **(Trung điểm đồng đội còn sống + Boss)**.

### ② Màn Hình Chọn Skin, Vũ Khí, Chiêu Thức Cập Nhật Real-Time Cho Cả 3 Màn Hình
- **Đánh giá:** Tính năng tạo cảm giác Co-op rõ rệt, rủi ro bug thấp nếu tách thành tệp độc lập `FightHUD.BossRaid.cs` với 3 preview camera (`_p1PreviewCam`, `_p2PreviewCam`, `_p3PreviewCam`) và gói tin riêng `RaidLobbyStateMsg` (tách hoàn toàn khỏi `MatchStateMsg` của PvP).

### ③ Quy Tắc Mở Khóa Trang Bị
- **Đã chốt:** Mở khóa toàn bộ **9 Vũ khí** (4 Mặc định + 5 vũ khí Elite) và **11 Chiêu thức** (6 Mặc định + 5 chiêu Elite); **khóa cứng 2 vũ khí & 4 chiêu độc quyền Boss Cuối** ở cả Host lẫn Client.
- Cập nhật `StoryProgressManager.GetAvailableWeapons(false, isCoopBoss: true)` và `GetAvailableSkills(false, isCoopBoss: true)` dùng chung danh sách `GetPlayablePvPWeapons()` / `GetPlayablePvPSkills()`.

### ④ Tăng Kích Thước Boss & Độ Lớn Chiêu Thức Theo Số Người Chơi
- **Phân tích rủi ro:** Phóng to đồng loạt 35+ chiêu thức/VFX dễ gây lại chuỗi lỗi lệch hình ảnh vs hitbox; phóng to thân Boss quá mức (`> 2.2x`) gây vướng bệ nhảy và che mất tầm nhìn người chơi.
- **Phương án đã chốt:**
  - **Kích thước Boss khi đi đơn (1P Solo) phải giữ nguyên 100% tương đồng với bản gốc bên Chế độ Cốt truyện** (tuyệt đối không thu nhỏ).
  - Tăng nhẹ có trần an toàn khi đi đông người: **2P = `+10%`** (trần `<= 1.92x`), **3P = `+18%`** (trần `<= 2.02x`).
  - **Giữ nguyên hitbox chuẩn đã qua 3 vòng QA của các chiêu thức**, thay bằng tăng sức ép thực chất: tăng **sát thương Boss** (`+12%` / `+22%`), **giảm hồi chiêu Boss** (`-15%` / `-25%`), tăng giới hạn trúng đòn AoE nhiều mục tiêu (`maxDirectHits: 3 → 5`), và bổ sung **Kháng Choáng (Anti-Stun-Lock)** khi có ≥ 2 người chơi để đội không thể đấm đứng im Boss.

### ⑤ Thêm Phase / Thanh Máu Nhiều Tầng & Hồi Sinh Đồng Đội
- **Phương án đã chốt:**
  - Dùng **Hệ thống Thanh Máu Nhiều Tầng (`HP Bars Stack`: `×1 / ×2 / ×3`)** thay vì viết thêm kịch bản phase riêng cho từng Elite:
    - **Elite 1–5:** 1P = `×1` thanh; 2P = `×2` thanh (hồi 100% HP 1 lần); 3P = `×3` thanh (hồi 100% HP 2 lần).
    - **Boss Cuối (2 Phase):** 1P = P1 `×1` + P2 `×1`; 2P = P1 `×1` + P2 **`×2`**; 3P = P1 **`×2`** + P2 **`×2`**.
    - Mỗi lần vỡ 1 tầng máu (trừ tầng cuối Phase): Boss phóng **Sóng Chấn Động Enrage** đẩy nhẹ không gây sát thương, gầm vang + flash, nạp đầy thanh máu kế tiếp, tăng `+8%` nhịp đánh, và hồi `+100 HP` cho cả đội.
  - **Gục Ngã & Cứu Đồng Đội (Downed & Revive — chỉ bật khi ≥ 2P):** Người chơi về 0 HP chuyển sang trạng thái **Gục Ngã** kèm vòng sáng vàng; đồng đội đứng trong vòng **3.0s** sẽ cứu dậy với **45% HP** (quỹ **3 lượt cứu chung/trận**). Cả đội chỉ thua khi tất cả cùng gục hoặc hết giờ.

### ⑥ Tăng Thời Gian Trận Đấu & Đấu Trường Rộng `50m`
- **Thời gian:** Tăng theo số người chơi (`150s → 300s` cho Elite; `240s → 420s` cho Boss Cuối).
- **Đấu trường rộng `50m`:**
  - **Boss Cuối Raid:** Dùng trực tiếp **`ChaosThrone` (`50m`)** đã chuẩn hóa.
  - **5 Elite Raid:** Xây mẫu **`ArenaType.RaidArena` (`50m`)** độc lập với 5 bảng màu theo 5 Elite + 4 bệ nhảy đối xứng (`x = -16, -7, +7, +16`), tuân thủ tuyệt đối **Invariant #1** (Collider tách khỏi Visual) & `FloorTopY`.

---

# PHẦN II: THỐNG KÊ ĐỘ PHỨC TẠP, TÍNH KHẢ THI & RỦI RO BUG

| STT | Hạng mục tính năng | Độ phức tạp | Tính khả thi | Nguy cơ sinh bug liên tục | Điểm nghẽn kỹ thuật & Cách kiểm soát |
| :-: | :--- | :---: | :---: | :---: | :--- |
| **1** | **Multi-Fighter 1–3P + 1 Boss** (`Aggro`, Friendly Fire OFF, Multi-Target Hit) | **RẤT CAO** | Cao | **CAO** | 156 chỗ dùng `opponent` → Kiểm soát bằng Aggro Target + 1 helper `GetActiveHostileTargets()` ở ~18 điểm gây dame. |
| **2** | **Đồng bộ Mạng 4P (LAN & Steam) + `BossRaidNetworkBridge` (VFX/Entity)** | **RẤT CAO** | Khả thi | **RẤT CAO** | Host-Authoritative tính 100% sát thương; Client chỉ nhận `RaidFighterSyncMsg`, `RaidBossStateMsg`, `RaidVfxEventMsg` và render visual proxy (chống desync). |
| **3** | **Lobby Boss Raid Real-Time 3 Màn Hình + Khán Giả** | **TRUNG BÌNH** | Rất cao | **THẤP** | Tách tệp `FightHUD.BossRaid.cs` + `_p3PreviewCam` + `RaidLobbyStateMsg` riêng, không sửa PvP Lobby. |
| **4** | **Thanh Máu Nhiều Tầng (`×1/×2/×3`) + Enrage + Gục Ngã / Cứu Đồng Đội** | **TRUNG BÌNH** | Rất cao | **THẤP – TB** | Xử lý tập trung trong `BossMechanicController` & `BossRaidManager`, không tạo coroutine chuyển cảnh mới cho Elite. |
| **5** | **Đấu Trường Rộng `50m` (`RaidArena` + `ChaosThrone`)** | **TRUNG BÌNH** | Rất cao | **THẤP** | Tách riêng hoàn toàn khỏi 5 map PvP `34m`; áp dụng ngay bộ kiểm tra bất biến Collider (`localScale = 1`) & `FloorTopY`. |
| **6** | **Scale Boss (1P = gốc Story, 2P `+10%`, 3P `+18%`) + Kháng Choáng + Timer** | **THẤP** | 100% | **RẤT THẤP** | Không phóng to hitbox chiêu thức cố định, giữ nguyên toàn bộ công thức `SetWorldSize` đã kiểm thử sạch. |
| **7** | **Mở Full 9 Vũ Khí & 11 Skill (Khóa Boss Cuối)** | **RẤT THẤP** | 100% | **RẤT THẤP** | Dùng chung bộ lọc `GetPlayablePvPWeapons()` / `GetPlayablePvPSkills()` & sanitize 2 đầu Server/Client. |
| **8** | **Camera Co-op (`Local Player + Boss`)** | **THẤP** | 100% | **THẤP** | Tránh zoom bé nhân vật khi 3 người tản rộng trên map `50m`. |

---

# PHẦN III: THÔNG SỐ CÂN BẰNG CHÍNH THỨC & KIẾN TRÚC TỆP

## 1. Bảng Thông Số Scaling Chi Tiết (1P / 2P / 3P)

| Thông số | 1 Người (Solo) | 2 Người (Co-op) | 3 Người (Co-op) |
| :--- | :---: | :---: | :---: |
| **Tỷ lệ kích thước Boss so với Story gốc** | **`1.00x`** *(nguyên bản Story)* | **`1.10x`** *(cap tối đa `1.92x`)* | **`1.18x`** *(cap tối đa `2.02x`)* |
| **Số thanh máu — Elite 1–5** | `×1` | `×2` | `×3` |
| **Số thanh máu — Boss Cuối** | P1 `×1` + P2 `×1` | P1 `×1` + P2 **`×2`** | P1 **`×2`** + P2 **`×2`** |
| **Sát thương Boss** | `1.00x` | `1.12x` | `1.22x` |
| **Hệ số Hồi chiêu Boss** | `1.00x` | `0.85x` | `0.75x` |
| **Giới hạn trúng AoE nhiều mục tiêu** | `3` | `5` | `5` |
| **Miễn nhiễm HitStun sau khi bị choáng** | `0s` | `3.0s` | `3.8s` |
| **Thời gian — Elite 1–5** | `150s` | `240s` | `300s` |
| **Thời gian — Boss Cuối** | `240s` | `330s` | `420s` |
| **Gục Ngã & Cứu Đồng Đội (`3.0s`, hồi `45% HP`)** | Tắt | Bật (`3` lượt chung) | Bật (`3` lượt chung) |

### Quy Chiếu Kích Thước Gốc 6 Raid Boss (Tại 1P Solo = 100% Bản Story)
1. **Elite 1 — Đại Sư Huynh (Màn 4):** Scale `1.05x`, `1300 HP/thanh`, Map `RaidArena 50m (Bích Thủy)`.
2. **Elite 2 — Thủ Lĩnh Huyết Nguyệt (Màn 8):** Scale `1.08x`, `1500 HP/thanh`, Map `RaidArena 50m (Huyết Đền)`.
3. **Elite 3 — Tổng Quản Lò Rèn (Màn 12):** Scale `1.20x`, `1700 HP/thanh`, Map `RaidArena 50m (Lò Rèn)`.
4. **Elite 4 — Thống Lĩnh Cận Vệ Cyber (Màn 16):** Scale `1.12x`, `1850 HP/thanh`, Map `RaidArena 50m (Cyber)`.
5. **Elite 5 — Hộ Vệ Tinh Tú (Màn 20):** Scale `1.15x`, `1950 HP/thanh`, Map `RaidArena 50m (Tinh Không)`.
6. **Boss Cuối — Vị Vua Hắc Hóa (Màn 21):** Phase 1 Scale `1.45x` (`1850 HP/thanh`) → Phase 2 Scale `1.75x` (`2350 HP/thanh`), Map `ChaosThrone 50m`.

## 2. Cấu Trúc Tệp Mới Dự Kiến
- `Assets/Scripts/Raid/BossRaidTypes.cs`
- `Assets/Scripts/Raid/BossRaidManager.cs`
- `Assets/Scripts/Arena/ArenaBuilder.BossRaid.cs`
- `Assets/Scripts/Network/RaidNetworkMessages.cs`
- `Assets/Scripts/Network/ShadowNetworkManager.BossRaid.cs`
- `Assets/Scripts/UI/FightHUD.BossRaid.cs`

---

# PHẦN IV: KẾ HOẠCH TRIỂN KHAI CHI TIẾT (4 CỘT MỐC — 8 BƯỚC)

## CỘT MỐC 1: Nền Tảng Lõi Boss Raid & Đấu Trường 50m (Solo & Kiến Trúc Multi-Fighter)

### Bước 1 — Dữ Liệu Raid, Mở Khóa Trang Bị & Đấu Trường `RaidArena` 50m
- [x] `CombatEnums.cs`: Thêm `GameMenuMode.BossRaidSetup`, `ArenaType.RaidArena` (đánh dấu `IsStoryOnlyArena == true`), `PlayerId.Player3`, `PlayerId.BossRaidTarget`.
- [x] `StoryProgressManager.cs`: Cập nhật `GetAvailableWeapons(false, isCoopBoss: true)` & `GetAvailableSkills(false, isCoopBoss: true)` trả về full 9 vũ khí & 11 chiêu, khóa trang bị Boss Cuối.
- [x] `Assets/Scripts/Raid/BossRaidTypes.cs`: Tạo danh sách 6 Raid Boss, `RaidBossScaling` tính chính xác scale (`1P = 1.00x`, `2P = 1.10x`, `3P = 1.18x` với trần an toàn), số thanh máu, dame, CD, thời gian.
- [x] `Assets/Scripts/Arena/ArenaBuilder.BossRaid.cs`: Xây dựng `BuildRaidArena(int eliteChapterIndex)` rộng **`50m`** với 5 bảng màu (Ch1–Ch5) và 4 bệ nhảy đối xứng (`x = -16, -7, +7, +16`), áp dụng tuyệt đối **Invariant #1** (Collider tách khỏi Visual) & `FloorTopY`.

### Bước 2 — Hệ Thống Multi-Fighter (1–3P + 1 Boss), Aggro, Multi-Bar HP, Revive & Camera
- [x] `Assets/Scripts/Raid/BossRaidManager.cs`: Quản lý 1–3 nhân vật người chơi + 1 Boss, khóa va chạm chéo (`IgnoreCollision`), **Friendly Fire = OFF**, hệ thống **Aggro Động** (đổi mục tiêu mỗi `2.8s` + vòng dấu hiệu `🎯`), điều kiện thắng/thua & dọn rác `CleanupRaid()`.
- [x] `FighterController.cs` & `FighterController.StoryBosses.cs`: Thêm helper `GetActiveHostileTargets()`, cập nhật ~18 điểm đánh Melee/AoE/Projectile hỗ trợ trúng nhiều người chơi; thêm trạng thái **Gục Ngã (`isDowned`, `reviveProgress`)** + vòng cứu hộ `3.0s` (hồi `45% HP`, quỹ 3 lượt cứu chung cho trận ≥ 2P); cho phép mọi người chơi sống nhặt `StoryHealOrb`.
- [x] `BossMechanicController.cs`: Bổ sung `raidHpBarsRemaining / raidHpBarsMax`, **Enrage Burst** khi vỡ từng tầng máu (+100 HP cả đội, +8% tốc độ đánh Boss), và **Kháng Choáng (`raidStunImmunityUntil`)** chống stun-lock.
- [x] `ArenaBuilder.cs` (`CameraFollow2D`): Bổ sung chế độ Camera Boss Raid bám theo **(Local Alive Player + Boss)** (hoặc trung điểm đội + Boss cho Khán giả / người đang Gục Ngã).

> **Chốt kiểm chứng Cột Mốc 1:** `dotnet build` 0 Warning/0 Error + Quét Invariant #1 cho `ArenaBuilder.BossRaid.cs` + Test Solo 1P cả 6 Boss xác nhận kích thước bằng 100% Story gốc, không sinh Bot đồng đội.

---

## CỘT MỐC 2: Mạng Mirror 4 Người (LAN & Steam) & Lobby Chọn Đồ Real-Time 3 Màn Hình

### Bước 3 — Mở Rộng Phòng 4 Người (3 Slot Chiến Đấu + Khán Giả)
- [x] `Assets/Scripts/Network/RaidNetworkMessages.cs`: Định nghĩa `RaidJoinRoleMsg`, `RaidSlotConfigMsg`, `RaidLobbyStateMsg`, `RaidInputMsg`, `RaidMatchControlMsg`.
- [x] `Assets/Scripts/Network/ShadowNetworkManager.BossRaid.cs`: Quản lý 3 slot chiến đấu (`raidSlotConnIds[3]`) + danh sách Khán giả (`_raidSpectatorConnIds`) đồng nhất trên cả **LAN/KCP** và **Steam/FizzySteamworks**; hỗ trợ đổi vai trò Đánh chính ↔ Khán giả trong Lobby; tự động sanitize loadout cấm Boss Cuối; xử lý ngắt kết nối an toàn trong Lobby và giữa trận.

### Bước 4 — Entry Point Menu Chính & Lobby Boss Raid 3 Người Real-Time
- [x] `FightHUD.cs`: Thêm thẻ chế độ thứ 3 trên Menu Chính **`⚔️ BOSS RAID (1–3P CO-OP)`** (bố cục 3 thẻ cân đối) + thêm `_p3PreviewCam` / `_p3PreviewRT`.
- [x] `Assets/Scripts/UI/FightHUD.BossRaid.cs`: Xây dựng Lobby Boss Raid đầy đủ:
  - Thanh kết nối: **Solo 1P** | **Steam 4P (Tạo/Tìm/Mời/ID)** | **LAN 4P (Tạo/Vào/IP)**.
  - Bảng chọn **6 Raid Boss** (Host chọn, Client cập nhật tức thì kèm thông số dự kiến theo số người hiện có).
  - **3 Thẻ Nhân Vật Real-Time (`Slot 1 / Slot 2 / Slot 3`)**: Live Preview 3 nhân vật song song, đổi Skin/Màu/Vũ khí/Chiêu 1/Chiêu 2/Ready đồng bộ tức thì lên mọi màn hình trong phòng; Khán giả xem đầy đủ 3 thẻ & danh sách phòng.

> **Chốt kiểm chứng Cột Mốc 2:** `dotnet build` 0 Warning/0 Error + Xác minh cân bằng IMGUI + Kiểm tra PvP 1v1 & Story Mode không bị ảnh hưởng.

---

## CỘT MỐC 3: Đồng Bộ Trận Đấu, VFX & Thực Thể Boss Cho Mọi Client (Zero Desync)

### Bước 5 — Đồng Bộ Trạng Thái Chiến Đấu (`RaidFighterSyncMsg` & `RaidBossStateMsg`)
- [x] `ShadowNetworkController.cs` & `ShadowNetworkManager.BossRaid.cs`:
  - Client gửi `RaidInputMsg` theo slot `1/2/3` lên Host.
  - Host phát `RaidFighterSyncMsg` (~30Hz) đồng bộ vị trí, vận tốc, HP/Mana/Stamina, state, scale, Skin/Vũ khí, trạng thái `isDowned`/`reviveProgress` của tối đa 4 nhân vật.
  - Host phát `RaidBossStateMsg` (~15Hz) đồng bộ Phase, `barsRemaining/barsMax`, thanh Giáp Ảo, Vết Nứt Không Gian, mục tiêu Aggro, đồng hồ, lượt cứu còn lại, `chaosGravityOverride` và kích hoạt `TriggerChaosThroneMorph()` đồng loạt trên mọi Client.

### Bước 6 — Đồng Bộ Chiêu Thức, Thực Thể Boss & Âm Thanh (`RaidVfxEventMsg` & Visual Proxies)
- [x] Xây cầu nối `BossRaidNetworkBridge`: Host phát `RaidVfxEventMsg` cho toàn bộ Telegraph (Zone/Circle/Flight), đòn đặc biệt của 5 Elite & Boss Cuối (`Long Uy`, `Hư Không Đoạn Giới`, `Hỗn Mang Nhật Thực`, `Bích Thủy Cuồng Phong`, `Cổ Nham Liệt Địa`, `Cận Vệ Quang Tử`, mảnh vỡ, hố nứt, số sát thương) và `SoundType` tương ứng.
- [x] Đồng bộ thực thể tồn tại trên sân (`RaidWorldEntitySyncMsg` ~10Hz): hiển thị chính xác **4 Cột Đá Cổ** (kèm HP), **Song Thể Tinh Tú** (kèm HP), **Vũng Dung Nham**, **Tường Laser Cyber**, **Kiếm Trời**, **Ngọc Sinh Khí**, và **Cổng Lỗ Sâu** dưới dạng visual proxy trên Client (Host vẫn là nguồn duy nhất tính va chạm/sát thương).

> **Chốt kiểm chứng Cột Mốc 3:** `dotnet build` 0 Warning/0 Error + Kiểm tra mọi sự kiện VFX & thực thể Boss đều có tuyến đồng bộ Host → Client và được dọn sạch khi kết thúc/thoát trận.

---

## CỘT MỐC 4: HUD Trong Trận Raid, Bảng Tổng Kết & Kiểm Thử Chốt Hạ

### Bước 7 — HUD Boss Raid, Giao Diện Khán Giả & Bảng Thành Tích Đội
- [x] `FightHUD.BossRaid.cs`:
  - **Đỉnh giữa:** Thanh Máu Boss nhiều tầng màu xếp lớp (`×3` / `×2` / `×1`), tên Boss (tự đổi sang *Chúa Tể Hỗn Mang* Phase 2), thanh Giáp Ảo / Vết Nứt Không Gian, đồng hồ đếm ngược.
  - **Góc trên trái:** Thẻ đồng đội (1–3 người) hiển thị HP/Mana/Stamina, biểu tượng `🎯` mục tiêu Aggro, tiến độ cứu hộ `✚` khi Gục Ngã, và bộ đếm `❤️ Lượt cứu còn lại`.
  - **Chế độ Khán giả:** Ẩn Action Dock, hiện banner theo dõi + danh sách phím chuyển góc nhìn (nếu cần).
  - **Màn hình Kết Quả Raid:** Thời gian hạ Boss + Bảng thành tích từng người chơi (**Tổng sát thương**, **Combo cao nhất**, **Số lần Parry**, **Số lần Cứu đồng đội**) + nút **Chơi lại / Về Lobby Raid / Menu Chính**.

### Bước 8 — Kiểm Thử Thuật Toán Tầng 1 & Ma Trận Kiểm Thử Tầng 2
- [x] Chạy bộ kiểm thử tự động (`dotnet build` 0 Warning/0 Error, kiểm tra bất biến Collider/VFX/IMGUI/Cleanup/Sanitize).
- [x] Xác minh hồi quy toàn bộ **PvP 1v1 (Offline/Online)**, **Story Mode 21 Màn + Cutscene Mở Đầu**, và **Training Mode** hoạt động nguyên vẹn 100%.
- [x] Nghiệm thu các ca test thực tế Boss Raid: Solo 1P (đúng scale gốc Story, không Bot), 2P/3P LAN & Steam + Khán giả (real-time Lobby, Aggro, Multi-Bar Enrage, Revive, Client thấy đủ Telegraph/Laser/Cột Đá/Mảnh vỡ).
