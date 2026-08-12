using UnityEngine;
using GoogleMobileAds.Api;
using System;

public class AdManager : MonoBehaviour
{
    // Events cho Banner đẩy UI
    public static event Action<float> OnBannerLoadedEvent;
    public static event Action OnBannerHiddenEvent;
    public static AdManager Instance { get; private set; }

    // Dùng ID Test của Google. KHI RELEASE GAME THÌ ĐỔI SANG ID THẬT CỦA BẠN.
#if UNITY_ANDROID
    private string bannerId = "ca-app-pub-3940256099942544/6300978111";
    private string interstitialId = "ca-app-pub-3940256099942544/1033173712";
    private string rewardedId = "ca-app-pub-3940256099942544/5224354917";
    private string appOpenId = "ca-app-pub-3940256099942544/9257395921";
#elif UNITY_IOS
    private string bannerId = "ca-app-pub-3940256099942544/2934735716";
    private string interstitialId = "ca-app-pub-3940256099942544/4411468910";
    private string rewardedId = "ca-app-pub-3940256099942544/1712485313";
    private string appOpenId = "ca-app-pub-3940256099942544/5575463023";
#else
    private string bannerId = "unexpected_platform";
    private string interstitialId = "unexpected_platform";
    private string rewardedId = "unexpected_platform";
    private string appOpenId = "unexpected_platform";
#endif

    private BannerView _bannerView;
    private InterstitialAd _interstitialAd;
    private RewardedAd _rewardedAd;
    private AppOpenAd _appOpenAd;
    private DateTime _appOpenExpireTime;
    public bool isFirstLoad = true;
    public bool isShowingAppOpenAd = false;
    public static bool isShowingFullScreenAd = false; // Cờ theo dõi xem có đang bật Ads to không
    private DateTime _lastAdCloseTime = DateTime.MinValue; // Chống bật Open Ad liên tục

