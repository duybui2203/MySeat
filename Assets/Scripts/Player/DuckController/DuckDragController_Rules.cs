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
            if (duck.currentSeat == null || !duck.isCurrentlyHappy)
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

    public bool IsHappy()
    {
        return GetFailedRequirementIndex() == -1;
    }

    public int GetFailedRequirementIndex()
    {
        if (currentSeat == null) return 0; // Trả về lỗi mặc định đầu tiên nếu chưa ngồi

        if (duckRules == null || duckRules.Count == 0) return -1;

        for (int i = 0; i < duckRules.Count; i++)
        {
            if (!CheckRequirement(i))
            {
                return i; // Trả về số thứ tự (index) của điều kiện bị sai
            }
        }

        return -1; // -1 nghĩa là không có lỗi nào cả (Thỏa mãn hết)
    }

    public bool CheckRequirement(int index)
    {
        if (currentSeat == null || duckRules == null || index < 0 || index >= duckRules.Count)
            return false;

        var reqData = duckRules[index];
        if (reqData == null) return true; // Bỏ qua nếu có ô rỗng

        var req = reqData.requirementType;

        switch (req)
        {
            // Các điều kiện check bản thân ghế
            case DuckRequirementType.WindowSeat:
                return currentSeat.isWindowSeat;
            case DuckRequirementType.Row1Seat:
                return currentSeat.isRow1;
            case DuckRequirementType.Row2Seat:
                return currentSeat.isRow2;
            case DuckRequirementType.Row3Seat:
                return currentSeat.isRow3;
            case DuckRequirementType.HatesDirtySeat:
                return !currentSeat.isDirty;
            case DuckRequirementType.WantsBrightSeat:
                return currentSeat.isBright;
            case DuckRequirementType.WantsDarkSeat:
                return !currentSeat.isBright;

            // Các điều kiện check hàng xóm xung quanh
            case DuckRequirementType.IsolatedSeat:
                return CheckIsolatedSeat();
            case DuckRequirementType.NextToFriend:
                return CheckNextToFriend();
            case DuckRequirementType.NextToTwoFriends:
                return CheckNextToTwoFriends();
            case DuckRequirementType.HatesLoudMusic:
                return CheckHatesLoudMusic();
            case DuckRequirementType.NotNextToEnemy:
                return CheckNotNextToEnemy();
            case DuckRequirementType.HatesBadSmell:
                return CheckHatesBadSmell();
            case DuckRequirementType.LikesPerfume:
                return CheckLikesPerfume();

            // Các đặc tính không ảnh hưởng bản thân con vịt
            case DuckRequirementType.PlaysLoudMusic:
            case DuckRequirementType.SmellsBad:
            case DuckRequirementType.WearsPerfume:
            case DuckRequirementType.AnySeat:
            default:
                return true;
        }
    }

    // --- CÁC HÀM HỖ TRỢ CHO CÔNG VIÊN (PARK LEVEL) ---
    public void ReEvaluateFaceAndHint()
    {
        if (currentSeat != null)
        {
            UpdateFaceExpression(); // Vui/Buồn lại
            CheckAndShowMyWrongHint(); // Hiện bong bóng nếu sai
        }
    }

    public void CheckWinConditionAfterLampToggled()
    {
        if (CheckGlobalWinCondition())
        {
            if (introManager != null)
            {
                introManager.PlayWinSequence(); // Kích hoạt chuỗi chiến thắng
                // Chú ý: Ở đây không trừ lượt move vì user chỉ bật/tắt đèn chứ không phải kéo vịt.
            }
        }
    }
    // -------------------------------------------------

    private float GetDynamicAdjacentDistance(SeatController seat, Vector2 direction)
    {
        // Lấy ngay giá trị đã được tính toán 1 lần duy nhất ở hàm Awake() của SeatController
        // Giúp tăng tốc độ xử lý (Performance)
        if (Mathf.Abs(direction.x) > 0)
        {
            return seat.adjacentDistanceX;
        }
        else if (Mathf.Abs(direction.y) > 0)
        {
            return seat.adjacentDistanceY;
        }
        return 3.5f; 
    }

    // Hàm dùng chung để quét lấy tất cả ghế sát vách ở 4 hướng
    private System.Collections.Generic.List<SeatController> GetAdjacentSeats()
    {
        var adjSeats = new System.Collections.Generic.List<SeatController>();
        if (currentSeat == null) return adjSeats;

        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        
        foreach (Vector2 dir in directions)
        {
            float dynamicDistance = GetDynamicAdjacentDistance(currentSeat, dir);
            RaycastHit2D[] hits = Physics2D.RaycastAll(currentSeat.transform.position, dir, dynamicDistance);
            
            SeatController closestSeat = null;
            float minDistance = float.MaxValue;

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

            if (closestSeat != null)
            {
                adjSeats.Add(closestSeat);
            }
        }
        
        return adjSeats;
    }

    private bool CheckNeighborHasTrait(DuckRequirementType trait)
    {
        var adjSeats = GetAdjacentSeats();
        foreach (var seat in adjSeats)
        {
            if (seat.currentOccupant != null && seat.currentOccupant.HasTrait(trait))
            {
                return true;
            }
        }
        return false;
    }

    private bool CheckIsolatedSeat()
    {
        foreach (var seat in GetAdjacentSeats())
        {
            if (seat.currentOccupant != null) return false;
        }
        return true;
    }

    private bool CheckNextToFriend()
    {
        if (targetFriend == null) return false;
        foreach (var seat in GetAdjacentSeats())
        {
            if (seat.currentOccupant == targetFriend) return true;
        }
        return false;
    }

    private bool CheckNextToTwoFriends()
    {
        if (targetFriend == null || targetFriend2 == null) return false;
        bool foundFriend1 = false;
        bool foundFriend2 = false;

        foreach (var seat in GetAdjacentSeats())
        {
            if (seat.currentOccupant == targetFriend) foundFriend1 = true;
            if (seat.currentOccupant == targetFriend2) foundFriend2 = true;
        }
        
        // Theo yêu cầu mới: Chỉ cần ngồi cạnh 1 trong 2 người bạn là thoả mãn (tạo thành chuỗi A-B-C)
        return foundFriend1 || foundFriend2;
    }

    private bool CheckNotNextToEnemy()
    {
        if (targetEnemy == null) return true;
        foreach (var seat in GetAdjacentSeats())
        {
            if (seat.currentOccupant == targetEnemy) return false;
        }
        return true;
    }

    private bool CheckHatesLoudMusic()
    {
        return !CheckNeighborHasTrait(DuckRequirementType.PlaysLoudMusic);
    }

    private bool CheckHatesBadSmell()
    {
        return !CheckNeighborHasTrait(DuckRequirementType.SmellsBad);
    }

    private bool CheckLikesPerfume()
    {
        return CheckNeighborHasTrait(DuckRequirementType.WearsPerfume);
    }
}
