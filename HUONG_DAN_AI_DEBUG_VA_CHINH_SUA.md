# HƯỚNG DẪN QUY TRÌNH LÀM VIỆC, CHỈNH SỬA & DEBUG 3 TẦNG DÀNH CHO AI
**Dự án:** `2BallsImpact` (*Shadow Fight: Duel of Spheres*)  
**Engine:** `Unity 6000.5.9f1` (2D Fighting Game — Mirror Networking + FizzySteamworks/Steamworks.NET + KCP LAN)

> **DÀNH CHO AI ĐỌC FILE NÀY:**  
> Bạn đang tiếp quản việc bảo trì, tinh chỉnh và sửa lỗi cho dự án `2BallsImpact` dựa trên phản hồi playtest của nhóm trong file `FEEDBACK_NHOM_CAN_SUA.md`.  
> **BẮT BUỘC** đọc kỹ toàn bộ tài liệu này trước khi sửa bất kỳ dòng code nào, và tuân thủ nghiêm ngặt quy trình **Phân tích → Lập kế hoạch → Triển khai từng bước → Kiểm thử 3 Tầng (Mã nguồn + Thuật toán + Unity thực tế)**. Tuyệt đối **không** sửa ồ ạt, **không** đoán mò, và **không** báo hoàn thành nếu chưa có bằng chứng biên dịch `0 Warning / 0 Error` và kết quả kiểm thử.

---

## 1. BẢN ĐỒ KIẾN TRÚC MÃ NGUỒN (SỬA ĐÚNG FILE — KHÔNG ĐỤNG NHẦM)

