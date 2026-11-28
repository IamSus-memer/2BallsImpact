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
     * *Cơ chế Huyết Nguyệt Cuồng Nộ:* Đứng trong vùng Đài Tế giữa sân (`|x| <= 5.0m`) giúp nhân vật được cường hóa **+25% Sát thương đòn đánh (`damageMultiplier = 1.25f`)**, **+12% Tốc độ chạy** và **+8% Lực nhảy**, nhưng bị sát khí rút **-2 HP/giây** (dùng biến tích lũy `_p1HpAccumulator` để trừ từng điểm máu nguyên và dừng ở mức tối thiểu `1 HP`); vùng Đài Thờ trên đỉnh hồi **+6.5 Mana/giây**.
  3. **Map 3 — Thác Nước Huyền Bí (`MysticWaterfall`):**
     * *Bối cảnh:* Bầu trời thung lũng ban mai tươi sáng, 4 luồng nắng mặt trời vàng ấm (`NaturalSunRayShaft`) chiếu xiên góc `-24°` qua tán cây rừng già, vách đá ướt sẫm màu (`WaterfallWetGorgeCliff`) điểm xuyết 4 mỏm đá rêu xanh và **5 cột thác nước lớn dài rộng (`2.2m - 3.0m` rộng x `4.4m - 6.4m` dài) bố trí thưa thoáng cách nhau `3.1m`** cùng 7 đám bọt nước trắng xóa cuộn trào dưới chân thác (`WaterfallStreamRoller`).
     * *Bục nhảy:* **Tảng Đá Cuội Rêu Phong Tự Nhiên (`BuildWaterfallStonePlatform`)** ghép từ các khối đá đa diện bất đối xứng (`GetOrganicRockBoulder`), mặt trên phủ thảm cỏ rêu xanh đón nắng vàng và các nhánh dây leo rủ xuống.
     * *Cơ chế Suối Nguồn Tươi Trẻ:* Đứng dưới làn nước mát của dòng thác trung tâm (`|x| <= 4.8m`) được **Hồi phục +4 HP/giây**, **+5.5 Mana/giây** và **giảm 30% thời gian hồi chiêu Lướt (`dashCooldownMultiplier = 0.70f`)**; hai rìa map tăng **+22% Tốc độ & +25% Lực nhảy**.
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

### Thuật toán 14: Đếm Thống Kê Trận Đấu, Giảm Hồi Chiêu Lướt (Dash) & Bảo Toàn Máu Khi Luyện Tập (`FighterController.cs` & `ShadowNetworkManager.cs`)
* **Kiến thức cơ bản sử dụng:** Biến đếm kiểu số nguyên (`int`), hàm tìm số lớn nhất (`Mathf.Max`), hệ số nhân số thực (`float`) và biến thời gian (`Time.time`).
* **Cách đếm chỉ số cả trận đấu mà không bị mất giữa các hiệp (Round):**
  * Vì mỗi trận đấu có thể đánh tối đa 3 hiệp (`Round 1`, `Round 2`, `Round 3`), hàm `ResetForRound()` sẽ được gọi lại đầu mỗi hiệp để hồi đầy máu và đưa nhân vật về vị trí xuất phát.
  * Do đó, nhóm tạo **3 biến đếm riêng biệt** trong `FighterController.cs`:
    * `matchTotalDamageDealt`: Tổng lượng sát thương gây ra (cộng dồn giá trị `finalDamage` mỗi khi hàm `TakeDamage()` được gọi thành công).
    * `matchMaxCombo`: Chuỗi đòn liên hoàn dài nhất (mỗi lần đánh trúng liên tiếp trong `1.25 giây`, biến `_currentComboCount` tăng lên `1`; sau đó kiểm tra nếu `_currentComboCount > matchMaxCombo` thì cập nhật lại kỷ lục mới).
    * `matchParryCount`: Số lần Đỡ đòn hoàn hảo thành công (tăng lên `1` ngay khi nhân vật kích hoạt nhánh Perfect Parry).
  * 3 biến này **không bị xóa trong `ResetForRound()`**, mà chỉ được đưa về `0` thông qua hàm `ResetMatchStats()` khi bắt đầu một trận đấu hoàn toàn mới. Khi chơi qua mạng LAN, 6 con số này cũng được gửi kèm trong gói tin `MatchStateMsg` để cả 2 máy hiển thị giống hệt nhau.
* **Cách tính Thời gian Hồi Chiêu Lướt thay đổi theo Bản đồ (`EffectiveDashCooldown`):**
  * Bình thường thời gian hồi lướt là `dashCooldown = 1.35f` giây. Nhóm thêm hệ số nhân `dashCooldownMultiplier` (mặc định là `1.0f`):
    $$\text{Thời gian hồi thực tế} = \text{dashCooldown} \times \text{dashCooldownMultiplier}$$
  * Khi đứng dưới dòng thác mát ở Map Thác Nước, `dashCooldownMultiplier` được đổi thành `0.70f`, tức là thời gian hồi chỉ còn `70%` (giảm `30%`, từ `1.35 giây` xuống còn khoảng `0.95 giây`).
* **Cách giữ nhân vật không chết và tự hồi phục trong Chế độ Luyện Tập (`isTrainingMode`):**
  * Nhờ biến cờ `bool isTrainingMode`, khi bị trúng đòn trong lúc luyện tập, chương trình dùng hàm `Mathf.Max(1, currentHealth - finalDamage)` để giữ cho máu luôn còn tối thiểu `1 HP` chứ không gọi hàm `Die()`.
  * Ngoài ra, nhóm dùng biến `_lastCombatActivityTime` lưu lại thời điểm cuối cùng nhân vật dính đòn; nếu sau `2.2 giây` không giao tranh (`Time.time - _lastCombatActivityTime > 2.2f`), chương trình tự động cộng dần máu và Mana lên lại mức tối đa.

---

### Thuật toán 15: Hiển Thị Nhãn Trạng Thái Bản Đồ & Bot Thông Minh Theo Địa Hình (`ArenaBuilder.cs` & `FighterAI.cs`)
* **Kiến thức cơ bản sử dụng:** Biến chuỗi ký tự (`string`), màu sắc (`Color`), giá trị tuyệt đối (`Mathf.Abs`), tỷ lệ phần trăm máu (`currentHealth / maxHealth`) và câu lệnh rẽ nhánh `if / else`.
* **Cách hiển thị Nhãn Buff/Debuff bản đồ trực tiếp lên màn hình:**
  * Mỗi khung hình trong hàm `ProcessTacticalZonesForFighter(FighterController f)` của `ArenaBuilder.cs`, chương trình kiểm tra xem tọa độ `x` của nhân vật đang đứng trong vùng nào của bản đồ.
  * Thay vì phải viết lại các công thức kiểm tra vị trí bên file giao diện `FightHUD.cs`, `ArenaBuilder.cs` trực tiếp gán kết quả vào 2 biến `f.activeArenaBuffText` (chữ hiển thị) và `f.activeArenaBuffColor` (màu khung viền) của nhân vật đó:
    * Đứng giữa **Đền Cổ** (`|x| <= 5.0m`) $\rightarrow$ gán `"🔥 +25% DMG  🩸 -2 HP/s"`.
    * Đứng dưới **Thác Nước** (`|x| <= 4.8m`) $\rightarrow$ đổi `f.dashCooldownMultiplier = 0.70f` (giảm `30%` thời gian hồi lướt) và gán `"💧 +4 HP/s  -30% DASH"`.
    * Đứng trên **Mạch Phun Nhiệt Núi Lửa** $\rightarrow$ gán `"🌋 ĐẨY BỔNG  +30% SPD"`.
    * Đứng trong **Vũ Trụ** $\rightarrow$ gán `"🪐 0.65x GRAV  +15% SPD"`.
  * Nhờ cách truyền chuỗi này, file giao diện chỉ cần kiểm tra nếu `f.activeArenaBuffText` không rỗng thì vẽ lên ngay dưới thanh Mana, giúp code cực kỳ gọn và không bị trùng lặp.
