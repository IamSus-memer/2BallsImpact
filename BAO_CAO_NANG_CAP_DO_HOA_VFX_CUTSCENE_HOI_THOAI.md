# BÁO CÁO ĐÁNH GIÁ ĐỒ HỌA, HIỆU ỨNG, CUTSCENE, HỘP THOẠI & GIẢI PHÁP CÔNG CỤ / ASSET BÊN NGOÀI

**Dự án:** `2BallsImpact` (*Shadow Fight: Duel of Spheres* — `Unity 6000.5.9f1`)  
**Dựa trên:** 7 ảnh chụp kiểm thử trực tiếp trong game + khảo sát mã nguồn (`FightHUD.StoryMode.cs`, `FighterController.StoryBosses.cs`, `ProceduralSprites.cs`, `Packages/manifest.json`).

---

## 1. CHẨN ĐOÁN THỰC TRẠNG TỪ 7 ẢNH CHỤP THỰC TẾ

Các nhận xét từ đợt chơi thử trực tiếp của bạn **hoàn toàn chính xác**: phần lõi cơ chế chiến đấu đã chắc, nhưng lớp thể hiện thị giác đang bị chạm trần bởi giới hạn "vẽ mọi thứ bằng code C# thuần (`ProceduralSprites` + `OnGUI`)".

| Vấn đề ghi nhận qua ảnh | Vị trí trong mã nguồn | Nguyên nhân gốc rễ |
| :--- | :--- | :--- |
| **1. Lỗi cắt chữ `✓ HOÀN` (mất chữ `TẤT`) — Ảnh 1** | `Assets/Scripts/UI/FightHUD.StoryMode.cs` (dòng `492–497`) | Ô `Rect(cRect.xMax - 76f, ..., 68f, 20f)` quá hẹp nên IMGUI tự ngắt dòng `"TẤT"` xuống dưới và bị cắt mất chiều cao. |
| **2. Hộp thoại bị biến thành "box chat" cuộn dọc — Ảnh 2** | `Assets/Scripts/UI/FightHUD.StoryMode.cs` (`DrawStoryDialogueModal`, dòng `1318+`) | Toàn bộ mảng `StoryDialogueLine[]` được đổ ra cùng lúc thành danh sách thẻ dọc → mất hoàn toàn nhịp kịch tính, người chơi không bấm đọc từng câu một được. |
| **3. Cutscene mở đầu quá sơ sài — Ảnh 3, 4, 5** | `FightHUD.StoryMode.cs` (`DrawPrologue...`) + `ProceduralSprites.cs` | Tranh minh họa đang vẽ bằng vài hình tròn + thanh thẳng (vòng tròn đỏ + 1 đường gạch trắng; 1 chấm xanh + 6 que cam) — code hình học không thể thay thế tranh minh họa điện ảnh. |
| **4. Skin 5 Elite & Boss Cuối đơn giản, kém nổi hơn Người chơi** | `FighterController.StoryBosses.cs` (`BuildBossBrotherSkin`..`BuildBossVoidSovereignSkin`, dòng `528+`) | Ghép từ vài `RoundedRect`/`Circle`/`Ring` phẳng, không có **Outline sắc nét**, không có **HDR Bloom**, một số màu thân Boss quá tối (`0.02, 0.01, 0.05`) bị chìm vào nền tối nên thua độ nổi của nhân vật người chơi. |
| **5. Hiệu ứng VFX phẳng, thiếu độ "đã mắt"** | `ShadowVFXManager.cs` & `ShadowVFXManager.StoryVFX.cs` | Đang tạo từng `GameObject` + `Coroutine` di chuyển sprite hình học phẳng; **chưa dùng** `ParticleSystem`, `TrailRenderer`, `Shader Graph`, hay `HDR Bloom` dù dự án **ĐÃ CÀI SẴN** toàn bộ gói đó trong `Packages/manifest.json`! |

> **Phát hiện quan trọng từ `Packages/manifest.json`:**  
> Dự án Unity `6000.5.9f1` của bạn **ĐÃ CÀI SẴN** các gói cực mạnh nhưng hiện đang dùng **0%**:
> - `com.unity.render-pipelines.universal` (`17.6.0` — URP 2D: **HDR Bloom, 2D Lights, Shader Graph, Post-Processing**)
> - `com.unity.2d.aseprite` (`5.0.3` — nhập trực tiếp file `.aseprite` ra Sprite Sheet + Animation)
> - `com.unity.2d.psdimporter` (`14.0.3` — nhập trực tiếp file `.psd`/`.psb` nhiều lớp cho Skin Boss!)
> - `com.unity.2d.animation` (`15.1.0` — gắn xương 2D cho áo choàng, dải lụa, vũ khí)
> - `com.unity.modules.particlesystem` (`1.0.0` — hệ thống hạt chuẩn thương mại)
> - `com.unity.ugui` (`2.5.0` — Canvas UI sắc nét thay thế IMGUI cho hộp thoại & cutscene)

