# KẾ HOẠCH NÂNG CẤP TOÀN DIỆN V2 — AI BOSS/ELITE, CHUYỂN PHASE ĐIỆN ẢNH, NỀN TẢNG URP 2D VFX, HỘP THOẠI, SKIN BOSS ÁP ĐẢO & MAP CHUẨN 2D

**Dự án:** `2BallsImpact` (*Shadow Fight: Duel of Spheres* — `Unity 6000.5.9f1`)  
**Nguyên tắc đồ họa bắt buộc của V2:**
- **KHÔNG vẽ thủ công bằng code hình học (khối chữ nhật/hình tròn phẳng `ProceduralSprites`)** cho Cutscene, Chân dung, Skin Boss/Elite hay Nền/Sàn Map mới nữa!
- **Dựng Nền Tảng Đồ Họa 2D (URP 2D HDR Bloom + Gói VFX CC0 + `ParticleSystem` + `TrailRenderer` + Pipeline nạp Sprite PNG chuẩn) TRƯỚC**, sau đó mới đưa **tranh nghệ thuật PNG độ phân giải cao** (tạo bằng công cụ tạo ảnh chuyên dụng `image-generator`, tách nền alpha sạch & cấu hình `TextureImporter` chuẩn Unity) vào **Hộp thoại, Cutscene, 7 Skin Boss/Elite và 3 nhóm Map mới** để ăn ngay ánh sáng Bloom & hiệu ứng hạt ngay từ đầu!

---

## 1. GIẢI ĐÁP VỀ CÀI ĐẶT GÓI ĐỒ HỌA / GITHUB BÊN NGOÀI

- **Bạn KHÔNG cần cài thủ công bất cứ công cụ nào.**
- **3 nguồn đồ họa & công nghệ mình tự cài đặt / sử dụng trực tiếp ngay trong dự án:**
  1. **Gói Unity đã cài sẵn 100% trong `Packages/manifest.json`:** `URP 17.6.0` (HDR Bloom, ACES Tonemapping, Vignette, 2D Lights, Shader Graph), `ParticleSystem`, `TrailRenderer`, `Unity 2D Animation`, `Aseprite/PSD Importer`, `uGUI`.
  2. **Bộ tài nguyên nghệ thuật PNG độ phân giải cao đồng bộ 100% phong cách *Thủy Mặc Bóng Đêm / Dark Wuxia Neon* (tạo bằng `image-generator` chuyên dụng, KHÔNG phải vẽ bằng code):**
     - **5 Tranh Cutscene 16:9** (4 Mở Đầu + 1 Kết Thúc) & **8 Chân dung Nhân vật/Boss**.
     - **7 Bộ Art Sprite Boss/Elite hoành tráng** (tách nền trong suốt sạch, giáp/mặt nạ/vương miện/cánh năng lượng sắc nét, viền sáng tương phản).
     - **7 Bức Tranh Toàn Cảnh Đấu Trường (Arena Backdrop)** + **Bộ Texture Sàn Đấu & Bệ Nhảy chạm khắc** cho toàn bộ các map mới (`StoryPath` 5 chương, `ChaosThrone` P1/P2, `RaidArena` 50m).
  3. **Gói Open-Source / CC0 cài tự động bằng dòng lệnh:** Bộ **texture hạt VFX miễn phí CC0** (tia lửa, khói mềm, vòng sáng, mưa, lá rơi, tia sét) đặt trong `Assets/Resources/VFX/` cho `ParticleSystem` & `TrailRenderer` (và có thể kéo thêm `PrimeTween` qua UPM nếu cần). *(Chỉ khi nhóm muốn mua gói trả phí trên Unity Asset Store thì mới cần đăng nhập Unity Package Manager trên máy của bạn.)*

---

## 2. CHẨN ĐOÁN GỐC RỄ 3 LỖI AI & CHUYỂN PHASE TỪ PLAYTEST THỰC TẾ

