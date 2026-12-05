# ⚔️ 2BallsImpact — Shadow Fight: Duel of Spheres

Dự án game đối kháng 2D PvP **1vs1** phong cách *Shadow Fight* với hai đấu thủ hình tròn (**Shadow Spheres**), sở hữu hệ thống vật lý mượt mà, 4 nhóm vũ khí độc bản, 6 tuyệt kỹ tùy chọn, cơ chế lướt đa hướng (Dash) và đỡ/phản đòn (Block & Perfect Parry), hỗ trợ đấu với **Bot AI**, **2 người trên cùng một máy** và **Multiplayer qua mạng LAN / IP**.

---

## 🛠️ Ngôn ngữ & Công cụ sử dụng

### 1. Ngôn ngữ lập trình
- **C# (.NET / Unity C#)**: Toàn bộ logic gameplay, vật lý chiến đấu, trí tuệ nhân tạo (AI), giao diện (HUD), sinh ảnh 2D (Procedural Sprites), tổng hợp âm thanh (Procedural Audio) và đồng bộ mạng đều được viết bằng C# trong thư mục `Assets/Scripts/`.

### 2. Game Engine & Thư viện / Packages
- **Unity Engine `6000.5.9f1` (Unity 6)**: Nền tảng phát triển game chính.
- **Universal Render Pipeline (URP) `17.6.0`**: Pipeline đồ họa 2D hiện đại (`com.unity.render-pipelines.universal`).
- **Unity Input System `1.20.0`**: Hệ thống nhận tín hiệu điều khiển bàn phím thế hệ mới (`com.unity.inputsystem`), kết hợp lớp trung gian `InputHelper.cs` hỗ trợ tương thích cả Input cũ và mới.
- **Mirror Networking `96.0.1` (KCP Transport)**: Framework mã nguồn mở tích hợp sẵn trong `Assets/Mirror/` để chơi đối kháng qua mạng LAN/IP theo mô hình *Server Authority* (hỗ trợ cả **Host-Client** và **Dedicated Server**).
- **Newtonsoft Json (`3.2.2`), Unity 2D Packages** (`2d.animation`, `2d.sprite`, `2d.tilemap`, `2d.aseprite`, `ugui`, `timeline`, v.v.): Xem chi tiết trong `Packages/manifest.json`.

### 3. Công cụ phát triển & Quản lý mã nguồn
- **Unity Hub**: Quản lý phiên bản Unity Editor và mở dự án.
- **IDE lập trình C#**: Visual Studio (`com.unity.ide.visualstudio`), JetBrains Rider (`com.unity.ide.rider`), hoặc Visual Studio Code.
- **Git & GitHub**: Quản lý phiên bản và cộng tác nhóm.

---

## 🌟 Tính năng nổi bật

- **4 Nhóm Vũ Khí Độc Bản**:
  - **Cận Thân (Unarmed / Quyền Giáp)**: Tốc độ áp sát nhanh, combo 3 đòn, tích Mana nhanh, đòn nặng *Thăng Long Quyền*.
  - **Cận Chiến (Katana)**: Cân bằng, tầm đánh trung bình, đòn nặng *Nhất Trảm Phân Thân (Iaijutsu Dash Slash)*.
  - **Cán Dài (Spear / Thương)**: Tầm với xa, kiểm soát khoảng cách tốt, đòn nặng xoay thương đẩy lùi.
  - **Tầm Xa (Ranged / Cung & Phi Tiêu)**: Bắn Kunai liên tục, đòn nặng nhảy lùi bắn mũi tên xuyên giáp gây nổ.
- **6 Chiêu Thức Tự Chọn** (chọn 2 chiêu trước trận): *Shadow Step*, *Dark Surge*, *Cyclone Spin*, *Meteor Slam*, *Shadow Counter*, *Execution Laser*.
- **5 Bộ Skin Đa Tầng & 8 Màu Neon**: Tạo hình hoàn toàn bằng code (`ProceduralSprites.cs`) kèm thuật toán chống trùng màu.
- **Cơ Chế Chiến Đấu Chuyên Sâu**:
  - **Dash 8 hướng** có khung hình bất tử (*i-frames*) và vệt tàn ảnh.
  - **Block & Perfect Parry**: Giữ đỡ giảm 75% sát thương; nhấn đúng thời điểm (0.18s) để triệt tiêu 100% sát thương, làm choáng đối thủ và hồi Mana.
  - **Đấu trường Cyber City Arena**: Rộng 34m với 6 sàn nhảy 1 chiều phân tầng, 2 ống phóng phản trọng lực và Lõi Năng Lượng Trung Tâm.