---

## 2. THIẾT KẾ LẠI HỆ THỐNG HỘP THOẠI THEO ĐÚNG MẪU ẢNH 6 & ẢNH 7

Thay vì đổ toàn bộ câu thoại thành 1 danh sách chat, ta nâng cấp thành **Hệ Thống Hội Thoại Tuần Tự (Visual Novel / Action RPG Dialogue)** — **tái sử dụng 100% kịch bản `StoryDialogueLine[]` sẵn có của 21 màn** mà không cần viết lại thoại:

### Cơ chế tương tác chuẩn
- Mỗi thời điểm chỉ hiển thị **đúng 1 câu thoại** với hiệu ứng chữ chạy **Typewriter** (kèm âm thanh `SoundType.TypewriterTick` nhẹ).
- **Click chuột / bấm `Space` / `Enter`:**
  - Nếu câu đang chạy chữ → hiện ngay hết câu hiện tại.
  - Nếu câu đã hiện đủ → chuyển sang câu tiếp theo (cho đến câu cuối thì hiện nút **`⚔️ BẮT ĐẦU TRẬN ĐẤU`** hoặc **`✓ TIẾP TỤC`**).
- Có nút nhỏ **`Bỏ qua [ESC]`** ở góc trên phải cho người đã chơi lại nhiều lần.

### 2 Phương án bố cục theo đúng ảnh tham khảo của bạn

| Kiểu bố cục | Mô tả chi tiết | Phù hợp nhất khi |
| :--- | :--- | :--- |
| **Kiểu A — Khung Đen Mờ Đáy Màn Hình (Nâng cấp từ Ảnh 6)** | • Nền đen mờ bán trong suốt (`rgba(6, 8, 14, 0.88)`) đặt sát đáy màn hình (`h ≈ 155–185px`), giữ trọn khung cảnh đấu trường & 2 nhân vật đứng đối mặt phía trên.<br>• **Chân dung nhân vật (Portrait PNG hoặc Live Camera Avatar)** nổi ở mép trái (NVC) hoặc mép phải (Elite/Boss) — người không nói tự làm tối nhẹ.<br>• Viền sáng mỏng đổi theo màu phe đang nói + tên/danh hiệu nổi bật + mũi tên **`Tiếp tục ▸`** nhấp nháy ở góc dưới phải. | Đối thoại trước & sau trận ngay trên đấu trường (không che nhân vật đang đứng thế thủ trên sàn). |
| **Kiểu B — Thanh Thoại Nổi Giữa Màn Hình (Theo phác thảo Ảnh 7 của bạn)** | • Làm tối nhẹ nền phía sau bằng lớp phủ vignette (`alpha 0.45`).<br>• Đặt 1 thanh thoại đen mờ rộng `~72%` màn hình ở vị trí **giữa / giữa-dưới**, có **khung tròn/bán thân Chân dung nhân vật (`NVC` / `Boss`)** cắt tràn nhẹ ra mép trái giống nét phác đỏ ở Ảnh 7, tên nhân vật nằm góc trên trái, 2–3 dòng thoại rõ ràng, và nút **`Tiếp tục ▸`** nổi ở góc dưới phải. | Các đoạn thoại kịch tính (Boss Cuối xuất hiện, chuyển Phase 2, hoặc màn Cutscene mở đầu/kết thúc) tạo điểm tập trung thị giác tuyệt đối. |

> **Đề xuất:** Dùng **Kiểu B (nổi bật + chân dung tràn viền trái/phải)** cho lời thoại Intro/Victory Boss & Cutscene, hoặc cho phép chọn 1 kiểu thống nhất toàn game (Kiểu B rất hợp phong cách bóng đêm hiện đại của *Shadow Fight: Duel of Spheres*!).

---

## 3. CÁC CÔNG CỤ, GÓI MỞ RỘNG & REPO BÊN NGOÀI PHÙ HỢP NHẤT VỚI DỰ ÁN

Bạn hoàn toàn **không nên** ép AI tự vẽ tranh/skin bằng code C# `Texture2D.SetPixel`. Thay vào đó, hãy kết hợp **4 nhóm công cụ/tài nguyên miễn phí & tương thích trực tiếp Unity 6** dưới đây — chất lượng hình ảnh sẽ tăng vọt từ "prototype hình học" lên ngang tầm **game Indie thương mại (*Hollow Knight / Dead Cells / Nine Sols*)**:

