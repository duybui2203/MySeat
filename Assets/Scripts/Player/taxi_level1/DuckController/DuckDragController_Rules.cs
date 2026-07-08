using System.Collections;
using UnityEngine;

public partial class DuckDragController : MonoBehaviour
{
    private bool CheckGlobalWinCondition()
    {
        DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();

        // 1. Kiểm tra xem TẤT CẢ vịt đã ngồi và đã vui chưa?
        foreach (var duck in allDucks)
        {
            if (duck.currentSeat == null || !duck.IsHappy())
            {
                return false; // Có 1 đứa buồn hoặc chưa có ghế -> Dừng lại, chưa thắng
            }
        }

        // 2. TẤT CẢ ĐỀU VUI! -> CHIẾN THẮNG
        foreach (var duck in allDucks)
        {
            duck.hasWon = true; // Khóa lại, không cho nhấc lên nữa
        }

        return true;
    }

    // Hàm kiểm tra nhanh xem con vịt có đang vui với chỗ ngồi hiện tại không
    public bool IsHappy()
    {
        if (currentSeat == null) return false;

        switch (requirementType)
        {
            case DuckRequirementType.WindowSeat:
                return currentSeat.isWindowSeat;
            case DuckRequirementType.IsolatedSeat:
                return CheckIsolatedSeatByRaycast();
            case DuckRequirementType.NextToFriend:
                return CheckNextToFriendByRaycast();
            case DuckRequirementType.AnySeat:
            default:
                return true;
        }
    }

    private bool CheckIsolatedSeatByRaycast()
    {
        if (currentSeat == null) return true;

        // 4 hướng chuẩn xác: Lên, Xuống, Trái, Phải
        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        
        foreach (Vector2 dir in directions)
        {
            // Bắn Laser (dài 10f bao trọn xe) theo 4 hướng từ TÂM CỦA CÁI GHẾ
            RaycastHit2D[] hits = Physics2D.RaycastAll(currentSeat.transform.position, dir, 10.0f);
            
            SeatController closestSeat = null;
            float minDistance = float.MaxValue;

            // Lọc ra cái ghế GẦN NHẤT trúng tia (Chính là ghế sát vách ở hướng đó)
            foreach (var hit in hits)
            {
                SeatController seat = hit.collider.GetComponent<SeatController>();
                if (seat != null && seat != currentSeat)
                {
                    float dist = Vector2.Distance(currentSeat.transform.position, seat.transform.position);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        closestSeat = seat;
                    }
                }
            }

            // Nếu hướng này TỒN TẠI 1 cái ghế bên cạnh
            if (closestSeat != null)
            {
                // Kiểm tra xem ghế liền kề đó có người ngồi không
                if (closestSeat.currentOccupant != null)
                {
                    return false;
                }
            }
        }
        
        return true; // Ngồi 1 mình -> Vui
    }

    private bool CheckNextToFriendByRaycast()
    {
        if (currentSeat == null || targetFriend == null) return false;

        // 4 hướng chuẩn xác: Lên, Xuống, Trái, Phải
        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        
        foreach (Vector2 dir in directions)
        {
            // Bắn Laser (dài 10f bao trọn xe) theo 4 hướng từ TÂM CỦA CÁI GHẾ
            RaycastHit2D[] hits = Physics2D.RaycastAll(currentSeat.transform.position, dir, 10.0f);
            
            SeatController closestSeat = null;
            float minDistance = float.MaxValue;

            // Lọc ra cái ghế GẦN NHẤT trúng tia (Chính là ghế sát vách ở hướng đó)
            foreach (var hit in hits)
            {
                SeatController seat = hit.collider.GetComponent<SeatController>();
                if (seat != null && seat != currentSeat)
                {
                    float dist = Vector2.Distance(currentSeat.transform.position, seat.transform.position);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        closestSeat = seat;
                    }
                }
            }

            // Nếu hướng này TỒN TẠI 1 cái ghế bên cạnh
            if (closestSeat != null)
            {
                // Kiểm tra xem người ngồi ở ghế đó CÓ PHẢI LÀ BẠN MÌNH KHÔNG
                if (closestSeat.currentOccupant != null && closestSeat.currentOccupant == targetFriend)
                {
                    return true; // Tìm thấy bạn ngồi sát vách -> Vui
                }
            }
        }
        
        return false; // Quét hết 4 hướng không thấy bạn -> Buồn
    }
}
