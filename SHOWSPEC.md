# SHOWSPEC — Khung Bài Thuyết Trình Cuối Cùng: `2BallsImpact` (*Shadow Fight: Duel of Spheres*)

> **Mục tiêu tài liệu:** Làm khung chuẩn cho bài thuyết trình tổng kết toàn bộ tính năng, kiến trúc kỹ thuật và kịch bản demo trực tiếp của dự án **2BallsImpact** (*Shadow Fight: Duel of Spheres*).

---

## 1. Cấu Trúc Slide Đề Xuất (10–12 Phút)

| Slide | Chủ đề | Nội dung trọng tâm | Thời lượng |
| :--- | :--- | :--- | :--- |
| **1** | **Giới thiệu & Concept** | Tên game, thể loại (2D PvP / Co-op Action Fighting), cảm hứng *Shadow Fight* kết hợp đấu thủ hình cầu (*Shadow Spheres*). | 1 phút |
| **2** | **Công nghệ & Kiến trúc** | Unity 6 (`6000.5.9f1`), C#, URP 2D, Mirror Networking + FizzySteamworks, Procedural Sprites & Audio (tạo hình & âm thanh bằng code). | 1.5 phút |
| **3** | **Hệ thống Chiến đấu Cốt lõi** | 4 nhóm vũ khí, 6 tuyệt kỹ tự chọn, Dash 8 hướng (*i-frames*), Block & Perfect Parry (`0.18s`). | 1.5 phút |
| **4** | **Chế độ Chơi Offline** | Đấu tự do (Bot AI 3 cấp độ, PvP 2 người chung máy, Luyện tập), **Story Mode 21 màn (5 Chương)**, **Boss Raid Solo (1P)**. | 1.5 phút |
| **5** | **Chế độ Chơi Online & Co-op** | PvP 1v1 (LAN/IP & Steam), **Co-op Boss Raid 4P** (1–3 người đánh chính + Khán giả, Dynamic Aggro, Camera thông minh). | 1.5 phút |
| **6** | **Đấu trường & Tùy biến** | Cyber City Arena (`34m`), Raid Arena (`50m`), Chaos Throne (`50m`), 5 bộ Skin đa tầng + 8 màu Neon chống trùng. | 1 phút |
| **7** | **Demo Trực Tiếp (Live Demo)** | Trình diễn thực tế trong game (dùng `Demo Mod [F2]` để show nhanh Combat, Boss Phase 2, Co-op/PvP). | 2.5 phút |

---

## 2. Nội Dung Chi Tiết Từng Phần

### Phần 1: Tổng Quan Dự Án
- **Tên dự án:** `2BallsImpact` — *Shadow Fight: Duel of Spheres*.
- **Thể loại:** Đối kháng 2D (1v1 PvP, Story Mode, Co-op Boss Raid).
- **Điểm nhấn sáng tạo:**
  - Nhân vật hình cầu tối giản nhưng giàu biểu cảm chiến đấu (*Shadow Spheres*).
  - Toàn bộ sprite nhân vật, vũ khí, hiệu ứng và âm thanh được sinh **Procedural bằng C#** (`ProceduralSprites.cs`), đảm bảo nhẹ, đồng bộ và linh hoạt.
  - Kiến trúc tách lớp rõ ràng giữa **Offline**, **Online PvP 1v1**, **Story Mode** và **Co-op Boss Raid**.

---

### Phần 2: Công Nghệ & Kiến Trúc Kỹ Thuật
- **Engine & Render:** Unity `6000.5.9f1` (Unity 6) + Universal Render Pipeline (URP `17.6.0`).
- **Ngôn ngữ:** C# (toàn bộ logic gameplay, AI, UI, VFX, Audio, Networking trong `Assets/Scripts/`).
- **Input System:** `Unity Input System 1.20.0` kết hợp lớp trung gian `InputHelper.cs` hỗ trợ đa nền tảng/bàn phím.
- **Networking (Multiplayer):**
  - **Mirror Networking (`96.0.1`)** với `KcpTransport` (LAN/IP) và `FizzySteamworks` (Steam).
  - Mô hình **Server-Authoritative / Host-Authoritative**, hỗ trợ cả **Host-Client** và **Dedicated Server** (trọng tài).
  - Lớp đồng bộ riêng cho Boss Raid (`BossRaidNetworkBridge`, `RaidNetworkMessages.cs`) để đồng bộ 100% chiêu thức Boss, Telegraph, Laser, Cột Đá Cổ, Song Thể cho mọi Client và Khán giả.

