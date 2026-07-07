using UnityEngine;
using TMPro;

public class PlaySceneUI : MonoBehaviour
{
    public static PlaySceneUI Instance;

    [Header("--- KÉO THẢ TỪ CANVAS VÀO ĐÂY ---")]
    public RectTransform topBar;
    public TextMeshProUGUI levelText; // Kéo chữ Level 1 trên TopBar vào đây
    public GameObject textIntro;
    public GameObject handPick;
    public GameObject winPanel;

    void Awake()
    {
        // Khởi tạo Singleton để các Level Prefab dễ dàng tìm tới xin Data
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void UpdateLevelText(int levelIndex)
    {
        if (levelText != null)
        {
            levelText.text = "Level " + levelIndex.ToString();
        }
    }
}
