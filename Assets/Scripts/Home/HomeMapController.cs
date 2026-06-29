using UnityEngine;
using UnityEngine.UI;
using System.Collections;

[DefaultExecutionOrder(100)] // Chạy SAU ScrollRect của Unity để đè lại vị trí
public class HomeMapController : MonoBehaviour
{
    public GameObject seatPrefab;
    public Transform contentContainer;
    public ScrollRect scrollRect;

    void Start()
    {
        // Chạy thuật toán đẻ map ngay lập tức (không đợi qua frame) để chống giật hình (flicker)
        BuildMap();
    }

    void BuildMap()
    {
        // Lấy kích thước thực tế của vùng hiển thị (Viewport) đã được ViewPagerSnap ép kích thước chuẩn
        // Lấy kích thước thực tế của vùng hiển thị (Viewport)
        RectTransform viewportRect = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();
        float viewportHeight = viewportRect.rect.height;
        Debug.Log($"[HomeMapController] BuildMap START -> viewportHeight: {viewportHeight}");
        // 2. Khai báo kích thước chuẩn
        float seatHeight = 238f; // Ghế 158 + Line 80
        int bleedCount = 2; // Số ghế "chim mồi" giấu bên ngoài để lừa hiệu ứng đàn hồi
        float peekAmount = seatHeight / 2f; // Lượng hở ra (nửa cái ghế)
        // 3. Tính toán độ lún (Padding Âm) thần thánh
        float hiddenPadding = (bleedCount * seatHeight) + peekAmount;
        
        // 4. Tính toán số ghế CẦN THIẾT để lấp vừa kín cái màn hình này
        int requiredSeats = Mathf.CeilToInt((viewportHeight + hiddenPadding) / seatHeight) + 1; // +1 để an toàn che kín mép dưới
        // --- DỮ LIỆU ĐỘNG ---
        // Lấy từ GameDataManager. Giả sử game có 5 level và User đang ở Level 1.
        int totalLevelsInGame = 5; 
        int currentUnlockedLevel = 1; 

        // 5. Đẻ đúng số ghế mà thuật toán vừa tính ra
        for(int i = 0; i < requiredSeats; i++){
            GameObject newSeat = Instantiate(seatPrefab, contentContainer);
            newSeat.transform.SetAsFirstSibling();

            // SỬA Ở ĐÂY: Ghế dưới cùng sẽ bắt đầu từ Level hiện tại (thay vì Level 1)
            int levelNumber = currentUnlockedLevel + i;

            // GỌI SCRIPT CỦA GHẾ ĐỂ TRANG ĐIỂM
            SeatNodeUI seatUI = newSeat.GetComponent<SeatNodeUI>();
            if (seatUI != null)
            {
                // Vì Map chỉ đẻ từ Level hiện tại trở lên, nên ghế duy nhất mở khóa/active chính là ghế đầu tiên (i == 0)
                bool isCurrentLevel = (i == 0);
                
                seatUI.SetupNode(levelNumber, isCurrentLevel);
            }
        }
        // 6. Áp dụng Padding Âm tự động
        VerticalLayoutGroup layout = contentContainer.GetComponent<VerticalLayoutGroup>();
        if (layout != null)
        {
            layout.padding.top = -Mathf.RoundToInt(hiddenPadding);
        }
        
        // BẮT BUỘC ÉP UNITY TÍNH TOÁN LẠI CHIỀU CAO CỦA CONTENT NGAY LẬP TỨC
        RectTransform contentRect = contentContainer.GetComponent<RectTransform>();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        Canvas.ForceUpdateCanvases(); // Bắt buộc ScrollRect phải nhận diện được chiều cao mới

        // 7. TỰ ÉP VỊ TRÍ CUỘN XUỐNG ĐÁY BẰNG TỌA ĐỘ THỰC TẾ (Không dùng verticalNormalizedPosition vì dễ bị bug)
        if (scrollRect.viewport != null)
        {
            float contentHeight = contentRect.rect.height;
            float viewportH = scrollRect.viewport.rect.height;
            float targetY = Mathf.Max(0, contentHeight - viewportH);
            Vector2 pos = contentRect.anchoredPosition;
            pos.y = targetY;
            contentRect.anchoredPosition = pos;
            
            Debug.Log($"[HomeMapController] BuildMap DONE -> requiredSeats: {requiredSeats}, cHeight: {contentHeight}, vHeight: {viewportH}, targetY: {targetY}, pos.y set to: {contentRect.anchoredPosition.y}");
        }
        scrollRect.verticalNormalizedPosition = 0f;
    }
}