### Nhóm 1 — Tạo Tranh Cutscene, Chân Dung & Skin Boss/Elite (Art Pipeline)

| Công cụ / Nguồn | Miễn phí? | Dùng để làm gì trong `2BallsImpact`? | Cách tích hợp vào Unity |
| :--- | :---: | :--- | :--- |
| **AI Image Generation** *(tích hợp sẵn `image-generator` ngay tại đây, hoặc **Leonardo.ai**, **Recraft.ai**, **Flux**, **Midjourney**)* | Có gói Free / Có sẵn ngay | • Tạo **4–10 bức tranh 16:9 phong cách Thủy Mặc Bóng Đêm / Dark Wuxia Neon** thay thế hoàn toàn Cutscene Mở Đầu & Kết Thúc.<br>• Tạo **8 Chân dung bán thân (Portrait)** cho NVC, 5 Elite, Boss Cuối P1 & P2.<br>• Tạo **Bộ phận Skin Boss độ phân giải cao** (vương miện, mặt nạ, giáp vai, cánh/hào quang, vũ khí thần binh) & **Hậu cảnh 8 Map Parallax**. | Xuất PNG độ phân giải cao → tách nền trong suốt bằng **Photopea / Krita / remove.bg** → đặt vào `Assets/Resources/Art/` để code tự động nạp (`Resources.Load<Sprite>`) có fallback về `ProceduralSprites` nếu thiếu file! |
| **Aseprite** (hoặc **LibreSprite** mã nguồn mở miễn phí) | LibreSprite: 100% Free | Vẽ & chỉnh sửa **Sprite Sheet hiệu ứng chém (Slash 6–8 frame)**, ngọn lửa, sấm sét, tinh chỉnh viền & hoạt ảnh Boss. | Kéo thẳng file `.aseprite` vào Unity — gói **`com.unity.2d.aseprite` đã cài sẵn** tự tạo Sprite Sheet + Animation Clip! |
| **Krita** / **Photopea** / **Figma** | 100% Free | • Cắt ghép Skin Boss thành nhiều lớp `.psd` (Thân, Giáp, Mũ, Áo choàng, Vũ khí).<br>• Thiết kế **khung hộp thoại cổ phong bóng đêm** (PNG 9-slice) và icon kỹ năng/vũ khí cực sắc nét. | Kéo thẳng `.psd` vào Unity qua **`com.unity.2d.psdimporter` đã cài sẵn**; gắn xương 2D cho áo choàng bằng `com.unity.2d.animation`. |

### Nhóm 2 — Hiệu Ứng VFX, Ánh Sáng & Shader Cho Unity 6 URP 2D (Đổi Đời Đồ Họa Nhanh Nhất)

| Công cụ / Repo / Gói Asset | Nguồn & Bản quyền | Tác dụng trực tiếp cho game |
| :--- | :--- | :--- |
| **Unity URP 2D Post-Processing + 2D Lights + Shader Graph** | **Có sẵn 100% trong dự án** (`URP 17.6.0`) | • Bật **Global Volume → Bloom (HDR) + Tonemapping ACES + Vignette**: lập tức làm mọi vết chém, mắt Boss, tia Laser Cyber, Hư Không Tím, Lửa Lò Rèn phát sáng rực rỡ có chiều sâu.<br>• Dùng **Light 2D** gắn lên vũ khí, đòn đánh & Ngọc Sinh Khí để ánh sáng chiếu thật lên sàn đấu!<br>• Dùng **Shader Graph 2D** tạo hiệu ứng **Dissolve (tan rã)** khi Boss chuyển Phase 2 / tử trận, **Glitch** cho Cyber/Chaos, **Outline phát sáng** để tách rõ silhouette Boss khỏi nền tối. |
| **Kenney Particle Pack** (`kenney.nl/assets/particle-pack`) | **CC0 (Miễn phí thương mại 100%, không cần bản quyền)** | Bộ ~80 texture hạt siêu sạch (khói mềm, tia lửa, vòng sóng xung kích, hào quang, ngôi sao, tia chớp) → đưa thẳng vào Unity **`ParticleSystem`** thay cho hình vuông/tròn vẽ bằng code. |
| **Brackeys' Free VFX Bundle** (Itch.io) | **Miễn phí** | Bộ sprite sheet & particle texture chuyên cho game 2D indie (bụi nhảy, vụ nổ, tia phép, vết chém). |
| **Itch.io Free 2D Slash / Anime VFX Packs** *(tìm từ khóa `"free 2D slash effect sprite sheet"` trên Itch.io, chọn mục CC0 / Free)* | **Miễn phí** | Sprite sheet đường chém kiếm, chém trăng máu, sóng xung kích 6–12 frame mượt mà cho đòn đánh Katana, Huyết Nguyệt, Lưỡi Hái Hư Không. |
| **Unity URP 2D Free Shaders** *(Itch.io — bộ của **VOiD1 Gaming**: Free Dissolve / Sprite Blur / Hologram Shader URP; và GitHub chính chủ **Unity-Technologies/2D-URP-Sample**)* | **Miễn phí / Open-Source** | Drop-in Shader Graph chuẩn URP cho Sprite 2D (nháy trúng đòn, viền phát sáng, hòa tan khi chết, bóp méo không gian Elite 5). |
| **PrimeTween** *(GitHub Open-Source — zero allocation)* hoặc **DOTween (Free)** | **Miễn phí** | Tạo chuyển động mượt "có lực" (juice): hộp thoại trượt mượt & fade in/out, hiệu ứng Ken Burns (zoom/pan chậm) cho tranh Cutscene, rung khung khi Boss gầm, giật scale vũ khí khi chém. |