* **Cách làm Bot biết tự xử lý theo từng Bản đồ & Chế độ Luyện Tập (`FighterAI.cs`):**
  * **Trong Chế độ Luyện Tập (`isTrainingMode == true`):** Bot kiểm tra biến `trainingBotMode`:
    * `Dummy` (Đứng yên): không di chuyển, tắt đỡ đòn để người chơi tập chuỗi combo.
    * `AutoBlock` (Tự đỡ): tự động bật đỡ đòn (`SetBlocking(true)`) khi người chơi lại gần dưới `4.2m` hoặc chuẩn bị ra đòn.
    * `ActiveAI` (Đánh trả): chiến đấu bình thường như đấu với máy.
  * **Trong trận đấu thật (khi độ khó từ Vừa trở lên):** Trước khi tiến lên đánh, Bot tính tỷ lệ máu còn lại `hpRatio = currentHealth / maxHealth` và kiểm tra loại bản đồ hiện tại:
    * Ở **Map Đền Cổ**: nếu máu thấp hơn `28%` mà đang đứng trong vùng bị rút máu (`|x| <= 5.0m`), Bot chủ động chạy hoặc lướt ra phía ngoài để bảo toàn máu.
    * Ở **Map Thác Nước**: nếu máu dưới `55%` và đang đứng xa đối thủ (`dist > 3.5m`), Bot tự chạy về phía trung tâm dòng thác (`|x| <= 4.2m`) để hồi `+4 HP/giây`.
    * Ở **Map Núi Lửa**: nếu bị dồn sát góc màn hình (`|x| > 10.6m`), Bot chạy vào mạch phun nhiệt (`x = ±11.8m`) và nhảy lên để mượn luồng khí nóng bay thoát góc.

---

### Thuật toán 16: Tạo Nhạc Nền Tự Lặp Không Cần File MP3 (`Procedural BGM`) & Lưu Cài Đặt Âm Lượng (`ProceduralAudio.cs`)
* **Kiến thức cơ bản sử dụng:** Mảng 1 chiều lưu tần số nốt nhạc (`float[]`), vòng lặp `for`, phép chia lấy dư (`%`), hàm sóng lượng giác `Mathf.Sin`, và bộ nhớ lưu biến cài đặt đơn giản `PlayerPrefs`.
* **Nguyên lý tạo 6 bản Nhạc nền riêng cho Menu và 5 Bản đồ (`GenerateBgmClip`):**
  * Tương tự cách tạo tiếng chém/đấm ở Thuật toán 5, nhóm tạo một đoạn âm thanh dài đúng `6.4 giây` (tương ứng `8 nhịp x 0.4 giây` lặp lại 2 lần) và đặt chế độ tự phát lặp vòng (`_bgmSource.loop = true`).
  * Mỗi bản đồ dùng một **mảng tần số nốt nhạc (`float[]`)** khác nhau (tính theo đơn vị Hz, ví dụ nốt La là `220 Hz`, nốt Đô là `261.63 Hz`):
    * **Menu (`Menu`):** Kết hợp 3 sóng `Sin` trầm tạo hợp âm nền êm dịu cùng chuỗi nốt rải nhẹ.
    * **Đô Thị Cyber (`Cyber`):** Nhịp trống điện tử đều mỗi `0.2 giây` kèm âm trầm mạnh mẽ.
    * **Đền Cổ (`Temple`):** Dùng mảng nốt âm giai 5 nốt truyền thống phương Đông kèm tiếng trống trầm mỗi `0.8 giây`.
    * **Thác Nước (`Waterfall`):** Làm mượt số ngẫu nhiên bằng công thức cộng trung bình `smoothNoise = smoothNoise * 0.93f + rawNoise * 0.07f` để giả lập tiếng nước suối chảy rì rào kết hợp tiếng đàn gảy êm tai.
    * **Núi Lửa (`Volcano`):** Nhịp trống trận dồn mỗi `0.4 giây` kèm tiếng nền trầm rền vang kịch tính.
    * **Vũ Trụ (`Galaxy`):** Hợp âm trầm ngân dài nhẹ nhàng kết hợp các nốt cao ngân vang như ánh sao.
  * Để khi nhạc hết `6.4 giây` quay lại từ đầu không bị tiếng "tách" khó chịu, nhóm nhân thêm hệ số giảm nhỏ dần ở `0.04 giây` đầu và `0.04 giây` cuối (`loopFade`). Toàn bộ bản nhạc sau khi tạo xong được cất vào từ điển `_bgmCache` để lần sau phát lại ngay lập tức.
* **Tách riêng 2 kênh âm thanh & Lưu cài đặt (`PlayerPrefs`):**
  * Chương trình dùng 2 loa độc lập: `_sfxSource` (tiếng chém, đỡ đòn, bấm nút) và `_bgmSource` (nhạc nền), nhờ đó người chơi có thể tăng/giảm riêng âm lượng **SFX**, **BGM** hoặc bấm **Tắt tiếng (`IsMuted`)**.
  * Các mức âm lượng được lưu lại bằng `PlayerPrefs.SetFloat(...)` và tự đọc lại bằng `PlayerPrefs.GetFloat(...)` khi mở lại game lần sau.

---

### Thuật toán 17: Màn Hình Tổng Kết `MatchOver`, Cảnh Báo 10 Giây Cuối, Thanh Chỉnh Âm Lượng & Chế Độ Luyện Tập (`GameManager.cs` & `FightHUD.cs`)
* **Kiến thức cơ bản sử dụng:** Biến trạng thái (`enum MatchState`), câu lệnh rẽ nhánh `if / else`, hàm nhấp nháy `Mathf.PingPong`, phép chia lấy dư (`%`) để đổi vòng tròn chế độ Bot và thanh trượt số thực (`GUI.HorizontalSlider`).
* **Màn hình Tổng kết Trận đấu (`DrawMatchOverScreen`) & Nút Đấu Lại Ngay (`Rematch`):**
  * Trước đây khi có người thắng 2 hiệp (`p1RoundWins >= 2 || p2RoundWins >= 2`), game tự quay thẳng về màn hình chọn đồ.
  * Hiện nay, `GameManager.EndRoundRoutine()` chuyển trạng thái sang `MatchState.MatchOver`. Hàm `DrawMatchOverScreen()` sẽ đọc 3 chỉ số đã lưu ở Thuật toán 14 (`matchTotalDamageDealt`, `matchMaxCombo`, `matchParryCount`) của P1 và P2, tô màu xanh lá cho bên có chỉ số cao hơn và cung cấp 3 nút bấm nhanh (**Đấu Lại Ngay**, **Đổi Nhân Vật & Bản Đồ**, **Về Menu Chính**).
* **Cảnh báo 10 Giây Cuối & Nhãn Buff Đấu trường (`DrawInGameHUD`):**
  * Khi thời gian còn lại `matchTimer <= 10f`, `GameManager` lưu lại giây nguyên vừa phát tiếng bíp (`_lastUrgentSecond`) để mỗi giây chỉ kêu đúng 1 lần, đồng thời `FightHUD` dùng `Mathf.PingPong(Time.unscaledTime * 5f, 1f)` để đổi màu viền đồng hồ nhấp nháy đỏ-vàng liên tục.
  * Ngay dưới thanh Mana của P1 và P2, hàm `DrawArenaBuffBadge()` vẽ thẻ thông báo nhỏ hiển thị trực tiếp nội dung `activeArenaBuffText` mà đấu trường truyền sang.