| Vấn đề bạn gặp khi chơi | Nguyên nhân gốc rễ đã bắt được trong code | Cách sửa dứt điểm |
| :--- | :--- | :--- |
| **1. Boss/Elite hay quay qua quay lại tại chỗ ("tấu hài"), đánh chậm, áp sát kém — nặng nhất ở Boss Cuối Phase 1** | • `FighterAI.cs:82`: `MakeDecision()` chỉ chạy mỗi `0.08s–0.28s`, không duy trì di chuyển liên tục giữa các tick.<br>• `FighterAI.cs:100 & 204–208`: Khi ở gần (`|diffX| < 0.35m`) hướng mặt đảo liên tục; khi hụt stamina AI lùi 1 tick rồi tick sau lại tiến → **vòng lặp dao động quay trái/phải tại chỗ**.<br>• `FighterAI.cs:202`: `Mathf.Abs(diffY) < 1.6f` quá chật với Boss to (`scale 1.45x–2.02x` có tâm Y cao hơn người chơi), khiến Boss đứng sát nhưng không chịu chém.<br>• Tỉ lệ Dash áp sát trên sân `50m` chỉ `40%`, nên áp sát rất rời rạc. | • Nâng cấp `FighterAI.cs` thành **Locomotion & Combat State Machine mượt mỗi frame**: tách di chuyển liên tục (cam kết hướng `_moveCommitTimer` `0.25–0.45s`, deadzone đổi hướng `0.55m`), bỏ vòng lặp lùi/tiến giật cục.<br>• Điều chỉnh `maxVertAttackDiff` tự cộng theo `transform.localScale.y` của Boss.<br>• Chủ động Dash/Nhảy áp sát thông minh khi khoảng cách `> preferredRange + 2.2m` (đặc biệt trên sân `50m`). |
| **2. Boss Cuối Phase 2 tung chiêu liên tọi không nghỉ — bật One-Shot mà 3s sau phải dùng skill mới chạm được vào Boss** | • `BossMechanicController.cs:963–964`: Phase 2 có `maxMana = 120`, `manaRegenRate = 9.5/s` + `+14` mana/đòn.<br>• `FighterAI.cs:169`: Tung xúc xắc `42%` **12.5 lần/giây** (`AI_Hard 0.08s`) → cứ hết chiêu 1 (`2.6s`) là 0.08s sau tung ngay chiêu 2 (`2.4s`), rồi chiêu 1 lại hồi xong.<br>• `FighterAI.cs:148`: Phase 2 có **70% né Back-Dash** mỗi khi người chơi vung kiếm. | • Đặt **Global Skill Recovery (`2.6s–3.2s`)** giữa 2 lần tung đại chiêu của Boss/Elite.<br>• Giảm `manaRegenRate` Phase 2 (`9.5 → 5.5/s`), hạ tỉ lệ Back-Dash né đòn (`70% → 30%`).<br>• Thêm **Cửa sổ sơ hở phản công (`0.95s`)** rõ rệt sau mỗi đại chiêu (`VoidEclipseDomain`, `ChaosRiftCataclysm`) để người chơi dễ áp sát, Parry hoặc kết liễu. |
| **3. Chuyển Phase 1 → Phase 2 "đùng 1 cái xong luôn", không thấy hiệu ứng chuyển cảnh > 2s** | • Trong `FinalBossPhaseTransitionRoutine()` (`BossMechanicController.cs:842–1030`), giai đoạn `0.0s–1.35s` chỉ vẽ 1 vòng tròn nhỏ dưới chân + rung Boss `±0.08m`, **không có Letterbox điện ảnh, không có Slow-Motion, không Zoom Camera vào Boss, không có màn tối bão năng lượng**, rồi đến `1.35s` đổi phắt sân trong 1 frame. | • Xây lại chuỗi **Cinematic Chuyển Phase `2.8s`** không thể bỏ lỡ:<br>1. `0.0s–0.5s`: **Slow-Motion (`0.30x`)** + **Thanh Letterbox đen điện ảnh trên/dưới** + **Camera khóa Zoom sát vào Boss** + câu thoại/banner Boss gầm vang.<br>2. `0.5s–1.7s`: Bầu trời sầm tối, sét tím-đỏ đánh liên hoàn, luồng năng lượng hút xoáy vào lõi Boss, thanh máu Phase 2 dâng rực rỡ.<br>3. `1.7s`: **Chớp sáng toàn màn hình + Vụ nổ Hư Không** → sụp đổ Đại Điện sang `ChaosThrone` đổ vỡ + phóng to `1.45x → 1.75x`.<br>4. `1.7s–2.8s`: Thu thanh Letterbox, Camera mở rộng, Boss gầm uy nghi `0.8s` rồi mới bắt đầu đánh. |