### Nhóm 3 — Giao Diện & Font Chữ Tiếng Việt

| Công cụ / Tài nguyên | Nguồn | Tác dụng |
| :--- | :--- | :--- |
| **Google Fonts (Tiếng Việt chuẩn):** *Be Vietnam Pro*, *Playfair Display*, *Noto Serif*, *Chakra Petch* (cho Cyber/UI) | **OFL (Miễn phí 100%)** | Thay font mặc định Unity → chữ Việt có dấu cực kỳ sắc nét, có khí chất võ hiệp / cyber, không bao giờ lỗi dấu hay vỡ nét. |
| **Unity Canvas (uGUI) + TextMeshPro** *(đã cài `com.unity.ugui`)* | **Có sẵn trong Unity 6** | Dùng cho **Hộp thoại mới** & **Cutscene Mở Đầu** để hỗ trợ đổ bóng chữ, ảnh chân dung cắt mặt nạ (Mask), khung 9-slice, hiệu ứng mở/đóng mượt mà (vẫn giữ nguyên các màn IMGUI khác hoạt động bình thường, chuyển dần không gây vỡ dự án). |

---

## 4. SO SÁNH PHƯƠNG ÁN NÂNG CẤP SKIN BOSS & ELITE (LÀM BOSS "OAI" HƠN NGƯỜI CHƠI RÕ RỆT)

Tại sao hiện tại Skin Boss nhìn thua người chơi? Vì người chơi là 1 khối tròn gọn + vũ khí rõ nét, còn Boss phóng to lên nhưng các phụ kiện vẽ bằng `RoundedRect` lại thưa và màu quá tối. Để Boss & Elite thực sự áp đảo về tạo hình, có **2 cấp độ nâng cấp** (có thể làm nối tiếp):

1. **Cấp 1 — Nâng cấp Kiến trúc Sprite Nhiều Lớp + HDR Glow (Làm nhanh bằng Code + Shader + PNG phụ kiện):**
   - Mỗi Boss có đủ **5 lớp thị giác tách bạch**:
     1. **Hào quang & Khí thế sau lưng** (`sortingOrder` thấp + `ParticleSystem` khí/lửa/lá bay liên tục + vòng bát quái/nhật thực xoay ngược chiều).
     2. **Áo choàng / Dải lụa / Cánh động** (phất phơ theo tốc độ di chuyển & hướng mặt).
     3. **Thân giáp có đường viền sáng (HDR Rim / Outline)** để thân Boss dù mặc giáp đen (*Thủ Lĩnh Huyết Nguyệt*, *Chúa Tể Hỗn Mang*) vẫn nổi bần bật khỏi nền tối!
     4. **Mặt nạ / Vương miện / Kính Visor / Sừng** vẽ bằng Sprite PNG độ phân giải cao (thay hình tam giác/chữ nhật phẳng).
     5. **Vũ khí kích thước đại + `TrailRenderer` phát sáng HDR** bám theo từng nhát chém.
