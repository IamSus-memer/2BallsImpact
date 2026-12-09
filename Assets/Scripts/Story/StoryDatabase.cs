using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.Story
{
    public class StoryPrologueSlide
    {
        public string chapterTag;
        public string headline;
        public string bodyText;
        public Color accentColor;
        public int visualSceneIndex; // 0: Thái Cổ Môn, 1: Đêm Trăng Máu, 2: Nỗi Oan Phản Đồ, 3: Bước Chân Minh Oan
    }

    public static class StoryDatabase
    {
        public const int TOTAL_STAGES = 21;
        public const int TOTAL_CHAPTERS = 6;

        /// <summary>
        /// MASTER SWITCH — Pre-Presentation Final Boss Seal.
        /// Set to <c>false</c> for full release / presentation (Chapter 6 / Stage 21, Demo Mod 21 stages,
        /// and Boss Raid Final Boss are all unlocked). Flip to <c>true</c> to temporarily seal Final Boss again.
        /// </summary>
        public const bool SEAL_FINAL_BOSS_FOR_PUBLIC_RELEASE = false;

        private static bool? _finalBossSealOverride = null;

        /// <summary>
        /// Active seal state (defaults to <see cref="SEAL_FINAL_BOSS_FOR_PUBLIC_RELEASE"/>).
        /// Automated QA verifiers can temporarily toggle this in-memory and restore via <see cref="ResetFinalBossSealToDefault"/>.
        /// </summary>
        public static bool IsFinalBossSealed
        {
            get => _finalBossSealOverride ?? SEAL_FINAL_BOSS_FOR_PUBLIC_RELEASE;
            set => _finalBossSealOverride = value;
        }

        public static void ResetFinalBossSealToDefault() => _finalBossSealOverride = null;

        public static int EffectivePlayableStages => IsFinalBossSealed ? 20 : TOTAL_STAGES;
        public static bool IsFinalBossStageSealed(int stageNumber) => IsFinalBossSealed && stageNumber >= 21;
        public static bool IsFinalBossChapterSealed(int chapterIndex) => IsFinalBossSealed && chapterIndex >= 6;

        private static StoryChapterInfo[] _chapters;
        private static StoryStageDef[] _stages;
        private static StoryPrologueSlide[] _prologueSlides;

        public static StoryPrologueSlide[] GetPrologueSlides()
        {
            if (_prologueSlides == null)
            {
                _prologueSlides = new StoryPrologueSlide[]
                {
                    new StoryPrologueSlide
                    {
                        chapterTag = "KHỞI NGUYÊN • THÁI CỔ MÔN",
                        headline = "BẢO VẬT TRẤN SƠN — ẢNH TÂM NGỌC",
                        bodyText = "Trên đỉnh mây mù Bích Thủy Thác, Thái Cổ Môn suốt trăm năm trấn giữ Ảnh Tâm Ngọc — kỳ bảo chứa đựng linh khí thuần khiết giữ yên cân bằng võ lâm.\n\nBạn từng là đệ tử chân truyền được Sư phụ tin yêu nhất, ngày đêm luyện kiếm cùng chính anh trai ruột của mình là Đại Sư Huynh.",
                        accentColor = new Color(0.32f, 0.90f, 0.96f),
                        visualSceneIndex = 0
                    },
                    new StoryPrologueSlide
                    {
                        chapterTag = "BI KỊCH • ĐÊM TRĂNG MÁU",
                        headline = "SƯ PHỤ NGÃ XUỐNG — BẢO VẬT THẤT LẠC",
                        bodyText = "Một đêm trăng nhuốm đỏ, bạn bất ngờ nhận mật lệnh giả bị điều rời khỏi chính điện. Khi quay về trong cơn giông bão, Sư phụ đã nằm bất động giữa vũng máu, còn Ảnh Tâm Ngọc biến mất không dấu vết.\n\nKinh hoàng hơn cả: vết chém chí mạng rạch ngang ngực Sư phụ lại mang đúng đường kiếm tuyệt kỹ độc nhất của chính bạn — nhưng ẩn chứa thứ tà khí lạnh lẽo chưa từng thấy!",
                        accentColor = new Color(0.95f, 0.18f, 0.24f),
                        visualSceneIndex = 1
                    },
                    new StoryPrologueSlide
                    {
                        chapterTag = "LƯU ĐÀY • LỆNH TRUY SÁT",
                        headline = "KẺ PHẢN ĐỒ BỊ CẢ SƠN MÔN QUAY LƯNG",
                        bodyText = "Bằng chứng quá rõ ràng khiến không một ai tin lời biện bạch. Ngay cả Đại Sư Huynh — người từng tin bạn hơn cả mạng sống — cũng rút kiếm gạt nước mắt ban lệnh thanh lý môn hộ.\n\nMang trên vai tội danh sát sư đoạt bảo, bạn buộc phải phá vòng vây trong đêm, sống chui lủi nơi biên ải với vết thương chằng chịt và nỗi uất ức khắc cốt ghi tâm.",
                        accentColor = new Color(0.98f, 0.62f, 0.22f),
                        visualSceneIndex = 2
                    },
                    new StoryPrologueSlide
                    {
                        chapterTag = "HÀNH TRÌNH BẮT ĐẦU • CHƯƠNG 1",
                        headline = "QUAY VỀ SƠN MÔN — ĐÒI LẠI CÔNG ĐẠO",
                        bodyText = "Nửa năm ẩn nhẫn rèn kiếm trong bóng tối, bạn quyết định quay trở lại chân núi Thái Cổ Môn để điều tra kẻ đã giả mạo đường kiếm đêm đó.\n\nDù phía trước là lưỡi gươm đồng môn cũ, huyết đền sát thủ hay âm mưu che trời... chỉ có tự tay phá tan màn sương dối trá, linh hồn Sư phụ mới được yên nghỉ!",
                        accentColor = new Color(1.00f, 0.84f, 0.30f),
                        visualSceneIndex = 3
                    }
                };
            }
            return _prologueSlides;
        }

        public static StoryChapterInfo[] GetAllChapters()
        {
            EnsureInitialized();
            return _chapters;
        }

        public static StoryChapterInfo GetChapter(int chapterIndex)
        {
            EnsureInitialized();
            for (int i = 0; i < _chapters.Length; i++)
            {
                if (_chapters[i].chapterIndex == chapterIndex)
                    return _chapters[i];
            }
            return _chapters[0];
        }

        public static StoryStageDef[] GetAllStages()
        {
            EnsureInitialized();
            return _stages;
        }

        public static StoryStageDef GetStage(int stageNumber)
        {
            EnsureInitialized();
            int idx = Mathf.Clamp(stageNumber - 1, 0, _stages.Length - 1);
            return _stages[idx];
        }

        public static List<StoryStageDef> GetStagesForChapter(int chapterIndex)
        {
            EnsureInitialized();
            var list = new List<StoryStageDef>();
            for (int i = 0; i < _stages.Length; i++)
            {
                if (_stages[i].chapterIndex == chapterIndex)
                {
                    list.Add(_stages[i]);
                }
            }
            return list;
        }

        private static void EnsureInitialized()
        {
            if (_chapters != null && _stages != null) return;
            BuildChapters();
            BuildStages();
        }

        private static void BuildChapters()
        {
            _chapters = new StoryChapterInfo[]
            {
                new StoryChapterInfo
                {
                    chapterIndex = 1,
                    chapterTitle = "CHƯƠNG 1: VẾT NỨT SƠN MÔN",
                    chapterSubtitle = "Bích Thủy Thác • Màn 1 – 4",
                    lockedHint = "Khởi đầu hành trình lưu đày của đệ tử Thái Cổ Môn.",
                    sealedLoreNotice = "Đêm Trăng Máu năm xưa, Sư phụ bị sát hại bằng đường kiếm giống hệt tuyệt kỹ của bạn và Ảnh Tâm Ngọc biến mất. Hãy phá vòng vây đồng môn và đối mặt Đại Sư Huynh tại Bích Thủy Thác để hé lộ chân tướng.",
                    fullStorySummary = "Quay lại vùng phụ cận Thái Cổ Môn để tìm chứng cứ minh oan cho cái chết của Sư phụ và sự biến mất của Ảnh Tâm Ngọc, chàng phải phá vỡ ba vòng vây đồng môn cũ trước khi đối mặt chính anh trai ruột tại Bích Thủy Thác. Trong khoảnh khắc sinh tử, người anh nhận ra đao ý của em mình thuần khiết, hoàn toàn khác thứ tà khí đỏ sẫm trên ngực Sư phụ. Trước lúc nhắm mắt, anh trai trăn trối chỉ điểm manh mối về cấm thuật phái Huyết Nguyệt và trao lại Sách Huyền Phong.",
                    accentColor = new Color(0.31f, 0.89f, 0.93f),
                    startStage = 1,
                    endStage = 4,
                    eliteArena = ArenaType.MysticWaterfall
                },
                new StoryChapterInfo
                {
                    chapterIndex = 2,
                    chapterTitle = "CHƯƠNG 2: BÓNG MA HUYẾT NGUYỆT",
                    chapterSubtitle = "Cổ Đền Huyết Nguyệt • Màn 5 – 8",
                    lockedHint = "Hoàn thành Chương 1 để mở khóa.",
                    sealedLoreNotice = "Cốt truyện chương đang bị phong ấn — Hãy tiến sâu vào lãnh địa Huyết Nguyệt và hạ gục Thủ Lĩnh để lần ra chủ mưu.",
                    fullStorySummary = "Ôm mối hận sư môn và di vật của anh trai, chàng vượt qua ba tuyến sát thủ ngoại vi để tiến vào Cổ Đền Huyết Nguyệt. Đánh bại Thủ Lĩnh Huyết Nguyệt trong vòng kết giới trăng máu, chàng phát hiện lưỡi Huyết Kiếm mang tà khí đỏ sẫm lại được đúc từ thứ thép kỳ lạ khắc nửa dấu ấn Nhật Nguyệt Khuyết của Hoàng Gia. Trước khi tắt thở, Thủ Lĩnh cười nhạt tiết lộ Huyết Nguyệt chỉ là con tốt nhận hợp đồng, còn bảo vật đã bị người của kẻ thuê thu hồi ngay trong đêm.",
                    accentColor = new Color(0.88f, 0.14f, 0.22f),
                    startStage = 5,
                    endStage = 8,
                    eliteArena = ArenaType.AncientTemple
                },
                new StoryChapterInfo
                {
                    chapterIndex = 3,
                    chapterTitle = "CHƯƠNG 3: LÒ RÈN BÓNG TỐI",
                    chapterSubtitle = "Cổ Nham Sơn Địa • Màn 9 – 12",
                    lockedHint = "Hoàn thành Chương 2 để mở khóa.",
                    sealedLoreNotice = "Cốt truyện chương đang bị phong ấn — Hãy lần theo dấu ấn thép Hoàng Gia tới Cổ Nham Sơn Địa.",
                    fullStorySummary = "Lần theo đường vận chuyển quặng cổ tới Cổ Nham Sơn Địa, chàng lập tức đối mặt chiến dịch thanh trừng khốc liệt của vệ binh triều đình. Hạ gục Tổng Quản Lò Rèn giữa những mạch nham thạch phun trào, chàng thu được phiến đồng ghi chép lộ trình vận chuyển: toàn bộ tinh kim và bản vẽ khung chứa vừa khít Ảnh Tâm Ngọc đều không đưa về binh bộ, mà chuyển ngầm xuống một Thành Trì Thí Nghiệm bí mật dưới lòng kinh đô.",
                    accentColor = new Color(1.0f, 0.45f, 0.14f),
                    startStage = 9,
                    endStage = 12,
                    eliteArena = ArenaType.VolcanicCanyon
                },
                new StoryChapterInfo
                {
                    chapterIndex = 4,
                    chapterTitle = "CHƯƠNG 4: THÀNH TRÌ CÔNG NGHỆ",
                    chapterSubtitle = "Đô Thị Công Nghệ Cao • Màn 13 – 16",
                    lockedHint = "Hoàn thành Chương 3 để mở khóa.",
                    sealedLoreNotice = "Cốt truyện chương đang bị phong ấn — Hãy đột nhập sâu vào Lõi Dữ Liệu dưới lòng đất để giải mã kế hoạch của Nhà Vua.",
                    fullStorySummary = "Đi qua đường hầm sau lò rèn, chàng bước vào đô thị hợp kim neon lạnh lẽo dưới lòng kinh đô — nơi Nhà Vua âm thầm cơ giới hóa cận vệ và số hóa võ công Thái Cổ Môn để gài bẫy từ đêm trăng máu. Đánh bại Thống Lĩnh Cận Vệ Cyber và giải mã Lõi Dữ Liệu, chàng phát hiện toàn bộ kế hoạch tối mật: Nhà Vua đang dùng Ảnh Tâm Ngọc làm lõi khuếch đại xé toạc không gian, mở Hành Lang Tinh Tú để hấp thụ thần lực bất tử.",
                    accentColor = new Color(0.0f, 0.90f, 1.0f),
                    startStage = 13,
                    endStage = 16,
                    eliteArena = ArenaType.CyberCity
                },
                new StoryChapterInfo
                {
                    chapterIndex = 5,
                    chapterTitle = "CHƯƠNG 5: HÀNH LANG TINH TÚ",
                    chapterSubtitle = "Vũ Trụ Vô Tận • Màn 17 – 20",
                    lockedHint = "Hoàn thành Chương 4 để mở khóa.",
                    sealedLoreNotice = "Cốt truyện chương đang bị phong ấn — Hãy vượt qua khe nứt tinh không và đánh bại Hộ Vệ Tinh Tú để mở cổng Ngai Vàng.",
                    fullStorySummary = "Kích hoạt cổng dịch chuyển theo tọa độ mật, chàng bước vào không gian Tinh Tú bị xé rách phía trên Hoàng Thành. Sau khi vượt qua ba tuyến cấm vệ bị năng lượng rò rỉ làm biến chất, chàng đánh bại Song Thể Hộ Vệ Tinh Tú và phá hủy 4 Cột Đá Cổ kịp thời trước khi không gian vỡ toang, mở toang cánh cổng dẫn thẳng đến Ngai Vàng.",
                    accentColor = new Color(0.68f, 0.45f, 1.0f),
                    startStage = 17,
                    endStage = 20,
                    eliteArena = ArenaType.CosmicGalaxy
                },
                new StoryChapterInfo
                {
                    chapterIndex = 6,
                    chapterTitle = "CHUNG KẾT: ĐẠI ĐIỆN HOÀNG KIM",
                    chapterSubtitle = "Ngai Vàng Hoàng Gia • Màn 21 (Boss Cuối)",
                    lockedHint = "Hoàn thành Chương 5 để mở khóa trận chiến cuối cùng.",
                    sealedLoreNotice = "Cánh cổng Ngai Vàng đã mở — Hãy đánh bại Vị Vua Hắc Hóa để thu hồi Ảnh Tâm Ngọc và kết thúc tất cả.",
                    fullStorySummary = "Giữa Cung Điện Hoàng Gia sa hoa sụp đổ thành Ngai Vàng Hỗn Mang khi Vị Vua giải phóng trọn vẹn quyền năng Ảnh Tâm Ngọc, chàng đã vượt qua cả hai giai đoạn tử chiến bằng tất cả những gì lĩnh hội suốt năm chương. Vị Vua Hắc Hóa gục ngã, Ảnh Tâm Ngọc trở về tay truyền nhân cuối cùng của Thái Cổ Môn — nỗi oan năm xưa được rửa sạch, linh hồn Sư phụ và Anh trai cuối cùng cũng được yên nghỉ.",
                    accentColor = new Color(1.0f, 0.82f, 0.22f),
                    startStage = 21,
                    endStage = 21,
                    eliteArena = ArenaType.ChaosThrone
                }
            };
        }

        private static void BuildStages()
        {
            string[] creep1Taunts = {
                "Chỉ có bấy nhiêu bản lĩnh mà cũng dám quay về đối mặt với sư môn? Đúng là nỗi nhục của Thái Cổ Môn.",
                "Kẻ phản thầy thì đường kiếm lúc nào cũng ngập ngừng và yếu ớt như thế sao?",
                "Ngươi không xứng bước chân lên bậc thềm Bích Thủy Thác một lần nào nữa."
            };
            string[] creep2Taunts = {
                "Đệ tử chân truyền gì mà phản xạ chậm chạp đến thảm hại. Thảo nào đêm đó không bảo vệ nổi thầy mình.",
                "Thêm một kẻ ngu ngốc tự tìm đến chỗ chết vì mấy lời đồn nhảm.",
                "Máu của ngươi thậm chí còn chẳng đủ để làm nóng lưỡi đao của bọn ta."
            };
            string[] creep3Taunts = {
                "Cũng chỉ là một con chó hoang chạy trốn lệnh truy nã. Đòi xông vào Lò Rèn Hoàng Gia bằng thứ võ công đó sao?",
                "Thân thể phàm tục mà dám đọ sức với giáp thép triều đình? Nực cười.",
                "Nằm yên dưới lớp tro bụi này đi, chẳng ai nhớ đến một kẻ phản nghịch đâu."
            };
            string[] creep4Taunts = {
                "Phân tích chiến đấu hoàn tất: kiếm pháp cổ điển hoàn toàn vô dụng trước tốc độ cơ giới hóa.",
                "Mỗi đòn đánh của ngươi đều đã nằm sẵn trong dữ liệu dự đoán. Ngươi thua ngay từ lúc bước vào đây rồi.",
                "Tàn dư của thời đại cũ chỉ đáng làm vật thí nghiệm hỏng dưới sàn hợp kim này thôi."
            };
            string[] creep5Taunts = {
                "Ánh sáng yếu ớt của ngươi không thể chạm tới được ngai vàng của Bệ Hạ đâu...",
                "Quỳ xuống trước nguồn thần lực sắp giáng thế đi, kẻ phàm trần lạc lối...",
                "Ý chí của ngươi rồi cũng sẽ bị nghiền nát thành tro bụi giữa tinh không này."
            };

            _stages = new StoryStageDef[]
            {
                // ==================== CHƯƠNG 1 (Màn 1 - 4) ====================
                new StoryStageDef
                {
                    stageNumber = 1, chapterIndex = 1, stageInChapter = 1,
                    stageTitle = "Màn 1-1: Vòng Vây Sơn Môn",
                    stageSubtitle = "Manh mối 1/3 • Truy sát kẻ phản đồ",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 1,
                    enemyName = "Môn Đồ Tuần Sơn", enemyTitle = "Đệ Tử Thái Cổ Môn",
                    enemySkin = SkinType.Classic, enemyColorIndex = 5,
                    enemyWeapon = WeaponType.Unarmed, enemySkill1 = SkillId.ShadowStep, enemySkill2 = SkillId.ShadowCounter,
                    enemyMaxHp = 750, enemyDamageMultiplier = 0.80f, enemyScale = 1.0f,
                    enemyMoveSpeed = 7.8f, enemyJumpForce = 15.0f, aiDifficulty = ControlType.AI_Easy,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Môn Đồ Tuần Sơn", "Dừng lại! Kẻ sát sư đoạt bảo mà còn dám quay mặt về chân núi Thái Cổ Môn sao?"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Ta không hề giết Sư phụ! Hãy để ta lên chính điện kiểm tra hiện trường!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Môn Đồ Tuần Sơn", "Khụ... Ai ai trên núi cũng thấy lệnh truy sát... Đêm trăng máu ngươi bỏ vị trí, rồi chính đường kiếm của ngươi đã hạ Sư phụ..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Đường kiếm giống hệt tuyệt kỹ của ta sao...? Chắc chắn có kẻ đã giả dạng ra tay.)", true)
                    },
                    defeatTaunts = creep1Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 2, chapterIndex = 1, stageInChapter = 2,
                    stageTitle = "Màn 1-2: Dấu Vết Đêm Trăng Máu",
                    stageSubtitle = "Manh mối 2/3 • Vết thương kỳ lạ",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 1,
                    enemyName = "Kiếm Sĩ Chấp Pháp", enemyTitle = "Hộ Sơn Thái Cổ Môn",
                    enemySkin = SkinType.Classic, enemyColorIndex = 0,
                    enemyWeapon = WeaponType.Katana, enemySkill1 = SkillId.DarkSurge, enemySkill2 = SkillId.ShadowStep,
                    enemyMaxHp = 850, enemyDamageMultiplier = 0.83f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.0f, enemyJumpForce = 15.2f, aiDifficulty = ControlType.AI_Easy,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Kiếm Sĩ Chấp Pháp", "Lệnh của Đại Sư Huynh: thấy ngươi ở đâu, trảm lập quyết tại đó!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Khoan đã! Trên thi thể Sư phụ có để lại dấu vết gì bất thường không?", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Kiếm Sĩ Chấp Pháp", "Hừ... Ngươi còn giả vờ hỏi sao? Vết chém rạch ngang ngực Sư phụ sắc lẹm y hệt đao ý của ngươi... chỉ lạ là quanh vết cắt tỏa ra mùi máu tanh lạnh đến rợn người..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Tà khí tanh lạnh? Võ học Thái Cổ Môn xưa nay vốn thanh khiết, không thể có thứ khí tức đó!)", true)
                    },
                    defeatTaunts = creep1Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 3, chapterIndex = 1, stageInChapter = 3,
                    stageTitle = "Màn 1-3: Ngõ Cụt Bích Thủy",
                    stageSubtitle = "Manh mối 3/3 • Lời hẹn bên thác nước",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 1,
                    enemyName = "Đệ Tử Nội Môn", enemyTitle = "Tinh Anh Sơn Môn",
                    enemySkin = SkinType.Taiji, enemyColorIndex = 5,
                    enemyWeapon = WeaponType.Spear, enemySkill1 = SkillId.CycloneSpin, enemySkill2 = SkillId.ShadowCounter,
                    enemyMaxHp = 950, enemyDamageMultiplier = 0.85f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.2f, enemyJumpForce = 15.4f, aiDifficulty = ControlType.AI_Easy,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Đệ Tử Nội Môn", "Ảnh Tâm Ngọc đã mất, sơn môn tan nát. Qua được ta rồi ngươi mới thấy nổi cơn thịnh nộ của Đại Sư Huynh!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Nếu huynh ấy ở Bích Thủy Thác, ta nhất định phải đích thân nói rõ sự thật!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Đệ Tử Nội Môn", "Đại Sư Huynh đang chờ ngươi ở Bích Thủy Thác... Ngài ấy đã thề sẽ tự tay thanh lý môn hộ..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Bích Thủy Thác... nơi hai anh em từng cùng luyện kiếm. Mong huynh chịu nghe đệ giải thích.)", true)
                    },
                    defeatTaunts = creep1Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 4, chapterIndex = 1, stageInChapter = 4,
                    stageTitle = "Màn 1-4 (ELITE 1): ĐẠI SƯ HUYNH",
                    stageSubtitle = "Bích Thủy Thác • Mở khóa Sách Huyền Phong & Bích Thủy Cuồng Phong",
                    kind = StoryStageKind.Elite,
                    arenaType = ArenaType.MysticWaterfall, creepTintIndex = 0,
                    enemyName = "Đại Sư Huynh", enemyTitle = "ELITE 1 — TRUYỀN NHÂN THÁI CỔ MÔN",
                    enemySkin = SkinType.BossBrother, enemyColorIndex = 0,
                    useCustomThemeColor = true, enemyThemeColor = new Color(0.31f, 0.89f, 0.93f),
                    enemyWeapon = WeaponType.WindTome, enemySkill1 = SkillId.TempestWindCombo, enemySkill2 = SkillId.TempestWindCombo,
                    enemyMaxHp = 1200, enemyDamageMultiplier = 0.90f, enemyScale = 1.05f,
                    enemyMoveSpeed = 8.6f, enemyJumpForce = 15.8f, aiDifficulty = ControlType.AI_Medium,
                    bossMechanicId = BossMechanicId.Elite1_WindFlight,
                    hasUnlockReward = true, unlockWeapon = WeaponType.WindTome, unlockSkill = SkillId.TempestWindCombo,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Đại Sư Huynh", "Đệ không nên quay lại nơi này. Chính đệ đã bỏ vị trí, và chính đường kiếm của đệ đã đoạt mạng Sư phụ. Hôm nay ta sẽ thay sư môn kết liễu tất cả."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Huynh hãy tin đệ một lần. Đêm đó đệ bị điều đi, khi trở về mọi chuyện đã thành ra thế này!", true),
                        new StoryDialogueLine("Đại Sư Huynh", "Ta từng tin đệ hơn cả mạng sống của mình. Nhưng vết thương trên người Sư phụ không biết nói dối. Rút kiếm đi.")
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Đại Sư Huynh", "Thì ra... không phải đệ. Qua từng đường công thủ vừa rồi, kình lực của đệ vẫn thuần khiết như thuở nhỏ... Ta đã mù quáng đến tận lúc nhắm mắt."),
                        new StoryDialogueLine("Đại Sư Huynh", "Thứ tà khí đỏ sẫm trên ngực Sư phụ... lạnh và tanh mùi máu... giống hệt cấm thuật của phái Huyết Nguyệt. Đừng để bọn chúng giữ Ảnh Tâm Ngọc... Hãy cầm lấy Sách Huyền Phong của ta... đi đòi lại công đạo cho sư môn...")
                    },
                    defeatTaunts = new string[]
                    {
                        "Kiếm của đệ nặng trĩu tội lỗi nên mới yếu ớt như vậy. Sư phụ ở trên cao cũng sẽ không tha thứ cho đệ đâu.",
                        "Ta từng tự hào về thiên phú của đệ... nhưng hôm nay nhìn lại, đệ thậm chí còn chẳng xứng cầm kiếm trước mặt ta.",
                        "Thế là kết thúc. Ta đã thay sư môn kết liễu kẻ phản đồ."
                    }
                },

                // ==================== CHƯƠNG 2 (Màn 5 - 8) ====================
                new StoryStageDef
                {
                    stageNumber = 5, chapterIndex = 2, stageInChapter = 1,
                    stageTitle = "Màn 2-1: Rừng Trăng Máu",
                    stageSubtitle = "Manh mối 1/3 • Dấu vết Huyết Nguyệt",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 2,
                    enemyName = "Ám Sát Huyết Nguyệt", enemyTitle = "Sát Thủ Ngoại Vi",
                    enemySkin = SkinType.Oni, enemyColorIndex = 1,
                    enemyWeapon = WeaponType.Ranged, enemySkill1 = SkillId.ShadowStep, enemySkill2 = SkillId.DarkSurge,
                    enemyMaxHp = 1000, enemyDamageMultiplier = 0.82f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.4f, enemyJumpForce = 15.5f, aiDifficulty = ControlType.AI_Easy,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Ám Sát Huyết Nguyệt", "Ồ, con chuột sống sót của Thái Cổ Môn tự mò tới tận rừng trăng máu sao?"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Đêm đó chính bọn ngươi đã lẻn lên núi sát hại Sư phụ ta phải không?!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Ám Sát Huyết Nguyệt", "Hừ... Phải thì sao? Nhiệm vụ xóa sổ Thái Cổ Môn đã xong xuôi từ đêm đó rồi, ngươi tới quá muộn."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Bọn chúng thừa nhận rồi! Ta phải truy tới tổng đàn lấy lại Ảnh Tâm Ngọc.)", true)
                    },
                    defeatTaunts = creep2Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 6, chapterIndex = 2, stageInChapter = 2,
                    stageTitle = "Màn 2-2: Lưỡi Đao Hợp Đồng",
                    stageSubtitle = "Manh mối 2/3 • Nguồn gốc vũ khí lạ",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 2,
                    enemyName = "Huyết Nhận Mật Thám", enemyTitle = "Đội Ám Sát Huyết Nguyệt",
                    enemySkin = SkinType.Oni, enemyColorIndex = 1,
                    enemyWeapon = WeaponType.Katana, enemySkill1 = SkillId.CycloneSpin, enemySkill2 = SkillId.ShadowStep,
                    enemyMaxHp = 1080, enemyDamageMultiplier = 0.85f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.5f, enemyJumpForce = 15.5f, aiDifficulty = ControlType.AI_Medium,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Huyết Nhận Mật Thám", "Món hàng bọn ta được trả giá cao nhất năm nay... không ngờ lại còn sót một tên đệ tử dai dẳng thế này!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Trả giá? Ai đã thuê các ngươi cướp Ảnh Tâm Ngọc?!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Huyết Nhận Mật Thám", "Khụ... Ta chỉ là lính quèn... Chỉ biết đêm hành sự, kẻ thuê còn gửi riêng cho Thủ Lĩnh một thanh đao kỳ lạ tỏa tà khí đỏ sẫm..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Kẻ thuê gửi vũ khí cho Thủ Lĩnh Huyết Nguyệt? Vậy đằng sau bọn chúng còn có kẻ khác!)", true)
                    },
                    defeatTaunts = creep2Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 7, chapterIndex = 2, stageInChapter = 3,
                    stageTitle = "Màn 2-3: Cổng Cổ Đền",
                    stageSubtitle = "Manh mối 3/3 • Tung tích Ảnh Tâm Ngọc",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 2,
                    enemyName = "Hộ Pháp Huyết Đền", enemyTitle = "Cận Vệ Tổng Đàn",
                    enemySkin = SkinType.Oni, enemyColorIndex = 7,
                    enemyWeapon = WeaponType.Spear, enemySkill1 = SkillId.MeteorSlam, enemySkill2 = SkillId.DarkSurge,
                    enemyMaxHp = 1150, enemyDamageMultiplier = 0.87f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.6f, enemyJumpForce = 15.6f, aiDifficulty = ControlType.AI_Medium,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Hộ Pháp Huyết Đền", "Phía sau cánh cửa này là Cổ Đền Huyết Nguyệt. Ngươi sẽ không bao giờ bước ra sống sót!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Tránh ra! Ta cần tự mình tra hỏi Thủ Lĩnh của các ngươi!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Hộ Pháp Huyết Đền", "Đừng hòng tìm thấy viên ngọc ở đây... Ngay đêm cướp được, người của bên thuê đã mang nó biến mất rồi..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Vậy chỉ còn Thủ Lĩnh Huyết Nguyệt biết kẻ đứng sau là ai.)", true)
                    },
                    defeatTaunts = creep2Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 8, chapterIndex = 2, stageInChapter = 4,
                    stageTitle = "Màn 2-4 (ELITE 2): THỦ LĨNH HUYẾT NGUYỆT",
                    stageSubtitle = "Cổ Đền Huyết Nguyệt • Mở khóa Huyết Katana & Huyết Nguyệt Tứ Kiếm",
                    kind = StoryStageKind.Elite,
                    arenaType = ArenaType.AncientTemple, creepTintIndex = 0,
                    enemyName = "Thủ Lĩnh Huyết Nguyệt", enemyTitle = "ELITE 2 — CHỦ NHÂN CỔ ĐỀN",
                    enemySkin = SkinType.BossBloodLeader, enemyColorIndex = 1,
                    useCustomThemeColor = true, enemyThemeColor = new Color(0.54f, 0.01f, 0.01f),
                    enemyWeapon = WeaponType.BloodmoonKatana, enemySkill1 = SkillId.BloodmoonSwords, enemySkill2 = SkillId.BloodmoonSwords,
                    enemyMaxHp = 1350, enemyDamageMultiplier = 0.90f, enemyScale = 1.08f,
                    enemyMoveSpeed = 9.0f, enemyJumpForce = 15.5f, aiDifficulty = ControlType.AI_Medium,
                    bossMechanicId = BossMechanicId.Elite2_BloodmoonDomain,
                    hasUnlockReward = true, unlockWeapon = WeaponType.BloodmoonKatana, unlockSkill = SkillId.BloodmoonSwords,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Thủ Lĩnh Huyết Nguyệt", "Kẻ cuối cùng của Thái Cổ Môn cũng chịu tìm đến đây rồi sao? Nếu ngươi tới để tìm viên ngọc, thì e là ngươi đến muộn một bước rồi."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Chính các ngươi đã bắt chước chiêu thức của ta để sát hại Sư phụ, khiến anh em ta tương tàn. Hôm nay món nợ này ta phải tính đủ!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Thủ Lĩnh Huyết Nguyệt", "Ngươi nghĩ Huyết Nguyệt có đủ bản lĩnh tự tạo ra thứ vũ khí mô phỏng được kiếm ý của ngươi sao? Chúng ta... cũng chỉ là con tốt nhận lệnh mà thôi."),
                        new StoryDialogueLine("Thủ Lĩnh Huyết Nguyệt", "Bảo vật đã bị người của kẻ thuê thu hồi ngay trong đêm. Muốn tìm chủ mưu... hãy nhìn dấu ấn Nhật Nguyệt Khuyết khắc trên chuôi thép trong tay ta... Nhưng coi chừng, kẻ truy sát ngươi từ giờ sẽ không chỉ còn là giang hồ nữa...")
                    },
                    defeatTaunts = new string[]
                    {
                        "Thảm hại thật. Ngươi hận ta đến tận xương tủy, vậy mà ngay cả vạt áo ta cũng không chạm tới được?",
                        "Đáng thương thay cho kẻ đi báo thù mà đến sức mạnh cũng chẳng có, chỉ biết sủa bậy giữa ngôi đền này.",
                        "Ngay cả việc giết ngươi cũng khiến ta thấy nhàm chán. Nằm lại đây làm vật hiến tế cho trăng máu đi."
                    }
                },

                // ==================== CHƯƠNG 3 (Màn 9 - 12) ====================
                new StoryStageDef
                {
                    stageNumber = 9, chapterIndex = 3, stageInChapter = 1,
                    stageTitle = "Màn 3-1: Lệnh Truy Nã Hoàng Gia",
                    stageSubtitle = "Manh mối 1/3 • Sự nhúng tay của Triều Đình",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 3,
                    enemyName = "Vệ Binh Biên Ải", enemyTitle = "Quân Đội Hoàng Gia",
                    enemySkin = SkinType.Classic, enemyColorIndex = 6,
                    enemyWeapon = WeaponType.Spear, enemySkill1 = SkillId.DarkSurge, enemySkill2 = SkillId.ShadowCounter,
                    enemyMaxHp = 1200, enemyDamageMultiplier = 0.84f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.3f, enemyJumpForce = 15.2f, aiDifficulty = ControlType.AI_Medium,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Vệ Binh Biên Ải", "Lệnh khẩn từ kinh thành: phàm thấy kẻ mang thanh Huyết Kiếm kia lập tức tiêu diệt không cần thẩm vấn!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Quả nhiên... Dấu ấn Nhật Nguyệt Khuyết này thuộc về chính Triều Đình!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Vệ Binh Biên Ải", "Đừng... đừng hòng tiến vào khu cấm địa Cổ Nham Sơn Địa... Không ai được phép biết xưởng đúc ở đó làm gì..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Xưởng đúc bí mật ở Cổ Nham Sơn Địa... Nơi rèn ra hung khí giết Sư phụ chắc chắn ở phía trước.)", true)
                    },
                    defeatTaunts = creep3Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 10, chapterIndex = 3, stageInChapter = 2,
                    stageTitle = "Màn 3-2: Đường Quặng Dung Nham",
                    stageSubtitle = "Manh mối 2/3 • Hợp kim Huyết Thiết",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 3,
                    enemyName = "Thiết Giáp Hộ Tống", enemyTitle = "Đội Áp Tải Hoàng Gia",
                    enemySkin = SkinType.Taiji, enemyColorIndex = 6,
                    enemyWeapon = WeaponType.Unarmed, enemySkill1 = SkillId.MeteorSlam, enemySkill2 = SkillId.CycloneSpin,
                    enemyMaxHp = 1250, enemyDamageMultiplier = 0.86f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.4f, enemyJumpForce = 15.4f, aiDifficulty = ControlType.AI_Medium,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Thiết Giáp Hộ Tống", "Khu vực vận chuyển tinh kim tối mật! Ngươi dám tự ý xông vào đây chỉ có con đường chết!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Chính các ngươi đã rèn hợp kim tà khí đó! Khai mau, lô hàng này chuyển đi đâu?", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Thiết Giáp Hộ Tống", "Bọn ta chỉ áp tải theo phiếu... Mọi thanh tinh kim luyện xong đều đóng thùng sắt nặng, đưa xuống đường hầm dưới đáy hẻm núi..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Đường hầm dưới đáy núi? Triều đình đang giấu thứ gì dưới lòng đất?)", true)
                    },
                    defeatTaunts = creep3Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 11, chapterIndex = 3, stageInChapter = 3,
                    stageTitle = "Màn 3-3: Cổng Lò Nung Cấm",
                    stageSubtitle = "Manh mối 3/3 • Khung chứa Ảnh Tâm Ngọc",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 3,
                    enemyName = "Đội Trưởng Xưởng Đúc", enemyTitle = "Cận Vệ Lò Rèn",
                    enemySkin = SkinType.Oni, enemyColorIndex = 6,
                    enemyWeapon = WeaponType.Katana, enemySkill1 = SkillId.ExecutionLaser, enemySkill2 = SkillId.ShadowCounter,
                    enemyMaxHp = 1300, enemyDamageMultiplier = 0.88f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.6f, enemyJumpForce = 15.5f, aiDifficulty = ControlType.AI_Medium,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Đội Trưởng Xưởng Đúc", "Tổng Quản đã biết ngươi lần tới tận đây. Hãy để tro bụi núi lửa vùi lấp bí mật này mãi mãi!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Ta sẽ phá nát cánh cổng này và hỏi thẳng Tổng Quản của các ngươi!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Đội Trưởng Xưởng Đúc", "Cả khung chứa năng lượng cũng đã chuyển xuống dưới lòng kinh đô rồi... Ngươi không cản nổi kế hoạch của Bệ Hạ đâu..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Bệ Hạ... Chính Nhà Vua là kẻ đứng sau mọi chuyện sao?!)", true)
                    },
                    defeatTaunts = creep3Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 12, chapterIndex = 3, stageInChapter = 4,
                    stageTitle = "Màn 3-4 (ELITE 3): TỔNG QUẢN LÒ RÈN",
                    stageSubtitle = "Cổ Nham Sơn Địa • Mở khóa Cổ Chùy Dung Nham & Cổ Nham Liệt Địa",
                    kind = StoryStageKind.Elite,
                    arenaType = ArenaType.VolcanicCanyon, creepTintIndex = 0,
                    enemyName = "Tổng Quản Lò Rèn", enemyTitle = "ELITE 3 — ĐẠI SƯ XƯỞNG ĐÚC HOÀNG GIA",
                    enemySkin = SkinType.BossForgeMaster, enemyColorIndex = 6,
                    useCustomThemeColor = true, enemyThemeColor = new Color(1.0f, 0.37f, 0.10f),
                    enemyWeapon = WeaponType.ForgeHammer, enemySkill1 = SkillId.ForgeQuake, enemySkill2 = SkillId.ForgeQuake,
                    enemyMaxHp = 1550, enemyDamageMultiplier = 0.90f, enemyScale = 1.20f,
                    enemyMoveSpeed = 7.6f, enemyJumpForce = 14.5f, aiDifficulty = ControlType.AI_Medium,
                    bossMechanicId = BossMechanicId.Elite3_TemperedArmor,
                    hasUnlockReward = true, unlockWeapon = WeaponType.ForgeHammer, unlockSkill = SkillId.ForgeQuake,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Tổng Quản Lò Rèn", "Mắt nhìn cũng tinh đấy, khi lần được từ thanh Huyết Khí tới tận xưởng đúc này. Tiếc là biết nhiều quá thì chỉ có thể chôn xác dưới lớp tro tàn này thôi."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Vậy toàn bộ vũ khí gài bẫy ta đều do tay ngươi đúc ra. Chính Nhà Vua đứng sau cái chết của Sư phụ ta phải không?!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Tổng Quản Lò Rèn", "Ta chỉ là kẻ làm phần vỏ thô... Phần lõi thực sự và món Ảnh Tâm Ngọc của môn phái ngươi... đã được đưa xuống Thành Trì Thí Nghiệm bên dưới kinh đô từ lâu rồi."),
                        new StoryDialogueLine("Tổng Quản Lò Rèn", "Nhà Vua... không còn muốn làm một bậc quân vương bình thường nữa đâu... Đường hầm ngay sau lò nung sẽ đưa ngươi thấy bộ mặt thật của triều đại này.")
                    },
                    defeatTaunts = new string[]
                    {
                        "Hừ, thứ võ công mềm oặt đó mà đòi đập nát giáp tinh kim của ta sao? Quay về luyện thêm mười năm nữa đi!",
                        "Đánh mãi không sứt nổi lớp vỏ giáp, thế mà vẫn mở miệng đòi hỏi công đạo?",
                        "Lửa lò ở đây còn chưa kịp nóng, vậy mà ngươi đã gục xuống như thanh phế liệu rồi."
                    }
                },

                // ==================== CHƯƠNG 4 (Màn 13 - 16) ====================
                new StoryStageDef
                {
                    stageNumber = 13, chapterIndex = 4, stageInChapter = 1,
                    stageTitle = "Màn 4-1: Hành Lang Hợp Kim",
                    stageSubtitle = "Manh mối 1/3 • Võ học bị số hóa",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 4,
                    enemyName = "Đặc Vụ Thử Nghiệm 01", enemyTitle = "An Ninh Thành Trì",
                    enemySkin = SkinType.Cyber, enemyColorIndex = 0,
                    enemyWeapon = WeaponType.Ranged, enemySkill1 = SkillId.ExecutionLaser, enemySkill2 = SkillId.ShadowStep,
                    enemyMaxHp = 1320, enemyDamageMultiplier = 0.86f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.7f, enemyJumpForce = 15.8f, aiDifficulty = ControlType.AI_Medium,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Đặc Vụ Thử Nghiệm 01", "Cảnh báo xâm nhập: Đối tượng khớp 99% hồ sơ đao pháp Thái Cổ Môn trong kho dữ liệu."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Bên dưới kinh thành lại có cả một thành trì cơ khí thế này sao?!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Đặc Vụ Thử Nghiệm 01", "Lỗi hệ thống... Các mô-đun mô phỏng đao ý của ngươi đã được biên dịch từ trước đêm ám sát nửa năm..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Bọn chúng đã lén theo dõi và sao chép chiêu thức của ta từ nửa năm trước để dựng màn kịch đó!)", true)
                    },
                    defeatTaunts = creep4Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 14, chapterIndex = 4, stageInChapter = 2,
                    stageTitle = "Màn 4-2: Trạm Khuếch Đại Lõi",
                    stageSubtitle = "Manh mối 2/3 • Ảnh Tâm Ngọc bị giam cầm",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 4,
                    enemyName = "Cơ Giới Tuần Tra", enemyTitle = "Lực Lượng Thành Trì",
                    enemySkin = SkinType.Cyber, enemyColorIndex = 4,
                    enemyWeapon = WeaponType.Katana, enemySkill1 = SkillId.DarkSurge, enemySkill2 = SkillId.ShadowCounter,
                    enemyMaxHp = 1360, enemyDamageMultiplier = 0.88f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.8f, enemyJumpForce = 15.8f, aiDifficulty = ControlType.AI_Medium,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Cơ Giới Tuần Tra", "Năng lượng từ Lõi Ảnh Tâm đang ổn định ở mức 85%. Không cho phép vật thể lạ tiếp cận phòng thí nghiệm!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Lõi Ảnh Tâm! Các ngươi đang rút cạn sinh khí của bảo vật môn phái ta để vận hành cỗ máy này!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Cơ Giới Tuần Tra", "Quá tải... Cỗ máy này chỉ là trạm khuếch đại để chọc thủng bầu trời... Tập tài liệu gốc nằm ngay trong Lõi Dữ Liệu trung tâm..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Chọc thủng bầu trời? Ta phải tiến thẳng vào Lõi Dữ Liệu xem Nhà Vua đang toan tính chuyện điên rồ gì!)", true)
                    },
                    defeatTaunts = creep4Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 15, chapterIndex = 4, stageInChapter = 3,
                    stageTitle = "Màn 4-3: Phòng Tuyến Lõi Dữ Liệu",
                    stageSubtitle = "Manh mối 3/3 • Lệnh phong tỏa tuyệt đối",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 4,
                    enemyName = "Cận Vệ Tiền Đồn Cyber", enemyTitle = "Đội Trưởng Cơ Giới",
                    enemySkin = SkinType.Cyber, enemyColorIndex = 0,
                    enemyWeapon = WeaponType.Spear, enemySkill1 = SkillId.CycloneSpin, enemySkill2 = SkillId.ExecutionLaser,
                    enemyMaxHp = 1400, enemyDamageMultiplier = 0.89f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.9f, enemyJumpForce = 16.0f, aiDifficulty = ControlType.AI_Hard,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Cận Vệ Tiền Đồn Cyber", "Thống Lĩnh đã khóa toàn bộ kho tài liệu mật. Thời đại võ học cổ xưa chấm dứt tại đây!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Hãy xem công nghệ đánh cắp của các ngươi chịu nổi mấy đường kiếm thật sự!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Cận Vệ Tiền Đồn Cyber", "Báo động cấp đỏ... Thống Lĩnh Cận Vệ Cyber đang tiếp quản khu vực Lõi Dữ Liệu..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Hạ gục tên Thống Lĩnh phía trước là toàn bộ kế hoạch của Nhà Vua sẽ phơi bày.)", true)
                    },
                    defeatTaunts = creep4Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 16, chapterIndex = 4, stageInChapter = 4,
                    stageTitle = "Màn 4-4 (ELITE 4): THỐNG LĨNH CẬN VỆ CYBER",
                    stageSubtitle = "Đô Thị Công Nghệ • Mở khóa Quang Kiếm Cơ Giới & Cận Vệ Quang Tử",
                    kind = StoryStageKind.Elite,
                    arenaType = ArenaType.CyberCity, creepTintIndex = 0,
                    enemyName = "Thống Lĩnh Cận Vệ Cyber", enemyTitle = "ELITE 4 — CHỈ HUY THÀNH TRÌ CÔNG NGHỆ",
                    enemySkin = SkinType.BossCyberCommander, enemyColorIndex = 0,
                    useCustomThemeColor = true, enemyThemeColor = new Color(0.0f, 0.90f, 1.0f),
                    enemyWeapon = WeaponType.CyberLightblade, enemySkill1 = SkillId.CyberVanguard, enemySkill2 = SkillId.CyberVanguard,
                    enemyMaxHp = 1650, enemyDamageMultiplier = 0.90f, enemyScale = 1.12f,
                    enemyMoveSpeed = 8.8f, enemyJumpForce = 15.8f, aiDifficulty = ControlType.AI_Hard,
                    bossMechanicId = BossMechanicId.Elite4_CyberMimicTitan,
                    hasUnlockReward = true, unlockWeapon = WeaponType.CyberLightblade, unlockSkill = SkillId.CyberVanguard,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Thống Lĩnh Cận Vệ Cyber", "Dữ liệu kiếm pháp của ngươi đã được thu thập từ rất lâu trước đêm ám sát. Những võ sĩ cổ hủ như các ngươi chỉ là bậc thang cho thời đại mới của Bệ Hạ."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Các ngươi đánh cắp võ đạo sư môn ta, cướp bảo vật, sát hại người vô tội rồi gọi đó là thời đại mới? Ta sẽ phá hủy cái thành trì này từ gốc rễ!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Hệ Thống Lõi Dữ Liệu", "[Giải mã thành công — Hồ Sơ Tối Mật Hoàng Gia]: Lo sợ tuổi thọ phàm trần cạn kiệt, Nhà Vua đã thuê Huyết Nguyệt cướp Ảnh Tâm Ngọc và dùng đồ đệ Thái Cổ Môn làm vật thế thân."),
                        new StoryDialogueLine("Hệ Thống Lõi Dữ Liệu", "Viên ngọc đã được dùng để xé rách không gian, mở Hành Lang Tinh Tú trên đỉnh Hoàng Thành nhằm hấp thụ thần lực bất tử. Nghi thức đang ở giai đoạn cuối — tọa độ cổng dịch chuyển đã mở khóa.")
                    },
                    defeatTaunts = new string[]
                    {
                        "Ta đã sao chép xong toàn bộ chiêu thức của ngươi — và thành thật mà nói, dữ liệu đó quá tầm thường.",
                        "Thật nực cười khi ngươi vẫn tin vào thứ võ đạo lỗi thời trước bộ giáp tối tân của Thành Trì.",
                        "Xác suất chiến thắng của ngươi là 0%. Kết quả này đã được tính trước từ lúc ngươi bước qua cánh cổng."
                    }
                },

                // ==================== CHƯƠNG 5 (Màn 17 - 20) ====================
                new StoryStageDef
                {
                    stageNumber = 17, chapterIndex = 5, stageInChapter = 1,
                    stageTitle = "Màn 5-1: Rìa Vết Nứt Không Gian",
                    stageSubtitle = "Manh mối 1/3 • Cấm vệ bị biến chất",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 5,
                    enemyName = "Cấm Vệ Hắc Hóa I", enemyTitle = "Tàn Dư Hoàng Cung",
                    enemySkin = SkinType.Celestial, enemyColorIndex = 4,
                    enemyWeapon = WeaponType.Unarmed, enemySkill1 = SkillId.ShadowStep, enemySkill2 = SkillId.MeteorSlam,
                    enemyMaxHp = 1400, enemyDamageMultiplier = 0.88f, enemyScale = 1.0f,
                    enemyMoveSpeed = 8.9f, enemyJumpForce = 16.0f, aiDifficulty = ControlType.AI_Hard,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Cấm Vệ Hắc Hóa", "Kẻ phàm trần... không được phép quấy rầy nghi thức thăng thần của Bệ Hạ..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Bọn chúng đều đã bị luồng năng lượng rò rỉ từ Ảnh Tâm Ngọc ăn mòn mất cả lý trí!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Cấm Vệ Hắc Hóa", "Bầu trời... đang nứt toác... Bệ Hạ sắp hợp nhất hoàn toàn với tinh không..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Không còn nhiều thời gian nữa, ta phải xuyên qua hành lang này ngay lập tức!)", true)
                    },
                    defeatTaunts = creep5Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 18, chapterIndex = 5, stageInChapter = 2,
                    stageTitle = "Màn 5-2: Hành Lang Mất Trọng Lực",
                    stageSubtitle = "Manh mối 2/3 • Nghi thức sắp hoàn tất",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 5,
                    enemyName = "Cấm Vệ Hắc Hóa II", enemyTitle = "Tinh Anh Cấm Quân",
                    enemySkin = SkinType.Celestial, enemyColorIndex = 4,
                    enemyWeapon = WeaponType.Katana, enemySkill1 = SkillId.CycloneSpin, enemySkill2 = SkillId.ExecutionLaser,
                    enemyMaxHp = 1425, enemyDamageMultiplier = 0.89f, enemyScale = 1.0f,
                    enemyMoveSpeed = 9.0f, enemyJumpForce = 16.0f, aiDifficulty = ControlType.AI_Hard,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Cấm Vệ Hắc Hóa", "Ánh sao đã hội tụ. Triều đại cũ đã chết, chỉ còn vị thần bất tử ngự trị!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Một kẻ chà đạp sinh linh để cầu trường sinh không bao giờ là thần!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Cấm Vệ Hắc Hóa", "Ngươi... vẫn cố chống cự sao? Hộ Vệ Tinh Tú sẽ xé nát không gian chôn vùi ngươi..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Phía trước là thực thể canh giữ lối vào Ngai Vàng. Ta đã đi tới tận đây rồi, không thể lùi bước.)", true)
                    },
                    defeatTaunts = creep5Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 19, chapterIndex = 5, stageInChapter = 3,
                    stageTitle = "Màn 5-3: Ngưỡng Cửa Tinh Không",
                    stageSubtitle = "Manh mối 3/3 • Phòng tuyến cuối cùng",
                    kind = StoryStageKind.Creep,
                    arenaType = ArenaType.StoryPath, creepTintIndex = 5,
                    enemyName = "Tổng Đội Cấm Vệ", enemyTitle = "Lá Chắn Cuối Của Ngai Vàng",
                    enemySkin = SkinType.Celestial, enemyColorIndex = 3,
                    enemyWeapon = WeaponType.Spear, enemySkill1 = SkillId.DarkSurge, enemySkill2 = SkillId.ShadowCounter,
                    enemyMaxHp = 1450, enemyDamageMultiplier = 0.90f, enemyScale = 1.02f,
                    enemyMoveSpeed = 9.0f, enemyJumpForce = 16.2f, aiDifficulty = ControlType.AI_Hard,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Tổng Đội Cấm Vệ", "Bước qua xác ta nếu ngươi dám đối mặt Hộ Vệ Tinh Tú và Bệ Hạ!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Vì Sư phụ, vì Anh trai, hôm nay ta sẽ chấm dứt toàn bộ cơn ác mộng này!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Tổng Đội Cấm Vệ", "Cổng Tinh Vực... đã ở ngay trước mặt ngươi..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Vũ Trụ Vô Tận... Hộ Vệ Tinh Tú đang đợi ở phía trước.)", true)
                    },
                    defeatTaunts = creep5Taunts
                },
                new StoryStageDef
                {
                    stageNumber = 20, chapterIndex = 5, stageInChapter = 4,
                    stageTitle = "Màn 5-4 (ELITE 5): HỘ VỆ TINH TÚ",
                    stageSubtitle = "Vũ Trụ Vô Tận • Mở khóa Thiên Luân & Tinh Không Lỗ Sâu",
                    kind = StoryStageKind.Elite,
                    arenaType = ArenaType.CosmicGalaxy, creepTintIndex = 0,
                    enemyName = "Hộ Vệ Tinh Tú", enemyTitle = "ELITE 5 — KẺ CANH GIỮ NGƯỠNG CỬA THẦN GIỚI",
                    enemySkin = SkinType.BossAstralGuardian, enemyColorIndex = 4,
                    useCustomThemeColor = true, enemyThemeColor = new Color(0.60f, 0.85f, 1.0f),
                    enemyWeapon = WeaponType.CelestialRing, enemySkill1 = SkillId.WormholeShift, enemySkill2 = SkillId.WormholeShift,
                    enemyMaxHp = 1750, enemyDamageMultiplier = 0.90f, enemyScale = 1.15f,
                    enemyMoveSpeed = 9.0f, enemyJumpForce = 16.0f, aiDifficulty = ControlType.AI_Hard,
                    bossMechanicId = BossMechanicId.Elite5_AstralAnomaly,
                    hasUnlockReward = true, unlockWeapon = WeaponType.CelestialRing, unlockSkill = SkillId.WormholeShift,
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Hộ Vệ Tinh Tú", "Một kẻ phàm trần lại dám đặt chân tới ngưỡng cửa của thần lực? Nghi thức hợp nhất Ảnh Tâm Ngọc sắp hoàn tất. Không ai được phép làm gián đoạn Bệ Hạ."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Một ngai vàng dựng trên xác của Sư phụ ta, anh trai ta và hàng ngàn sinh mạng bị chà đạp không bao giờ xứng đáng bước lên hàng thần thánh. Tránh đường!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Hộ Vệ Tinh Tú", "Bốn cột đá cổ đã vỡ... Không gian kết giới không còn giữ được nữa... Cánh cổng dẫn thẳng đến Ngai Vàng đã mở toang..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "(Chỉ còn một trận cuối cùng. Ta đến đòi lại Ảnh Tâm Ngọc đây, Bệ Hạ!)", true)
                    },
                    defeatTaunts = new string[]
                    {
                        "Một hạt bụi phàm trần mà cũng mơ tưởng chạm tay vào ngưỡng cửa của các vị thần?",
                        "Ngay cả trọng lực ở đây ngươi còn không chống nổi, lấy gì để đối mặt với Bệ Hạ phía sau cánh cổng?",
                        "Biến mất giữa tinh không đi. Nơi này không có chỗ cho sự kiêu ngạo ngu xuẩn của kẻ yếu."
                    }
                },

                // ==================== CHUNG KẾT (Màn 21 — BOSS CUỐI 2 PHASE) ====================
                new StoryStageDef
                {
                    stageNumber = 21, chapterIndex = 6, stageInChapter = 1,
                    stageTitle = "Màn 21 (BOSS CUỐI): VỊ VUA HẮC HÓA",
                    stageSubtitle = "Đại Điện Hoàng Kim • Quyết Chiến Tối Thượng",
                    kind = StoryStageKind.FinalBoss,
                    arenaType = ArenaType.ChaosThrone, creepTintIndex = 0,
                    enemyName = "Hoàng Đế Phán Quyết", enemyTitle = "BOSS CUỐI — VỊ VUA HẮC HÓA",
                    enemySkin = SkinType.BossEmperor, enemyColorIndex = 3,
                    useCustomThemeColor = true, enemyThemeColor = new Color(1.0f, 0.78f, 0.18f),
                    enemyWeapon = WeaponType.BossScepterBlade, enemySkill1 = SkillId.ImperialSwordArray, enemySkill2 = SkillId.SovereignJudgmentBeam,
                    enemyMaxHp = 1750, phase2MaxHp = 2100,
                    enemyDamageMultiplier = 1.00f, enemyScale = 1.45f, phase2Scale = 1.75f,
                    enemyMoveSpeed = 7.8f, enemyJumpForce = 14.5f, aiDifficulty = ControlType.AI_Hard,
                    bossMechanicId = BossMechanicId.FinalBoss_TwoPhaseSovereign,
                    isMultiPhaseBoss = true,
                    hasUnlockReward = false, // Boss Cuối giữ độc quyền hoàn toàn, không mở khóa Skill/Vũ khí Boss cho Player
                    introDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Vị Vua Hắc Hóa", "Cuối cùng ngươi cũng tới được đây, quân cờ cứng đầu nhất của Thái Cổ Môn. Ta đã cho ngươi nếm đủ nỗi nhục của kẻ phản đồ, đẩy huynh đệ ngươi tự giết lẫn nhau, rồi mượn tay ngươi dọn sạch cả Huyết Nguyệt."),
                        new StoryDialogueLine("Vị Vua Hắc Hóa", "Tất cả mọi người đều phải làm nền cho giây phút ta bước lên đỉnh cao tối thượng này!"),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Ngươi có thể tính toán từng bước đi của kẻ khác, có thể sao chép chiêu thức của ta để lừa dối thiên hạ. Nhưng thứ ngươi cướp được chỉ là vỏ ngoài của sức mạnh. Hôm nay ta đứng đây với di nguyện của Sư phụ và Anh trai — và triều đại dối trá của ngươi sẽ chấm dứt tại đây!", true)
                    },
                    victoryDialogue = new StoryDialogueLine[]
                    {
                        new StoryDialogueLine("Chúa Tể Hỗn Mang", "Không... Không thể nào... Ảnh Tâm Ngọc... sức mạnh bất tử mà ta đánh đổi cả triều đại... đang tan biến..."),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Sức mạnh đoạt bằng máu và dối trá vốn chưa từng thuộc về ngươi. Ánh sáng của Ảnh Tâm Ngọc đã tự mình chối bỏ ngai vàng mục ruỗng này!", true),
                        new StoryDialogueLine("Chúa Tể Hỗn Mang", "Khụ... Một kẻ phàm trần... lại đánh bại cả Tam Giới hợp nhất... Thế gian này rồi sẽ...", false),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Triều đại dối trá đã chấm dứt. Nỗi oan đêm trăng máu cuối cùng cũng được rửa sạch.", true),
                        new StoryDialogueLine("Truyền Nhân Thái Cổ", "Sư phụ, Đại Sư Huynh... đệ đã mang Ảnh Tâm Ngọc trở về Thái Cổ Môn rồi. Hai người hãy yên nghỉ nhé.", true)
                    },
                    defeatTaunts = new string[]
                    {
                        "Thậm chí còn chưa ép nổi ta rời khỏi Hoàng Quyền mà đã gục xuống rồi sao? Quả nhiên ngươi mãi mãi chỉ là một quân cờ hạ đẳng.",
                        "Sư phụ ngươi đặt cả niềm tin vào thứ đệ tử bất tài như ngươi ư? Thật là trò cười lớn nhất của triều đại này!",
                        "Ta còn chưa dùng đến một phần sức mạnh của Ảnh Tâm Ngọc. Cút khỏi ngai điện của ta đi, kẻ bại trận."
                    },
                    defeatTauntsPhase2 = new string[]
                    {
                        "Nhìn xem! Đây mới chính là sức mạnh của Tam Giới hợp nhất — thứ mà lũ phàm nhân ngu muội các ngươi cả đời chỉ biết quỳ lạy!",
                        "Ngươi đã tận mắt chứng kiến Cung Điện sụp đổ, đã nếm trải Hỗn Mang... và rốt cuộc vẫn chỉ là con kiến bị nghiền nát dưới chân ta!",
                        "Di nguyện của sư phụ và anh trai ngươi ư? Tất cả đều vô nghĩa trước vị thần bất tử mới của thế giới này!"
                    }
                }
            };
        }
    }
}
