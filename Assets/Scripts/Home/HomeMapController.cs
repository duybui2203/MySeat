using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class HomeMapController : MonoBehaviour
{
    public GameObject seatPrefab;
    public Transform contentContainer;
    public ScrollRect scrollRect;

    IEnumerator Start()
    {
        BuildMap();

        yield return null;
        yield return null;

        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 0f;
        }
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
    }
}