2. **Cấp 2 — Thay bằng Bộ Sprite Vẽ / Tạo Ảnh Độc Quyền (PNG/PSD 2D):**
   - Dùng `image-generator` (ngay tại đây) hoặc Krita/Aseprite tạo **7 bộ nhân vật Boss/Elite dạng hình khối cầu cách điệu cao cấp** (hoặc bán thân/toàn thân phong cách bóng đêm *Shadow Fight* đồng bộ với nhân vật người chơi!) → đặt vào `Assets/Resources/Sprites/Bosses/`.
   - **Điểm cộng cực lớn về kỹ thuật:** Chỉ cần nâng cấp 1 lớp tải Sprite (`TryLoadCustomSprite("Bosses/BossEmperor")`) thì **toàn bộ Hitbox, AI, BossMechanic, Mạng LAN/Steam và Boss Raid giữ nguyên 100%, 0% rủi ro vỡ gameplay!**

---

## 5. LỘ TRÌNH NÂNG CẤP ĐỀ XUẤT (4 GIAI ĐOẠN — TỪ DỄ ĐẾN ĐỈNH CAO)

| Giai đoạn | Hạng mục cụ thể | Tác động nhìn thấy ngay | Độ khó / Rủi ro |
| :---: | :--- | :---: | :---: |
| **Giai đoạn 1**<br>*(Ưu tiên làm ngay)* | • Sửa ngay lỗi cắt chữ `✓ HOÀN TẤT` (`FightHUD.StoryMode.cs:497`).<br>• **Làm lại hoàn toàn Hộp Thoại Tuần Tự** (từng câu 1, chữ chạy Typewriter, bấm Click/`Space`/`Enter` tiếp tục, nút Bỏ qua, khung đen mờ + chân dung nhân vật theo đúng mẫu Ảnh 6/Ảnh 7).<br>• Bật **URP 2D Global Volume (HDR Bloom + ACES + Vignette)** + gắn `TrailRenderer` lên vũ khí. | **+60% cảm giác game thương mại ngay lập tức** | Thấp / Rủi ro cực thấp |
| **Giai đoạn 2**<br>*(Tranh Cutscene & Chân dung)* | • Dùng công cụ tạo ảnh (tích hợp sẵn `image-generator` hoặc nhóm tự vẽ) tạo **4 tranh 16:9 Cutscene Mở Đầu** + **1 tranh Kết Thúc** + **8 Chân dung (NVC + 5 Elite + Boss P1/P2)**.<br>• Nạp vào `Assets/Resources/Art/` + hiệu ứng trượt/zoom điện ảnh (Ken Burns) cho Cutscene. | **Xóa sổ hoàn toàn cảm giác "hình tròn + 6 que cam"** | Thấp / 0% ảnh hưởng gameplay |
| **Giai đoạn 3**<br>*(Lột xác 7 Skin Boss/Elite)* | • Thiết kế lại 7 Skin Boss (`BossBrother`..`BossVoidSovereign`) bằng **Sprite PNG độ phân giải cao + Viền phát sáng Outline + Hào quang ParticleSystem + Áo choàng động**.<br>• Phân tách rõ uy lực Boss > Elite > Creep > Người chơi. | **Boss & Elite ngầu vượt trội người chơi** | Trung bình / 0% phá hitbox |
| **Giai đoạn 4**<br>*(VFX Particle Pack & Hậu cảnh 8 Map)* | • Nhập **Kenney Particle Pack (CC0)** / **Brackeys VFX** thay dần các VFX coroutine cũ bằng `ParticleSystem` thật + thêm Shader **Dissolve / Glitch** khi Boss chuyển Phase 2.<br>• Thay hậu cảnh 8 đấu trường bằng tranh nền Parallax nhiều lớp. | **Chất lượng tiệm cận game Indie phát hành Steam** | Trung bình |

---

## 6. KHUYẾN NGHỊ BƯỚC TIẾP THEO

Bạn có thể chọn 1 trong 2 hướng triển khai ngay bây giờ:
1. **Làm nhanh trước khi push cho nhóm (Giai đoạn 1 + 2):** Mình có thể sửa ngay lỗi `✓ HOÀN TẤT`, làm lại **Hộp Thoại Từng Câu Một** đúng theo mẫu Ảnh 7 (khung đen mờ + chân dung + nút `Tiếp tục ▸`) **VÀ** tạo thử ngay bộ **4 tranh minh họa Cutscene Mở Đầu + 8 chân dung nhân vật/Boss** bằng `image-generator` để game lột xác rõ rệt trước khi gửi nhóm!
2. **Hoặc push bản hiện tại kèm file báo cáo này + `HUONG_DAN_AI_DEBUG_VA_CHINH_SUA.md`:** Để cả nhóm cùng xem, chọn phong cách Art thống nhất (Thủy mặc bóng đêm / Anime Neon / Pixel Art) rồi chia nhau tạo Asset trên Krita/Aseprite/Itch.io và ghép vào theo đúng lộ trình 4 giai đoạn ở trên.
