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

    public IEnumerator CoverScreen()
    {
        if (transitionImage == null) yield break;

        transitionImage.gameObject.SetActive(true);
        // Bắt buộc dùng bg_paint_dripping
        transitionImage.sprite = loadingDownSprite; // BẠN HÃY GÁN ẢNH bg_paint_dripping VÀO Ô NÀY!
        
        Image img = transitionImage.GetComponent<Image>();
        if (img != null) img.preserveAspect = false;
        
        RectTransform rt = transitionImage.GetComponent<RectTransform>();
        RectTransform parentRT = rt.parent.GetComponent<RectTransform>();
        
        float screenHeight = parentRT.rect.height;
        float screenWidth = parentRT.rect.width;

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        
        // Vì ảnh bg_paint_dripping cực kỳ dài (2000x4332), 
        // ta thiết lập chiều cao gấp 2.5 lần màn hình để đảm bảo phần Đen Đặc ở giữa che kín hoàn toàn
        float imageHei = screenHeight * 2.5f;
        rt.sizeDelta = new Vector2(screenWidth, imageHei);

        // Bắt đầu: Đáy của ảnh (bọt nước rơi xuống) vừa chạm đỉnh màn hình
        float startY = (imageHei + screenHeight) / 2f;
        // Kết thúc: Tâm ảnh (vùng đen đặc) nằm ngay chính giữa màn hình (0)
        float endY = 0f;

        rt.anchoredPosition = new Vector2(0, startY);

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);
            rt.anchoredPosition = new Vector2(0, Mathf.Lerp(startY, endY, t));
            yield return null;
        }
        
        rt.anchoredPosition = new Vector2(0, endY);
    }

    /// <summary>
    /// Kéo bức màn tuột xuống tiếp để lộ ra màn hình Game
    /// </summary>
    public IEnumerator RevealScreen()
    {
        if (transitionImage == null) yield break;

        // Dùng luôn tấm ảnh bg_paint_dripping đang che dở, không cần tráo
        RectTransform rt = transitionImage.GetComponent<RectTransform>();
        RectTransform parentRT = rt.parent.GetComponent<RectTransform>();
        float screenHeight = parentRT.rect.height;

        float imageHei = rt.sizeDelta.y;

        // Bắt đầu: Vùng đen đặc đang nằm chính giữa màn hình (khớp với CoverScreen)
        float startY = 0f;
        
        // Kết thúc: Tiếp tục tuột xuống, phần bọt nước chĩa lên trên sẽ đi qua màn hình và rời khỏi đáy màn hình
        float endY = -(imageHei + screenHeight) / 2f;

        rt.anchoredPosition = new Vector2(0, startY);

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);
            rt.anchoredPosition = new Vector2(0, Mathf.Lerp(startY, endY, t));
            yield return null;
        }

        transitionImage.gameObject.SetActive(false);
    }

    /// <summary>
    /// Kéo màn đen xuống, chuyển cảnh, rồi màn đen tự kéo lên ở Scene mới
    /// </summary>
    public void LoadScene(string sceneName)
    {
        // Khi bắt đầu chuyển cảnh (ví dụ bấm nút Play), tắt luôn Banner ngay lập tức cho đỡ vướng
        if (AdManager.Instance != null)
        {
            AdManager.Instance.HideBannerAd();
        }

        StartCoroutine(TransitionAndLoad(sceneName));
    }

    private IEnumerator TransitionAndLoad(string sceneName)
    {
        // 1. Chờ màn đen che kín
        yield return StartCoroutine(CoverScreen());
        
        // 2. Load Scene mới (Dùng Async để không bị giật lag/ANR)
        AsyncOperation asyncLoad = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        // 3. Mở rèm (Có thể gọi ở Start của Scene mới cũng được, nhưng gọi luôn ở đây cho tiện)
        yield return StartCoroutine(RevealScreen());
    }
}
