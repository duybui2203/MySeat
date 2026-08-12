using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class WinPanelController : MonoBehaviour
{
    [Header("UI References")]
    public Button x2RewardBtn;
    public TextMeshProUGUI continueCoinText; // Gắn cục countCoint của nút Continue vào đây
    public TextMeshProUGUI x2RewardCoinText; // Gắn cục countCoint của nút Reward vào đây

    private void OnEnable()
    {
        // Kiểm tra xem nút X2 có nên được hiển thị/bấm được hay không
        if (x2RewardBtn != null)
        {
            // Điều kiện để được bấm: Remote Config cho phép hiển thị quảng cáo (IsRemoteAdsEnabled == true)
            // VÀ AdManager phải có sẵn 1 cái video Reward đang sẵn sàng để chiếu.
            bool canShowAd = GameDataManager.IsRemoteAdsEnabled && 
                             AdManager.Instance != null && 
                             AdManager.Instance.IsRewardedAdReady();
            
            // Hàm này tự động làm mờ nút (xám đi) và vô hiệu hóa các cú bấm (ko phản hồi) nếu false
            x2RewardBtn.interactable = canShowAd;
        }

        // Cập nhật số tiền hiển thị trên 2 nút dựa trên Remote Config
        int baseReward = GameDataManager.RemoteLevelRewardCoin;
        
        if (continueCoinText != null)
        {
            continueCoinText.text = "+" + baseReward.ToString();
        }

        if (x2RewardCoinText != null)
        {
            x2RewardCoinText.text = "+" + (baseReward * 2).ToString();
        }
    }
    // Hàm này sẽ được gán vào sự kiện OnClick() của Nút Continue
    public void OnContinueClicked()
    {
        int baseReward = GameDataManager.RemoteLevelRewardCoin;
        
        if (AdManager.Instance != null)
        {
            // Bấm Continue thì hiện Ads Full (Interstitial), tắt ads thì chạy tiếp luồng bình thường
            AdManager.Instance.ShowInterstitialAd(onClosed: () => 
            {
                ProceedToHome(baseReward); // Nhận vàng theo Remote Config
            });
        }
        else
        {
            ProceedToHome(baseReward);
        }
    }

    // Hàm này sẽ được gán vào sự kiện OnClick() của Nút X2 Reward
    public void OnX2RewardClicked()
    {
        int baseReward = GameDataManager.RemoteLevelRewardCoin;
        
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
                    // Đóng ads xong thì về Home, nếu có xem thành công thì x2 vàng, còn nếu tắt ngang thì x1
                    ProceedToHome(isRewarded ? baseReward * 2 : baseReward);
                }
            );
        }
        else
        {
            // Nếu không có ads (hoặc mạng lỗi) thì luồng bình thường, user yêu cầu x2 reward vẫn được x2
            ProceedToHome(baseReward * 2);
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
