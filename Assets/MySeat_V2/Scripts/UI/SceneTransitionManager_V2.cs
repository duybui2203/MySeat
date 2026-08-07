using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SceneTransitionManager_V2 : MonoBehaviour
{
    public static SceneTransitionManager_V2 Instance;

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
            transform.SetParent(null); 
            DontDestroyOnLoad(gameObject); 
            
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
        transitionImage.sprite = loadingDownSprite; 
        
        Image img = transitionImage.GetComponent<Image>();
        if (img != null) img.preserveAspect = false;
        
        RectTransform rt = transitionImage.GetComponent<RectTransform>();
        RectTransform parentRT = rt.parent.GetComponent<RectTransform>();
        
        float screenHeight = parentRT.rect.height;
        float screenWidth = parentRT.rect.width;

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        
        float imageHei = screenHeight * 2.5f;
        rt.sizeDelta = new Vector2(screenWidth, imageHei);

        float startY = (imageHei + screenHeight) / 2f;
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

    public IEnumerator RevealScreen()
    {
        if (transitionImage == null) yield break;

        RectTransform rt = transitionImage.GetComponent<RectTransform>();
        RectTransform parentRT = rt.parent.GetComponent<RectTransform>();
        float screenHeight = parentRT.rect.height;

        float imageHei = rt.sizeDelta.y;
        float startY = 0f;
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
        yield return StartCoroutine(CoverScreen());
        
        AsyncOperation asyncLoad = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(sceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
        while (!asyncLoad.isDone)
        {
            yield return null;
        }

        yield return StartCoroutine(RevealScreen());
    }
}