- **3 Chế Độ Chơi**: Đấu với **Bot AI** (3 cấp độ: Dễ, Vừa, Khó), **PvP Offline** (2 người chung bàn phím) và **Online LAN/IP** (Mirror).

---

## 📥 Hướng dẫn cài đặt & chạy dự án

### Yêu cầu hệ thống
- **Hệ điều hành**: Windows 10/11 (hoặc macOS / Linux hỗ trợ Unity 6).
- **Unity Hub** và **Unity Editor phiên bản `6000.5.9f1`** (khuyến nghị cài đúng phiên bản trong `ProjectSettings/ProjectVersion.txt` để tránh lỗi tương thích).
- **Git** để clone mã nguồn.

### Các bước cài đặt

1. **Clone repository về máy:**
   ```bash
   git clone https://github.com/IamSus-memer/2BallsImpact.git
   cd 2BallsImpact
   ```

2. **Cài đặt đúng phiên bản Unity Editor:**
   - Mở **Unity Hub** -> tab **Installs** -> **Install Editor**.
   - Chọn hoặc tìm phiên bản **`6000.5.9f1`** (Unity 6) và cài đặt kèm module build mục tiêu (Windows/Linux Build Support nếu cần xuất file `.exe`).

3. **Mở dự án trong Unity:**
   - Tại **Unity Hub**, chọn **Projects** -> **Add** -> **Add project from disk**.
   - Trỏ tới thư mục `2BallsImpact` vừa clone.
   - Nhấn mở dự án (lần đầu mở Unity sẽ mất vài phút để import `Library/` và biên dịch các package).

4. **Chạy game trong Unity Editor:**
   - Trong cửa sổ **Project**, mở scene chính: `Assets/Scenes/SampleScene.unity`.
   - *(Tùy chọn - nếu scene chưa có GameManager)*: Trên thanh menu của Unity, chọn **`Shadow Fight -> 1-Click Scene Setup (Thiết lập Đấu Trường)`**.
   - Nhấn nút **Play (▶️)** trên thanh công cụ để bắt đầu.

5. **Bắt đầu trận đấu:**
   - Ở màn hình chờ, chọn **Chế độ chơi** (PvP / Bot AI / Online), **Vũ khí**, **2 Chiêu thức**, **Skin** và **Màu sắc**.
   - Nhấn **`⚔️ SẴN SÀNG - VÀO TRẬN ĐẤU (FIGHT!) ⚔️`** để vào trận (thể thức Best-of-3).

---

## 🎮 Bảng điều khiển nhanh

### 🔵 Player 1 (Cyan)
| Hành động | Phím |
| :--- | :--- |
| **Di chuyển / Nhảy / Ngồi** | `W` `A` `S` `D` |
| **Dash Đa Hướng** | `Left Shift` + Hướng (hoặc `Space`) |
| **Đánh Thường (Combo)** | `J` |
| **Đòn Nặng (Heavy)** | `K` |
| **Tuyệt Chiêu 1 / 2** | `U` / `I` |
| **Đỡ / Phản Đòn (Parry)** | `L` |

### 🔴 Player 2 (Crimson) *(khi chơi 2 người)*
| Hành động | Phím Chính | Phím Phụ (Laptop / Không Numpad) |
| :--- | :--- | :--- |
| **Di chuyển / Nhảy / Ngồi** | `Các phím Mũi Tên` | `Các phím Mũi Tên` |
| **Dash Đa Hướng** | `Right Shift` / `Numpad 0` | `Right Shift` |
| **Đánh Thường** | `Numpad 1` | `B` |
| **Đòn Nặng** | `Numpad 2` | `N` |
| **Tuyệt Chiêu 1 / 2** | `Numpad 4` / `Numpad 5` | `H` / `Y` |
| **Đỡ / Phản Đòn** | `Numpad 3` | `M` |