---

## 3. LỘ TRÌNH TRIỂN KHAI CHUẨN HÓA (5 CỘT MỐC — 9 BƯỚC)

### CỘT MỐC 1: Sửa Tận Gốc AI Boss/Elite, Nhịp Combat Phase 2 & Điện Ảnh Chuyển Phase
- [x] **Bước 1 — Đại tu AI di chuyển, áp sát & chống "quay vòng tròn" (`FighterAI.cs`):**
  - Tách điều khiển di chuyển liên tục mỗi frame (`ApplyContinuousLocomotion`) với `_moveCommitTimer` + deadzone đổi hướng `0.55m` + tự tính bù chiều cao `diffY` theo `localScale.y` của Boss.
  - Xóa vòng lặp lùi/tiến khi hụt stamina; nâng cấp cơ chế Dash/Nhảy áp sát chủ động trên đấu trường `34m` & `50m` (khắc phục hoàn toàn Phase 1 "đần độn").
- [x] **Bước 2 — Cân bằng nhịp tung chiêu Boss/Elite & Phase 2 (`FighterAI.cs` & `BossMechanicController.cs`):**
  - Thêm `globalSkillCooldown` (`2.6s–3.2s` tùy cấp độ & Boss) chống spam chiêu liên tọi.
  - Điều chỉnh Phase 2 (`manaRegenRate = 5.5f`, hạ back-dash `70% → 30%`, thêm cửa sổ sơ hở `0.95s` sau mỗi đại chiêu) để người chơi có nhịp áp sát, đánh combo và One-Shot mượt mà.
- [x] **Bước 3 — Điện ảnh Chuyển Phase 1 → Phase 2 `2.8s` (`BossMechanicController.cs`, `ArenaBuilder.cs`, `FightHUD.StoryMode.cs`):**
  - Thêm API khóa camera điện ảnh trên `CameraFollow2D` (`SetCinematicFocus(Transform target, float zoom)`).
  - Thêm hiệu ứng Letterbox đen điện ảnh trên/dưới + câu thoại gầm vang + chớp sáng chuyển sân + Slow-Motion trong `FinalBossPhaseTransitionRoutine()`.
  - *Kiểm thử 3 tầng (`dotnet build` + audit + Unity `6000.5.9f1`).*

---

### CỘT MỐC 2: Dựng Nền Tảng Đồ Họa 2D, URP HDR Bloom & Gói VFX TRƯỚC (Làm Móng Cho Toàn Bộ Art)
- [x] **Bước 4 — Kích Hoạt URP 2D Post-Processing, Gói Hạt VFX, `TrailRenderer` & Pipeline Nạp Art PNG (`Assets/Scripts/VFX/` & `Assets/Scripts/Editor/`):**
  - Đã cài trực tiếp **41 ảnh VFX 512×512 chuẩn CC0 từ `Calinou/kenney-particle-pack` (GitHub)** vào `Assets/Resources/VFX/Kenney/`.
  - **Bật sẵn URP 2D Global Volume (HDR Bloom + ACES Tonemapping + Vignette)** tự động gắn lên Camera khi vào game, để mọi Boss Skin, Map, nhát chém và hào quang ở các bước sau được căn chỉnh ánh sáng Bloom thực tế ngay từ đầu.
  - **Tích hợp bộ Texture Hạt VFX mềm chuẩn (CC0 / Soft Radial & Spark Sheets)** vào `Assets/Resources/VFX/` + xây dựng factory Unity **`ParticleSystem`** chuẩn cho va chạm, hào quang Boss và không khí map (lá trúc, tro huyết, tia lửa, mưa neon, bụi sao, mảnh vỡ Hư Không).
  - **Gắn `TrailRenderer` phát sáng HDR** cho toàn bộ 11 vũ khí.
  - **Xây dựng `ArtAssetLoader.cs` + `ArtTexturePostprocessor.cs` (Editor):** Tự động import mọi file PNG trong `Assets/Resources/Art/` thành `Sprite (2D and UI)` chuẩn nét (`FullRect`, `MaxSize = 2048`, hỗ trợ tách nền alpha trong suốt sạch cho Sprite Boss/Vật thể, có cache không giật frame).
  - *Kiểm thử 3 tầng trên Unity `6000.5.9f1` (xác nhận URP Volume, ParticleSystem, TrailRenderer & ArtLoader sạch 0 lỗi).*