* **Thanh Công Cụ Nhanh của Chế Độ Luyện Tập (`DrawTrainingQuickBar`) & Âm Lượng Trong Pause Menu:**
  * Khi bấm nút **🥊 LUYỆN TẬP (TRAINING)** ở màn hình Offline, biến `isTrainingMode = true` tắt đếm ngược `99 giây` (đồng hồ hiện biểu tượng vô cực `∞`) và mở thanh công cụ 3 nút gọn ngay trên màn hình: đổi vòng tròn hành vi Bot bằng phép chia dư `((int)trainingBotMode + 1) % 3`, nút đặt lại vị trí P1/P2 và nút xoay vòng chuyển nhanh cả 5 bản đồ `((int)activeMatchArena + 1) % 5`.
  * Trong Menu Tạm Dừng (`DrawPauseMenu`), người chơi có thể bấm nút **Bật/Tắt tiếng** hoặc kéo 2 thanh trượt `SFX` / `BGM` từ `0%` đến `100%` bất kỳ lúc nào.

---

### Thuật toán 18: Chống Rơi Ra Khỏi Màn Hình Ở 5 Bản Đồ (`BuildArenaSafetyBounds` & `ClampWithinArenaBounds`) & Dữ Liệu Thể Lực (`Stamina`)
* **Kiến thức cơ bản sử dụng:** Hàm kẹp giá trị trong khoảng cho phép (`Mathf.Clamp`), câu lệnh rẽ nhánh `if / else`, biến số thực (`float`) và 4 hộp va chạm vật lý (`BoxCollider2D`).
* **Cách vá triệt để lỗi lướt/nhảy hoặc dịch chuyển văng ra ngoài góc màn hình ở cả 5 Map:**
  1. **Khung rào chắn 4 phía cho mọi bản đồ (`BuildArenaSafetyBounds` trong `ArenaBuilder.cs`):** Ngay sau khi dựng xong bất kỳ bản đồ nào trong 5 bản đồ, chương trình luôn tạo thêm 4 tấm chắn vô hình dày dặn bao bọc quanh sân: 2 tường trái/phải dày `6m` cao `80m`, 1 trần chặn trên ở độ cao `y = 14.2m` (ngăn nhân vật bay vượt qua đỉnh tường khi ở Map Vũ Trụ trọng lực nhẹ) và 1 sàn dự phòng bên dưới mặt đất để bịt kín khe góc vuông.
  2. **Tính điểm dịch chuyển an toàn (`GetSafeTeleportX` trong `FighterController.cs`):** Trước khi dịch chuyển ra sau lưng đối thủ bằng chiêu `ShadowStep` hoặc `ShadowCounter`, chương trình kiểm tra xem tọa độ sau lưng đối thủ có vượt ra ngoài biên `[-15.6m, +15.6m]` hay không; nếu đối thủ đang đứng ép sát góc tường không còn chỗ sau lưng, nhân vật tự động dịch chuyển ra phía trước mặt đối thủ và kẹp an toàn bên trong sân.
  3. **Hàm kẹp tọa độ phòng hộ (`ClampWithinArenaBounds`):** Cuối mỗi khung hình, chương trình kiểm tra nếu `x` hoặc `y` của nhân vật lỡ chạm ra ngoài giới hạn sân thì lập tức kéo gọn về mép trong và đặt vận tốc hướng ra ngoài bằng `0`.
* **Nền tảng Dữ liệu Thanh Thể Lực (`WeaponDef.cs`, `FighterController.cs` & `ShadowNetworkMessages.cs`):**
  * Mỗi đấu thủ có `maxStamina = 100` điểm thể lực, hồi lại tự nhiên khi không ra đòn và được gửi đồng bộ qua gói tin `FighterSyncMsg` trong mạng LAN.
  * Mỗi vũ khí có chi phí Thể lực riêng lưu trong `WeaponData`: **Quyền Giáp** tốn ít nhất (`8 / 18`), **Kiếm Katana** trung bình (`13 / 26`), **Phi Tiêu** (`12 / 25`), còn **Long Thương** tầm đánh xa nhất sẽ tốn nhiều thể lực nhất (`20 / 34`) để ngăn việc đánh khống chế liên tục.

---

### Thuật toán 19: Cơ Chế Chiến Đấu Thể Lực (`Stamina`), Phá Thủ (`Guard Break`) & Bot Giữ Nhịp (`FighterController.cs`, `FighterAI.cs` & `FightHUD.cs`)
* **Kiến thức cơ bản sử dụng:** Biến lưu thời điểm (`_lastStaminaSpendTime`), phép trừ và cộng tích lũy theo `Time.deltaTime`, câu lệnh rẽ nhánh `if / else` và tỷ lệ phần trăm vẽ thanh ngang `[0..1]`.
* **Nguyên lý tiêu hao & hồi phục Thể lực (`TryConsumeStamina` & `Update`):**
  * Trước mỗi lần Đánh thường (`PerformNormalAttack`), Đánh mạnh (`PerformHeavyAttack`) hoặc Lướt (`TryDash` tốn `18` Thể lực), chương trình gọi hàm `TryConsumeStamina(cost)`:
    * Nếu `currentStamina < cost` $\rightarrow$ trả về `false` (chặn không cho ra đòn), hiện chữ bay `"HẾT THỂ LỰC!"` màu vàng cam trên đầu nhân vật.
    * Nếu đủ $\rightarrow$ trừ `currentStamina -= cost` và ghi lại thời điểm vừa dùng `_lastStaminaSpendTime = Time.time`.
  * Sau `0.55 giây` không tiêu hao Thể lực (`Time.time - _lastStaminaSpendTime >= 0.55f`), Thể lực tự hồi lại `24 điểm/giây` (nếu đang giữ nút Đỡ thì chỉ hồi chậm `8 điểm/giây`).
* **Cơ chế Phá Thủ (`Guard Break`) & Phần thưởng Đỡ Hoàn Hảo (`Perfect Parry`):**
  * Nếu giữ Đỡ đòn thường khi bị đánh trúng, nhân vật mất `10` Thể lực. Nếu Thể lực tụt về `0`, nhân vật bị **PHÁ THỦ (`guardBroken = true`)**: mất trạng thái đỡ, nhận `55%` sát thương và bị choáng `0.36 giây`.
  * Ngược lại, nếu canh đúng **Perfect Parry** (`<= 0.18 giây`), nhân vật không mất thể lực mà còn được hồi ngay **`+25` Thể lực** và **`+22` Mana**, khuyến khích lối chơi kỹ năng thay vì spam đòn.
* **Bot biết giữ Thể lực (`FighterAI.cs`) & Thanh Thể lực trên HUD (`FightHUD.cs`):**
  * Khi Bot thấy `currentStamina` thấp hơn chi phí đánh thường của vũ khí đang cầm, Bot tự động lùi ra sau (`-dirToTarget`) để chờ hồi thể lực rồi mới vào đánh tiếp.
  * Trên màn hình chiến đấu, thanh Thể lực màu vàng cam (`_staminaBarTex`) được vẽ ngay dưới thanh Mana theo tỷ lệ `currentStamina / maxStamina`, và tự đổi sang màu đỏ cam (`_lowStaminaBarTex`) khi Thể lực dưới `25%` để cảnh báo người chơi.

---

