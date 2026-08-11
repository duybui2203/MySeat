using UnityEngine;

public static class GameDataManager
{
    private const string KEY_UNLOCKED_LEVEL = "UnlockedLevel";
    private const string KEY_JUST_COMPLETED_LEVEL = "JustCompletedLevel";
    private const string KEY_TOTAL_COINS = "TotalCoins";
    private const string KEY_HAS_SHOWN_DRAG_TUTORIAL = "HasShownDragTutorial";
    private const string KEY_CURRENT_PLAYING_LEVEL = "CurrentPlayingLevel";
    private const string KEY_PENDING_COIN_REWARD = "PendingCoinReward";

    // 1. Level cao nhất đã mở khóa (Mặc định bắt đầu từ Level 1)
    public static int UnlockedLevel
    {
        get { return PlayerPrefs.GetInt(KEY_UNLOCKED_LEVEL, 1); }
        set { PlayerPrefs.SetInt(KEY_UNLOCKED_LEVEL, value); PlayerPrefs.Save(); }
    }

    // 2. Level vừa mới hoàn thành (Dùng để kích hoạt Animation màn Home)
    // -1 nghĩa là không có (Chưa hoàn thành level nào mới)
    public static int JustCompletedLevel
    {
        get { return PlayerPrefs.GetInt(KEY_JUST_COMPLETED_LEVEL, -1); }
        set { PlayerPrefs.SetInt(KEY_JUST_COMPLETED_LEVEL, value); PlayerPrefs.Save(); }
    }

    // 3. Level ĐANG CHƠI HIỆN TẠI (Lưu tạm lúc bấm nút Play ở màn Home)
    public static int CurrentPlayingLevel
    {
        get { return PlayerPrefs.GetInt(KEY_CURRENT_PLAYING_LEVEL, 1); }
        set { PlayerPrefs.SetInt(KEY_CURRENT_PLAYING_LEVEL, value); PlayerPrefs.Save(); }
    }

    // Tiền thưởng đang chờ được cộng (Sau khi xem ads xong hoặc ấn continue)
    public static int PendingCoinReward
    {
        get { return PlayerPrefs.GetInt(KEY_PENDING_COIN_REWARD, 0); }
        set { PlayerPrefs.SetInt(KEY_PENDING_COIN_REWARD, value); PlayerPrefs.Save(); }
    }

    public static int CurrentLevel
    {
        get => PlayerPrefs.GetInt("CurrentLevel", 1);
        set => PlayerPrefs.SetInt("CurrentLevel", value);
    }

    // --- IAP Settings ---
    public static bool IsNoAds
    {
        get => PlayerPrefs.GetInt("IsNoAds", 0) == 1;
        set => PlayerPrefs.SetInt("IsNoAds", value ? 1 : 0);
    }

    // --- Remote Config Settings ---
    public static bool IsRemoteAdsEnabled { get; set; } = true;
    public static int RemoteLevelRewardCoin { get; set; } = 10;

    // 4. Tổng số tiền (Coins)
    public static int TotalCoins
    {
        get { return PlayerPrefs.GetInt(KEY_TOTAL_COINS, 0); }
        set { PlayerPrefs.SetInt(KEY_TOTAL_COINS, value); PlayerPrefs.Save(); }
    }

    // 5. Biến nhớ xem đã từng hiển thị Tutorial Kéo Thả chưa
    // Mặc định là 0 (chưa hiển thị), nếu bằng 1 là đã hiển thị
    public static bool HasShownDragTutorial
    {
        get { return PlayerPrefs.GetInt(KEY_HAS_SHOWN_DRAG_TUTORIAL, 0) == 1; }
        set { PlayerPrefs.SetInt(KEY_HAS_SHOWN_DRAG_TUTORIAL, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // Hàm tiện ích: Cộng thêm tiền
    public static void AddCoins(int amount)
    {
        TotalCoins += amount;
    }

    // Hàm tiện ích: Xóa sạch Data (Dùng cho lúc Dev/Test)
    public static void ResetData()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
    }
}