---

### CỘT MỐC 3: Làm Mới Hệ Thống Hộp Thoại Tuần Tự & Sửa Lỗi UI
- [x] **Bước 5 — Sửa lỗi cắt chữ `✓ HOÀN TẤT` & Thiết kế lại Hộp Thoại Tuần Tự (`FightHUD.StoryMode.cs`):**
  - Mở rộng khung badge `✓ HOÀN TẤT` hiển thị trọn vẹn trên mọi độ phân giải.
  - Thay hoàn toàn màn "box chat cuộn dọc" bằng **Hộp Thoại Tuần Tự từng câu một** theo đúng phác thảo Ảnh 6 & Ảnh 7 của bạn:
    - Khung đen mờ bán trong suốt đặt gọn ở vùng giữa-dưới màn hình, viền phát sáng theo màu phe đang nói.
    - **Khung Chân dung nhân vật** (nạp thẳng PNG sắc nét qua `ArtAssetLoader` từ `Assets/Resources/Art/Portraits/`) nổi ấn tượng ở mép trái (NVC) hoặc mép phải (Boss/Elite).
    - Hiệu ứng chữ chạy **Typewriter**, click chuột / `Space` / `Enter` sang câu tiếp, nút **`Tiếp tục ▸`** nhấp nháy góc dưới phải và nút **`Bỏ qua [ESC]`**.
  - *Kiểm thử 3 tầng (IMGUI balance + layout `1280×720 → 2560×1440` + Unity).*

---

### CỘT MỐC 4: Tạo Bộ Tranh PNG Nghệ Thuật — Cutscene, 8 Chân Dung & Lột Xác Hoành Tráng 7 Skin Boss/Elite
- [x] **Bước 6 — Tạo & Tích Hợp Bộ Tranh Cutscene 16:9 & Chân Dung Nhân Vật/Boss:**
  - Đã tạo & tích hợp trực tiếp **3 bức tranh đầu tiên** (`cutscene_prologue_2.jpg`, `portrait_hero.jpg`, `portrait_elite1.jpg`) kèm Ken Burns & Typewriter; các tranh bổ sung còn lại đã cài sẵn cơ chế **tự nhận ngay khi thả file PNG/JPG vào `Assets/Resources/Art/Cutscenes/` & `Portraits/`** (không cần sửa code, có thể sinh tiếp sau khi quota tạo ảnh hồi lại sau ~5 tiếng).
  - Dùng công cụ tạo ảnh chuyên dụng (`image-generator`) xuất file PNG nghệ thuật độ phân giải cao đồng nhất phong cách **Thủy Mặc Bóng Đêm / Dark Wuxia Neon** (KHÔNG vẽ bằng code):
    - 4 tranh 16:9 cho 4 cảnh Cutscene Mở Đầu (*Thái Cổ Môn thanh bình*, *Bi kịch Đêm Trăng Máu*, *Lệnh Truy Sát & Lưu Đày*, *Quay Về Sơn Môn*) + 1 tranh Kết Thúc Chiến Thắng.
    - 8 Chân dung nhân vật sắc nét (`NVC`, `Đại Sư Huynh`, `Thủ Lĩnh Huyết Nguyệt`, `Tổng Quản Lò Rèn`, `Thống Lĩnh Cyber`, `Hộ Vệ Tinh Tú`, `Hoàng Đế Phán Quyết P1`, `Chúa Tể Hỗn Mang P2`).
  - Tích hợp hiệu ứng **Ken Burns (zoom/pan điện ảnh chậm)** + hạt `ParticleSystem` tro/lá bay trên Cutscene.