### Thuật toán 20: Dựng Chiều Sâu 3 Lớp (Xa – Trung – Gần) Cho Map Thác Nước & Núi Lửa (`ProceduralSprites.cs` & `ArenaBuilder.cs`)
* **Kiến thức cơ bản sử dụng:** Hai vòng lặp `for` lồng nhau duyệt mảng ảnh `Color[]`, thứ tự xếp lớp vẽ `sortingOrder` (số càng âm thì vẽ càng lùi về phía sau), hàm sóng `Mathf.Sin` và hàm nhiễu mượt `Mathf.PerlinNoise`.
* **Nguyên lý tạo chiều sâu không gian 3 lớp bằng `sortingOrder`:**
  * Thay vì đặt tất cả núi, thác, cây lên cùng một mặt phẳng làm cảnh bị phẳng lì, nhóm chia hậu cảnh thành **3 lớp từ xa đến gần** giống như tranh cắt giấy nhiều tầng:
    1. **Lớp Xa (`sortingOrder = -16 .. -14`):** Dãy núi trùng điệp (`GetLayeredMountainRange`) và hàng rừng thông xa (`GetPineForestSilhouette`) được tô màu nhạt và hơi trong suốt (`alpha = 0.56 .. 0.84`), ngăn cách bằng một dải sương mờ để mắt người nhìn cảm nhận rặng núi cách xa hàng cây số.
    2. **Lớp Trung (`sortingOrder = -13 .. -10`):** Vách đá chính, khóm trúc hai bên sườn núi, thềm đá chia **Thác nước thành 2 tầng** (ở Map 3) hoặc **Ngọn núi lửa 3D có 7 nhánh dung nham** kèm các cột đá bazan nứt lửa và **5 tia nham thạch phun cao nhịp nhàng** (`lavaFountains` trong `VolcanoEruptionAnimator` ở Map 4).
    3. **Lớp Gần & Mặt nước/dung nham (`sortingOrder = -9 .. +6`):** Mặt hồ gợn sóng bạc (`GetRipplingWaterLagoon`) kèm **3 dải cầu vồng mờ ẩn hiện trong bọt thác** (`WaterfallPrismAnimator`) ở Map 3; và mặt **hồ dung nham nứt vỏ đá đen** (`GetCrustyLavaLake`) bốc hơi nóng ở chân Map 4.
* **Cách vẽ 4 hình ảnh thiên nhiên mới trên mảng `Color[]` (`ProceduralSprites.cs`):**
  * **Dãy núi xa (`GetLayeredMountainRange`) & Rừng thông (`GetPineForestSilhouette`):** Chạy vòng lặp theo chiều ngang `x`, cộng hàm `Mathf.Abs(Mathf.Sin(...))` với `Mathf.PerlinNoise(...)` để tính độ cao ngọn núi/ngọn thông `topH`. Điểm ảnh nào nằm cao hơn `topH` thì để trong suốt (`Color.clear`), điểm ảnh bên dưới thì tô sáng dần lên đỉnh.
  * **Mặt hồ nước gợn sóng (`GetRipplingWaterLagoon`):** Dùng hàm `Mathf.Sin` theo chiều dọc `ty` để tạo các vệt sóng ngang lấp lánh màu trắng bạc trên nền nước xanh ngọc ở ngay dưới chân thác.
  * **Mặt hồ dung nham nứt vỏ (`GetCrustyLavaLake`) & Đỉnh núi lửa 3D (`GetVolcanoPeakWithCaldera`):** Tính độ nóng `heat` từ nhiễu Perlin: chỗ `heat` thấp tô màu vỏ đá đen nguội, chỗ `heat` cao (khe nứt) tô chuyển dần sang đỏ cam và vàng rực; riêng sườn núi lửa so sánh độ cao điểm ảnh bên trái và bên phải (`n1 - n1Right`) để tạo mảng sáng – tối nổi khối 3D tự nhiên.

---

### Thuật toán 21: Chiều Sâu Đa Tầng & Hiệu Ứng Hậu Cảnh Động Cho Đô Thị Cyber, Ngôi Đền & Vũ Trụ (`ArenaBuilder.cs`)
* **Kiến thức cơ bản sử dụng:** Mảng 1 chiều (`Transform[]`, `float[]`), vòng lặp `for`, phép cộng dịch chuyển `pos += speed * Time.deltaTime`, phép chia lấy dư `% 1f` để tạo chu kỳ lặp lại và câu lệnh `if / else` để quay vòng tọa độ.
* **Cách tạo chuyển động hậu cảnh sống động cho 3 bản đồ còn lại:**
  1. **Đô Thị Cyber (`CyberHoverTrafficAnimator`):**
     * Thêm dãy 11 siêu cao ốc mờ phía xa (`sortingOrder = -15`) ngăn cách bằng màn sương tím để tạo độ sâu thành phố nhiều lớp.
     * Tạo 14 luồng ánh sáng xe bay chạy ngang trên 4 làn đường trên không (`y = 0.4m .. 6.5m`): mỗi khung hình cộng `p.x += speeds[i] * dt`; nếu đi hết mép phải (`p.x > 21.5m`) thì đặt lại về mép trái (`p.x = -21.5m`) để dòng xe bay nối đuôi nhau không ngừng.
  2. **Ngôi Đền Cổ (`SkyLanternDrifter`):**
     * Phía sau Chính Điện và Mặt Trăng Máu, bổ sung rặng núi xa (`GetLayeredMountainRange`) và hàng rừng thông đêm (`GetPineForestSilhouette`).
     * Tạo 14 chiếc **đèn trời giấy đỏ** từ từ bay thẳng lên trời (`p.y += riseSpeeds[i] * dt`), vừa bay vừa đung đưa nhẹ sang hai bên bằng hàm `Mathf.Sin(t * 1.15f + phases[i])`; khi bay khuất đỉnh màn hình (`p.y > 9.8m`) thì tự quay về chân núi (`p.y = -3.0m`) để bay lên đợt mới.
  3. **Ngân Hà Vũ Trụ (`CosmicMilkyWayBand` & `CosmicShootingStarAnimator`):**
     * Xếp chuỗi các đám mây tinh vân xoay nghiêng góc `19°` kèm vệt bụi tối ở giữa để tạo **dải Ngân Hà phát sáng vắt chéo bầu trời sao**, đồng thời mở rộng phông nền không gian phủ kín toàn bộ màn hình rộng.
     * Sao băng (`CosmicShootingStarAnimator`) dùng phép chia lấy dư chu kỳ `cycle = ((t + phase) / duration) % 1f`: chỉ trong `22%` thời gian đầu mỗi chu kỳ (`cycle < 0.22f`), ngôi sao băng mới hiện sáng và lướt chéo qua bầu trời theo công thức đường thẳng `pos = startPos + travelVector * prog`, còn `78%` thời gian còn lại thì ẩn đi (`alpha = 0`) để sao băng thỉnh thoảng mới xẹt qua tự nhiên như ngoài đời thực.

---

### Thuật toán 22: Quy Đổi Kích Thước Mét Chuẩn (`SetSpriteWorldSize`), Nền Trời Tràn Viền Liền Khối & Dựng Khối Thân Đền Cổ (`ProceduralSprites.cs` & `ArenaBuilder.cs`)
* **Kiến thức cơ bản sử dụng:** Phép chia tỷ lệ (`desiredMeters / baseMeters`), hàm chuyển màu 3 mốc (`Color.Lerp`), lũy thừa mờ dần (`Mathf.Pow(1 - t, 1.65f)`) và vòng lặp `for` xếp tầng kiến trúc.
* **Cách sửa triệt để lỗi "khung đen trên trời" và "vạch cắt ngang" ở hậu cảnh:**
  * Hàm `GetSkyGradientTexture` tô đặc hoàn toàn (`alpha = 1`) chuyển mượt từ màu chân trời $\rightarrow$ màu giữa $\rightarrow$ màu đỉnh trời trên tấm nền cực rộng `92m × 52m`, nên dù nhân vật nhảy cao hay camera phóng rộng ra cũng không bao giờ lộ nền đen.
  * Hàm `GetUpwardFadeGradient` đặt độ rõ lớn nhất ở đáy (`y = 0`) và mờ dần về `0` ở đỉnh (`alpha = (1 - t)^1.65`), giúp các dải sương/ánh sáng chân trời hòa tan êm vào bầu trời mà không tạo đường cắt ngang cứng.
