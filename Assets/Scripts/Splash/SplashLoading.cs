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
    public float loadingTime = 2f; // Thời gian chạy (2 giây)
    public string nextSceneName = "MainMenuScene"; // Tên scene tiếp theo

    void Start()
    {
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

        Debug.Log("Loading xong 100%! Chuẩn bị chuyển cảnh...");
        // SceneManager.LoadScene(nextSceneName);
    }
}