---

### Phần 3: Hệ Thống Chiến Đấu Chuyên Sâu (Core Combat)
1. **4 Nhóm Vũ Khí Độc Bản:**
   - **Cận Thân (Unarmed / Quyền Giáp):** Tốc độ áp sát nhanh, combo 3 đòn, tích Mana nhanh, đòn nặng *Thăng Long Quyền*.
   - **Cận Chiến (Katana):** Cân bằng, tầm đánh trung bình, đòn nặng *Nhất Trảm Phân Thân (Iaijutsu Dash Slash)*.
   - **Cán Dài (Spear / Thương):** Tầm với xa, kiểm soát khoảng cách tốt, đòn nặng xoay thương đẩy lùi.
   - **Tầm Xa (Ranged / Cung & Phi Tiêu):** Bắn Kunai liên tục, đòn nặng nhảy lùi bắn mũi tên xuyên giáp gây nổ.
2. **6 Tuyệt Kỹ Tự Chọn** *(chọn 2 chiêu trước trận)*:
   - *Shadow Step*, *Dark Surge*, *Cyclone Spin*, *Meteor Slam*, *Shadow Counter*, *Execution Laser*.
3. **Cơ Chế Phòng Thủ & Di Chuyển:**
   - **Dash 8 hướng:** Có khung hình bất tử (*i-frames*) và vệt tàn ảnh.
   - **Block & Perfect Parry:** Giữ đỡ giảm 75% sát thương; nhấn đỡ đúng thời điểm (`0.18s`) để triệt tiêu 100% sát thương, làm choáng đối thủ và hồi Mana.

---

### Phần 4: Hệ Thống Chế Độ Chơi (Menu 2 Trụ Cân Đối)

#### A. Hub `CHƠI OFFLINE` (3 Tab)
1. **Đấu Tự Do / Bot / Luyện Tập:**
   - **Bot AI:** 3 cấp độ (Dễ, Vừa, Khó).
   - **PvP Offline:** 2 người chơi trên cùng một bàn phím (có bộ phím phụ cho Laptop không Numpad).
   - **Luyện Tập:** Thử nghiệm combo, vũ khí và tuyệt kỹ.
2. **Story Mode (Cốt Truyện — 21 Màn, 5 Chương):**
   - Cốt truyện xuyên suốt hành trình minh oan của đệ tử Thái Cổ Môn đi tìm *Ảnh Tâm Ngọc* và sự thật về vệt tà khí đỏ sẫm.
   - 5 Elite Boss & Boss Cuối (có chuyển **Phase 1 → Phase 2**) với các cơ chế đặc biệt (Cột Đá Cổ, Song Thể, Kiếm Trời, Vũng Dung Nham, Tường Laser).
   - Hệ thống hội thoại tuần tự và cắt cảnh dẫn truyện.
3. **Boss Raid Solo (1P):**
   - Trải nghiệm săn Boss độc lập trên đấu trường rộng, có nút chuyển nhanh sang Co-op Online.

#### B. Hub `CHƠI ONLINE` (2 Tab)
1. **Đấu PvP 1v1 (Steam / LAN):**
   - Hỗ trợ **Host-Client** (2 máy) và **Dedicated Server** (1 máy trọng tài + 2 máy đấu).
   - Thể thức Best-of-3.
2. **Co-op Boss Raid 4P (Steam / LAN):**
   - Phòng tối đa **4 người**: **1–3 người đánh chính** + người còn lại làm **Khán giả** (không dùng Bot đồng đội).
   - **Dynamic Aggro Target:** Boss tự động chuyển mục tiêu linh hoạt giữa các người chơi.
   - **Camera Raid thông minh:** Bám theo `(Local Player + Boss)` để không bị loạn khung hình trên map `50m`; khi Gục Ngã hoặc là Khán giả sẽ bám theo `(Trung điểm đồng đội còn sống + Boss)`.
   - Màn hình chọn Skin, Vũ khí, Chiêu thức cập nhật real-time cho cả 3 người chơi.

---

### Phần 5: Đấu Trường, Tùy Biến & Tiện Ích Hỗ Trợ
- **Đấu Trường:**
  - *Cyber City Arena* (`34m`): 6 sàn nhảy 1 chiều phân tầng, 2 ống phóng phản trọng lực, Lõi Năng Lượng Trung Tâm.
  - *Raid Arena* (`50m`) & *Chaos Throne* (`50m`): Thiết kế riêng cho Boss Raid và Boss Cuối.
