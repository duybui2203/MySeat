using UnityEngine;

public class AutoShowBanner : MonoBehaviour
{
    void Start()
    {
        // Khi màn hình này vừa bật lên (Ví dụ: HomeScene) thì tự động gọi lệnh bật Banner
        if (AdManager.Instance != null)
        {
            AdManager.Instance.ShowBannerAd();
        }
    }

    void OnDestroy()
    {
        // Khi người chơi rời khỏi màn hình này (Ví dụ: bấm nút Play để sang màn Gameplay)
        // Thì script này bị hủy -> Tự động gọi lệnh ẩn Banner đi để không vướng víu lúc chơi game.
        if (AdManager.Instance != null)
        {
            AdManager.Instance.HideBannerAd();
        }
    }
}