| Phân hệ | Đường dẫn file chính | Trách nhiệm |
| :--- | :--- | :--- |
| **Enum, Luật Khóa & Sanitize** | `Assets/Scripts/Core/CombatEnums.cs` | `WeaponType` (11), `SkillId` (15), `SkinType` (12), `ArenaType` (8), bảng màu, hàm khóa đồ Boss Cuối & `SanitizeRaid*` |
| **Vòng lặp Trận đấu & Pause** | `Assets/Scripts/Core/GameManager.cs` | Quản lý Round/KO/Timer cho PvP/Story/Training, phím Pause (`ESC`/`P`), tách biệt luồng Boss Raid |
| **Đầu vào (Input)** | `Assets/Scripts/Core/InputHelper.cs` | Bọc đọc bàn phím thống nhất (New/Old Input System) |
| **Nhân vật & Chiến đấu lõi** | `Assets/Scripts/Fighters/FighterController.cs` | Di chuyển, nhảy kép (`jumpForce=15.5`, `gravityScale=3.6`), đánh thường/mạnh, Parry, Block, Dash, `TakeDamage`, đồng bộ Raid |
| **Chiêu thức Elite & Boss Cuối** | `Assets/Scripts/Fighters/FighterController.StoryBosses.cs` | Toàn bộ 25 chiêu & 9 thực thể bền vững của 5 Elite + Boss Cuối (`AstralAncientPillar`, `AstralTwinEntity`, `ForgeLavaZone`, `ChaosLaserWall`, `ImperialSwordEntity`, `CosmicWormholePair`, `BloodmoonHomingSword`, `AstralAnomalyField`, `EventHorizonProjectile`) |
| **AI Máy (Bot / Boss)** | `Assets/Scripts/AI/FighterAI.cs` | AI 3 cấp độ + hành vi Boss đa mục tiêu trong Boss Raid |
| **Vũ khí (11 loại)** | `Assets/Scripts/Weapons/WeaponDef.cs`<br>`Assets/Scripts/Weapons/WeaponVisualRenderer.cs`<br>`Assets/Scripts/Weapons/WeaponVisualRenderer.StoryWeapons.cs` | Chỉ số sát thương/tầm đánh (`WeaponData`) và dựng hình vũ khí thủ tục (`ProceduralSprites`) |
| **Chiêu thức (15 loại)** | `Assets/Scripts/Skills/SkillDef.cs` | Chỉ số Mana, Cooldown, mô tả (`SkillData`) |
| **Đạn & Hitbox bay** | `Assets/Scripts/Combat/CombatProjectile.cs` | Đạn tầm xa, kiểm tra `IsHostileTo` (tắt Friendly Fire trong Boss Raid) |
| **8 Đấu trường & Camera** | `Assets/Scripts/Arena/ArenaBuilder.cs`<br>`Assets/Scripts/Arena/ArenaBuilder.StoryMaps.cs`<br>`Assets/Scripts/Arena/ArenaBuilder.BossRaid.cs`<br>`Assets/Scripts/Arena/ArenaVisualCraft.cs` | 5 Map PvP `34m`, `StoryPath` (`34m`), `ChaosThrone` (`50m`, biến hình Phase 2), `RaidArena` (`50m`), `CameraFollow2D` (kèm `SetCinematicFocus`), Parallax + Sàn/Bệ chạm khắc V2 |
| **Cốt Truyện 21 Màn** | `Assets/Scripts/Story/StoryData.cs`<br>`Assets/Scripts/Story/StoryDatabase.cs`<br>`Assets/Scripts/Story/StoryProgressManager.cs`<br>`Assets/Scripts/Story/BossMechanicController.cs`<br>`Assets/Scripts/Story/StoryHealOrb.cs` | 15 Creep + 5 Elite + Boss Cuối 2 Phase (Cinematic chuyển Phase `2.85s`), thoại/cutscene, tiến độ lưu `PlayerPrefs`, cơ chế đặc trưng từng Boss, Ngọc Sinh Khí |
| **Chế độ Boss Raid (1–3P + Khán giả)** | `Assets/Scripts/Raid/BossRaidTypes.cs`<br>`Assets/Scripts/Raid/BossRaidManager.cs` | Scaling 6 Boss × 1P/2P/3P, Aggro 2.8s, Gục Ngã/Hồi Sinh 3.0s (3 lượt chung), Multi-Bar HP, thống kê đội |
| **Mạng Mirror (LAN & Steam 4P)** | `Assets/Scripts/Network/ShadowNetworkManager.cs`<br>`Assets/Scripts/Network/ShadowNetworkManager.BossRaid.cs`<br>`Assets/Scripts/Network/ShadowNetworkController.cs`<br>`Assets/Scripts/Network/RaidNetworkMessages.cs`<br>`Assets/Scripts/Network/BossRaidNetworkBridge.cs`<br>`Assets/Scripts/Network/SteamLobbyManager.cs` | Phòng 1v1 PvP & Phòng 4P Boss Raid thống nhất LAN/Steam, đồng bộ 30Hz/15Hz/10Hz, 25 VFX, 10 Visual Proxies |
| **Giao diện IMGUI** | `Assets/Scripts/UI/FightHUD.cs`<br>`Assets/Scripts/UI/FightHUD.StoryMode.cs`<br>`Assets/Scripts/UI/FightHUD.BossRaid.cs`<br>`Assets/Scripts/UI/FightHUD.LoadoutLayout.cs` | Menu Chính 2 Trụ (`ONLINE` 2 Tab \| `OFFLINE` 3 Tab), Chọn nhân vật, Story Map, Hộp Thoại Tuần Tự kèm Chân dung, Cutscene Ken Burns, Lobby Raid 3 màn hình, HUD trong trận, Letterbox Chuyển Phase |
| **Đồ họa V2, URP 2D Bloom & VFX** | `Assets/Scripts/VFX/GraphicsPipelineBootstrap.cs`<br>`Assets/Scripts/VFX/ParticleVFXFactory.cs`<br>`Assets/Scripts/VFX/ArtAssetLoader.cs`<br>`Assets/Scripts/VFX/BossVisualOverhaulRig.cs`<br>`Assets/Scripts/VFX/ShadowVFXManager.cs`<br>`Assets/Scripts/VFX/ShadowVFXManager.StoryVFX.cs`<br>`Assets/Scripts/Editor/ArtTexturePostprocessor.cs` | URP 2D HDR Bloom + ACES + Vignette, 41 ảnh VFX 512×512 CC0 (`Assets/Resources/VFX/Kenney/`), `ParticleSystem` chiến đấu/hào quang/môi trường, nạp tranh PNG tự động (`Assets/Resources/Art/`), 7 Boss Visual Rigs |
| **Âm thanh thủ tục** | `Assets/Scripts/Audio/ProceduralAudio.cs` | Tổng hợp trực tiếp 28 `SoundType` SFX & 10 `BgmTheme` bằng sóng toán học |
| **Demo Mod tách biệt** | `Assets/Scripts/DemoMod/DemoModConfig.cs`<br>`Assets/Scripts/DemoMod/DemoModRuntimeController.cs` | Bảng Mod Demo `[F2]` / `[F3]` / `[F4]` (God Mode, One-Shot thông minh, Mở 21 màn, Bảo vệ Save thật, Khóa cứng Online PvP) |
| **Bộ Kiểm Thử Unity Editor** | `Assets/Scripts/Editor/*Verifier.cs` | 11 trình Verifier chạy trực tiếp trong Unity Editor (`ShadowFight2D → Verify → ...`) hoặc Batchmode (gồm `V2OverhaulUnityVerifier`) |