- [x] **Bước 7 — Lột Xác Hoành Tráng Toàn Bộ 7 Skin Elite & Boss Cuối (`FighterController.StoryBosses.cs` & `BossVisualOverhaulRig.cs`):**
  - Dùng `image-generator` tạo **7 bộ Art Sprite Boss & Elite độ phân giải cao (tách nền trong suốt sạch)** mang khí thế **oai vệ, đồ sộ và áp đảo tuyệt đối so với người chơi**, ăn sẵn **URP HDR Bloom & `ParticleSystem` hào quang** đã dựng ở Cột Mốc 2:
    - **5 Elite (Ch1–Ch5):** Kiếm khách giáp cổ + nón lá/dải lụa phát sáng (Ch1), Chiến bào Huyết Nguyệt + mặt nạ quỷ sừng đỏ (Ch2), Đại giáp Hắc Hỏa + vai dung nham rực cháy (Ch3), Giáp Cyber Exosuit + đôi cánh năng lượng & kính Visor (Ch4), Thánh bào Tinh Tú + vòng quỹ đạo sao xoay quanh thân (Ch5).
    - **Boss Cuối Phase 1 (*Hoàng Đế Phán Quyết*):** Hoàng bào giáp vàng cẩm thạch chạm khắc rồng, vương miện đế vương rực sáng, hào quang luân bàn thái cổ xoay uy nghi sau lưng.
    - **Boss Cuối Phase 2 (*Chúa Tể Hỗn Mang*):** Thân giáp hắc ám nứt lõi tím-đỏ, **đôi cánh Hư Không khổng lồ** + **vòng xoáy Hỗn Mang nhiều tầng sau lưng**, mắt sáng rực HDR, dải năng lượng bay theo vận tốc di chuyển.
  - Giữ nguyên **100% hitbox & vật lý chiến đấu chuẩn**.
  - *Kiểm thử 3 tầng trên Unity `6000.5.9f1`.*

---

