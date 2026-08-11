using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Firebase.RemoteConfig;
using Firebase.Extensions;

public class RemoteConfigManager : MonoBehaviour
{
    public static RemoteConfigManager Instance { get; private set; }

    // === DANH SÁCH CÁC KEY TRÊN REMOTE CONFIG ===
    // Bạn phải tạo đúng các key này trên trang web Firebase Console nhé!
    private const string KEY_IS_ADS_ENABLED = "is_ads_enabled";
    private const string KEY_LEVEL_REWARD_COIN = "level_reward_coin";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        // Lắng nghe khi FirebaseManager khởi tạo xong thì bắt đầu kéo dữ liệu về
        FirebaseManager.OnFirebaseInitialized += SetupAndFetchRemoteConfig;
    }

    private void OnDisable()
    {
        FirebaseManager.OnFirebaseInitialized -= SetupAndFetchRemoteConfig;
    }

    private void SetupAndFetchRemoteConfig()
    {
        // 1. Cài đặt các giá trị MẶC ĐỊNH (phòng khi không có mạng hoặc chưa tải được)
        Dictionary<string, object> defaults = new Dictionary<string, object>
        {
            { KEY_IS_ADS_ENABLED, true },      // Mặc định là CÓ quảng cáo
            { KEY_LEVEL_REWARD_COIN, 10 }      // Mặc định qua màn thưởng 10 xu
        };

        FirebaseRemoteConfig.DefaultInstance.SetDefaultsAsync(defaults).ContinueWithOnMainThread(task =>
        {
            Debug.Log("[RemoteConfig] Đã set giá trị mặc định xong. Đang tiến hành tải dữ liệu từ Server...");
            FetchDataAsync();
        });
    }

    private void FetchDataAsync()
    {
        // Đặt thời gian cache bằng 0 để lúc Dev nó cập nhật ngay lập tức. 
        // LƯU Ý: Khi phát hành game thật, bạn nên đổi thành TimeSpan.FromHours(12) để đỡ tốn băng thông.
        Task fetchTask = FirebaseRemoteConfig.DefaultInstance.FetchAsync(TimeSpan.Zero);
        
        fetchTask.ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled)
            {
                Debug.LogWarning("[RemoteConfig] Việc tải bị hủy.");
                return;
            }
            if (task.IsFaulted)
            {
                Debug.LogError("[RemoteConfig] Việc tải bị lỗi. Vẫn dùng giá trị mặc định.");
                ApplyRemoteConfigValues(); // Vẫn gọi để áp dụng giá trị mặc định
                return;
            }

            Debug.Log("[RemoteConfig] Đã tải dữ liệu thành công! Đang kích hoạt...");
            FirebaseRemoteConfig.DefaultInstance.ActivateAsync().ContinueWithOnMainThread(activateTask => 
            {
                ApplyRemoteConfigValues();
            });
        });
    }

    private void ApplyRemoteConfigValues()
    {
        // 2. LẤY DỮ LIỆU TỪ REMOTE CONFIG VÀ LƯU VÀO GAME
        
        // Lấy cờ bật/tắt quảng cáo
        bool isAdsEnabled = FirebaseRemoteConfig.DefaultInstance.GetValue(KEY_IS_ADS_ENABLED).BooleanValue;
        
        // Lấy số xu thưởng
        int levelReward = (int)FirebaseRemoteConfig.DefaultInstance.GetValue(KEY_LEVEL_REWARD_COIN).LongValue;

        // Lưu vào GameDataManager để các hệ thống khác (AdManager, WinPanel...) lấy dùng
        GameDataManager.IsRemoteAdsEnabled = isAdsEnabled;
        GameDataManager.RemoteLevelRewardCoin = levelReward;

        Debug.Log($"[RemoteConfig] Áp dụng thành công! Ads Enabled: {isAdsEnabled}, Level Reward: {levelReward}");
    }
}
