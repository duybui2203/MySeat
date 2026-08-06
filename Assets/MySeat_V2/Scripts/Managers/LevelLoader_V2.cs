using UnityEngine;
using TMPro;

public class LevelLoader_V2 : MonoBehaviour
{
    [Header("--- NƠI CHỨA CÁC PREFAB LEVEL (V2) ---")]
    public GameObject[] levelPrefabs; 

    [Header("UI")]
    public TextMeshProUGUI txtLevelNumber;

    // Biến lưu giữ Level đang nằm trên màn hình để sau này còn xóa đi
    private GameObject currentSpawnedLevel;

    void Start()
    {
        LoadCurrentLevel();
    }

    public void LoadCurrentLevel()
    {
        // 1. Lấy ra Level hiện tại người chơi đang bấm vào từ màn hình Home
        int currentLvl = GameDataManager_V2.CurrentPlayingLevel;

        // 2. Vì mảng bắt đầu từ 0 (Level 1 = Index 0, Level 2 = Index 1)
        int index = currentLvl - 1;

        // An toàn: Nếu user chơi tới level chưa làm, cho chơi lại level cuối cùng
        if (index >= levelPrefabs.Length) 
        {
            index = levelPrefabs.Length - 1;
        }

        // Nếu index bị âm (lỗi data), cho chơi tạm Level 1
        if (index < 0) index = 0;

        // 3. Xóa Level cũ nếu có (để giải phóng RAM khi chơi lại)
        if (currentSpawnedLevel != null)
        {
            Destroy(currentSpawnedLevel);
        }

        // 4. Đẻ cái Level tương ứng ra màn hình tại tọa độ gốc (0,0,0)
        if (levelPrefabs[index] != null)
        {
            currentSpawnedLevel = Instantiate(levelPrefabs[index], Vector3.zero, Quaternion.identity);
        }

        // 5. Cập nhật chữ hiển thị Level trên TopBar
        if (txtLevelNumber != null)
        {
            txtLevelNumber.text = currentLvl.ToString();
        }
        else if (PlaySceneUI_V2.Instance != null)
        {
            PlaySceneUI_V2.Instance.UpdateLevelText(currentLvl);
        }
    }
}
