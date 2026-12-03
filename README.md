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

## 🤖 Hướng dẫn Prompt thiết kế Boss Elite (Story Mode) cho Cộng tác viên

Khi cần dùng AI để thiết kế bộ khung **Boss chính (Elite)** cho các chương tiếp theo trong `COT_TRUYEN_STORY_MODE.md`, cộng tác viên cần đảm bảo các nguyên tắc sau:
1. **Khác hoàn toàn** 4 vũ khí mặc định (`WeaponDef.cs`) và 6 skill mặc định (`SkillDef.cs`).
2. **Chỉ thiết kế 1 Skill duy nhất** cho mỗi Boss/bộ trang bị mở khóa (khớp với cơ chế 1 nút skill `SkillData` của game lõi; nếu là combo nhiều nhịp thì gom vào 1 skill tự động nối chuỗi).
3. **Đầy đủ thông số Dev**: Trả về đủ các trường của `WeaponData` (`attackRange`, `attackSpeed`, `comboHits`, `comboDamage[]`, `heavyDamage`, `heavyCooldown`, `manaGainOnHit`, `normalStaminaCost`, `heavyStaminaCost`), `SkillData` (`manaCost`, `cooldown`, `damage`, `castTime`), và thông số cơ chế riêng (thời gian duy trì, cooldown, dấu hiệu báo trước, điểm yếu khắc chế).

> **Prompt mẫu cho cộng tác viên (copy & điền vào chỗ `[...]`):**  
> *"Trong file `COT_TRUYEN_STORY_MODE.md` có cốt truyện của game, hãy suy nghĩ và thiết kế bộ khung (khác hoàn toàn các skill và weapon đã làm trong `Assets/Scripts/Weapons/WeaponDef.cs` và `Assets/Scripts/Skills/SkillDef.cs`) cho Chương `[Số Chương]` Boss chính (Elite) gồm:*
> *- Đồ họa: `[ví dụ: tông đỏ sẫm ma mị / kim loại neon lạnh lẽo / ...]`*
> *- Skill đặc biệt (gom thành 1 skill duy nhất theo cơ chế game lõi): `[ví dụ: lấy ý tưởng từ ..., biến tấu lại cho hợp lý với core gameplay]`*
> *- Vũ khí riêng: `[Tên vũ khí & hệ nguyên tố/công nghệ]`*
> *- Cơ chế riêng của Boss: `[ví dụ: tạo kết giới rút máu / triệu hồi tháp pháo / phân thân / ..., kèm cooldown hợp lý]`*
> *Ghi các suy nghĩ và trả về đầy đủ thông số cần thiết (`WeaponData`, `SkillData`, thông số AI/Physics) để đội dev có thể dev dễ dàng và chính xác vào cuối file `COT_TRUYEN_STORY_MODE.md`."*