* **Cách tính đúng kích thước khối thân Đền Cổ (`SetSpriteWorldSize`):**
  * Trong Unity 2D, mỗi ảnh do code vẽ có mật độ `100 pixel = 1 mét` (ví dụ ảnh ô vuông `32px` chỉ dài `0.32m`, còn mái ngói `256px` dài tới `2.56m`). Nếu không chia lại tỷ lệ thì thân nhà sẽ bị nhỏ gấp nhiều lần mái ngói.
  * Hàm `SetSpriteWorldSize(obj, sprite, worldW, worldH)` tính kích thước gốc `baseW = sprite.rect.width / sprite.pixelsPerUnit`, rồi gán `localScale = (worldW / baseW, worldH / baseH, 1)`. Nhờ đó từng tầng của Đền Cổ (`BuildGrandAncientPagoda`) có khối tường chính, cột sơn son, lan can ban công, khung cửa Shoji và mái đao khớp nhau từng centimet, đồng thời bỏ khối tường đặc hai biên để cảnh tràn viền liền mạch.

---

### Thuật toán 23: Thác Nước 2D Liền Mảng (`GetSmoothWaterfallBackdrop`) & Núi Lửa 2D Sừng Sững Trung Tâm (`GetMajesticVolcano2D`)
* **Kiến thức cơ bản sử dụng:** Hai vòng lặp `for` tạo ảnh 2D, hàm làm mượt biên (`Mathf.SmoothStep`), sóng hình sin (`Mathf.Sin`), phép so sánh `if / else` chia mảng sáng – tối 2D và căn tọa độ chân đế không xuyên sàn.
* **Nâng cấp Thác Nước 2D mượt mà (`BuildMysticWaterfallBackground`):**
  * Thay vì ghép 5 cột nước tách rời dễ lộ vết cắt, nhóm vẽ **1 tấm màn thác rộng liền mảng (`14.2m × 16.8m`)** có biên mờ dần bằng `Mathf.SmoothStep` rồi cho 12 dải tia sáng lụa (`GetWaterfallStreakRibbon`, mờ dần ở cả đầu và đuôi bằng `Mathf.Sin(ty * PI)`) trôi liên tục từ trên xuống dưới.
  * Giữ hàng tre hai bờ gọn gàng, gỡ bỏ các nhúm cây lơ lửng trên mỏm đá và tường chắn hai biên; phần sàn là cầu đá ngọc đặt trên mặt hồ gợn sóng mịn chuyển màu dần xuống tầng nước sâu `16m`.
* **Nâng cấp Hẻm Núi Lửa 2D sừng sững (`BuildVolcanicCanyonBackground` & `BuildThermalGeyserVent`):**
  * Thiết kế ngọn núi lửa phong cách 2D rõ khối (`GetMajesticVolcano2D`, rộng `32m`, cao `15.8m` đứng sừng sững giữa bản đồ từ sàn lên đỉnh trời), chia rõ 2 mặt sáng – tối theo sườn núi, miệng hố Caldera rực lửa và 5 dòng dung nham uốn lượn rõ nét.
  * Để **chống lửa xuyên xuống dưới mặt sàn (`y < -3.8m`)**, nhóm đặt gốc cột luồng khí nóng (`ThermalUpdraftStream`) dùng `GetUpwardFadeGradient` tại đúng độ cao `localPosition.y = 1.92m` (đúng bằng một nửa chiều cao `3.84m` của cột khí) để mép đáy chạm khít mặt sàn `-3.78m`, đồng thời đặt điểm đặt lại của mảnh vỡ và tàn lửa luôn cao hơn mặt sàn (`y >= -3.35m`).

---

### Thuật toán 24: Hoàn Thiện Vũ Trụ Tràn Viền 4 Phía, Bổ Sung Hành Tinh Cân Bố Cục & Tối Ưu Sàn Đấu (`ArenaBuilder.cs`)
* **Kiến thức cơ bản sử dụng:** Vòng lặp `for` rải đều tọa độ bằng phép nội suy `Mathf.Lerp`, góc xoay `Quaternion.Euler`, quy đổi kích thước thực `SetSpriteWorldSize` và khung chặn vô hình `BuildArenaSafetyBounds`.
* **Lấp đầy khoảng trống bố cục & phủ sao kín toàn màn hình (`BuildCosmicGalaxyBackground` & `BuildDistantExoplanets`):**
  * Mở rộng phạm vi sinh `260` ngôi sao lấp lánh từ `[-16.8, +16.8]` ra **`[-32m, +32m]`** theo chiều ngang và **`[-12m, +20m]`** theo chiều dọc, kết hợp nền không gian đặc 3 màu (`GetSkyGradientTexture`) và dải Ngân Hà kéo dài hai đầu để mọi góc trên/dưới/trái/phải đều tràn viền tự nhiên.
  * Thêm cặp **Hành tinh tinh thể tím có vành đai nghiêng `-24°` + Mặt trăng vệ tinh nhỏ** tại vùng giữa bên phải `(x = +5.6m, y = +0.72m)` giúp bố cục hai nửa sân cân đối hài hòa.
* **Tối ưu mặt sàn và ranh giới hai biên đồng bộ trên Map 2, 3, 4, 5:**
  * Bỏ hoàn toàn các khối đá/cột tường chắn tầm nhìn ở `x = ±17m`, chỉ dùng vạch sáng mảnh `BuildSubtleEdgeMarker` kết hợp khung tường tàng hình `BuildArenaSafetyBounds` để vừa giữ nhân vật không rơi ra ngoài, vừa giữ hậu cảnh tràn viền liền mạch.
  * Sàn đấu Map 5 (`BuildCosmicGround`) và các bệ nhảy (`BuildCosmicMeteorPlatform`) được thiết kế thành cầu năng lượng thiên thạch tối có viền tinh thể xanh-tím và lớp chiều sâu không gian bên dưới dài `16m`, tạo cảm giác chắc chắn, gọn gàng.

---

### Thuật toán 25: Tinh Chỉnh Bố Cục 3 Bản Đồ (Đền Cổ, Thác Nước, Núi Lửa), Sửa Lỗi `NaN` VFX, Chống Chồng Chéo HUD & Vẽ 5 Biểu Tượng Ngoại Trang (`ArenaBuilder.cs`, `ShadowVFXManager.cs`, `CustomGameIcons.cs`, `FightHUD.cs`)
* **Kiến thức cơ bản sử dụng:** Hàm kẹp biên `Mathf.Clamp01` & `Mathf.Max`, hàm chia lấy dư `% 1f` tạo vòng lặp thời gian mượt, hàm lượng giác `Mathf.Sin`, vòng lặp `for` lồng nhau tô màu từng điểm ảnh `SetPixel(x, y, color)` trên lưới `20×20`, và tính toán hình chữ nhật `Rect(x, y, width, height)` không giao nhau.
* **Tinh chỉnh bố cục không gian Map 2, Map 3, Map 4 (`ArenaBuilder.cs`):**
  * **Map 2 (Đền Cổ):** Tăng kích thước chính điện `CentralGrandTempleHall` lên `11.4m × 11.4m` (`4` tầng mái) đặt giữa trung tâm và kéo 2 tháp phụ (`5.0m × 8.4m`) vào sát hơn tại `x = ±9.6m`, tạo cụm kiến trúc tam sơn cân đối; đồng thời nâng Mặt Trăng Máu lên `y = 6.2m` để ôm trọn đỉnh chính điện.
  * **Map 3 (Thác Nước):** Gắn bộ dịch chuyển nhẹ `GentleCloudDrifter` cho 8 cụm mây sương trôi ở hai góc trên cùng đàn chim xa; bổ sung tia sáng khúc xạ dưới nước (`UnderwaterCausticRay`), gợn sóng nhiều tầng, sỏi cuội rêu dưới đáy và lá sen/hoa sen sát mép nước để phần dưới sàn sống động hơn.
  * **Map 4 (Núi Lửa):** Bổ sung mây tro và 4 khối đá bazan lơ lửng phát sáng ở hai góc trên; tách 2 bệ nhảy trung tâm từng xếp chồng sát nhau thành 2 bệ đối xứng hai bên dòng dung nham (`x = ±4.6m, y = 1.45m`) dẫn lên bệ đỉnh duy nhất (`y = 3.35m`). Khôi phục 2 mạch phun ở góc thành cột khói cuộn kết hợp tàn lửa (`VolcanicSmokePlumeAnimator`), trong đó mọi đám khói luôn đảm bảo tâm `y >= Mathf.Max(0.24f, scale * 0.45f + 0.04f)` so với miệng lỗ (`groundY + 0.70m`) để tuyệt đối không đâm xuyên xuống chân bản đồ.
