using UnityEngine;
using Firebase;
using Firebase.Extensions;
using System;

public class FirebaseManager : MonoBehaviour
{
    public static FirebaseManager Instance { get; private set; }
    
    // Cờ báo hiệu Firebase đã sẵn sàng để các script khác biết
    public static bool IsFirebaseReady { get; private set; } = false;

    // Sự kiện được gọi khi Firebase khởi tạo xong
    public static event Action OnFirebaseInitialized;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeFirebase();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeFirebase()
    {
        Debug.Log("[Firebase] Đang kiểm tra và khởi tạo...");

        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled)
            {
                Debug.LogError("[Firebase] Quá trình kiểm tra bị hủy!");
                return;
            }
            if (task.IsFaulted)
            {
                Debug.LogError($"[Firebase] Lỗi khởi tạo: {task.Exception}");
                return;
            }

            DependencyStatus dependencyStatus = task.Result;

            if (dependencyStatus == DependencyStatus.Available)
            {
                // Firebase đã sẵn sàng để sử dụng
                Debug.Log("[Firebase] ✅ Khởi tạo THÀNH CÔNG! Sẵn sàng sử dụng các dịch vụ.");
                IsFirebaseReady = true;

                // Gọi sự kiện để báo cho RemoteConfigManager biết mà bắt đầu tải dữ liệu
                OnFirebaseInitialized?.Invoke();
            }
            else
            {
                Debug.LogError($"[Firebase] ❌ Không thể phân giải tất cả các dependencies: {dependencyStatus}");
            }
        });
    }
}
