namespace InkLine
{
    // 抖音渠道专属复访与成长福利状态（partial 拆分，避免膨胀 MetaProgress.cs）：
    // - 侧边栏复访每日补给（严格由 scene=021036 & homepage & sidebar_card 解锁）；
    // - 添加到桌面一次性补给（Android + iOS 全端支持）；
    // - 拍抖音录屏每日首次分享补给。
    public sealed partial class MetaProgress
    {
        public const int DySidebarInk = 200;
        public const int DySidebarStamina = 5;
        public const int DySidebarDiamond = 10;

        public const int DyDesktopInk = 300;
        public const int DyDesktopDiamond = 30;
        public const ChestTier DyDesktopChest = ChestTier.Silver;

        public const int DyVideoInk = 150;
        public const int DyVideoDiamond = 15;

        public int DySidebarClaimDay;
        public bool DyDesktopClaimed;
        public int DyVideoShareDay;

        public bool DySidebarClaimedToday => DySidebarClaimDay == Today;
        public bool DyVideoSharedToday => DyVideoShareDay == Today;

        public bool ClaimDySidebar()
        {
            if (DySidebarClaimedToday) return false;
            DySidebarClaimDay = Today;
            Ink += DySidebarInk;
            Stamina += DySidebarStamina;
            Diamond += DySidebarDiamond;
            Save();
            return true;
        }

        public bool ClaimDyDesktop(out int chestSlot)
        {
            chestSlot = -1;
            if (DyDesktopClaimed) return false;
            DyDesktopClaimed = true;
            Ink += DyDesktopInk;
            Diamond += DyDesktopDiamond;
            chestSlot = GrantChest(DyDesktopChest);
            Save();
            return true;
        }

        public bool ClaimDyVideoShare()
        {
            if (DyVideoSharedToday) return false;
            DyVideoShareDay = Today;
            Ink += DyVideoInk;
            Diamond += DyVideoDiamond;
            Save();
            return true;
        }
    }
}