---

## 2. 10 BẤT BIẾN CỨNG TUYỆT ĐỐI KHÔNG ĐƯỢC VI PHẠM ("ĐỤNG LÀ GÃY")

1. **Bất biến #1 — Tách biệt Collider & Scale (`ArenaBuilder`):**
   - **KHÔNG BAO GIỜ** gắn `BoxCollider2D` và gọi `SetWorldSize()` / `SetSpriteWorldSize()` trên **cùng một GameObject** (sẽ nhân đôi kích thước collider và làm hỏng sàn/bục nhảy).
   - **Quy tắc chuẩn:** GameObject chứa `BoxCollider2D` luôn giữ `transform.localScale = Vector3.one` và đặt `col.size = new Vector2(width, height)`. Mọi `SpriteRenderer` hiển thị phải đặt ở **GameObject con**!
2. **Tuân thủ API Unity `6000.5.9f1`:**
   - **CẤM** dùng `obj.GetInstanceID()` (gây lỗi biên dịch `CS0619` trên Unity 6.5) → dùng `obj.GetEntityId().GetHashCode()`.
   - **CẤM** dùng `FindObjectOfType<T>()` hoặc `FindObjectsByType<T>(FindObjectsSortMode.None)` → dùng `FindAnyObjectByType<T>()` và `FindObjectsByType<T>()` (bản không tham số).
3. **An toàn EditMode khi hủy đối tượng:**
   - Trong mọi hàm dọn dẹp tĩnh (`ClearAll()`, `CleanupRaid()`, `DestroyTex()`), bắt buộc viết:
     ```csharp
     if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
     else UnityEngine.Object.DestroyImmediate(obj);
     ```
4. **Cân bằng tuyệt đối IMGUI (`GUILayout`):**
   - Mỗi `GUILayout.BeginArea / BeginHorizontal / BeginVertical / BeginScrollView` bắt buộc có đúng số lượng `End*` tương ứng trên mọi nhánh `if/else/return`.
   - Mọi cửa sổ Modal mới phải bổ sung điều kiện vào biến `blockBackground` trong `FightHUD.OnGUI()` và gọi `Event.current.Use()` với sự kiện chuột/cuộn để chặn click xuyên xuống nền.
   - Bố cục UI phải tính động theo `Screen.width` / `Screen.height` và không chồng lấn từ `1280×720` đến `2560×1440`.
5. **Định dạng số/thời gian độc lập Locale Windows:**
   - Khi format số thập phân (như thời gian `mm:ss.f`, tỷ lệ scale) hiển thị HUD hoặc kiểm thử, dùng `System.Globalization.CultureInfo.InvariantCulture` để tránh máy Windows tiếng Việt (`vi-VN`) đổi dấu `.` thành dấu `,`.