### ⚙️ Phím chức năng chung
- **`Esc`** hoặc **`P`**: Tạm dừng trận đấu (Pause).
- **`F1`**: Mở / Đóng **Sổ Tay Võ Học** ngay trong trận (game không tạm dừng).
- **`Tab`**: Mở / Đóng bảng chọn Vũ khí & Chiêu thức.
- **`R`**: Chơi lại ván mới nhanh (Quick Restart).

---

## 🌐 Chơi Online Multiplayer (LAN / IP)

1. **Chế độ Host - Client (2 máy):**
   - **Máy 1 (Host)**: Nhấn **`👑 HOST (P1)`** để tạo phòng và điều khiển Player 1.
   - **Máy 2 (Client)**: Nhập IP của máy Host và nhấn **`🔗 VÀO PHÒNG`** để điều khiển Player 2.
2. **Chế độ Dedicated Server (1 máy làm Server trọng tài, 2 máy khác đấu):**
   - **Máy Server**: Nhấn **`🖥️ SERVER RIÊNG`**.
   - **2 Máy người chơi**: Nhập IP máy Server và nhấn **`🔗 VÀO PHÒNG`** (máy vào trước nhận P1, máy vào sau nhận P2).

---

## 📁 Cấu trúc mã nguồn chính (`Assets/Scripts/`)

```text
Assets/Scripts/
├── Core/       # CombatEnums.cs, GameManager.cs, InputHelper.cs
├── Fighters/   # FighterController.cs (di chuyển, combat, dash, parry, skin)
├── Weapons/    # WeaponDef.cs, WeaponVisualRenderer.cs
├── Skills/     # SkillDef.cs
├── Combat/     # CombatProjectile.cs
├── Arena/      # ArenaBuilder.cs (dựng đấu trường Cyber City & Camera)
├── VFX/        # ProceduralSprites.cs, ShadowVFXManager.cs, CustomGameIcons.cs
├── Audio/      # ProceduralAudio.cs (tổng hợp 13 hiệu ứng âm thanh)
├── UI/         # FightHUD.cs (HUD, bảng chọn đồ, Sổ tay F1, menu Pause)
├── AI/         # FighterAI.cs (Bot 3 cấp độ)
├── Network/    # ShadowNetworkManager.cs, ShadowNetworkController.cs, ShadowNetworkMessages.cs
└── Editor/     # SceneSetupHelper.cs
```

---

## 📚 Tài liệu bổ sung trong repo
- [GIAI_THICH_CODE_VA_THUAT_TOAN.md](GIAI_THICH_CODE_VA_THUAT_TOAN.md): Tài liệu giải thích chi tiết 17 file mã nguồn và các thuật toán cốt lõi trong game.
- [Assets/README_SHADOWFIGHT.md](Assets/README_SHADOWFIGHT.md): Mô tả chi tiết tính năng chiến đấu và hệ thống chiêu thức.

---

## 📦 Quy chuẩn Build Demo (.exe) cho nhóm & AI Assistant

Khi cần build nhanh bản demo chạy trực tiếp trên Windows (không cần mở Unity Editor), thực hiện theo đúng quy chuẩn sau:

1. **Build Unity Windows 64-bit Player vào thư mục `Build/`** (cùng cấp với `README.md`), sử dụng đúng phiên bản Unity trong `ProjectSettings/ProjectVersion.txt` (`6000.5.9f1`):
   - Toàn bộ file phụ thuộc của Unity (`2BallsImpact.exe`, `2BallsImpact_Data/`, `UnityPlayer.dll`, `MonoBleedingEdge/`, `D3D12/`, `dstorage*.dll`, `UnityCrashHandler64.exe`, ...) được đặt gọn trong `Build/`.
   - Đảm bảo `Build/` đã nằm trong `.gitignore` để không đẩy các file build nặng lên GitHub.
