# TÀI LIỆU GIẢI THÍCH CẤU TRÚC CODE VÀ THUẬT TOÁN DỰ ÁN GAME 2D
## Dự án: **2BallsImpact (Shadow Fight: Duel of Spheres)**
**Mục đích tài liệu:** Tài liệu chú thích độc lập (tách rời hoàn toàn khỏi mã nguồn C#) giúp các thành viên trong nhóm nắm vững cấu trúc chương trình, vai trò của từng hàm và cách giải thích mọi thuật toán trong game bằng kiến thức lập trình cơ bản (**Mảng 1 chiều, Hàm, Vòng lặp `for`/`while`, Cấu trúc điều kiện `if`/`else`/`switch`, Struct & Enum**) phục vụ buổi Seminar giữa kỳ môn **Nhập môn Công nghệ Thông tin**.

---

## PHẦN 1: TỔNG QUAN KIẾN TRÚC THƯ MỤC & 17 FILE MÃ NGUỒN

Toàn bộ mã nguồn của game nằm trong thư mục `Assets/Scripts/` và được chia thành **10 phân hệ độc lập** theo nguyên tắc chia để trị (Modular Programming):

| STT | Phân hệ | Tên file C# | Vai trò chính trong chương trình |
| :-- | :--- | :--- | :--- |
| 1 | **Core** | `CombatEnums.cs` | Định nghĩa các danh sách hằng số (`enum`: Vũ khí, Kỹ năng, Trạng thái, Màu sắc, Skin) và bảng 8 màu Neon + thuật toán chống trùng màu. |
| 2 | **Core** | `InputHelper.cs` | Lớp trung gian đọc tín hiệu bàn phím (hỗ trợ cả hệ thống Input mới và cũ của Unity). |
| 3 | **Core** | `GameManager.cs` | Bộ điều phối trung tâm: tự động khởi tạo Sân đấu, Camera, 2 Đấu thủ, HUD, đếm giờ hiệp đấu và xử lý thắng/thua Best-of-3 (BO3). |
| 4 | **Fighters** | `FighterController.cs` | Điều khiển toàn bộ hành vi của nhân vật: di chuyển, nhảy đôi, lướt 8 hướng (Dash), đánh combo, đỡ đòn (Parry), tung 6 chiêu thức và hiển thị 5 bộ Skin đa tầng. |
| 5 | **Weapons** | `WeaponDef.cs` | Lưu thông số 4 hệ vũ khí (`Unarmed`, `Katana`, `Spear`, `Ranged`): tầm đánh thực tế chuẩn khớp độ dài model (Katana 3.2m, Thương 4.8m), mảng sát thương combo được cân bằng lại. |
| 6 | **Weapons** | `WeaponVisualRenderer.cs` | Dựng mô hình 2D chi tiết cho 4 loại vũ khí (Găng tay móng vuốt, Kiếm Katana + vỏ kiếm, Thương rồng + tua rua đỏ, Cung tên + Phi tiêu xoay) và hoạt ảnh vung vũ khí. |
| 7 | **Skills** | `SkillDef.cs` | Lưu thông số của 6 chiêu thức (`ShadowStep`, `DarkSurge`, `CycloneSpin`, `MeteorSlam`, `ShadowCounter`, `ExecutionLaser`): sát thương, Mana tiêu hao, thời gian hồi chiêu. |
| 8 | **Combat** | `CombatProjectile.cs` | Xử lý đường bay, tự xoay tròn, để lại vệt tàn ảnh và kiểm tra va chạm của các loại đạn/phi tiêu/cầu năng lượng. |
| 9 | **Arena** | `ArenaBuilder.cs` | Tự động xây dựng Đấu trường Thành Phố Công Nghệ Cao (Cyber City Arena) hình chữ nhật rộng 34m, 6 sàn nhảy 1 chiều phân tầng chiến thuật chống rối mắt, 2 Ống phóng phản trọng lực (Anti-Grav Plasma Vent), 1 Lõi Năng Lượng Trung Tâm (Cyber Data Core) và Camera tự động zoom. |
| 10 | **VFX** | `ProceduralSprites.cs` | Thuật toán tạo hình ảnh 2D bằng mảng điểm ảnh (`Color[]`) cho nhân vật, Nón kiếm khách Ronin, Mặt nạ quỷ Oni, Bát Quái Đồ, Cánh Mecha Cyber, Vương miện Tinh Tú, lưỡi kiếm Katana, mũi thương, phi tiêu, hoa anh đào. |
| 11 | **VFX** | `ShadowVFXManager.cs` | Quản lý các hiệu ứng chiến đấu: vệt chém lưỡi liềm, tia lửa va chạm, sóng xung kích, đất đá văng, pháo Laser 3 lớp, số sát thương bay lên và khựng khung hình (Hit-Stop). |
| 12 | **Audio** | `ProceduralAudio.cs` | Thuật toán tổng hợp 13 hiệu ứng âm thanh (tiếng chém, tiếng đấm, tiếng đỡ đòn, tiếng sấm, tiếng cồng K.O.) bằng hàm lượng giác trên mảng `float[]`. |
| 13 | **UI** | `FightHUD.cs` | Vẽ toàn bộ giao diện: Menu chọn đồ chia lưới 2 dòng chống tràn, Thanh kỹ năng thu gọn kiểu Liên Minh Huyền Thoại (`50x50px`), Sổ Tay Võ Học `[F1]` mở trực tiếp trong trận không dừng game, Thanh máu kép, Huy hiệu thắng hiệp (`● ○`) và Menu Tạm dừng. |
| 14 | **AI** | `FighterAI.cs` | Trí tuệ nhân tạo điều khiển Bot (3 mức Dễ, Vừa, Khó): biết phản đòn `ShadowCounter`, nhảy né `ExecutionLaser`, giữ khoảng cách và nhảy lên Linh Tuyền hồi Mana. |
| 15 | **Network** | `ShadowNetworkMessages.cs` | Định nghĩa 5 cấu trúc gói tin (`struct`) truyền qua mạng LAN/Online. |
| 16 | **Network** | `ShadowNetworkManager.cs` | Quản lý kết nối mạng Mirror (Host vừa làm máy chủ vừa điều khiển P1, Client điều khiển P2, Dedicated Server), đồng bộ trạng thái trận đấu theo mô hình Server Authority. |
| 17 | **Network** | `ShadowNetworkController.cs` | Thu thập phím bấm của Client gửi lên Server mỗi khung hình và phát sóng vị trí/máu/mana từ Server xuống các máy với tần số 30 lần/giây (30Hz). |

---

## PHẦN 2: GIẢI THÍCH CÁC THUẬT TOÁN CỐT LÕI BẰNG KIẾN THỨC LẬP TRÌNH CƠ BẢN

Khi giảng viên hỏi *"Nhóm mới học Nhập môn CNTT (mảng, hàm, vòng lặp) thì giải thích các thuật toán trong game như thế nào?"*, các bạn hãy trình bày 10 thuật toán dưới đây:

---

### Thuật toán 1: Tạo hình ảnh 2D & 5 Bộ Skin Đa Tầng bằng Mảng 1 chiều (`Color[]`) trong `ProceduralSprites.cs`
* **Kiến thức cơ bản sử dụng:** Mảng 1 chiều (`Color[]`), 2 vòng lặp `for` lồng nhau, công thức khoảng cách hình học và hàm lượng giác.
* **Nguyên lý:**
  * Một bức ảnh số thực chất là một lưới các điểm ảnh (pixel) có chiều rộng `W` và chiều cao `H`.
  * Trong C#/Unity, toàn bộ bức ảnh được lưu trong **một mảng 1 chiều** `Color[] colors = new Color[W * H]`.
  * Để truy cập điểm ảnh tại dòng `y`, cột `x`, ta dùng công thức ánh xạ mảng 2 chiều sang mảng 1 chiều:
    $$\text{Chỉ số mảng (index)} = y \times W + x$$
* **Ví dụ các hình học tạo nên Vũ khí & 5 Bộ Skin trong game:**
  1. **Hình tròn (`GetCircle`) & Vành khăn (`GetRing`)**: Tính khoảng cách $d = \sqrt{(x - c_x)^2 + (y - c_y)^2}$ từ điểm $(x, y)$ đến tâm để tô màu trong bán kính $R$.
  2. **Nón Lá Kiếm Khách (`GetRoninHat` - Skin Cổ Điển)**: Dùng hàm lũy thừa tính độ thu hẹp của nón từ vành nón dưới đáy (`ty = 0`) lên chóp nón (`ty = 1`), kết hợp phép chia nguyên `((x / 6 + y / 4) % 2 == 0)` để tạo họa tiết nan tre đan chéo như nón thật.
  3. **Mặt Nạ Răng Nanh Quỷ (`GetDemonMask` - Skin Quỷ Oni)**: Dùng hàm bậc hai `jawBottom = ax * ax * 0.28f` tạo đường cong hàm dưới và 2 hàm tam giác nhọn đối xứng tại `fangCenter1 = 0.34f`, `fangCenter2 = 0.68f` để vẽ 2 cặp răng nanh trắng sắc nhọn.
  4. **Đồ Hình Bát Quái (`GetBaguaRing` - Skin Thái Cực)**: Đổi tọa độ `(dx, dy)` sang góc $\theta = \text{atan2}(dy, dx)$, chia vòng tròn thành 8 cung bằng nhau (`angle * 8f`) và vẽ 3 vạch quẻ liền/đứt trên từng cung.
  5. **Cánh Cơ Khí (`GetMechaWing` - Skin Cyber)** & **Vương Miện Tinh Tú (`GetCrown` - Skin Tinh Tú)**: Dùng phương trình đường thẳng giới hạn biên trên/biên dưới và hàm sóng $\left|\sin(5\pi x)\right|$ để tạo 5 đỉnh nhọn của vương miện.

---

### Thuật toán 2: Chia Lưới Giao Diện 2 Dòng (2D Grid Mapping) chống tràn màn hình trong `FightHUD.cs`
* **Kiến thức cơ bản sử dụng:** 2 vòng lặp `for` lồng nhau (`row` và `col`), công thức tính chỉ số mảng `i = row * numCols + col`.
* **Nguyên lý:**
  * Nếu đặt cả 8 nút chọn màu hoặc 6 nút chọn chiêu thức trên 1 dòng ngang duy nhất, tổng chiều rộng các nút sẽ vượt quá khung chứa và bị cắt mất chữ.
  * Giải pháp là dùng **2 vòng lặp `for` lồng nhau** để biến mảng 1 chiều gồm 8 phần tử thành bảng 2 dòng x 4 cột:
    ```csharp
    float colBtnW = (contentWidth - 18f) / 4f;
    for (int row = 0; row < 2; row++)
    {
        GUILayout.BeginHorizontal();
        for (int col = 0; col < 4; col++)
        {
            int i = row * 4 + col; // Ánh xạ dòng row, cột col về chỉ số mảng i (0..7)
            ...
        }
        GUILayout.EndHorizontal();
    }
    ```
  * Nhờ chia chiều rộng khả dụng `contentWidth` cho số cột (`4` cột đối với màu sắc, `3` cột đối với kỹ năng), mọi nút bấm đều tự động co giãn vừa khít khung hình ở mọi độ phân giải màn hình.

---

### Thuật toán 3: Thanh Kỹ Năng Thu Gọn kiểu Liên Minh Huyền Thoại (LoL HUD) & Tính Thời Gian Hồi Chiêu (`FightHUD.cs`)
* **Kiến thức cơ bản sử dụng:** Tỷ lệ phần trăm `[0.0 -> 1.0]`, phép nhân tuyến tính.
* **Nguyên lý:**
  * Để không che khuất tầm nhìn chiến đấu, 6 hành động của mỗi người chơi (`Đánh [J]`, `Mạnh [K]`, `Chiêu 1 [U]`, `Chiêu 2 [I]`, `Lướt [Shift]`, `Đỡ [L]`) được gom vào một thanh công cụ nhỏ gọn ở sát góc dưới màn hình (`6 ô vuông x 50px`).
  * Tiến độ hồi chiêu `progress` được tính trong đoạn `[0, 1]`:
    $$\text{progress} = \text{Clamp01}\left(\frac{\text{Time.time} - \text{lastCastTime}}{\text{cooldown}}\right)$$
  * Khi `progress < 1` (chiêu đang hồi):
    1. **Lớp màn đen phủ dọc (Cooldown Wipe):** Chiều cao lớp phủ đen giảm dần từ trên xuống dưới theo công thức:
       $$h_{\text{overlay}} = \text{slotHeight} \times (1 - \text{progress})$$
    2. **Số giây đếm ngược trực tiếp trên ô chiêu:**
       $$\text{remainingSec} = (1 - \text{progress}) \times \text{cooldown}$$
       Hiển thị định dạng `remainingSec:F1` (ví dụ `2.4s`, `1.1s`, `0.3s`) giống hệt giao diện Liên Minh Huyền Thoại.

---

### Thuật toán 4: Sổ Tay Võ Học Thời Gian Thực (Non-Pausing Guidebook Modal trong `FightHUD.cs`)
* **Kiến thức cơ bản sử dụng:** Biến cờ trạng thái `bool showGuidebook`, chỉ số tab `int _guidebookTab`, tách biệt luồng hiển thị UI và luồng vật lý game.
* **Nguyên lý:**
  * Khi người chơi bấm nút `📖 SỔ TAY [F1]` hoặc nhấn phím `F1`, biến `showGuidebook` đảo giá trị (`showGuidebook = !showGuidebook`).
  * Khác với Menu Tạm Dừng (`PauseGame()` gán `Time.timeScale = 0f`), khi mở Sổ Tay trong trận đấu (`matchState == MatchState.Fighting`), **biến `Time.timeScale` vẫn giữ nguyên bằng `1.0f`**.
  * Nhờ vậy, nhân vật và đối thủ vẫn hoạt động theo thời gian thực phía sau cửa sổ Sổ tay: ai quên chiêu hoặc muốn tra cứu sát thương ngay trong trận vẫn mở xem được, nhưng phải chấp nhận rủi ro chiến thuật là đối phương có thể lao vào tấn công trong lúc mình đang đọc.

---

### Thuật toán 5: Tổng hợp Âm thanh bằng Mảng số thực (`float[]`) trong `ProceduralAudio.cs`
* **Kiến thức cơ bản sử dụng:** Mảng 1 chiều `float[]`, vòng lặp `for`, hàm `Mathf.Sin()`.
* **Nguyên lý:**
  * Âm thanh kỹ thuật số là một mảng các dao động biên độ nằm trong đoạn `[-1.0, 1.0]`, phát với tốc độ `44,100` mẫu mỗi giây (`SAMPLE_RATE = 44100`).
  * Tại mỗi phần tử `i` trong vòng lặp `for (int i = 0; i < sampleCount; i++)`, thời gian thực là `t = (float)i / 44100`:
    $$\text{data}[i] = \sin(2\pi \times f \times t) \times \left(1 - \frac{t}{\text{duration}}\right)$$

---

### Thuật toán 6: Chọn màu nhân vật và Chống trùng màu giữa 2 người chơi (`CombatEnums.cs`)
* **Kiến thức cơ bản sử dụng:** Mảng hằng số `ColorPalette[8]`, phép chia lấy dư (`%`), câu lệnh điều kiện `if`.
* **Nguyên lý:**
  * Nếu hai bên có cùng chỉ số màu (`desiredIndex == forbiddenIndex`), hàm `GetNonDuplicateColorIndex` tự động dịch sang màu kế tiếp bằng toán tử chia lấy dư:
    ```csharp
    if (desiredIndex == forbiddenIndex)
    {
        return (desiredIndex + 1) % ColorPalette.Length;
    }
    ```
  * Phép chia lấy dư `% 8` đảm bảo nếu chỉ số đang ở `7` (màu cuối mảng) thì `(7 + 1) % 8 = 0` (quay về màu đầu mảng), không bao giờ gây lỗi tràn mảng.

---

### Thuật toán 7: Đánh thường theo Chuỗi Combo xoay vòng (`FighterController.cs`)
* **Kiến thức cơ bản sử dụng:** Mảng 1 chiều `int[] comboDamage`, biến đếm `_comboIndex`, toán tử chia lấy dư (`%`).
* **Nguyên lý:**
  * Mỗi vũ khí có một mảng sát thương theo từng nhịp đánh, ví dụ kiếm Katana có `comboDamage = { 55, 65, 95 }` (`comboHits = 3`).
  * Sau mỗi nhát chém, chỉ số combo tăng theo vòng tròn:
    ```csharp
    _comboIndex = (_comboIndex + 1) % WeaponData.comboHits;
    ```

---

### Thuật toán 8: Kiểm tra Trúng đòn Cận chiến (`CheckMeleeHit`), Đồng bộ Model Vũ khí & Đỡ đòn Hoàn hảo (`Perfect Parry`)
* **Kiến thức cơ bản sử dụng:** Khoảng cách Euclid giữa 2 điểm, biểu thức logic `&&`, `||`, biến cờ `bool hitChecked` kết hợp tỷ lệ tiến trình hoạt ảnh `progress >= 0.45f`.
* **Nguyên lý:**
  * **Đồng bộ thời điểm trúng đòn với mô hình vũ khí:** Trước đây lệnh `CheckMeleeHit` được gọi sau khi vòng lặp thời gian vung vũ khí kết thúc. Hiện nay, nhóm sử dụng biến cờ `hitChecked` và kiểm tra ngay khi tiến trình hoạt ảnh `progress >= 0.45f` (thời điểm mũi thương phóng ra xa nhất hoặc lưỡi kiếm chém ngang phía trước) để sát thương được ghi nhận ngay lập tức, hoàn toàn trùng khớp với cảm giác mắt nhìn.
  * **Tầm đánh và cân bằng sát thương:**
    * **Kiếm Katana:** Tầm đánh nâng từ `2.4m` lên `3.2m` tương xứng với độ dài lưỡi kiếm; để giữ cân bằng game, sát thương combo được điều chỉnh nhẹ thành `{ 32, 42, 66 }` và đòn nặng thành `95`.
    * **Long Thương:** Tầm đánh nâng từ `3.6m` lên `4.8m` tương xứng với thân thương dài; sát thương combo điều chỉnh thành `{ 42, 58 }` và đòn nặng thành `98`.
    * **Quyền Giáp Cận Thân:** Tầm đánh `1.5m`, sát thương combo `{ 28, 36, 56 }` và tốc độ ra đòn nhanh nhất game (`0.11s`).
  * **Trúng đòn cận chiến:** Khoảng cách `Vector2.Distance(p1, p2) <= range + 0.5f` VÀ đối thủ nằm đúng phía trước mặt (`facingDirection`).
  * **Đỡ đòn hoàn hảo (`Perfect Parry`):** Nếu người chơi bấm đỡ trong vòng `0.18 giây` trước khi đòn đánh chạm tới (`Time.time - _blockStartTime <= 0.18f`), nhân vật miễn nhiễm 100% sát thương, hồi `+22 Mana` và làm choáng kẻ tấn công `0.45 giây`.

---

### Thuật toán 9: Thiết kế Đấu Trường Cyber City Luminous, Kiến Trúc Cao Ốc Sắc Nét & 6 Sàn Nhảy Neon Rực Rỡ (`ArenaBuilder.cs`)
* **Kiến thức cơ bản sử dụng:** Danh sách `List<Collider2D>`, thành phần vật lý `PlatformEffector2D`, hàm sóng hình sin $\sin(\omega t + \phi)$, vòng lặp `for`, kiểm tra vận tốc và khoảng cách.
* **Nguyên lý cải tiến Đấu trường Công nghệ cao Luminous & Nổi bật:**
  * **Kiến trúc Cao Ốc Cyber City sắc nét, rõ ràng:**
    * Trước đây các tòa nhà bị chìm trong nền đen chỉ thấy vài đốm cửa sổ. Nhóm đã bổ sung dải trời chuyển sắc tím dạ quang (`#140a2e` đến `#381459`), dải sương mù chân trời (`CyberHorizonHaze`) và 7 đường quét laser quét chân trời (`HorizonGrid`).
    * **Khung viền Neon cột tháp:** Mỗi tòa cao ốc có 2 cột biên dọc phát sáng neon (`PillarBorderLeft/Right`) định hình rõ rệt hình khối kiến trúc.
    * **Chi tiết tầng thượng & Biển hiệu Hologram:** Tầng áp mái giật cấp (`PenthouseTier`), ăng-ten phát sóng với quầng sáng cảnh báo bán kính lớn (`BeaconHalo`), các biển hiệu quảng cáo Hologram phát quang (`HoloBillboard`) và ống dẫn năng lượng dọc thân tháp (`PowerConduit`).
    * **Đèn pha rọi bầu trời (`SkySearchlight`):** 4 chùm đèn rọi quét qua lại trên nền trời thành phố theo chu kỳ góc $\theta = \theta_0 + A \sin(\omega t)$ tạo không gian đô thị tương lai sống động và sáng sủa.
  * **Hệ thống 6 Sàn nhảy Neon Chiến thuật Nổi bật Tối đa (`PlatformNeonBorder` & `NeonPlatformGlow`):**
    * Để người chơi dễ dàng nhận diện vị trí nhảy lên chiến đấu, mỗi sàn nhảy được cấu tạo đa tầng:
      1. *Lớp hào quang phát quang diện rộng (`PlatformNeonAura`):* Tỏa ánh sáng neon dịu ra xung quanh sàn (Cyan, Hồng Magenta, Vàng Kim, Ngọc Lục Bảo, Tím Neon).
      2. *Khung viền Neon nổi bật (`PlatformNeonBorder`):* Bao bọc lấy khối khung kim loại sẫm màu, giúp phân định rõ bề mặt sàn.
      3. *Đường laser bề mặt trắng sáng (`PlatformTopLaser`):* Vạch laser cực sáng ở mặt trên để người chơi biết chính xác vị trí chân nhân vật sẽ chạm vào khi đáp.
      4. *Cặp động cơ phản trọng lực phun luồng lửa Plasma (`PlasmaJetFlame`):* Đặt dưới gầm sàn với ngọn lửa hình nón tỏa sáng hướng xuống đất.
      5. *Hiệu ứng Neon thở nhịp nhàng (`NeonPlatformGlow`):* Sử dụng hàm sin để điều biến độ sáng và độ trong suốt (Alpha) của dải laser theo thời gian thực:
         $$\text{pulse} = 0.82 + 0.18 \times \sin(\text{Time.time} \times 2.8 + \text{offset})$$
  * **Sàn đấu mặt đất hình chữ nhật rực sáng:**
    * Dải đèn LED dài viền sàn đấu P1 (Xanh Cyan) và P2 (Hồng Magenta) có lớp hào quang kép phía dưới (`Trim_Aura`).
    * Đài đấu danh dự trung tâm màu Vàng Kim có biểu tượng sao kim cương (`CenterDeckStar`).
    * Các rãnh khớp nối công nghệ (`GridSeam`) đều được gắn đèn LED kim cương phát sáng tại các giao điểm.
  * **Cơ chế nhảy xuyên sàn (`One-Way Platform`):** Gắn thành phần `PlatformEffector2D` với `useOneWay = true` và `surfaceArc = 160f`. Khi bấm phím `S` (hướng xuống), hàm `Physics2D.IgnoreCollision` cho phép người chơi rơi xuống tầng dưới mượt mà.
  * **Ống Phóng Phản Trọng Lực & Lõi Cyber Trung Tâm:** Ống phóng phản trọng lực dưới đất có quầng sáng nền và luồng plasma cao 3 mét; Lõi Cyber có 2 vành đai con quay hồi chuyển (`GyroRing`) quay nghịch hướng nhau và tinh thể ma trận tesseract tỏa ánh hào quang rực rỡ nạp `+7.5 Mana/s`.

---

### Thuật toán 10: Phân quyền Host/Client & Đồng bộ Mạng LAN/Online (`ShadowNetworkManager.cs` & `ShadowNetworkController.cs`)
* **Kiến thức cơ bản sử dụng:** Cấu trúc gói tin `struct`, phân nhánh theo `connectionId`, nội suy tuyến tính `Lerp`.
* **Nguyên lý phân quyền Host vừa làm Máy chủ vừa điều khiển Nhân vật 1:**
  * Trong kiến trúc Mirror, khi một máy bấm nút **HOST**, máy đó đồng thời khởi chạy `NetworkServer` và một `LocalClient` nội bộ có `conn.connectionId == 0`.
  * Trong hàm `OnServerConnect(NetworkConnectionToClient conn)`:
    * Nếu `conn.connectionId == 0` (chính là người tạo phòng Host): Hệ thống gán `assignedId = 1` (Player 1) và đặt `player1.controlType = ControlType.Human`. Đồng thời trong `FighterController.Update()`, điều kiện `(!Mirror.NetworkClient.active || Mirror.NetworkServer.active)` cho phép máy Host đọc trực tiếp phím bấm bàn phím của mình để điều khiển Player 1.
    * Nếu `conn.connectionId != 0` (máy khách từ xa kết nối vào): Hệ thống gán `assignedId = 2` (Player 2) và nhận gói tin phím bấm `FighterInputMsg` từ máy khách gửi lên.
  * Máy chủ phát sóng gói tin `FighterSyncMsg` ở tần số `30Hz` (30 lần/giây) và máy khách dùng hàm nội suy tuyến tính `Vector3.Lerp` để làm mượt chuyển động.

---

### Thuật toán 11: Hệ Sinh Thái 5 Bản Đồ Chiến Thuật (`ArenaType`), Bục Nhảy Độc Bản & Cơ Chế Môi Trường Riêng Biệt (`ArenaBuilder.cs`)
* **Kiến thức cơ bản sử dụng:** Kiểu liệt kê `enum ArenaType`, cấu trúc phân nhánh `switch - case`, kỹ thuật quản lý cây đối tượng cha-con (`_arenaRoot`), bộ tích lũy số thực (`float accumulator`) và điều chỉnh hệ số vật lý (`gravityScale`).
* **Nguyên lý Tái tạo Đấu trường Động (`RebuildArena`):**
  * Toàn bộ các vật thể kiến trúc, bầu trời, bục nhảy và hiệu ứng hạt của bản đồ hiện tại đều được gắn làm con (`SetParent`) của một đối tượng gốc duy nhất là `_arenaRoot`.
  * Khi người chơi bấm chọn xem trước bản đồ ở màn hình chờ hoặc khi bắt đầu trận đấu, hàm `RebuildArena(ArenaType type)` chỉ cần gọi `Destroy(_arenaRoot.gameObject)` để xóa sạch bản đồ cũ trong 1 dòng lệnh, xóa danh sách `oneWayPlatforms.Clear()`, sau đó dùng `switch (currentArenaType)` để dựng bản đồ mới tương ứng.
* **Thiết kế Bục nhảy Độc bản & Cơ chế Chiến thuật của 5 Đấu trường:**
  1. **Map 1 — Đô Thị Công Nghệ Cao (`CyberCity`):**
     * *Bục nhảy:* **Đài Đệm Từ Trường Neon (`BuildPlatform`)** gắn 2 động cơ phản trọng lực phun lửa Plasma dưới đáy và dải laser bề mặt phát sáng theo hàm $\sin$.
     * *Cơ chế:* 2 Ống phóng Plasma ở góc sân (`x = ±13.2m`) tăng **+28% Tốc độ chạy & +38% Lực nhảy**; Lõi Cyber trên đỉnh hồi **+7.5 Mana/giây**.
  2. **Map 2 — Cổ Đền Trăng Máu (`AncientTemple`):**
     * *Bối cảnh:* Mặt trăng máu 3D chân thực (`GetRealisticBloodMoon`) có biển trăng tối màu (Lunar Maria) và các hố thiên thạch lồi lõm kèm mây đêm trôi ngang; quần thể kiến trúc **Chính Điện 3 tầng & 2 Lầu Vọng Nguyệt 4 tầng** với mái đao cong vút truyền thống (`GetCurvedTempleRoof`) được làm trầm màu và phủ màn sương đêm (`TempleAtmosphericSeparationVeil`) để tạo chiều sâu tách biệt hoàn toàn với tiền cảnh.
     * *Bục nhảy:* **Đài Gỗ Sơn Mài Đấu Củng (`BuildTempleWoodPlatform`)** xếp theo hình Kim Tự Tháp 3 tầng, có lớp bóng đổ tách nền đậm nét (`PlatformSeparationShadow`), 3 cụm đấu củng gỗ mun đính chốt vàng, mặt sàn gỗ tuyết tùng kèm **viền vàng kim rực sáng (`LuminousGoldWalkwayTrim`)** và treo **đôi đèn lồng giấy đỏ đung đưa kèm ánh nến lập lòe tự nhiên bằng Perlin Noise (`TempleLanternSway`)**.
     * *Cơ chế Huyết Nguyệt Cuồng Nộ:* Đứng trong vùng Đài Tế giữa sân (`|x| <= 5.0m`) giúp nhân vật được cường hóa **+25% Sát thương đòn đánh (`damageMultiplier = 1.25f`)** và **+12% Tốc độ chạy**, nhưng bị sát khí rút **-2 HP/giây** (dùng biến tích lũy `_p1HpAccumulator` để trừ từng điểm máu nguyên và dừng ở mức tối thiểu `1 HP`).
  3. **Map 3 — Thác Nước Huyền Bí (`MysticWaterfall`):**
     * *Bối cảnh:* Bầu trời thung lũng ban mai tươi sáng, 4 luồng nắng mặt trời vàng ấm (`NaturalSunRayShaft`) chiếu xiên góc `-24°` qua tán cây rừng già, vách đá ướt sẫm màu (`WaterfallWetGorgeCliff`) điểm xuyết 4 mỏm đá rêu xanh và **5 cột thác nước lớn dài rộng (`2.2m - 3.0m` rộng x `4.4m - 6.4m` dài) bố trí thưa thoáng cách nhau `3.1m`** cùng 7 đám bọt nước trắng xóa cuộn trào dưới chân thác (`WaterfallStreamRoller`).
     * *Bục nhảy:* **Tảng Đá Cuội Rêu Phong Tự Nhiên (`BuildWaterfallStonePlatform`)** ghép từ các khối đá đa diện bất đối xứng (`GetOrganicRockBoulder`), mặt trên phủ thảm cỏ rêu xanh đón nắng vàng và các nhánh dây leo rủ xuống.
     * *Cơ chế Suối Nguồn Tươi Trẻ:* Đứng dưới làn nước mát của dòng thác trung tâm (`|x| <= 4.8m`) được **Hồi phục +4 HP/giây** và **+5.5 Mana/giây**.
  4. **Map 4 — Hẻm Núi Lửa (`VolcanicCanyon`):**
     * *Bối cảnh:* **Ngọn Núi Lửa trung tâm khổng lồ (`GrandCentralEruptingVolcano`, rộng `29.4m`, cao `10m`) kèm 2 ngọn núi lửa phụ hai bên (`GetVolcanoPeakWithCaldera`)** làm nhân vật chính giữa khung hình, lộ rõ miệng hố **Caldera** trũng sâu sôi sục dung nham và 5 nhánh sông nham thạch uốn lượn rẽ nhánh trên sườn núi; kết hợp hệ thống `VolcanoEruptionAnimator` điều khiển **14 đám khói lửa/tro bụi cuồn cuộn bốc lên từ miệng núi lửa** và **18 mảnh đất đá vụn xoay tròn bay lơ lửng**, cùng **Dấu Ấn Thái Dương Lửa Cổ Xưa (`GetBlazingFlameSigil`)** ở đỉnh trung tâm.
     * *Bục nhảy:* **Tảng Đá Bazan Gồ Ghề & Vỏ Dung Nham Nóng Chảy (`BuildVolcanicBasaltPlatform`)** tạo hình từ đá tảng tự nhiên không đối xứng, phủ lớp vỏ dung nham cam-vàng nóng chảy trên đỉnh, hiệu ứng khói nhiệt bốc dưới đáy và các giọt xỉ nham thạch nhỏ giọt.
     * *Cơ chế Mạch Phun Nhiệt Cận Biên:* Hai miệng núi lửa nhỏ ở 2 biên (`x = ±11.8m`) phun luồng khói lửa tự động **đẩy bổng nhân vật bay vọt lên cao (`ApplyUpdraftLift(13.8f)`)** kèm **+30% Tốc độ chạy & +35% Lực nhảy** để thoát góc và không kích.
  5. **Map 5 — Tinh Vân Vũ Trụ (`CosmicGalaxy`):**
     * *Bối cảnh:* Không gian vũ trụ tối sâu (`#020108`) điểm xuyết các đám mây bụi tinh vân mềm mại (`GetSoftSmokePuff`), **165 ngôi sao đa quang phổ lấp lánh độc lập theo pha sóng hình sin (`CosmicStarfieldTwinkler`)**, **Hành tinh khí khổng lồ kèm vành đai 3D chuẩn phối cảnh ở góc trái (`GetRealisticRingedGasGiant`)** (nửa vành đai sau tự động lùi ra sau lưng hành tinh bị che khuất, nửa vành đai trước vắt ngang mặt trước kèm bóng đổ và khe Cassini) cùng **3 thiên thể hành tinh xa** (Hành tinh đỏ cam, Hành tinh băng xanh ngọc và Mặt trăng bề mặt hố thiên thạch ở chân trời).
     * *Bục nhảy:* **Thiên Thạch Đá Gồ Ghề Găm Pha Lê Tinh Tú (`BuildCosmicMeteorPlatform`)** tạo hình từ các khối thiên thạch bất đối xứng (`GetOrganicRockBoulder`), phủ lớp khoáng thạch phát sáng và các mũi pha lê lơ lửng bên dưới (`CosmicPlatformFloat`).
     * *Cơ chế Trọng Lực Vũ Trụ Thấp (`0.65x` Gravity):* Trọng lực toàn sân giảm xuống còn **65%** (`_rb.gravityScale = 3.6f * 0.65f`), kết hợp **+15% Tốc độ & +18% Lực nhảy**, cho phép nhân vật bay lượn lâu trên không trung để thực hiện các chuỗi **Aerial Combo (Không chiến)** đẹp mắt.

---

### Thuật toán 12: Bỏ Phiếu Bản Đồ Công Bằng 50/50 (`ResolveArenaVote`) & Đồng Bộ Bản Đồ Qua Mạng LAN (`FightHUD.cs` & `ShadowNetworkManager.cs`)
* **Kiến thức cơ bản sử dụng:** Câu lệnh điều kiện `if - else`, hàm sinh số thực ngẫu nhiên phân phối đều `UnityEngine.Random.value`, toán tử 3 ngôi `? :`, và truyền cấu trúc gói tin `MatchStateMsg`.
* **Nguyên lý Thuật toán Bỏ phiếu Bản đồ trước trận đấu (`ResolveArenaVote`):**
  * Ở màn hình chuẩn bị (`MatchState.Selection`), mỗi người chơi có một biến lưu lựa chọn bản đồ riêng: `p1SelectedArena` (của P1) và `p2SelectedArena` (của P2), được hiển thị trên lưới 2 hàng (Hàng 1 gồm 3 nút, Hàng 2 gồm 2 nút).
  * Khi bấm nút **BẮT ĐẦU TRẬN ĐẤU (`StartDuel`)**, hàm `ResolveArenaVote()` được thực thi:
    1. **Trường hợp Đồng thuận (`p1SelectedArena == p2SelectedArena`):** Cả 2 người chơi cùng yêu thích 1 bản đồ $\rightarrow$ Chọn ngay bản đồ đó (`activeMatchArena = p1SelectedArena`, xác suất 100%) và hiển thị thông báo *"🗺️ ĐỒNG THUẬN: [Tên Bản Đồ]"*.
    2. **Trường hợp Bất đồng (`p1SelectedArena != p2SelectedArena`):** Mỗi người chọn 1 bản đồ khác nhau $\rightarrow$ Hệ thống tung đồng xu xác suất công bằng tuyệt đối **50% / 50%** bằng biểu thức:
       ```csharp
       bool p1WonRoll = UnityEngine.Random.value > 0.5f;
       activeMatchArena = p1WonRoll ? p1SelectedArena : p2SelectedArena;
       ```
       Vì `Random.value` trả về số thực ngẫu nhiên phân phối đều trong đoạn $[0.0, 1.0]$, xác suất để lớn hơn $0.5$ là đúng $50\%$. Kết quả người thắng phiếu bầu (`P1 THẮNG` hoặc `P2 THẮNG`) được thông báo rõ ràng ngay trong màn hình đếm ngược `ROUND 1`.
* **Đồng bộ Kết quả Bỏ phiếu qua Mạng LAN (`MatchStateMsg`):**
  * Gói tin `MatchStateMsg` được bổ sung các trường `p1Arena`, `p2Arena`, `activeArena` và `mapVoteSummary`.
  * Máy chủ (Host/Server) là bên duy nhất thực hiện tung đồng xu `ResolveArenaVote()`, sau đó gửi `activeArena` xuống cho Máy khách (Client) qua hàm `SendMatchStateToAll()`. Khi Client nhận gói tin mà thấy `ArenaBuilder.Instance.currentArenaType != activeMatchArena`, Client lập tức gọi `RebuildArena(activeMatchArena)` để đảm bảo cả 2 máy thi đấu trên cùng một bản đồ duy nhất.

---

### Thuật toán 13: Tạo Hình Hữu Cơ Tự Nhiên Bằng Nhiễu Perlin (`Mathf.PerlinNoise`) & Đổ Bóng Khối Cầu 3D (`ProceduralSprites.cs`)
* **Kiến thức cơ bản sử dụng:** Hàm nhiễu liên tục 2 chiều `Mathf.PerlinNoise(x, y)` có sẵn trong Unity, công thức hình học giải tích (khoảng cách Euclid, phương trình parabol bậc 2, tích vô hướng mô phỏng ánh sáng 3D) trên mảng 1 chiều `Color[]`.
* **Tại sao cần dùng `Mathf.PerlinNoise` thay vì hình học cơ bản?**
  * Nếu chỉ dùng hình chữ nhật bo góc (`GetRoundedRect`) và hình tròn đơn sắc (`GetCircle`), các bản đồ thiên nhiên (Đền Cổ, Thác Nước, Núi Lửa, Vũ Trụ) sẽ bị cứng nhắc và giống khuôn mẫu đèn Neon của `CyberCity`.
  * Hàm `Mathf.PerlinNoise(x, y)` trả về giá trị số thực biến thiên mượt mà trong đoạn $[0.0, 1.0]$ (không bị nhảy bậc đột ngột như `Random`), cực kỳ lý tưởng để mô phỏng địa hình tự nhiên: vân mây, hố mặt trăng, tảng đá gồ ghề, sườn núi lửa, khói bụi và dải khí quyển hành tinh.
* **Các hàm Tạo hình Hữu cơ Tiêu biểu trong `ProceduralSprites.cs`:**
  1. **Mặt Trăng Máu & Thiên Thể Khối Cầu 3D (`GetRealisticBloodMoon`):**
     * Với mỗi điểm ảnh $(x, y)$ trong đĩa tròn bán kính $r \le 1$, tính tọa độ chiều sâu $z = \sqrt{1 - r^2}$ trên mặt cầu đơn vị 3D và hiệu ứng tối dần ở rìa khối cầu (**Limb Darkening**: $\text{limb} = (1 - r^2)^{0.38}$).
     * Kết hợp 2 tầng nhiễu Perlin (`n1`, `n2`) để vẽ vùng biển trăng sẫm màu (**Lunar Maria**) và duyệt qua mảng 7 tọa độ hố va chạm để khắc các **miệng hố thiên thạch (Craters)** có vành sáng và lòng hố tối.
  2. **Mái Đao Chùa Cổ Á Đông Uốn Cong (`GetCurvedTempleRoof`):**
     * Sử dụng hàm lũy thừa bậc 2 – bậc 3 theo khoảng cách ngang tính từ tâm $ax = |nx|$:
       $$y_{\text{top}}(x) = 0.76 - 0.50 \cdot ax^{1.35} + 0.24 \cdot ax^{3.2}$$
     * Nhờ số hạng dương $+0.24 \cdot ax^{3.2}$ ở gần biên ($ax \to 1$), hai đầu đao mái ngói tự động **vểnh ngược lên trời** đúng chuẩn kiến trúc đình chùa Á Đông, đồng thời dùng hàm $\sin$ để vẽ các rãnh ngói âm dương.
  3. **Tảng Đá Tự Nhiên Bất Đối Xứng (`GetOrganicRockBoulder`) & Đỉnh Núi Lửa Phun Trào (`GetVolcanoPeakWithCaldera`):**
     * Dùng nhiễu Perlin làm biến dạng đường biên trên/dưới của khối đá để tạo dáng vẻ gồ ghề tự nhiên và chia các mảng sáng/tối đa diện (Rock Facets).
     * Với núi lửa (`GetVolcanoPeakWithCaldera`), đường biên sườn núi thu hẹp dần từ chân lên đỉnh theo hàm mũ $ax^{1.18}$, khoét lõm miệng hố **Caldera** ở chính giữa đỉnh núi và vẽ 3 dòng sông dung nham uốn lượn theo sóng $\sin$ chảy từ miệng hố xuống chân núi.
  4. **Hành Tinh Khí Khổng Lồ 3D Có Mắt Bão (`GetTexturedGasGiant`):**
     * Chiếu điểm ảnh $(nx, ny)$ lên mặt cầu 3D $(nx, ny, nz)$, nhân tích vô hướng với vector nguồn sáng chiếu xiên từ góc trái trên để tạo **vùng tối bán cầu khuyết (Terminator Crescent Shadow)** chân thực.
     * Dọc theo vĩ độ $ny$, kết hợp hàm $\sin$ và nhiễu Perlin để tạo các **dải mây bão khí quyển xoắn nhẹ** và một **Vết Đỏ Lớn / Mắt Bão xoáy (Great Storm Vortex)** hình elip trên bề mặt hành tinh.
  5. **Đám Mây Khói Mềm (`GetSoftSmokePuff`) & Màn Thác Nước Uốn Lượn (`GetWavyWaterfallVeil`):**
     * Kết hợp 5 tâm cầu mờ Gaussian chồng lên nhau cùng nhiễu Perlin để tạo đám mây khói/bọt nước mềm mại không có viền cứng; dùng sóng $\sin$ dịch chuyển tâm dòng chảy theo chiều dọc để tạo màn thác nước mềm mại như dải lụa.

---

## PHẦN 3: BỘ CÂU HỎI PHẢN BIỆN THƯỜNG GẶP TỪ GIẢNG VIÊN & GỢI Ý TRẢ LỜI

1. **Câu hỏi 1: *"Tại sao dự án game của nhóm không cần dùng file ảnh PNG hay file nhạc MP3 bên ngoài mà vào game vẫn có đầy đủ 5 bộ Skin, 4 vũ khí, cổng Torii và âm thanh?"***
   * **Trả lời:** Nhóm áp dụng kỹ thuật **Procedural Generation (Khởi tạo thủ tục bằng thuật toán)**. Toàn bộ hình ảnh được vẽ bằng code thông qua mảng 1 chiều `Color[]` trong file `ProceduralSprites.cs` (sử dụng phương trình đường tròn, hàm bậc 2, phép chia dư và hàm lượng giác). Tương tự, toàn bộ 13 hiệu ứng âm thanh được tổng hợp trực tiếp trên mảng `float[]` bằng sóng hình sin và nhiễu trắng trong `ProceduralAudio.cs`. Cách làm này giúp dự án cực nhẹ và vận dụng trực tiếp kiến thức **Mảng & Hàm** của môn Nhập môn CNTT.

2. **Câu hỏi 2: *"Làm sao nhóm thiết kế được giao diện chọn màu/chiêu thức không bị tràn màn hình và thanh kỹ năng kiểu Liên Minh Huyền Thoại hoạt động như thế nào?"***
   * **Trả lời:** Ở màn hình chọn đồ, nhóm dùng thuật toán ánh xạ mảng 1 chiều sang lưới 2 chiều (`i = row * numCols + col`) bằng 2 vòng lặp `for` lồng nhau để chia 8 màu thành 2 dòng x 4 cột và 6 chiêu thức thành 2 dòng x 3 cột. Khi vào trận, thanh kỹ năng được thu gọn thành 6 ô vuông `50x50px` đặt sát góc dưới màn hình, tính tỷ lệ thời gian hồi chiêu `progress = (Time.time - lastTime) / cooldown` để vẽ màn phủ đen co dần và hiển thị số giây đếm ngược `(1 - progress) * cooldown`.

3. **Câu hỏi 3: *"Khi bấm nút HOST trong chế độ chơi mạng, làm sao chương trình phân biệt được người tạo phòng (Host) và người vào phòng (Client)?"***
   * **Trả lời:** Khi khởi tạo Host, kết nối nội bộ của chính máy chủ luôn có `connectionId == 0`, còn các máy khách kết nối qua mạng LAN có `connectionId > 0`. Trong hàm `OnServerConnect`, nhóm kiểm tra nếu `conn.connectionId == 0` thì gán quyền điều khiển trực tiếp Nhân vật 1 (`assignedId = 1`, `ControlType.Human`) cho máy Host; nếu `conn.connectionId != 0` thì gán quyền điều khiển Nhân vật 2 (`assignedId = 2`) cho máy Client.

4. **Câu hỏi 4: *"Tại sao nhóm lại đổi bản đồ sang hình chữ nhật và sắp xếp các thanh ngang như thế nào để phục vụ chiến đấu mà không bị rối mắt?"***
   * **Trả lời:** Bản đồ hình chữ nhật (`34m x 1.4m`) phù hợp với cơ học di chuyển 2D đối kháng truyền thống. Nhóm đã loại bỏ triệt để các cột và thanh xà gỗ tĩnh không tương tác của cổng Torii cũ. Thay vào đó, nhóm thiết kế 6 sàn nhảy công nghệ cao (`PlatformEffector2D`) phân bố đối xứng qua 4 tầng độ cao rõ rệt: Tầng thấp hai cánh (`-1.6m`), Tầng sàn đấu trung tâm (`0.6m`), Tầng cao đón đà bay (`2.4m`) và Tầng đỉnh Lõi Cyber (`3.6m`). Các sàn có khoảng cách cách biệt hợp lý theo tầm nhảy của nhân vật, có động cơ phản trọng lực dưới đáy và viền đèn laser phát sáng, giúp người chơi lập tức nhận diện được chỗ đáp chân mà không bị rối mắt.

5. **Câu hỏi 5: *"Vũ khí dài như Kiếm và Thương trước đây có tầm đánh ngắn hơn hình ảnh mô hình, nhóm đã xử lý bài toán này và cân bằng sát thương ra sao?"***
   * **Trả lời:** Nhóm đo đạc lại độ dài mô hình khi vung đòn tối đa (Thương vươn dài đến `4.8m`, Katana vươn dài `3.2m`) và cập nhật lại biến `attackRange` trong `WeaponDef.cs`. Đồng thời, nhóm dời thời điểm kích hoạt `CheckMeleeHit` vào đúng lúc hoạt ảnh đạt `45%` thời gian vung thay vì đợi hết chiêu. Để đảm bảo tính cân bằng (không để vũ khí dài quá bá đạo so với quyền giáp cận thân), nhóm đã giảm nhẹ sát thương đòn đánh của Thương (combo giảm còn `{42, 58}`, đòn nặng `98`) và Katana (combo giảm còn `{32, 42, 66}`, đòn nặng `95`), giúp người chơi quyền giáp khi áp sát thành công vẫn có ưu thế dồn sát thương nhanh hơn.

6. **Câu hỏi 6: *"Thuật toán bỏ phiếu chọn bản đồ giữa 2 người chơi hoạt động như thế nào? Nếu chơi qua mạng LAN mà mỗi máy tự random thì có bị lệch bản đồ không?"***
   * **Trả lời:** Nhóm sử dụng cấu trúc `if - else` trong hàm `ResolveArenaVote()`. Nếu `p1SelectedArena == p2SelectedArena` thì chọn luôn bản đồ đồng thuận đó (100%). Nếu 2 người chọn khác nhau, chương trình gọi `UnityEngine.Random.value > 0.5f` (sinh số thực ngẫu nhiên từ $0.0$ đến $1.0$, xác suất đúng 50% / 50%) để chọn bản đồ của P1 hoặc P2. Khi chơi qua mạng LAN, **chỉ duy nhất máy Host/Server** được quyền chạy hàm `ResolveArenaVote()` rồi đóng gói kết quả `activeArena` vào gói tin `MatchStateMsg` gửi sang máy Client, nhờ đó cả 2 máy luôn tải đúng 1 bản đồ giống hệt nhau.

7. **Câu hỏi 7: *"Làm sao nhóm lập trình được 5 bản đồ có cơ chế khác hẳn nhau (như rút máu/hồi máu theo giây hay giảm trọng lực vũ trụ) mà code vẫn gọn gàng?"***
   * **Trả lời:** Nhóm dùng cấu trúc `switch (currentArenaType)` trong `ArenaBuilder.cs`. Với bản đồ Ngân Hà (`CosmicGalaxy`), nhóm chỉ cần nhân hệ số trọng lực vật lý `_rb.gravityScale = 3.6f * 0.65f` để nhân vật bay bổng lâu hơn. Với bản đồ Cổ Tự (rút `-2 HP/giây`) và Thác Nước (hồi `+4 HP/giây`), vì máu `currentHealth` là số nguyên (`int`) trong khi lượng máu thay đổi mỗi khung hình `Time.deltaTime` là số thực rất nhỏ, nhóm sử dụng kỹ thuật **Bộ tích lũy số thực (`float _p1HpAccumulator`)**: cộng dồn lượng máu lẻ qua từng khung hình, khi nào biến tích lũy đủ $\ge 1.0$ (hoặc $\le -1.0$) mới cộng/trừ `1` điểm máu nguyên vào `currentHealth`. Kỹ thuật này vừa chính xác tuyệt đối theo thời gian thực vừa chỉ dùng kiến thức biến và vòng lặp `while` cơ bản.

8. **Câu hỏi 8: *"Làm thế nào nhóm vẽ được Mặt trăng máu 3D có hố thiên thạch, mái chùa cong, tảng đá tự nhiên, núi lửa phun khói và hành tinh khí khổng lồ bằng code mà không bị vuông vức như đèn Neon?"***
   * **Trả lời:** Thay vì dùng hình chữ nhật hay hình tròn trơn, nhóm kết hợp **Phương trình hình học giải tích** với hàm nhiễu liên tục **`Mathf.PerlinNoise(x, y)`** trong `ProceduralSprites.cs`. Cụ thể:
     * Để vẽ **Mặt trăng máu (`GetRealisticBloodMoon`)** và **Hành tinh khí (`GetTexturedGasGiant`)**, nhóm tính độ sâu mặt cầu 3D $z = \sqrt{1 - r^2}$ để làm tối viền cầu và tạo vùng bóng tối bán cầu khuyết (Terminator Shadow), kết hợp Perlin Noise để vẽ các dải mây bão và hố thiên thạch.
     * Để vẽ **Mái chùa cong (`GetCurvedTempleRoof`)** và **Đỉnh núi lửa (`GetVolcanoPeakWithCaldera`)**, nhóm dùng hàm đa thức bậc cao theo tọa độ $x$ để uốn cong hai đầu mái đao vểnh lên hoặc tạo sườn núi hình nón có hố Caldera lõm xuống ở đỉnh.
     * Để vẽ **Tảng đá tự nhiên (`GetOrganicRockBoulder`)** và **Mây khói (`GetSoftSmokePuff`)**, nhóm dùng Perlin Noise làm biến dạng biên dạng hình học, giúp mỗi tảng đá và cụm khói có hình thù gồ ghề, mềm mại hoàn toàn tự nhiên.