6. **Quyền uy Host & Proxy thuần đồ họa trong Mạng Mirror:**
   - Mọi `struct` kế thừa `NetworkMessage` chỉ dùng kiểu cơ bản/Unity/struct/mảng được Mirror IL Weaver hỗ trợ.
   - Mọi Client Visual Proxy trong `BossRaidNetworkBridge` tuyệt đối có **0 `Collider2D`** và **0 `Rigidbody2D`** (Host là nguồn duy nhất tính va chạm & sát thương).
   - Khi viết VFX mới cần đồng bộ trong Boss Raid, dùng `BossRaidNetworkBridge.BroadcastVfxScoped(...)` để không gửi lặp gói tin khi hàm VFX gọi lồng `SpawnShockwave`.
7. **Luật cứng Chế độ Boss Raid:**
   - **Không sinh AI Bot đồng đội** (`BossRaidCatalog.ALLOW_ALLY_BOTS = false`).
   - **Solo 1P Boss Raid** bắt buộc giữ nguyên **100% scale gốc Story Mode** (`1.05, 1.08, 1.20, 1.12, 1.15`, Boss Cuối `1.45 / 1.75`).
   - Phòng thống nhất tối đa **4 người** cả LAN & Steam (tối đa 3 đánh chính + Khán giả).
   - **Khóa cứng** vũ khí Boss Cuối (`BossScepterBlade`, `BossVoidScythe`), 4 chiêu Boss Cuối và 7 Skin Boss khỏi người chơi trên cả UI lẫn Server (`Sanitize()`).
8. **Tách biệt tuyệt đối Demo Mod (`Assets/Scripts/DemoMod/`):**
   - Mọi tính năng gian lận / God Mode / One-Shot chỉ được phép viết trong `Assets/Scripts/DemoMod/`, bắt buộc tự khóa khi `IsCombatModAllowed == false` (Online PvP / Client), và không ghi đè Save thật (`PlayerPrefs`) khi `ProtectRealSaveWhenModActive == true`.
9. **Chống hồi quy 0% cho 4 chế độ chơi:**
   - Sửa một chế độ tuyệt đối không được làm hỏng **PvP 1v1 (Offline/Online)**, **Cốt truyện 21 Màn + Cutscene mở đầu**, **Training Mode**, hay **Boss Raid**. Không tự ý sửa thông số 5 đấu trường PvP `34m` gốc nếu feedback không yêu cầu.
10. **Cập nhật `.csproj` khi tạo file `.cs` mới:**
    - Nếu tạo file `.cs` mới và chạy `dotnet build` trước khi mở Unity Editor, nhớ khai báo thêm `<Compile Include="..." />` vào `Assembly-CSharp.csproj` (cho runtime) hoặc `Assembly-CSharp-Editor.csproj` (cho Editor).
11. **Bất biến #11 — Quy Chuẩn Nâng Cấp Đồ Họa / VFX & Bảo Toàn Pipeline Nạp Tranh PNG (BẮT BUỘC):**
    - **KHÔNG BAO GIỜ** vẽ lại đồ họa Boss, Skill, Cutscene hay Map bằng các khối hình chữ nhật/hình tròn đơn sắc thô (`ProceduralSprites.GetSolidSquare/GetCircle`) khi thành viên phàn nàn hình ảnh chưa đẹp!
    - **Khi thấy hiệu ứng skill, skin Boss hoặc Map chưa đẹp, AI BẮT BUỘC nâng cấp theo chuẩn V2 có sẵn:**
      1. **Hiệu ứng chiêu thức (Skill VFX):** Dùng 41 ảnh PNG 512×512 CC0 đã cài sẵn tại `Assets/Resources/VFX/Kenney/` qua `ArtAssetLoader.LoadKenneyVfxSprite(...)` (`magic_01..05`, `twirl_01..03`, `flame_01..05`, `fire_01..02`, `slash_01..04`, `spark_01..06`, `star_04..08`, `flare_01`, `light_01..03`, `smoke_01..07`, `scorch_01..02`), gắn `GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial()`, nâng sáng HDR bằng `GraphicsPipelineBootstrap.ToHDRColor(...)`, kích `GraphicsPipelineBootstrap.Instance.PulseBloom(...)` và kết hợp `ParticleVFXFactory.SpawnHitBurstParticles(...)`.
      2. **Skin Boss / Elite:** Tinh chỉnh qua `BossVisualOverhaulRig.cs` (vòng phép HDR, cánh năng lượng, viền Rim-Outline, `ParticleSystem` hào quang) hoặc tạo/thay ảnh PNG sắc nét vào `Assets/Resources/Art/Bosses/` (tách nền trong suốt qua `ShadowFight2D → Art → Process Boss PNG Transparency`).
      3. **Map mới & Đấu trường:** Chỉnh qua `ArenaVisualCraft.cs` (sàn/bệ chạm khắc có vân vật liệu thực, `ArenaParallaxLayer`, luồng sáng & `ParticleSystem` môi trường) hoặc đặt tranh nền 16:9 vào `Assets/Resources/Art/Arenas/`.
      4. **Bảo toàn cơ chế tự nạp tranh không xung đột Git:** **TUYỆT ĐỐI KHÔNG XÓA** `ArtAssetLoader.cs`, `ArtTexturePostprocessor.cs` hay cấu trúc thư mục `Assets/Resources/Art/` để các thành viên có thể bổ sung/thay thế tranh PNG bất cứ lúc nào sau khi `git pull` mà không cần sửa code và không bao giờ gây merge conflict!

