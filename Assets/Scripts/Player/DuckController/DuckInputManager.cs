using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Spine.Unity;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class DuckInputManager : MonoBehaviour
{
    private DuckDragController currentDraggedDuck = null;
    private float dragThreshold = 20f;
    private Vector2 pointerDownPos;
    private Finger trackingFinger = null;

    [Header("Tối ưu hóa (Optimization)")]
    [Tooltip("Chọn đúng Layer của Vịt để bỏ qua việc quét các vật thể thừa (Ghế, Nền)")]
    public LayerMask duckLayerMask = ~0; // Mặc định là All (Everything)
    private Camera mainCamera;
    
    // Mảng cố định để chứa kết quả va chạm, KHÔNG tốn rác RAM (GC Allocation)
    private Collider2D[] hitResults = new Collider2D[20]; 

    void Awake()
    {
        mainCamera = Camera.main; // Lưu sẵn Camera để tránh Unity phải đi tìm mỗi khi chạm
    }

    // 1. Đăng ký Event (Chỉ lắng nghe, không tốn CPU mỗi frame)
    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
        Touch.onFingerDown += OnFingerDown;
        Touch.onFingerMove += OnFingerMove;
        Touch.onFingerUp += OnFingerUp;
    }

    // 2. Hủy đăng ký Event để dọn dẹp bộ nhớ
    void OnDisable()
    {
        Touch.onFingerDown -= OnFingerDown;
        Touch.onFingerMove -= OnFingerMove;
        Touch.onFingerUp -= OnFingerUp;
        EnhancedTouchSupport.Disable();
    }

    // 3. EVENT: Chỉ bắn ra đúng 1 lần khi có ngón tay CHẠM vào màn hình
    private void OnFingerDown(Finger finger)
    {
        // Đang kéo vịt rồi thì bỏ qua các ngón tay khác chạm thêm vào
        if (currentDraggedDuck != null) return;

        Vector2 mousePos = finger.screenPosition;
        // Dùng Camera đã cache (Nhanh hơn Camera.main)
        Vector2 worldPos = mainCamera.ScreenToWorldPoint(mousePos);
        
        // Zero GC Allocation: Bắn tia quét và lưu kết quả vào mảng có sẵn (hitResults). Kèm theo lọc Layer.
        int hitCount = Physics2D.OverlapPointNonAlloc(worldPos, hitResults, duckLayerMask.value);
        
        DuckDragController topDuck = null;
        int maxOrder = int.MinValue;

        for (int i = 0; i < hitCount; i++)
        {
            if (hitResults[i].TryGetComponent<DuckDragController>(out var duck))
            {
                if (!duck.hasWon)
                {
                    MeshRenderer mr = duck.skeletonAnimation != null ? duck.skeletonAnimation.GetComponent<MeshRenderer>() : null;
                    int order = mr != null ? mr.sortingOrder : 0;
                    if (order > maxOrder)
                    {
                        maxOrder = order;
                        topDuck = duck;
                    }
                }
            }
        }

        if (topDuck != null)
        {
            Debug.Log($"[DuckInputManager EVENT] 🎯 Chọn trúng Vịt: {topDuck.gameObject.name}");
            currentDraggedDuck = topDuck;
            trackingFinger = finger;
            pointerDownPos = mousePos;
            currentDraggedDuck.OnManualPointerDown();
        }
    }

    // 4. EVENT: Chỉ bắn ra liên tục khi ngón tay DI CHUYỂN (không di chuyển = không chạy)
    private void OnFingerMove(Finger finger)
    {
        if (currentDraggedDuck != null && trackingFinger == finger)
        {
            Vector2 mousePos = finger.screenPosition;
            
            if (!currentDraggedDuck.isDragging)
            {
                // Nếu ngón tay trượt quá ngưỡng dragThreshold -> Bắt đầu nhấc vịt lên
                if (Vector2.Distance(pointerDownPos, mousePos) > dragThreshold)
                {
                    if (currentDraggedDuck.introManager == null || currentDraggedDuck.introManager.CanDrag())
                    {
                        currentDraggedDuck.OnManualBeginDrag(mousePos);
                    }
                }
            }
            else
            {
                // Cập nhật tọa độ vịt theo tay
                currentDraggedDuck.OnManualDrag(mousePos);
            }
        }
    }

    // 5. EVENT: Chỉ bắn ra đúng 1 lần khi NHẤC ngón tay lên
    private void OnFingerUp(Finger finger)
    {
        if (currentDraggedDuck != null && trackingFinger == finger)
        {
            if (currentDraggedDuck.isDragging)
            {
                currentDraggedDuck.OnManualEndDrag();
            }
            else
            {
                // Nếu chỉ tap nhẹ (không trượt quá dragThreshold) -> Hiện bong bóng thông tin
                currentDraggedDuck.ToggleInfoBubble();
            }
            currentDraggedDuck = null;
            trackingFinger = null;
        }
    }
}