    public bool IsAppOpenAdAvailable
    {
        get { return _appOpenAd != null && _appOpenAd.CanShowAd() && DateTime.Now < _appOpenExpireTime; }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private bool _isAdMobInitialized = false;

    private void Start()
    {
        // Khai báo ID điện thoại của bạn là máy Test để không bị Google khóa nick
        System.Collections.Generic.List<string> testDeviceIds = new System.Collections.Generic.List<string>()
        {
            "E1E7B8B6E58F72A70F2E997634FBC153" // ID điện thoại của bạn
        };
        RequestConfiguration requestConfiguration = new RequestConfiguration
        {
            TestDeviceIds = testDeviceIds
        };
        MobileAds.SetRequestConfiguration(requestConfiguration);

        // Khởi tạo AdMob SDK
        MobileAds.Initialize(initStatus => 
        {
            Debug.Log("AdMob Khởi tạo xong!");
            // QUAN TRỌNG: Callback này thường chạy trên Background Thread. 
            // Nếu gọi LoadAds ở đây nó sẽ bị "tịt ngầm" và không bao giờ báo Thành công/Thất bại.
            // Phải dùng cờ này để bắt Update() gọi lệnh Load trên Main Thread!
            _isAdMobInitialized = true;
        });
    }

    private void Update()
    {
        if (_isAdMobInitialized)
        {
            _isAdMobInitialized = false;
            LoadInterstitialAd();
            LoadRewardedAd();
            LoadAppOpenAd();
        }
    }

    // ================= BANNER ADS =================
    public void ShowBannerAd()
    {
        if (GameDataManager.IsNoAds || !GameDataManager.IsRemoteAdsEnabled) return;


        // TRICK TRÁNH GIẬT UI: Dùng lại chiều cao của Banner lần trước lưu trong bộ nhớ
        // Nếu là lần đầu mở game (chưa có lưu), lấy mặc định 50dp quy ra pixel của máy hiện tại.
        float defaultDpi = Screen.dpi == 0 ? 160f : Screen.dpi;
        float defaultHeightPixels = 50f * (defaultDpi / 160f);
        
        float savedHeight = PlayerPrefs.GetFloat("SavedBannerHeight", defaultHeightPixels);
        
        if (savedHeight > 0)
        {
            OnBannerLoadedEvent?.Invoke(savedHeight);
        }

        if (_bannerView != null) 
        {
            _bannerView.Show();
            return;
        }

        // Khởi tạo Banner ở TÍT NGOÀI MÀN HÌNH (Tọa độ -10000) 
        // Để nó tự âm thầm load mạng, người chơi không bị nhìn thấy cái ô trắng xóa cùi bắp
        _bannerView = new BannerView(bannerId, AdSize.Banner, -10000, -10000);
        
        _bannerView.OnBannerAdLoaded += () => 
        {
            float height = _bannerView.GetHeightInPixels();
            
            // Quảng cáo đã có hình đàng hoàng -> Kéo nó về lại đúng vị trí đáy màn hình
            _bannerView.SetPosition(AdPosition.Bottom);

            // Lưu lại chiều cao để lần sau dùng trick
            PlayerPrefs.SetFloat("SavedBannerHeight", height);
            PlayerPrefs.Save();

            // Báo lại cho UI để căn chỉnh chuẩn xác (nhỡ may banner đổi kích thước)
            OnBannerLoadedEvent?.Invoke(height);
        };

        _bannerView.OnBannerAdLoadFailed += (GoogleMobileAds.Api.LoadAdError error) => 
        {
            Debug.LogError("[AdManager] ❌ Banner tải thất bại. Bỏ qua, chờ lần Show sau hoặc gọi lại.");
        };

        AdRequest request = new AdRequest();
        _bannerView.LoadAd(request);
    }

    public void HideBannerAd()
    {
        if (_bannerView != null) 
        {
            _bannerView.Hide();
            OnBannerHiddenEvent?.Invoke(); // Báo UI hạ xuống
        }
    }

    public void DestroyBannerAd()
    {
        if (_bannerView != null) 
        {
            _bannerView.Destroy();
            OnBannerHiddenEvent?.Invoke(); // Báo UI hạ xuống
        }
    }

    // ================= INTERSTITIAL ADS (FULL) =================
    public void LoadInterstitialAd()
    {
        if (GameDataManager.IsNoAds || !GameDataManager.IsRemoteAdsEnabled) return;

        if (_interstitialAd != null)
        {
            _interstitialAd.Destroy();
            _interstitialAd = null;
        }

        AdRequest adRequest = new AdRequest();
        InterstitialAd.Load(interstitialId, adRequest, (InterstitialAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null) 
            {
                Debug.LogError("[AdManager] ❌ Load Interstitial Ad thất bại: " + (error != null ? error.GetMessage() : "ad is null"));
                return;
            }
            
            Debug.Log("[AdManager] ✅ Load Interstitial Ad thành công! Sẵn sàng show.");
            _interstitialAd = ad;

            // Tự động load ads mới khi ads cũ bị đóng
            _interstitialAd.OnAdFullScreenContentClosed += () => 
            {
                Debug.Log("[AdManager] ✖️ Đã đóng Interstitial Ad. Đang load lại cái mới...");
                isShowingFullScreenAd = false;
                _lastAdCloseTime = DateTime.Now;
                _onInterstitialClosed?.Invoke();
                _onInterstitialClosed = null;
                LoadInterstitialAd();
            };
        });
    }

    private Action _onInterstitialClosed;

    public void ShowInterstitialAd(Action onClosed = null)
    {
        if (GameDataManager.IsNoAds || !GameDataManager.IsRemoteAdsEnabled)
        {
            Debug.Log("[AdManager] Bỏ qua Interstitial (Do đã mua NoAds hoặc Remote Config tắt).");
            onClosed?.Invoke();
            return;
        }

        if (_interstitialAd != null && _interstitialAd.CanShowAd())
        {
            Debug.Log("[AdManager] 🚀 Bắn Interstitial Ad lên màn hình!");
            isShowingFullScreenAd = true;
            _onInterstitialClosed = onClosed;
            _interstitialAd.Show();
        }
        else
        {
            Debug.LogWarning("[AdManager] ⚠️ Interstitial Ads chưa sẵn sàng hoặc load bị lỗi trước đó. Chạy luồng bình thường.");
            LoadInterstitialAd();
            onClosed?.Invoke();
        }
    }