---

## 3. QUY TRÌNH 5 BƯỚC CHUẨN KHI AI NHẬN FILE `FEEDBACK_NHOM_CAN_SUA.md`

### Bước 1 — Đọc, Phân Tích & Phản Biện (CHƯA SỬA CODE NGAY)
1. Đọc toàn bộ mục chưa hoàn thành (`[ ]`) trong `FEEDBACK_NHOM_CAN_SUA.md`.
2. Đọc trực tiếp các file mã nguồn liên quan trước khi đưa ra nhận định.
3. Lập bảng phân tích ngắn gọn gửi người dùng:
   - Phân loại từng mục: **Bug thật** / **Tinh chỉnh Cảm giác đánh (Combat/Skill/Weapon)** / **Đồ họa & Map** / **Giao diện UI**.
   - Chỉ rõ **mức độ phức tạp**, **rủi ro ảnh hưởng chéo** (nếu yêu cầu nào vi phạm 10 Bất Biến ở Mục 2, đề xuất phương án thay thế tốt hơn).
   - Chia thành từng **Bước triển khai nhỏ** (mỗi bước tập trung 1 nhóm thay đổi rõ ràng).
4. **Chỉ bắt đầu sửa code sau khi người dùng đồng ý kế hoạch** (trừ khi người dùng yêu cầu sửa ngay bug khẩn cấp rõ ràng).

### Bước 2 — Triển Khai Sạch & Tối Thiểu Xung Đột
- Sửa gọn đúng phạm vi, không viết lại cả file lớn nếu chỉ cần sửa 1 hàm.
- Nếu thêm tính năng mới lớn, ưu tiên tách sang file `partial class` hoặc thư mục riêng để dễ bảo trì.
- Nếu sửa **Bục nhảy / Map**, kiểm tra ngay điều kiện tầm nhảy của nhân vật (`H1 ≈ 3.40m`, `H2 ≈ 6.53m`, tường `±17m` với map `34m` hoặc `±25m` với map `50m`).
- Nếu sửa **Vũ khí / Chiêu thức / Boss**, kiểm tra cả 2 nơi: **Story Mode** và **Boss Raid (đa mục tiêu `PopulateHostileTargets` / `ForEachActiveHero`)**.
- Nếu sửa **Giao diện**, kiểm tra tương thích cả **Menu Chính 2 Trụ**, **Offline 3 Tab**, **Online 2 Tab**, và không che HUD / Modal `[F2]`.

### Bước 3 — Quy Trình Debug & Kiểm Thử 3 Tầng Bắt Buộc

Sau **MỖI BƯỚC** sửa code, AI phải chạy đủ 3 tầng sau (không được bỏ qua):

