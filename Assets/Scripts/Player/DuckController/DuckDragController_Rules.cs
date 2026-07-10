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

    public bool IsHappy()
    {
        return GetFailedRequirementIndex() == -1;
    }

    public int GetFailedRequirementIndex()
    {
        if (currentSeat == null) return 0; // Trả về lỗi mặc định đầu tiên nếu chưa ngồi

        if (requirementTypes == null || requirementTypes.Count == 0) return -1;

        for (int i = 0; i < requirementTypes.Count; i++)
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
        if (currentSeat == null || requirementTypes == null || index < 0 || index >= requirementTypes.Count)
            return false;

        var req = requirementTypes[index];
        bool passed = true;

        switch (req)
        {
            case DuckRequirementType.WindowSeat:
                passed = currentSeat.isWindowSeat;
                break;
            case DuckRequirementType.IsolatedSeat:
                passed = CheckIsolatedSeatByRaycast();
                break;
            case DuckRequirementType.NextToFriend:
                passed = CheckNextToFriendByRaycast();
                break;
            case DuckRequirementType.NextToTwoFriends:
                passed = CheckNextToTwoFriendsByRaycast();
                break;
            case DuckRequirementType.PlaysLoudMusic:
                passed = true; // Bản thân nó thì không bị lỗi gì
                break;
            case DuckRequirementType.HatesLoudMusic:
                passed = CheckHatesLoudMusicByRaycast();
                break;
            case DuckRequirementType.NotNextToEnemy:
                passed = CheckNotNextToEnemyByRaycast();
                break;
            case DuckRequirementType.Row1Seat:
                passed = currentSeat.isRow1;
                break;
            case DuckRequirementType.Row2Seat:
                passed = currentSeat.isRow2;
                break;
            case DuckRequirementType.Row3Seat:
                passed = currentSeat.isRow3;
                break;
            case DuckRequirementType.SmellsBad:
            case DuckRequirementType.WearsPerfume:
                passed = true; 
                break;
            case DuckRequirementType.HatesBadSmell:
                passed = CheckHatesBadSmellByRaycast();
                break;
            case DuckRequirementType.LikesPerfume:
                passed = CheckLikesPerfumeByRaycast();
                break;
            case DuckRequirementType.HatesDirtySeat:
                passed = !currentSeat.isDirty;
                break;
            case DuckRequirementType.WantsBrightSeat:
                passed = currentSeat.isBright;
                break;
            case DuckRequirementType.WantsDarkSeat:
                passed = !currentSeat.isBright;
                break;
            case DuckRequirementType.AnySeat:
            default:
                passed = true;
                break;
        }
        return passed;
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

    private bool CheckIsolatedSeatByRaycast()
    {
        if (currentSeat == null) return true;

        // 4 hướng chuẩn xác: Lên, Xuống, Trái, Phải
        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        
        foreach (Vector2 dir in directions)
        {
            // Tính toán khoảng cách quét động dựa trên kích thước thực tế của cái ghế!
            float dynamicDistance = GetDynamicAdjacentDistance(currentSeat, dir);

            // Chỉ bắn tia với chiều dài vừa tính toán
            RaycastHit2D[] hits = Physics2D.RaycastAll(currentSeat.transform.position, dir, dynamicDistance);
            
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
                Debug.Log($"[IsolatedCheck] Duck {gameObject.name} on seat {currentSeat.name} checking {dir}. DynamicDist = {dynamicDistance}. Found closest seat {closestSeat.name} at distance {minDistance}. Occupant = {(closestSeat.currentOccupant != null ? closestSeat.currentOccupant.name : "None")}");

                // Kiểm tra xem ghế liền kề đó có người ngồi không
                if (closestSeat.currentOccupant != null)
                {
                    return false;
                }
            }
            else
            {
                Debug.Log($"[IsolatedCheck] Duck {gameObject.name} on seat {currentSeat.name} checking {dir}. DynamicDist = {dynamicDistance}. NO SEAT FOUND.");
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
            // Tính toán khoảng cách quét động dựa trên kích thước thực tế của cái ghế!
            float dynamicDistance = GetDynamicAdjacentDistance(currentSeat, dir);

            // Chỉ bắn tia với chiều dài vừa tính toán
            RaycastHit2D[] hits = Physics2D.RaycastAll(currentSeat.transform.position, dir, dynamicDistance);
            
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

    private bool CheckNextToTwoFriendsByRaycast()
    {
        if (currentSeat == null) return false;
        if (targetFriend == null || targetFriend2 == null) return false; // Lỗi thiết lập: Chưa kéo đủ 2 bạn vào Inspector

        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        
        bool foundFriend1 = false;
        bool foundFriend2 = false;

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

            if (closestSeat != null && closestSeat.currentOccupant != null)
            {
                if (closestSeat.currentOccupant == targetFriend)
                {
                    foundFriend1 = true;
                }
                else if (closestSeat.currentOccupant == targetFriend2)
                {
                    foundFriend2 = true;
                }
            }
        }
        
        return foundFriend1 || foundFriend2; // Chỉ cần ngồi cạnh 1 trong 2 người bạn là đã vui rồi!
    }

    private bool CheckNotNextToEnemyByRaycast()
    {
        if (currentSeat == null || targetEnemy == null) return true; // Không có kẻ thù thì lúc nào cũng an toàn

        // 4 hướng chuẩn xác: Lên, Xuống, Trái, Phải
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

            if (closestSeat != null && closestSeat.currentOccupant != null)
            {
                // Nếu kẻ ngồi ngay cạnh chính là kẻ thù -> Toang!
                if (closestSeat.currentOccupant == targetEnemy)
                {
                    return false;
                }
            }
        }
        
        return true; // Xung quanh không có kẻ thù -> An toàn
    }

    private bool CheckHatesLoudMusicByRaycast()
    {
        if (currentSeat == null) return true;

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
                if (closestSeat.currentOccupant != null)
                {
                    // Kiểm tra xem vịt hàng xóm có mang tính chất Ồn ào không?
                    if (closestSeat.currentOccupant.requirementTypes.Contains(DuckRequirementType.PlaysLoudMusic))
                    {
                        return false; // Có hàng xóm ồn ào sát vách -> Bực mình
                    }
                }
            }
        }
        
        return true; // Không có ai ồn ào xung quanh -> Vui
    }

    private bool CheckHatesBadSmellByRaycast()
    {
        if (currentSeat == null) return true;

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
                if (closestSeat.currentOccupant != null)
                {
                    if (closestSeat.currentOccupant.requirementTypes.Contains(DuckRequirementType.SmellsBad))
                    {
                        return false; 
                    }
                }
            }
        }
        
        return true;
    }

    private bool CheckLikesPerfumeByRaycast()
    {
        if (currentSeat == null) return false;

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
                if (closestSeat.currentOccupant != null)
                {
                    if (closestSeat.currentOccupant.requirementTypes.Contains(DuckRequirementType.WearsPerfume))
                    {
                        return true; 
                    }
                }
            }
        }
        
        return false;
    }
}