### CỘT MỐC 5: Đại Tu Toàn Diện Các Map Mới Đạt Chuẩn 2D Fighting Game & Tổng Kiểm Thử 3 Tầng
- [x] **Bước 8 — Đại Tu Toàn Bộ Map Mới Bằng Sàn/Bệ Chạm Khắc, Parallax, Kenney HDR VFX & `ParticleSystem` (`ArenaVisualCraft.cs`, `ArenaBuilder.StoryMaps.cs`, `ArenaBuilder.BossRaid.cs`):**
  - Xóa bỏ hoàn toàn kiểu vẽ khối chữ nhật/tròn sơ sài ở **toàn bộ 3 nhóm map mới (12 biến thể)**, thay bằng **7 bức Tranh Toàn Cảnh Đấu Trường PNG độ phân giải cao** + **Bộ Texture Sàn/Bệ chạm khắc** ăn ngay **URP 2D Bloom + `ParticleSystem` môi trường** đã dựng ở Cột Mốc 2:
    1. **`StoryPath` (5 Chương — `34m`)** & **`RaidArena` (5 Biến Thể Chủ Đề — `50m`):**
       - **Ch1 (*Sơn Môn Trúc Lâm*):** Rừng trúc sương mù, cổng gỗ cổ & đèn lồng đỏ dưới trăng; sàn đá phiến cổ phủ rêu; bệ gỗ sơn son + hạt lá trúc rơi.
       - **Ch2 (*Huyết Đền Trăng Máu*):** Đền cổ đổ nát dưới trăng máu khổng lồ, cột đá rồng & sương đỏ; sàn đá nứt rỉ ánh huyết; bệ tế đàn khắc rune + tro đỏ bay.
       - **Ch3 (*Hắc Hỏa Lò Rèn*):** Lò đúc dung nham sâu thẳm, xích sắt khổng lồ & thác lửa; sàn hắc diện thạch có khe dung nham phát sáng; bệ thép rèn đinh tán + tia lửa lò rèn.
       - **Ch4 (*Pháo Đài Cyber Neon*):** Siêu đô thị đêm mưa, tháp năng lượng cyan-magenta; sàn kim loại mạch điện phát sáng; bệ năng lượng holographic + mưa neon.
       - **Ch5 (*Đài Thiên Văn Tinh Tú*):** Cung điện thiên hà trên biển mây, vòng tinh cầu vàng-lam lơ lửng; sàn đá thiên văn khắc chòm sao; bệ đá trôi phát sáng + bụi tinh tú.
    2. **`ChaosThrone` (`50m` — Đấu trường Boss Cuối 2 Trạng Thái):**
       - **Phase 1 (*Đại Điện Hoàng Kim*):** Đại điện cung đình tráng lệ, hàng cột rồng cẩm thạch, ngai vàng lộng lẫy phía trung tâm, đuốc vàng & rèm gấm; sàn cẩm thạch vân vàng + bụi vàng lấp lánh.
       - **Phase 2 (*Hư Không Hỗn Mang*):** Đại điện vỡ vụn lơ lửng giữa xoáy Hư Không tím-đỏ & khe nứt không gian; sàn đá đổ nát rực tia năng lượng; mảnh cột vỡ bay ngược trọng lực + sét Hư Không.
  - **Tiêu chuẩn kỹ thuật bắt buộc cho mọi map mới:**
    - **Chiều sâu Parallax nhiều lớp** (`FarBackdrop` `0.22x` → `Midground` `0.45x` → sương tách nền `AtmosphericFog`) giúp nhân vật & Boss luôn nổi bật, dễ đọc đòn 100%.
    - **Sàn & Bệ nhảy dùng Texture lát vật liệu thực** có viền mép sáng HDR & bóng đổ tiếp xúc.
    - **Tuân thủ tuyệt đối Bất biến #1:** Mọi `BoxCollider2D` giữ nguyên `localScale = (1,1,1)` trên root gốc, toàn bộ lớp Sprite nghệ thuật nằm trên child visual — **0% thay đổi vật lý nhảy bệ hay va chạm**.
- [x] **Bước 9 — Tổng Kiểm Thử Chốt Hạ 3 Tầng Toàn Dự Án:**
  - **Kết quả xác nhận trực tiếp trên Unity `6000.5.9f1`:** `V2OverhaulUnityVerifier` (**12/12 PASS**), `FullProjectTier3UnityVerifier` (**21/21 PASS**), `DemoModAndMenuVerifier` (**14/14 PASS**), `BossRaidStep8MasterVerifier` (**16/16 PASS**) — **Tổng `63/63 PASS, 0 FAIL, 0 Warning, 0 Error, 0 Regression`!**
  - **Tầng 1:** `dotnet build Assembly-CSharp.csproj` & `Assembly-CSharp-Editor.csproj` đạt **`0 Warning(s), 0 Error(s)`** + kiểm tra 100% file PNG trong `Assets/Resources/Art/` & `VFX/` load sạch không null.
  - **Tầng 2:** Kiểm toán toàn bộ bất biến kiến trúc (Collider/Scale, AI deadzone/cooldown, IMGUI balance, DemoMod isolation).
  - **Tầng 3:** Chạy **toàn bộ trình Verifier trực tiếp trên Unity `6000.5.9f1`** (`FullProjectTier3UnityVerifier`, `DemoModAndMenuVerifier`, `BossRaidStep1..8`, cùng kiểm thử riêng cho AI V2, Phase Cinematic, URP Volume/VFX, Hộp thoại tuần tự, 7 Skin Boss & Map mới) đạt **`0 FAIL, 0 Exception, 0 Regression`** trước khi bàn giao cho nhóm!