#### Tầng 1 — Kiểm tra Mã nguồn & Biên dịch (`dotnet build`)
Chạy trong PowerShell (tại thư mục gốc dự án):
```powershell
dotnet build "Assembly-CSharp.csproj" -nologo -v minimal
dotnet build "Assembly-CSharp-Editor.csproj" -nologo -v minimal
```
- **Tiêu chuẩn đạt:** `Assembly-CSharp` và `Assembly-CSharp-Editor` đạt **`0 Warning(s), 0 Error(s)`** (không tính warning có sẵn của thư viện bên thứ 3 `Mirror` / `Steamworks.NET`; có thể xác minh riêng bằng cờ `--no-dependencies` sau khi đã build dependency).
- Kiểm tra lại bằng tìm kiếm tĩnh: 0 `GetInstanceID()`, 0 vi phạm Bất biến #1, cân bằng 100% `GUILayout.Begin* == End*`.

#### Tầng 2 — Kiểm tra Thuật toán & Mô phỏng
- Nếu sửa **Giao diện / HUD:** Tính toán hình học tọa độ `Rect` cho cả 4 độ phân giải `1280×720`, `1600×900`, `1920×1080`, `2560×1440` để chứng minh **0 chồng lấn, 0 tràn viền**.
- Nếu sửa **Map / Bục nhảy:** Kiểm tra tất cả bục nằm trong `[-arenaWidth/2 + 0.5, +arenaWidth/2 - 0.5]`, cao hơn sàn `>= 1.8m`, không đè lên nhau, và nối thông bằng thuật toán BFS tầm nhảy kép (`<= 6.53m`).
- Nếu sửa **Vũ khí / Skill / Boss / Scaling:** Kiểm tra không có phép chia `0`, `cooldown > 0.2s`, `heavyDamage > comboDamage[0]`, giữ nguyên luật khóa đồ Boss Cuối.

#### Tầng 3 — Chạy Thực Tế Trên Unity Engine `6000.5.9f1`
- **Lưu ý quan trọng trên Windows PowerShell 5.1:**
  - Không dùng `&&` hay `||`; dùng `;` và kiểm tra `$LASTEXITCODE`.
  - Bắt buộc chạy `Unity.exe` bằng `Start-Process -Wait -PassThru -NoNewWindow` (vì `Unity.exe` là app Windows GUI, gọi trực tiếp bằng `&` sẽ thoát ngay trước khi chạy xong!).
  - Nếu trong máy đang mở sẵn Unity Editor trên cùng dự án, có thể chạy trực tiếp bằng menu trong Unity: **`Tools → ShadowFight2D → Run FULL 3-TIER QA VERIFIER (All Systems)`**.
  - Nếu đóng Unity Editor, chạy bằng Batchmode:
    ```powershell
    $unity = "C:\Program Files\Unity\Hub\Editor\6000.5.9f1\Editor\Unity.exe"
    $log = "$env:TEMP\unity_qa_verify.log"
    $argStr = '-batchmode -nographics -quit -projectPath "' + (Get-Location).Path + '" -executeMethod ShadowFight2D.Editor.FullProjectTier3UnityVerifier.RunFullQA -logFile "' + $log + '"'
    $proc = Start-Process -FilePath $unity -ArgumentList $argStr -Wait -PassThru -NoNewWindow
    Write-Host "UNITY_EXIT_CODE=$($proc.ExitCode)"
    Get-Content "full_project_tier3_unity_report.txt"
    Select-String -Path $log -Pattern "error CS\d+:|warning CS\d+:|Destroy may not be called from edit mode|Weaver failed|NullReferenceException|InvalidOperationException"
    ```
  - **Danh sách các trình Verifier Unity có sẵn để chạy theo vùng vừa sửa:**
    - Sửa Đồ họa V2 / URP 2D Bloom / Kenney VFX / Boss Visual Rig / Map mới / AI V2 / Phase Cinematic: `ShadowFight2D.Editor.V2OverhaulUnityVerifier.RunBatchVerification`
    - Sửa tổng thể / Map / Vũ khí / Skill / Story 21 màn: `ShadowFight2D.Editor.FullProjectTier3UnityVerifier.RunFullQA`
    - Sửa Menu Phương án A / Demo Mod: `ShadowFight2D.Editor.DemoModAndMenuVerifier.RunAllChecks`
    - Sửa Boss Raid HUD / Khán giả / Scoreboard: `ShadowFight2D.Editor.BossRaidStep7Verifier.RunAllChecks`
    - Sửa Boss Raid VFX / SFX / Visual Proxies: `ShadowFight2D.Editor.BossRaidStep6Verifier.RunAllChecks`
    - Sửa Mạng LAN/Steam 4P / Đồng bộ 30Hz-15Hz: `BossRaidStep3Verifier.RunAllChecks` & `BossRaidStep5Verifier.RunAllChecks`
    - Chốt hồi quy tổng: `ShadowFight2D.Editor.BossRaidStep8MasterVerifier.RunMasterVerification`
  - **Lưu ý khi viết thêm Test Mirror trong EditMode:** `[RuntimeInitializeOnLoadMethod]` không tự chạy ở EditMode, nên cần gọi `Mirror.GeneratedNetworkCode.InitReadWriters()` qua Reflection trước khi test `NetworkWriterPool` / `NetworkReaderPool`.
  - **Xử lý khi Unity Batchmode trả mã `198` (`No valid Unity Editor license found`):** Tuyệt đối không can thiệp/bypass license — báo rõ cho người dùng mở Unity Hub làm mới license hoặc bấm chạy trực tiếp menu `Tools → ShadowFight2D → ...` trong Unity Editor.

