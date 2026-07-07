using UnityEngine;
using UnityEngine.SceneManagement;

public class WinPanelController : MonoBehaviour
{
    // Hàm này sẽ được gán vào sự kiện OnClick() của Nút Continue
    public void OnContinueClicked()
    {
        // 1. Lấy ra Level người chơi vừa đánh bại
        int completedLevel = GameDataManager.CurrentPlayingLevel;

        // 2. Ghi vào Trí Nhớ Game là "Tôi vừa thắng Level này!"
        // (Để xíu nữa sang màn Home nó biết mà chạy Animation nảy tiền)
        GameDataManager.JustCompletedLevel = completedLevel;

        // 3. Mở khóa Level tiếp theo (nếu chưa mở)
        if (GameDataManager.UnlockedLevel <= completedLevel)
        {
            GameDataManager.UnlockedLevel = completedLevel + 1;
        }

        // 4. Bỏ cộng tiền trực tiếp ở đây. 
        // Tiền sẽ được cộng và lưu chính thức ở HomeMapController lúc chạy xong Animation bay tiền!

        // 5. CHUYỂN CẢNH (HỦY DIỆT MÀN PLAY CŨ BẰNG SCENETRANSITIONMANAGER)
        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadScene("HomeScene");
        }
        else
        {
            // Dự phòng nếu quên thả SceneTransitionManager vào màn hình
            SceneManager.LoadScene("HomeScene", LoadSceneMode.Single);
        }
    }
}
