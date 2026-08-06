using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlaySceneUI_V2 : MonoBehaviour
{
    public static PlaySceneUI_V2 Instance;

    [Header("--- KÉO THẢ TỪ CANVAS VÀO ĐÂY ---")]
    public RectTransform topBar;
    public TextMeshProUGUI levelText; 
    public TextMeshProUGUI movesText; 
    public GameObject textIntro;
    public GameObject handPick;
    public GameObject winPanel;
    public GameObject losePanel;      
    public Button btnExit;            
    public ParticleSystem winFireworks; 

    void Awake()
    {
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
                if (SceneTransitionManager_V2.Instance != null)
                {
                    SceneTransitionManager_V2.Instance.LoadScene("HomeScene");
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