### Bước 4 — Bắt Lỗi & Xử Lý Gốc Rễ Khi Test Fail
- **Không sửa ngọn / không che lỗi bằng `try/catch` nuốt exception!**
- Khi gặp `[FAIL]` hoặc Exception trong log Unity:
  1. Đọc đúng dòng stacktrace trong file log.
  2. Truy về nguyên nhân gốc (ví dụ: sai locale, quên reset state khi Restart, sai thứ tự `Update()`, thiếu null-guard ở EditMode, lồng lặp VFX broadcast).
  3. Sửa gốc rễ → **chạy lại đủ Tầng 1 + Tầng 2 + Tầng 3** cho đến khi `0 FAIL, 0 Warning, 0 Exception`.

### Bước 5 — Cập Nhật Trạng Thái & Báo Cáo Rõ Ràng
- Đánh dấu `[x]` kèm mô tả ngắn cách sửa ngay tại mục tương ứng trong `FEEDBACK_NHOM_CAN_SUA.md`.
- Báo cáo lại cho thành viên trong nhóm gồm 3 phần ngắn gọn:
  1. **Đã sửa gì** (kèm đường dẫn file cụ thể).
  2. **Bằng chứng kiểm thử 3 tầng** (`dotnet build`, kết quả kiểm toán Tầng 2, kết quả chạy Unity Tầng 3).
  3. **Hướng dẫn kiểm tra lại bằng mắt trong Unity Play Mode** (nên bấm nút nào, vào màn nào để nghiệm thu).

---

## 4. CẨM NANG XỬ LÝ NHANH CÁC NHÓM LỖI THƯỜNG GẶP

