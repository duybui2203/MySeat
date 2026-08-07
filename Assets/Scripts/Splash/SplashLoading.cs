using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro; // Thêm thư viện TextMeshPro

public class SplashLoading : MonoBehaviour
{
    [Header("UI References")]
    public Image loadingFill; // Thay vì dùng Slider, ta dùng trực tiếp Image (chế độ Filled)
    public TextMeshProUGUI loadingText; // Khai báo dòng chữ cần tạo hiệu ứng
    
    [Header("Settings")]
    public float loadingTime = 3f; // Thời gian chạy thanh Progress (3 giây)
    public string nextSceneName = "HomeScene"; // Tên scene tiếp theo
    
    [Header("--- DEV HACK ---")]
    [Tooltip("Tích vào đây để XÓA SẠCH DATA mỗi khi chạy game từ màn Splash này")]
    public bool clearDataOnLaunch = true;

    void Start()
    {
        // Khóa tốc độ khung hình ở mức 60 FPS cho toàn bộ game để đảm bảo độ mượt mà
        Application.targetFrameRate = 60;

        // 1. Dọn dẹp dữ liệu nếu được yêu cầu
        if (clearDataOnLaunch)
        {
            GameDataManager.ResetData();
            // Tặng ngay 20 xu làm vốn khởi nghiệp cho người chơi mới
            GameDataManager.TotalCoins = 20;
            Debug.Log("[Splash] Đã xóa sạch Data game (Tặng 20 xu khởi nghiệp)");
        }

        // Đảm bảo thanh bắt đầu từ 0
        if (loadingFill != null)
        {
            loadingFill.fillAmount = 0f;
            StartCoroutine(RunLoading());
        }
        else
        {
            Debug.LogError("Bạn chưa kéo thanh LoadingFill vào Script nhé!");
        }
    }

    IEnumerator RunLoading()
    {
        float timer = 0f;
        string originalText = "Your journey begins soon"; // Nội dung gốc

        // BẮT ĐẦU TẢI NGẦM MÀN HOME TỪ SỚM:
        // Động tác này dời toàn bộ sự giật lag lúc load sang chạy ngầm phía sau thanh Loading
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(nextSceneName);
        asyncLoad.allowSceneActivation = false; // Chốt khóa: Tải xong 100% vẫn không được phép sang màn mới

        // Chạy vòng lặp trong đúng 2 giây
        while (timer < loadingTime)
        {
            timer += Time.deltaTime;
            
            // 1. Cập nhật thanh Loading
            float progress = Mathf.Clamp01(timer / loadingTime);
            loadingFill.fillAmount = progress;
            
            // 2. Hiệu ứng cho Text (Nếu đã kéo Text vào script)
            if (loadingText != null)
            {
                // Hiệu ứng 1: Hiển thị % chạy dần lên
                int percent = Mathf.RoundToInt(progress * 100);
                
                // Hiệu ứng 2: Dấu chấm nhấp nháy (... .. .)
                int dots = Mathf.FloorToInt(timer * 3f) % 4; // Thay đổi 0, 1, 2, 3
                string dotString = new string('.', dots);
                
                // Gắn chữ + dấu chấm + %
                loadingText.text = originalText + dotString + " " + percent + "%";
                
                // Hiệu ứng 3: Làm mờ nhấp nháy (Pulsing Alpha)
                Color textColor = loadingText.color;
                // PingPong giúp giá trị chạy mượt lên xuống giữa 0.3 và 1.0
                textColor.a = 0.3f + Mathf.PingPong(timer * 2f, 0.7f); 
                loadingText.color = textColor;
            }
            
            // Đợi 1 frame rồi chạy tiếp
            yield return null;
        }

        // Đảm bảo đầy 100% khi kết thúc vòng lặp
        loadingFill.fillAmount = 1f;
        if (loadingText != null) 
        {
            loadingText.text = "Ready!";
            Color finalColor = loadingText.color;
            finalColor.a = 1f; // Sáng rõ 100%
            loadingText.color = finalColor;
        }

        // --- TỐI ƯU HÓA OPEN ADS (BẢN CHUẨN MAIN THREAD) ---
        // Thanh progress đã chạy xong 3s. Giờ kiểm tra xem quảng cáo đã có chưa.
        // Nếu chưa có, bắt Main Thread đứng đợi thêm TỐI ĐA 3 GIÂY nữa.
        float waitAdTimer = 0f;
        while (AdManager.Instance != null && !AdManager.Instance.IsAppOpenAdAvailable && waitAdTimer < 3f)
        {
            waitAdTimer += Time.unscaledDeltaTime; // Dùng unscaled để đếm giây thực tế
            yield return null;
        }

        // Nếu mạng tải xong (kể cả ngay lập tức sau 3s đầu, hoặc trong 3s chờ thêm), ta bật nó lên!
        if (AdManager.Instance != null && AdManager.Instance.IsAppOpenAdAvailable && AdManager.Instance.isFirstLoad)
        {
            AdManager.Instance.isFirstLoad = false;
#if !UNITY_EDITOR
            AdManager.Instance.ShowAppOpenAd();
            
            // --- ĐIỂM CHỐT QUAN TRỌNG ---
            // Bắt Splash Scene ĐỨNG IM CHỜ ĐỢI cho đến khi người chơi xem xong và bấm (X) tắt quảng cáo
            while (AdManager.Instance.isShowingAppOpenAd)
            {
                yield return null;
            }
            
            // Người chơi đã tắt quảng cáo xong, chờ thêm 1 tí cho êm rồi mới sang màn Home
            yield return new WaitForSecondsRealtime(0.2f);
#else
            Debug.Log("Đã bỏ qua hiển thị Open Ads trên Editor để tránh lỗi Pause Game.");
#endif
        }

        Debug.Log("Loading xong 100%! Chuẩn bị chuyển cảnh...");
        
        // Kéo bức màn đen che lại trước khi chuyển
        if (SceneTransitionManager.Instance != null)
        {
            yield return StartCoroutine(SceneTransitionManager.Instance.CoverScreen());
        }

        // Bức màn đã che kín bưng -> Mở khóa cho HomeScene lập tức hiện ra
        // Vì đã tải ngầm xong xuôi từ nãy, thao tác này diễn ra trong nháy mắt, KHÔNG HỀ CÓ SỰ KHỰNG LẠI (Freeze)
        asyncLoad.allowSceneActivation = true;
    }
}