* **Sửa lỗi `ShockwaveRing localScale = NaN` (`ShadowVFXManager.cs`):**
  * Khi vòng lặp `while (elapsed < duration)` cộng `Time.deltaTime` ở khung hình cuối, tỷ số `t = elapsed / duration` có thể lớn hơn `1.0` một chút khiến `1f - t` bị âm; truyền số âm vào hàm lũy thừa số thực `Mathf.Pow(1f - t, 2.2f)` sẽ trả về `NaN` (Not a Number). Khắc phục triệt để bằng cách kẹp `t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration))`.
* **Chống chồng chéo HUD trong trận, vẽ 5 biểu tượng Ngoại trang & làm gọn Menu Thiết lập (`FightHUD.cs`, `CustomGameIcons.cs`, `CombatEnums.cs`):**
  * Trong `DrawInGameHUD()`, dời hộp `HIỆP THẮNG` (`DrawRoundWinOrbs`) của P1 ra mép trái (`p1X`) và P2 ra mép phải (`p2X + barWidth - badgeW`), tách hẳn khỏi vùng giữa chứa đồng hồ, nút `TẠM DỪNG`, `SỔ TAY [F1]` và thanh công cụ Luyện tập gọn hơn (`342 × 24px`).
  * Viết hàm `CustomGameIcons.GetSkinBtnIcon(SkinType)` vẽ 5 ảnh `20×20` phân biệt rõ cho từng ngoại trang (`Classic` khăn ninja, `Oni` mặt nạ quỷ có sừng, `Taiji` vòng tròn Âm Dương, `Cyber` mũ giáp kính neon, `Celestial` vương miện hào quang).
  * Chuẩn hóa 100% chuỗi tiếng Việt có dấu trên toàn bộ Menu Thiết lập và Sổ tay `[F1]`; bỏ các thẻ ngoặc vuông lặp thừa (`[SKIN]`, `[VU KHI]`, `[V]`, `[CLASSIC]`), dùng hàm `DrawSectionHeader` (vạch màu nhấn bên trái + đường kẻ mảnh) và `DrawSubInfoCard` (thẻ thông số nền tối viền mỏng) để giữ đủ mọi chỉ số mà giao diện thoáng mắt hơn.

---

### Thuật toán 26: Đổ Bóng Mượt Sườn Núi Lửa, Mở Rộng Mây Thung Lũng, 5 Icon Bản Đồ, Co Giãn Khung Chữ & Chặn Chuột Xuyên Modal (`ProceduralSprites.cs`, `ArenaBuilder.cs`, `CustomGameIcons.cs`, `FightHUD.cs`)
* **Kiến thức cơ bản sử dụng:** Hàm chuyển mượt `Mathf.SmoothStep` thay cho lệnh rẽ nhánh cứng `if/bool`, tính chiều cao văn bản động `GUIStyle.CalcHeight`, thao tác sự kiện chuột `Event.current.mousePosition` & `Event.current.Use()`, và vẽ ảnh pixel `20×20` bằng vòng lặp `for`.
* **Sửa đồ họa Núi Lửa & nâng cấp Mây Map 3 (`ProceduralSprites.cs` & `ArenaBuilder.cs`):**
  * Trong `GetMajesticVolcano2D`: bỏ điều kiện cứng `bool litFace` (nguyên nhân tạo mảng đốm tối hình bầu dục), chuyển sang tính độ sáng liên tục `litFactor` bằng `Mathf.SmoothStep` kết hợp vân đá chảy dọc sườn núi; làm mượt vùng giao miệng núi lửa (`rimBlend`) để xóa khấc gãy ở đỉnh phải; gỡ bỏ giới hạn `ty > 0.22f` giúp dòng dung nham giữa `streamC` chảy trọn vẹn xuống tận chân núi (`ty = 0`).
  * Làm nổi bật 2 cột khói buff Map 4 (`BuildThermalGeyserVent` & `VolcanicSmokePlumeAnimator`) bằng 10 tầng khói dày màu cam-vàng pha xám sáng (`alpha 0.84`), 8 tàn lửa sáng và quầng nhiệt miệng hố, vẫn kẹp đáy trên mặt sàn.
  * Nâng cấp mây góc trên Map 3 thành 8 cụm mây thung lũng đa tầng kích thước lớn (`9.8m–13.8m`, ghép 3 lớp sáng – bóng) lấp đầy 2 góc trên tự nhiên.
* **Chống cắt chữ HUD, vẽ 5 biểu tượng Bản đồ & chặn bấm xuyên Sổ tay (`FightHUD.cs` & `CustomGameIcons.cs`):**
  * **Chống cắt tên Player & Combo > 9 đòn:** Đẩy `topY = 26f` để nhãn tên `P1`/`P2` có đủ chiều cao `21px` cho dấu tiếng Việt; tắt `wordWrap = false`, mở rộng khung combo lên `280 × 36px` đặt dưới thanh Buff Map kèm bóng đổ nhẹ nên `13 HITS COMBO!` trở lên hiển thị trọn vẹn một dòng.
  * **5 Icon Bản đồ (`GetArenaBtnIcon`) & Co giãn khung mô tả (`DrawSubInfoCard`):** Tự vẽ 5 biểu tượng khối `20×20` đại diện cho Đô Thị Cyber, Đền Cổ, Thác Nước, Núi Lửa và Vũ Trụ; dùng `dStyle.CalcHeight(...)` để khung mô tả tự mở rộng theo số dòng thực tế, không còn bị cắt dòng cuối.
  * **Ưu tiên chuột cho Sổ tay `[F1]` (`OnGUI`):** Khi `showGuidebook == true`, chương trình lưu tọa độ chuột hiện tại rồi tạm gán `GUI.enabled = false` và đặt `Event.current.mousePosition = (-99999, -99999)` trong lúc vẽ menu nền phía sau, sau đó khôi phục lại tọa độ chuột thật và vẽ lớp màn mờ + `DrawGuidebookModal()` ở trên cùng kèm `Event.current.Use()`. Nhờ vậy mọi thao tác nhấn nút hay cuộn chuột chỉ tác động duy nhất lên Sổ tay phía trước.

---

### Thuật toán 27: Cân Đối Tầng Núi Lửa Map 4, Đệm Nhảy Phản Trọng Lực Trung Tâm Map 1 & Lồng Kết Giới Huyết Nguyệt Map 2 (`ArenaBuilder.cs`, `FighterController.cs`, `CombatEnums.cs`)
* **Kiến thức cơ bản sử dụng:** Phân lớp chiều sâu bằng số thứ tự `sortingOrder`, mảng tọa độ bất đối xứng, kiểm tra vùng hình chữ nhật `Mathf.Abs(x) <= halfWidth` kết hợp kiểm tra vận tốc rơi `linearVelocity.y < -5.5f`, và điều chỉnh độ sáng mượt bằng `Mathf.MoveTowards`.
* **Cân đối 3 ngọn núi lửa Map 4 (`BuildVolcanicCanyonBackground`):**
  * Thu nhỏ ngọn núi lửa chính (`GrandCentralToweringVolcano2D`) từ `32m × 15.8m` xuống **`18.5m × 13.4m`** (`sortingOrder = -13`) và căn lại quầng sáng, tia dung nham đúng đỉnh `summitY` mới.
  * Đưa 2 ngọn núi phụ lên lớp **`sortingOrder = -12`** đè nhẹ phía trước sườn dưới núi chính, trong đó núi bên trái giữ kích thước lớn hơn (`14.5m × 9.2m` tại `x = -10.8m`) còn núi bên phải thu nhỏ hơn (`10.6m × 6.6m` tại `x = +11.6m`) để tạo chiều sâu và sự tự nhiên.
