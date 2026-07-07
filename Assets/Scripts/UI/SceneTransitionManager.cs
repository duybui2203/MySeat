using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance;

    [Header("UI References")]
    public Image transitionImage; 
    public Sprite loadingDownSprite;
    public Sprite loadingUpSprite;
    
    [Header("Settings")]
    public float transitionDuration = 0.5f;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            transform.SetParent(null); // Đảm bảo nó nằm ngoài cùng để DontDestroyOnLoad hoạt động
            DontDestroyOnLoad(gameObject); // Giữ nguyên Canvas này khi chuyển sang Scene khác
            
            // Không tự động che màn hình ở Awake nữa, để Splash tự gọi lệnh CoverScreen khi nó load xong.
            if (transitionImage != null)
            {
                transitionImage.gameObject.SetActive(false);
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Kéo bức màn đen từ trên xuống để che kín màn hình
    /// </summary>
    public IEnumerator CoverScreen()
    {
        if (transitionImage == null) yield break;

        transitionImage.gameObject.SetActive(true);
        transitionImage.sprite = loadingDownSprite;
        
        RectTransform rt = transitionImage.GetComponent<RectTransform>();
        float screenHeight = rt.parent.GetComponent<RectTransform>().rect.height;

        // Bắt đầu từ trên đỉnh (ngoài màn hình)
        rt.anchoredPosition = new Vector2(0, screenHeight);

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);
            rt.anchoredPosition = new Vector2(0, Mathf.Lerp(screenHeight, 0, t));
            yield return null;
        }
        
        // Chốt vị trí ở giữa để che hoàn toàn
        rt.anchoredPosition = Vector2.zero;
    }

    /// <summary>
    /// Kéo bức màn đen tuột xuống dưới đáy để lộ ra màn hình Game
    /// </summary>
    public IEnumerator RevealScreen()
    {
        if (transitionImage == null) 
        { 
            Debug.LogError("Transition Image is NULL. Hãy gán CurtainImage vào SceneTransitionManager!"); 
            yield break; 
        } 

        // Không tráo sang loadingUpSprite nữa vì loading_up bị trong suốt một nửa, gây lỗi hở hình.
        // Ta sẽ dùng luôn cái màn đen đang che (loading_down) và rút ngược nó lên trần nhà.
        RectTransform rt = transitionImage.GetComponent<RectTransform>();
        float screenHeight = rt.parent.GetComponent<RectTransform>().rect.height;

        // Bắt đầu từ giữa màn hình (đang che kín)
        rt.anchoredPosition = Vector2.zero;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);
            // Trượt từ giữa màn hình (0) bay ngươc lên trên đỉnh (screenHeight)
            rt.anchoredPosition = new Vector2(0, Mathf.Lerp(0, screenHeight, t));
            yield return null;
        }

        // Ẩn đi khi xong
        transitionImage.gameObject.SetActive(false);
    }

    /// <summary>
    /// Kéo màn đen xuống, chuyển cảnh, rồi màn đen tự kéo lên ở Scene mới
    /// </summary>
    public void LoadScene(string sceneName)
    {
        StartCoroutine(TransitionAndLoad(sceneName));
    }

    private IEnumerator TransitionAndLoad(string sceneName)
    {
        // 1. Chờ màn đen che kín
        yield return StartCoroutine(CoverScreen());
        
        // 2. Load Scene mới (Dùng Single để chắc chắn hủy vĩnh viễn Scene cũ khỏi RAM)
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);

        // 3. Mở rèm (Có thể gọi ở Start của Scene mới cũng được, nhưng gọi luôn ở đây cho tiện)
        yield return StartCoroutine(RevealScreen());
    }
}