| Triệu chứng thành viên báo | Nơi kiểm tra đầu tiên | Nguyên nhân hay gặp nhất |
| :--- | :--- | :--- |
| Nhân vật rơi xuyên sàn / đứng lơ lửng / vướng tường vô hình | `ArenaBuilder.cs`, `ArenaBuilder.StoryMaps.cs`, `ArenaBuilder.BossRaid.cs` | Vi phạm Bất biến #1 (gọi `SetWorldSize` trực tiếp trên object có `BoxCollider2D`) |
| Nút bấm bị đè nhau, chữ tràn khung hoặc bấm xuyên xuống nền | `FightHUD.cs`, `FightHUD.StoryMode.cs`, `FightHUD.BossRaid.cs`, `DemoModRuntimeController.cs` | Quên clamp theo `Screen.width`, lệch cặp `GUILayout.Begin/End`, hoặc thiếu cờ trong `blockBackground` |
| Đánh Boss Cuối chết luôn không sang Phase 2 hoặc kẹt không mở Cutscene | `BossMechanicController.cs` (`OnStoryInterceptDeath`), `DemoModConfig.cs` | `OneShotSkipPhases = true` hoặc `isTransitioningPhase` chưa reset khi Restart |
| Chơi LAN/Steam Client không thấy chiêu Boss / Cột Đá / Tường Laser | `BossRaidNetworkBridge.cs`, `ShadowVFXManager.StoryVFX.cs`, `FighterController.StoryBosses.cs` | Chiêu/thực thể mới chưa thêm vào `RaidVfxKind` / `RaidWorldEntityKind` và chưa gắn `BroadcastVfxScoped` |
| Bấm `ESC` đóng bảng phụ lại bật luôn Pause | `FightHUD.cs`, `GameManager.cs`, `DemoModConfig.cs` | Tranh chấp thứ tự `Update()` — cần tiêu thụ phím theo `Time.frameCount` như `ShouldConsumeEscape` |
| Bật Demo Mod xong bị hỏng tiến độ Story thật hoặc bị mang vào Online PvP | `DemoModConfig.cs`, `StoryProgressManager.cs` | Kiểm tra lại cổng `IsCombatModAllowed` và `ShouldSkipRealSavePersistence()` |
| Boss/Elite bị quay trái-phải tại chỗ hoặc Phase 2 spam chiêu không nghỉ | `FighterAI.cs`, `BossMechanicController.cs` | Kiểm tra `FACING_DEADZONE` (`0.55f`), `_globalSkillCooldownTimer` (`2.6s–3.0s`) và `_postSkillRecoveryTimer` (`0.95s`) |
| Hiệu ứng chiêu thức, Skin Boss hoặc Map bị phẳng, tối hoặc thô | `ShadowVFXManager.StoryVFX.cs`, `BossVisualOverhaulRig.cs`, `ArenaVisualCraft.cs`, `GraphicsPipelineBootstrap.cs` | Chưa dùng ảnh 512×512 từ `Assets/Resources/VFX/Kenney/` + vật liệu HDR Additive + `ParticleVFXFactory` hoặc chưa bổ sung tranh PNG vào `Assets/Resources/Art/` |

---

## 5. BẢNG TRA CỨU TÊN FILE TRANH TỰ ĐỘNG NẠP (`Assets/Resources/Art/`)

Mọi file ảnh (`.png` hoặc `.jpg`) đặt đúng tên dưới đây sẽ được `ArtTexturePostprocessor.cs` tự cấu hình chuẩn Unity Sprite và `ArtAssetLoader.cs` tự hiển thị trong game **không cần sửa code**:

| Nhóm | Thư mục đích | Danh sách tên file chuẩn |
| :--- | :--- | :--- |
| **Cutscene 16:9** | `Assets/Resources/Art/Cutscenes/` | `cutscene_prologue_1`, `cutscene_prologue_2` *(đã có)*, `cutscene_prologue_3`, `cutscene_prologue_4`, `cutscene_ending` |
| **Chân dung Hộp thoại (1:1)** | `Assets/Resources/Art/Portraits/` | `portrait_hero` *(đã có)*, `portrait_elite1` *(đã có)*, `portrait_elite2..5`, `portrait_boss_p1`, `portrait_boss_p2`, **riêng lính (Creep):** `portrait_creep_ch1..5` *(KHÔNG dùng chung ảnh Elite cho Lính)* |
| **Skin Boss/Elite (1:1 nền trong suốt)** | `Assets/Resources/Art/Bosses/` | `boss_elite1_wind`, `boss_elite2_bloodmoon`, `boss_elite3_forge`, `boss_elite4_cyber`, `boss_elite5_astral`, `boss_final_p1_emperor`, `boss_final_p2_void` |
| **Vũ khí Boss/Elite PNG (nền trong suốt)** | `Assets/Resources/Art/Weapons/` | `weapon_wind_tome`, `weapon_bloodmoon_katana`, `weapon_forge_hammer`, `weapon_cyber_lightblade`, `weapon_celestial_ring`, `weapon_boss_scepter`, `weapon_boss_void_scythe` |
| **Tranh nền Map 16:9 (Parallax)** | `Assets/Resources/Art/Arenas/` | `arena_ch1_bamboo_gate`, `arena_ch2_blood_shrine`, `arena_ch3_obsidian_forge`, `arena_ch4_neon_citadel`, `arena_ch5_astral_sanctum`, `arena_ch6_palace_intact`, `arena_ch6_chaos_ruined` |