* **Đệm nhảy chiến thuật rộng ~3.5× giữa Map 1 (`BuildCenterSuperJumpPad` & `ApplyBouncePad`):**
  * Lắp thêm `CenterCyberJumpPad` rộng `9.8m` (`3.5×` cột nhảy thường `2.8m`) ngay giữa mặt sàn `(0, groundY + 0.72f)` kèm hiệu ứng 5 dải sóng năng lượng trôi lên (`CenterJumpPadPulse`).
  * Khi đứng trên đệm (`|x| <= 4.9f, y <= -2.1f`), nhân vật được tăng `+48%` lực nhảy & `+16%` tốc độ; khi rơi nhanh chạm đệm (`linearVelocity.y < -5.5f`), hàm `ApplyBouncePad(12.2f)` đẩy nảy nhân vật bật lên và hồi 1 lần nhảy giữa không trung.
* **Lồng Kết Giới Huyết Nguyệt Map 2 (`BuildBloodMoonCageZone` & `BloodMoonCageAnimator`):**
  * Dựng 2 vách ngăn mờ không chặn va chạm tại đúng 2 ranh giới `x = -5.0f` và `x = +5.0f` cao `10.6m`, gắn 6 ấn phù Thái Cực xoay chậm theo 3 tầng độ cao, thanh vòm kết nối phía trên và phủ màn hào quang đỏ son–vàng bán trong suốt bên trong vùng `[-5m, +5m]`.
  * Script `BloodMoonCageAnimator` tự động tăng độ sáng rực của cả lồng kết giới mỗi khi có đấu thủ bước vào nhận buff (`+25% DMG, -2 HP/s`), giúp quan sát vùng chiến đấu cực kỳ trực quan.

---

### Thuật toán 28: Dải Sáng Vùng Buff Mờ Dần Lên Trời Map 2, Toàn Cảnh Dãy Núi Lửa Liền Khối 48m & Cột Khói Phễu Loe Rộng Map 4 (`ProceduralSprites.cs`, `ArenaBuilder.cs`)
* **Kiến thức cơ bản sử dụng:** Đường cong phân thức dạng $h(d) = \frac{H}{1 + k \cdot d^p}$ tạo dáng sườn núi cong võng tự nhiên không cắt cạnh, phép lấy cực đại `Mathf.Max` nối mượt nhiều đỉnh núi vào 1 bức ảnh duy nhất, và phép nội suy `Mathf.Lerp` kết hợp lệch ngang theo lũy thừa `Mathf.Pow(prog, 1.15f)` tạo cột khói hình phễu loe rộng.
* **Tinh gọn vùng Huyết Nguyệt & sửa đầu mái cong Đền Cổ Map 2 (`BuildBloodMoonCageZone` & `GetCurvedTempleRoof`):**
  * Gỡ bỏ toàn bộ thanh chắn trên, biểu tượng, thanh viền 2 bên và viền vàng mặt sàn; giữ lại vùng sáng `GetUpwardFadeGradient` (`10m × 18.5m`) pha sắc đỏ hồng nhạt hơn (`(0.95, 0.34, 0.28)`) và giảm độ đục lớp chân sàn (`alpha ≈ 0.12–0.15`) để vừa dễ nhận biết vùng buff vừa không che đục nền kiến trúc Đền Cổ.
  * Sửa hàm vẽ mái chùa `GetCurvedTempleRoof` bằng công thức độ dày thuôn dần về `0` tại hai đầu mái (`thickness = 0.74f * Pow(1 - dxNorm, 0.88f)`) kết hợp độ cong vểnh `eaveFlip`, giúp hai đầu mái đao vuốt nhọn cong vút tự nhiên, chấm dứt tình trạng bị cắt cụt thẳng đứng ở hai bên; đồng thời nâng nhẹ 2 bệ giữa (`y = 1.25m`), bệ đỉnh (`y = 3.55m`) và ấn Thái Cực (`y = 4.65m`) để thoát khỏi các tầng mái cong, cân đối hài hòa với chính điện.
* **Thác Nước Đêm Trăng Map 3 (`GetSilverNightMoon` & mây tầng cao):**
  * Vẽ riêng Mặt Trăng Bạc đêm (`GetSilverNightMoon`) đặt tại góc trên bên trái (`x = -11.4m, y = 8.4m`) kèm bầu trời đêm xanh thẫm, 26 ngôi sao nhỏ và bổ sung thêm 4 cụm mây tầng cao bên góc trên phải (`y = 7.3m–9.8m`) để khi nhân vật nhảy cao vẫn thấy bầu trời đầy đặn, giàu chiều sâu.
* **Toàn cảnh dãy núi lửa 2D liền khối & Mặt Trời Rực Cháy Map 4 (`GetVolcanicPanorama2D`, `GetBlazingVolcanicSun`):**
  * Vẽ toàn bộ núi lửa chính ở giữa và 2 dãy núi phụ bất đối xứng hai bên trên cùng 1 ảnh trải dài `48m`, loại bỏ 100% đường cắt cạnh.
  * Tự vẽ riêng **Mặt Trời Rực Cháy (`GetBlazingVolcanicSun`)** bằng tâm trắng–vàng chói chuyển sang vòng plasma cam rực và vành nhật hoa bốc lửa xoay chậm (`CosmicNebulaSpinner`) đặt nổi bật tại góc trên bên phải (`x = 8.2m, y = 5.75m`).
* **Cột khói buff dạng phễu loe rộng (`BuildThermalGeyserVent` & `VolcanicSmokePlumeAnimator`):**
  * Bỏ cột sáng dọc `GeyserUpdraftCoreGlow` và giảm nhẹ ánh cam miệng hố xuống `alpha ≈ 0.16`.
  * Dùng 14 đám khói chia 2 lớp sáng–tối (tương phản cao trên nền hẻm núi tối, `alpha` tới `0.88`): gom gọn tại miệng đá (`scaleX = 0.66`), càng bay lên cao càng mở rộng bề ngang (`scaleX → 3.45`) và tản ra hai bên thành hình phễu chữ V ngược, vẫn giữ kẹp đáy `minY >= scaleY * 0.45f + 0.05f` để không xuyên xuống sàn.

---

## PHẦN 3: BỘ CÂU HỎI PHẢN BIỆN THƯỜNG GẶP TỪ GIẢNG VIÊN & GỢI Ý TRẢ LỜI

1. **Câu hỏi 1: *"Tại sao dự án game của nhóm không cần dùng file ảnh PNG hay file nhạc MP3 bên ngoài mà vào game vẫn có đầy đủ 5 bộ Skin, 4 vũ khí, cổng Torii và âm thanh?"***
   * **Trả lời:** Nhóm áp dụng kỹ thuật **Procedural Generation (Khởi tạo thủ tục bằng thuật toán)**. Toàn bộ hình ảnh được vẽ bằng code thông qua mảng 1 chiều `Color[]` trong file `ProceduralSprites.cs` (sử dụng phương trình đường tròn, hàm bậc 2, phép chia dư và hàm lượng giác). Tương tự, toàn bộ 15 hiệu ứng âm thanh và 6 bản nhạc nền được tổng hợp trực tiếp trên mảng `float[]` bằng sóng hình sin và nhiễu trong `ProceduralAudio.cs`. Cách làm này giúp dự án cực nhẹ và vận dụng trực tiếp kiến thức **Mảng & Hàm** của môn Nhập môn CNTT.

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

