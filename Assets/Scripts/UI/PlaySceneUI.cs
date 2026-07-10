using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlaySceneUI : MonoBehaviour
{
    public static PlaySceneUI Instance;

    [Header("--- KÉO THẢ TỪ CANVAS VÀO ĐÂY ---")]
    public RectTransform topBar;
    public TextMeshProUGUI levelText; // Kéo chữ Level 1 trên TopBar vào đây
    public TextMeshProUGUI movesText; // Kéo text của số lượt chơi (Moves) vào đây
    public GameObject textIntro;
    public GameObject handPick;
    public GameObject winPanel;
    public GameObject losePanel;      // Kéo panel Lose vào đây
    public Button btnExit;            // Kéo nút Home/Exit trên Lose Panel vào đây
    public ParticleSystem winFireworks; // Kéo cục MyAwesomeFirework từ Canvas vào đây
    public CanvasGroup hardPanel;     // Kéo cái HardPanel ở ngoài PlayScene vào đây (Nhớ Add Component CanvasGroup cho nó)
    
    [Header("--- PARK LEVEL UI ---")]
    public GameObject introTurnOnLamp; // Kéo bảng IntroTurnOnLamp từ Canvas vào đây
    public Transform introArrow;       // Kéo cái mũi tên bên trong IntroTurnOnLamp vào đây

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

    void Start()
    {
        // Thiết lập nút Exit để quay về Home
        if (btnExit != null)
        {
            btnExit.onClick.AddListener(() =>
            {
                if (SceneTransitionManager.Instance != null)
                {
                    SceneTransitionManager.Instance.LoadScene("HomeScene");
                }
                else
                {
                    SceneManager.LoadScene("HomeScene");
                }
            });
        }
    }

    public void UpdateLevelText(int levelIndex)
    {
        if (levelText != null)
        {
            levelText.text = "Level " + levelIndex.ToString();
        }
    }

    public void UpdateMovesText(int moves)
    {
        if (movesText != null)
        {
            movesText.text = moves.ToString();
        }
    }
}
