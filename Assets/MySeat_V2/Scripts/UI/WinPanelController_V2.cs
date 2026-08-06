using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class WinPanelController_V2 : MonoBehaviour
{
    private bool isClicked = false;

    // Hàm gốc gắn vào sự kiện OnClick của Button
    public void OnContinueClicked()
    {

        // 1. Lấy thông tin Level vừa chơi xong
        int completedLevel = GameDataManager_V2.CurrentPlayingLevel;

        // 2. Cập nhật Level vừa hoàn thành
        GameDataManager_V2.JustCompletedLevel = completedLevel;

        // 3. Nếu level vừa hoàn thành bằng hoặc lớn hơn level cao nhất đang mở khóa, thì mở khóa level tiếp theo
        if (GameDataManager_V2.UnlockedLevel <= completedLevel)
        {
            GameDataManager_V2.UnlockedLevel = completedLevel + 1;
        }

        // 4. Thiết lập level chuẩn bị chơi là level tiếp theo
        GameDataManager_V2.CurrentPlayingLevel = completedLevel + 1;


        // CHUYỂN CẢNH (Dùng SceneTransitionManager_V2 để không bị giật lag và lỗi UI)
        if (SceneTransitionManager_V2.Instance != null)
        {
            SceneTransitionManager_V2.Instance.LoadScene("Gameplay");
        }
        else
        {
            SceneManager.LoadScene("Gameplay", LoadSceneMode.Single);
        }
    }
}