    // ================= REWARDED ADS (VIDEO NHẬN THƯỞNG) =================
    public void LoadRewardedAd()
    {
        if (_rewardedAd != null)
        {
            _rewardedAd.Destroy();
            _rewardedAd = null;
        }

        AdRequest adRequest = new AdRequest();
        RewardedAd.Load(rewardedId, adRequest, (RewardedAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null) 
            {
                Debug.LogError("[AdManager] ❌ Load Rewarded Ad thất bại: " + (error != null ? error.GetMessage() : "ad is null"));
                return;
            }
            
            Debug.Log("[AdManager] ✅ Load Rewarded Ad thành công! Sẵn sàng show.");
            _rewardedAd = ad;

            _rewardedAd.OnAdFullScreenContentClosed += () => 
            {
                Debug.Log("[AdManager] ✖️ Đã đóng Rewarded Ad. Đang load lại cái mới...");
                isShowingFullScreenAd = false;
                _lastAdCloseTime = DateTime.Now;
                _onRewardedClosed?.Invoke();
                _onRewardedClosed = null;
                LoadRewardedAd();
            };
        });
    }

    private Action _onRewardedClosed;

    public bool IsRewardedAdReady()
    {
        return _rewardedAd != null && _rewardedAd.CanShowAd();
    }

    public void ShowRewardedAd(Action onSuccess, Action onClosed = null)
    {
        if (_rewardedAd != null && _rewardedAd.CanShowAd())
        {
            Debug.Log("[AdManager] 🚀 Bắn Rewarded Ad lên màn hình!");
            isShowingFullScreenAd = true;
            _onRewardedClosed = onClosed;
            _rewardedAd.Show((Reward reward) =>
            {
                Debug.Log("[AdManager] 🎁 Đã nhận được thưởng từ Rewarded Ad!");
                onSuccess?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[AdManager] ⚠️ Rewarded Ads chưa sẵn sàng hoặc load bị lỗi trước đó. Chạy luồng bình thường.");
            LoadRewardedAd();
            // Nếu không có ads, luồng bình thường vẫn cho nhận thưởng theo yêu cầu
            onSuccess?.Invoke();
            onClosed?.Invoke();
        }
    }

    // ================= APP OPEN ADS =================
    public void LoadAppOpenAd()
    {
        if (GameDataManager.IsNoAds || !GameDataManager.IsRemoteAdsEnabled) return;

        if (_appOpenAd != null)
        {
            _appOpenAd.Destroy();
            _appOpenAd = null;
        }

        AdRequest adRequest = new AdRequest();
        AppOpenAd.Load(appOpenId, adRequest, (AppOpenAd ad, LoadAdError error) =>
        {
            if (error != null)
            {
                Debug.LogError("[AdManager] ❌ Load App Open Ad THẤT BẠI. Lỗi: " + error.GetMessage());
                return;
            }
            if (ad == null) return;

            Debug.Log("[AdManager] ✅ Load App Open Ad THÀNH CÔNG! Sẵn sàng hiển thị.");
            _appOpenAd = ad;
            // App Open Ad sẽ hết hạn sau 4 tiếng theo luật của Google
            _appOpenExpireTime = DateTime.Now + TimeSpan.FromHours(4);
            
            // Xử lý sự kiện khi tắt quảng cáo
            _appOpenAd.OnAdFullScreenContentClosed += () => 
            {
                Debug.Log("[AdManager] ✖️ Người chơi đã đóng App Open Ad!");
                isShowingAppOpenAd = false;
                _lastAdCloseTime = DateTime.Now;
                LoadAppOpenAd(); // Tự tải lại cái mới
            };
        });
    }

    public void ShowAppOpenAd()
    {
        if (GameDataManager.IsNoAds || !GameDataManager.IsRemoteAdsEnabled) return;

        if (_appOpenAd != null && _appOpenAd.CanShowAd() && DateTime.Now < _appOpenExpireTime)
        {
            Debug.Log("[AdManager] 🚀 Bắn App Open Ad lên màn hình!");
            isShowingAppOpenAd = true;
            _appOpenAd.Show();
        }
        else
        {
            Debug.Log("[AdManager] ⚠️ App Open Ad chưa sẵn sàng để show. Gọi load lại.");
            LoadAppOpenAd();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused) // Khi quay lại game
        {
            // TÌNH HUỐNG 1: Unity tỉnh dậy TRƯỚC KHI AdMob kịp báo sự kiện Close
            if (isShowingFullScreenAd)
            {
                Debug.Log("[AdManager] Vừa quay lại từ Full/Reward Ad (Biến cờ). Bỏ qua Open Ad.");
                isShowingFullScreenAd = false; 
                _lastAdCloseTime = DateTime.Now; // Chốt lại thời gian cho an toàn
                return;
            }

            // TÌNH HUỐNG 2: AdMob báo Close TRƯỚC, sau đó Unity mới tỉnh dậy
            if ((DateTime.Now - _lastAdCloseTime).TotalSeconds < 5) 
            {
                Debug.Log("[AdManager] Vừa mới tắt quảng cáo khác xong (Time check), bỏ qua Open Ad!");
                return;
            }

#if !UNITY_EDITOR
            ShowAppOpenAd();
#else
            Debug.Log("[AdManager] Bỏ qua App Open Ad khi Unpause trong Editor để tránh phiền phức.");
#endif
        }
    }
}