9. **Câu hỏi 9: *"Làm sao game phát được nhạc nền riêng cho từng bản đồ mà vẫn không cần chép file nhạc MP3 nào vào thư mục dự án?"***
   * **Trả lời:** Trong `ProceduralAudio.cs`, nhóm dùng một mảng số thực `float[] samples` dài `6.4 giây` kết hợp các mảng tần số nốt nhạc (tính bằng Hz) và vòng lặp `for` chạy hàm sóng lượng giác `Mathf.Sin()`. Mỗi bản đồ có mảng nốt và nhịp trống riêng (ví dụ Đền Cổ dùng thang âm 5 nốt phương Đông, Thác Nước dùng nhiễu làm mượt tạo tiếng suối chảy). Cuối cùng, nhóm đặt `_bgmSource.loop = true` để đoạn nhạc tự lặp lại mượt mà và tự chuyển bài mỗi khi người chơi đổi sang bản đồ khác.

10. **Câu hỏi 10: *"Tại sao chế độ Luyện Tập không bị hết giờ hay K.O., và làm sao đổi nhanh bản đồ hay chế độ Bot ngay khi đang chơi?"***
    * **Trả lời:** Nhóm dùng một biến cờ `bool isTrainingMode` để kiểm tra bằng câu lệnh `if`: trong `GameManager.Update()`, nếu `isTrainingMode == true` thì bỏ qua bước trừ thời gian và bỏ qua kiểm tra thắng/thua; trong `FighterController.TakeDamage()`, nhóm giữ máu luôn $\ge 1$ bằng `Mathf.Max(1, ...)` và tự hồi đầy máu/Mana sau `2.2 giây` đứng yên. Còn nút đổi Bot và đổi Bản đồ dùng đúng toán tử chia lấy dư `% 3` và `% 5` để xoay vòng qua các giá trị `enum` rồi gọi lại `RebuildArena()`.

11. **Câu hỏi 11: *"Làm sao nhóm khắc phục lỗi nhân vật lướt văng ra khỏi góc màn hình, và thanh Thể lực (`Stamina`) giải quyết bài toán cân bằng vũ khí tầm xa như thế nào?"***
    * **Trả lời:**
      * **Về chống văng khỏi sân:** Nhóm kết hợp 2 lớp bảo vệ: (1) Vật lý: hàm `BuildArenaSafetyBounds()` dựng khung rào 4 phía dày `6m` kèm trần chặn ở `y = 14.2m` cho cả 5 bản đồ; (2) Tọa độ: hàm `GetSafeTeleportX()` và `ClampWithinArenaBounds()` dùng `Mathf.Clamp` giữ tọa độ nhân vật luôn nằm gọn trong lòng sân `[-15.7m, +15.7m]`, kể cả khi dịch chuyển sau lưng đối thủ đang đứng sát tường.
      * **Về thanh Thể lực (`Stamina`):** Mỗi đòn đánh thường, đánh mạnh và cú lướt đều trừ điểm `currentStamina` (tối đa `100`, tự hồi `24 điểm/giây` sau `0.55 giây` nghỉ tay). Vũ khí tầm xa như **Long Thương** tiêu tốn nhiều thể lực nhất (`20` điểm đánh thường, `34` điểm đánh mạnh — tối đa 5 nhịp đâm là cạn sức), nên không thể đứng xa đâm khống chế vô hạn. Ngược lại, người chơi canh đúng **Đỡ Hoàn Hảo (`Perfect Parry`)** được thưởng ngay `+25` Thể lực để phản công.

12. **Câu hỏi 12: *"Khi vẽ nhiều hình ảnh có kích thước pixel khác nhau bằng code (`32px`, `128px`, `256px`), làm sao nhóm căn chuẩn tỷ lệ để thân Đền Cổ không bị lệch với mái ngói và nền trời tràn viền 4 phía không bị hở khung đen?"***
    * **Trả lời:** Vì Unity quy ước `100 pixel = 1 mét`, nhóm viết hàm dùng chung `SetSpriteWorldSize(obj, sprite, worldW, worldH)` chia kích thước mét mong muốn cho kích thước gốc `(sprite.rect.width / 100f)` để gán chính xác `localScale`. Nhờ vậy phần thân đền, cột gỗ, ban công, mái ngói và mặt sàn luôn khớp khít theo mét thực tế. Để tạo hiệu ứng tràn viền 4 phía, nhóm tạo tấm bầu trời 3 màu đặc hoàn toàn (`alpha = 1`) rộng `92m × 52m`, dùng gradient mờ dần lên trên (`GetUpwardFadeGradient`) để xóa vạch cắt ngang, kéo lớp chân sàn sâu `16m` xuống đáy và bỏ các khối tường chắn đặc hai bên.

13. **Câu hỏi 13: *"Tại sao cột khói núi lửa không đâm xuyên xuống chân map và tại sao hàm `Mathf.Pow(1f - t, 2.2f)` từng gây ra lỗi `NaN`?"***
    * **Trả lời:**
      * **Với cột khói núi lửa (`VolcanicSmokePlumeAnimator`):** Mỗi đám khói được đặt bên trong đối tượng gốc tại mặt đất (`groundY + 0.70m`) và luôn bắt đầu ở độ cao nhỏ nhất `minY = Mathf.Max(0.24f, scale * 0.45f + 0.04f)` (tâm khói luôn cao hơn bán kính của chính nó cộng thêm lề an toàn), nên mép dưới của đám khói không bao giờ vượt xuống dưới mặt sàn khi phóng to và bay lên.
      * **Với lỗi `NaN` ở vòng sóng xung kích (`AnimateRingLayer`):** Trong toán học số thực, lũy thừa bậc thập phân của một số âm (như `(-0.01)^2.2`) không xác định nên máy tính trả về `NaN`. Khi thời gian trôi vượt nhẹ `duration` ở khung hình cuối, `1f - elapsed / duration` trở thành số âm. Chỉ cần bọc bằng `Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration))` để đảm bảo `t` luôn nằm trong đoạn `[0, 1]` là lỗi biến mất hoàn toàn.

14. **Câu hỏi 14: *"Trong Unity IMGUI (`OnGUI`), tại sao bật cửa sổ Sổ tay ở phía trên nhưng bấm chuột lại bị dính vào menu phía sau, và nhóm đã xử lý thế nào?"***
    * **Trả lời:** Trong `OnGUI()`, thứ tự vẽ từ trên xuống dưới quyết định ai nhận sự kiện chuột trước: menu nền vẽ trước nên sẽ "ăn" luôn sự kiện `MouseDown` và `ScrollWheel` trước khi hàm vẽ Sổ tay kịp chạy. Để giữ menu nền vẫn hiển thị đẹp phía sau mà không bấm xuyên qua được (đồng thời không gây lỗi lệch khung `GUILayout`), khi `showGuidebook == true` nhóm lưu lại biến `Event.current.mousePosition`, tạm dời tọa độ chuột ra `(-99999, -99999)` và tắt `GUI.enabled = false` lúc vẽ menu nền, sau đó khôi phục lại tọa độ chuột thật rồi mới vẽ Sổ tay phía trên cùng. Nhờ vậy 100% thao tác click và cuộn chuột đều chỉ ưu tiên cho Sổ tay.

15. **Câu hỏi 15: *"Làm sao Đệm nhảy trung tâm Map 1 giúp người chơi nhảy cao và nảy lên khi rơi mà không làm nhân vật bị nảy liên tục khi đang đứng giao chiến bình thường?"***
    * **Trả lời:** Nhóm tách rõ hai điều kiện bằng câu lệnh `if`: khi đứng bình thường trong vùng đệm (`|x| <= 4.9m`), nhân vật chỉ được cộng hệ số lực nhảy `jumpMultiplier = 1.48f` (nên vẫn di chuyển và đánh mặt đất bình thường, chỉ khi bấm Nhảy mới phóng cao vượt trội). Còn cơ chế bật nảy tự động `ApplyBouncePad(12.2f)` chỉ kích hoạt khi vận tốc dọc đang rơi xuống đủ mạnh (`_rb.linearVelocity.y < -5.5f`), nhờ vậy đi bộ qua đệm không bị nảy ngoài ý muốn nhưng rơi từ trên bệ cao xuống sẽ bật nảy lại rất mượt.
