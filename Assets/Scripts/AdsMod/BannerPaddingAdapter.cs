using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class BannerPaddingAdapter : MonoBehaviour
{
    public enum RectAdjustMode
    {
        MovePosition,  // Dành cho các object kích thước cố định (ví dụ: BottomNavBar). Nó sẽ BÊ NGUYÊN object đẩy lên trên.
        ShrinkBottom   // Dành cho các object dãn toàn màn hình (ví dụ: ContentContainer). Nó sẽ BÓP ĐÁY object lại để chừa chỗ cho Banner, tránh bị lẹm UI.
    }

    [Tooltip("Chọn cách đẩy UI: \n- MovePosition: Đẩy vị trí lên. \n- ShrinkBottom: Bóp chiều cao đáy lại.")]
    public RectAdjustMode adjustMode = RectAdjustMode.MovePosition;

    [Tooltip("Hệ số nhân chiều cao (Ví dụ: 0.7 nghĩa là đẩy lên 70% chiều cao gốc của Banner).")]
    public float heightMultiplier = 0.7f;

    [Tooltip("Điều chỉnh khoảng cách cộng thêm/trừ đi (pixel).")]
    public float heightOffset = 0f;

    private RectTransform rectTransform;
    private Vector2 originalPosition; // Dùng cho MovePosition
    private Vector2 originalOffsetMin; // Dùng cho ShrinkBottom
    private Canvas parentCanvas;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        originalPosition = rectTransform.anchoredPosition;
        originalOffsetMin = rectTransform.offsetMin;
        parentCanvas = GetComponentInParent<Canvas>();
    }

    void OnEnable()
    {
        AdManager.OnBannerLoadedEvent += HandleBannerLoaded;
        AdManager.OnBannerHiddenEvent += HandleBannerHidden;
    }

    void OnDisable()
    {
        AdManager.OnBannerLoadedEvent -= HandleBannerLoaded;
        AdManager.OnBannerHiddenEvent -= HandleBannerHidden;
    }

    private void HandleBannerLoaded(float bannerHeightPixels)
    {
        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas == null) return;

        // CÁCH TÍNH CHUẨN XÁC 100%:
        // 1. Tính xem Banner chiếm bao nhiêu % chiều cao của màn hình điện thoại thực tế
        float screenPercentage = bannerHeightPixels / (float)Screen.height;

        // 2. Nhân % đó với chiều cao của Canvas trong Unity để ra số Pixel Ảo chính xác tuyệt đối
        // CỘNG THÊM heightOffset và NHÂN VỚI heightMultiplier để linh hoạt điều chỉnh.
        float canvasBannerHeight = (screenPercentage * parentCanvas.GetComponent<RectTransform>().rect.height * heightMultiplier) + heightOffset;

        if (adjustMode == RectAdjustMode.MovePosition)
        {
            Vector2 pos = rectTransform.anchoredPosition;
            pos.y = originalPosition.y + canvasBannerHeight;
            rectTransform.anchoredPosition = pos;
        }
        else if (adjustMode == RectAdjustMode.ShrinkBottom)
        {
            Vector2 offset = rectTransform.offsetMin;
            offset.y = originalOffsetMin.y + canvasBannerHeight;
            rectTransform.offsetMin = offset;
        }
    }

    private void HandleBannerHidden()
    {
        if (adjustMode == RectAdjustMode.MovePosition)
        {
            rectTransform.anchoredPosition = originalPosition;
        }
        else if (adjustMode == RectAdjustMode.ShrinkBottom)
        {
            rectTransform.offsetMin = originalOffsetMin;
        }
    }
}
