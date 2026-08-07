using UnityEngine;
using UnityEngine.SceneManagement;

public class WinPanelController : MonoBehaviour
{
    // Hàm này sẽ được gán vào sự kiện OnClick() của Nút Continue
    public void OnContinueClicked()
    {
        if (AdManager.Instance != null)
        {
            // Bấm Continue thì hiện Ads Full (Interstitial), tắt ads thì chạy tiếp luồng bình thường
            AdManager.Instance.ShowInterstitialAd(onClosed: () => 
            {
                ProceedToHome(10); // Nhận 10 vàng
            });
        }
        else
        {
            ProceedToHome(10);
        }
    }

    // Hàm này sẽ được gán vào sự kiện OnClick() của Nút X2 Reward
    public void OnX2RewardClicked()
    {
        if (AdManager.Instance != null)
        {
            bool isRewarded = false;
            AdManager.Instance.ShowRewardedAd(
                onSuccess: () => 
                {
                    isRewarded = true; // Đánh dấu là đã xem xong video nhận thưởng thành công
                },
                onClosed: () => 
                {
                    // Đóng ads xong thì về Home, nếu có xem thành công thì x2 vàng (20), còn nếu tắt ngang thì chỉ được 10 vàng
                    ProceedToHome(isRewarded ? 20 : 10);
                }
            );
        }
        else
        {
            // Nếu không có ads (hoặc mạng lỗi) thì luồng bình thường, user yêu cầu x2 reward vẫn được 20 vàng
            ProceedToHome(20);
        }
    }

    private void ProceedToHome(int coinReward)
    {
        // 1. Lấy ra Level người chơi vừa đánh bại
        int completedLevel = GameDataManager.CurrentPlayingLevel;

        // 2. Ghi vào Trí Nhớ Game là "Tôi vừa thắng Level này!"
        GameDataManager.JustCompletedLevel = completedLevel;

        // 3. Mở khóa Level tiếp theo (nếu chưa mở)
        if (GameDataManager.UnlockedLevel <= completedLevel)
        {
            GameDataManager.UnlockedLevel = completedLevel + 1;
        }

        // 4. Lưu số tiền chờ được cộng vào HomeMapController (10 hoặc 20 vàng)
        GameDataManager.PendingCoinReward = coinReward;

        // 5. CHUYỂN CẢNH VỀ HOME
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene("HomeScene");
        }
        else
        {
            SceneManager.LoadScene("HomeScene", LoadSceneMode.Single);
        }
    }
}