2. **Đặt 1 file `2BallsImpact.exe` (launcher) ở thư mục gốc** (chung thư mục cha với `README.md`) để chạy trực tiếp `Build\2BallsImpact.exe` (với `WorkingDirectory` là `Build/`).

> **Prompt mẫu cho thành viên nhóm khi nhờ AI build lại:**  
> *"Dựa vào cách cài đặt trong README, hãy build game thành 1 file `.exe` (chung thư mục cha với README). Các file dùng để build game thì đặt vào 1 folder `Build` (chung thư mục cha với README). Nhớ đảm bảo folder `Build` đã có trong `.gitignore`."*

---

📢 LƯU Ý KHI TEST BẢN GAME V2 (VỀ MỘT SỐ TRANH 2D ĐANG BỔ SUNG)

Mọi người kéo code mới về có thể test đầy đủ toàn bộ gameplay (PvP 1v1, Cốt truyện 21 màn, Boss Raid Solo/Co-op 4P, Mod Demo [F2], AI Boss mới, Cinematic chuyển Phase, Hộp thoại tuần tự, URP 2D Bloom, hiệu ứng chiêu thức mới & các Map mới).

1. Tình trạng ảnh hiện đang thiếu (do giới hạn quota tạo ảnh tạm thời, sẽ bổ sung ở đợt commit ảnh kế tiếp):
- Cutscene Mở Đầu & Kết Thúc (Assets/Resources/Art/Cutscenes/):
  • Đã có: cutscene_prologue_2 (Đêm Trăng Máu).
  • Chưa có (4 tranh): cutscene_prologue_1, cutscene_prologue_3, cutscene_prologue_4, cutscene_ending.
- Chân dung Hộp Thoại Tuần Tự (Assets/Resources/Art/Portraits/):
  • Đã có: portrait_hero (Nhân Vật Chính), portrait_elite1 (Đại Sư Huynh - Chương 1).
  • Chưa có (6 tranh): portrait_elite2, portrait_elite3, portrait_elite4, portrait_elite5, portrait_boss_p1, portrait_boss_p2.
- Tranh Skin Boss riêng & Tranh nền Map toàn cảnh 16:9 (tùy chọn nâng cấp thêm):
  • Assets/Resources/Art/Bosses/ (7 Boss/Elite) & Assets/Resources/Art/Arenas/ (7 nền Map).

2. Ảnh hưởng tới trải nghiệm hiện tại:
- KHÔNG gây lỗi, KHÔNG bị khung trắng/đen và KHÔNG ảnh hưởng đến chiến đấu, hitbox hay hiệu ứng skill (toàn bộ 7 Boss & 12 biến thể Map mới hiện đã có VFX 512x512 HDR, sàn/bệ chạm khắc, hạt môi trường và URP Bloom đầy đủ).
- Chỉ có 2 chỗ tạm thời chưa đồng bộ mỹ thuật hoàn toàn:
  • Cutscene Mở Đầu: Cảnh 2 là tranh minh họa mới, còn Cảnh 1/3/4 tạm hiện nền cũ.
  • Hộp Thoại từ Chương 2 → Chương 6: Khung chân dung phía Boss tạm hiện chữ "BOSS" trên nền hào quang thay vì mặt nhân vật.

3. Cách giải quyết & lưu ý khi nhóm sửa code:
- Hệ thống nạp ảnh đã được tách độc lập hoàn toàn khỏi code C# (Assets/Resources/Art/ + ArtAssetLoader.cs + ArtTexturePostprocessor.cs).
- Mọi người cứ thoải mái test, ghi góp ý vào FEEDBACK_NHOM_CAN_SUA.md và nhờ AI sửa code theo đúng file HUONG_DAN_AI_DEBUG_VA_CHINH_SUA.md (lưu ý KHÔNG xóa 2 file ArtAssetLoader.cs và ArtTexturePostprocessor.cs).
- Sau khi mọi người push code chỉnh sửa, mình chỉ cần pull về rồi thả nốt các file ảnh còn thiếu vào đúng thư mục Assets/Resources/Art/ — Unity sẽ tự nhận và hiển thị ngay trong game, 0% xung đột code (merge conflict)!