- **Tùy Biến Nhân Vật:** 5 bộ Skin đa tầng + 8 màu Neon (kèm thuật toán chống trùng màu giữa các người chơi).
- **Tiện Ích Trong Trận:**
  - `F1`: Mở **Sổ Tay Võ Học** ngay trong trận (không tạm dừng game).
  - `Tab`: Bảng chọn Vũ khí & Chiêu thức.
  - `Esc` / `P`: Pause; `R`: Quick Restart.
- **Hệ Thống Demo Mod (`[F2]`):**
  - Tách biệt hoàn toàn trong `Assets/Scripts/DemoMod/`, khóa cứng 100% trong Online PvP 1v1 và không ghi đè Save thật.
  - Hỗ trợ thuyết trình: Mở khóa nhanh 21 màn, God Mode (bất tử để ngắm hiệu ứng Boss), One-Shot thông minh (`[F3]`), ép chuyển Phase 2 (`[F4]`), chỉnh tốc độ game (`0.5x / 1x / 1.5x`).

---

## 3. Kịch Bản Demo Trực Tiếp (Live Demo Script)

1. **Mở đầu (Menu Chính 2 Trụ):** Giới thiệu nhanh giao diện `CHƠI ONLINE` / `CHƠI OFFLINE` và bảng chọn Vũ khí, Chiêu thức, Skin + Màu Neon.
2. **Demo Combat Cơ Bản (Đấu Tự Do / Luyện Tập):**
   - Biểu diễn 1–2 vũ khí tiêu biểu (ví dụ: *Katana* với *Nhất Trảm Phân Thân* và *Cận Thân* với *Thăng Long Quyền*).
   - Thực hiện **Dash 8 hướng** và **Perfect Parry** để thấy hiệu ứng làm choáng + hồi Mana.
3. **Demo Story Mode / Boss Raid (Dùng Demo Mod `[F2]`):**
   - Bật `[F2]` mở khóa nhanh màn Boss Cuối / Elite.
   - Bật **God Mode** để người xem thấy rõ chiêu thức Boss, VFX và cơ chế **Phase 1 → Phase 2** (`[F4]`).
   - Bật **One-Shot (`[F3]`)** kết liễu Boss để trình diễn nhanh đoạn hội thoại/cốt truyện hậu trận.
4. **Demo Online / Co-op (Nếu có 2 máy/LAN):**
   - Tạo phòng Host, máy 2 join bằng IP/Steam, cho thấy đồng bộ vị trí, sát thương và màn hình chờ real-time.

---

## DECISION — Các Quyết Định Thiết Kế & Tính Năng Đã Thêm (`SHOW.html`)

1. **Đóng gói 1 file HTML độc lập (`SHOW.html`):** Không phụ thuộc thư viện ngoài (zero-dependency), mở trực tiếp trên mọi trình duyệt khi thuyết trình offline.
2. **Bảng màu & Phong cách đồng bộ 100% với game (`ArenaBuilder.BossRaid.cs`):**
   - Nền tối Cyber City (`#030512` → `#0d1229`) kết hợp lưới cyber grid mờ.
   - Màu nhấn theo phe và hệ thống trong game: **Cyan Neon (`#00e6ff`)** cho P1, **Crimson (`#ff5761`)** cho P2/Boss, **Molten Amber (`#ffad38`)** cho Boss/Elite, **Astral Violet (`#9d5cff`)** và **Magenta (`#eb38ad`)** cho hiệu ứng/đấu trường.
3. **Trình bày trực quan, ít chữ (Visual-first):**
   - Thay thế đoạn văn dài bằng thẻ chỉ số (`4`, `6`, `21`, `4P`), sơ đồ luồng kiến trúc (`Unity 6 -> Core -> Mirror`), thanh tỉ lệ `Perfect Parry 0.18s vs Block -75% DMG`, sơ đồ đấu trường `Cyber City 34m` (SVG) và mô hình mạng Co-op 4P + Khán giả.
4. **Tính năng điều khiển trình chiếu tích hợp:**
   - Hỗ trợ phím mũi tên / `Space` / `1–7` để chuyển nhanh từng slide.
   - **Chế độ Grid Overview (`G`):** Xem toàn bộ 7 slide dạng lưới để nhảy nhanh tới phần cần trả lời Q&A.
   - **Chế độ Toàn màn hình (`F`):** Tối ưu hiển thị 16:9 trên máy chiếu kèm thanh tiến độ ở cạnh dưới.
