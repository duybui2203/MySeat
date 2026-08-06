using UnityEngine;
using System.Collections.Generic;

public class DuckRuleManager_V2 : MonoBehaviour
{
    public static DuckRuleManager_V2 Instance { get; private set; }

    [Header("Thông số chung cho các Luật")]
    public float adjacentDistance = 2.5f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
    }

    // Đánh giá xem Vịt có thỏa mãn các luật mà nó yêu cầu không
    public bool EvaluateDuck(DuckModel duck, List<DuckRequirementType_V2> requiredRules, out string failedHintMessage)
    {
        failedHintMessage = "";

        // Nếu vịt chưa có ghế, mặc định là không vui (trừ khi luật cho phép bay lơ lửng, nhưng game này phải ngồi)
        if (duck.currentSeat == null)
        {
            failedHintMessage = "Cho tui cái ghế!";
            return false;
        }

        // Kiểm tra từng luật mà Vịt yêu cầu
        foreach (var rule in requiredRules)
        {
            if (!CheckSingleRule(duck, rule))
            {
                // Nếu vi phạm 1 luật nào đó, lấy ngay câu thoại chửi mắng của luật đó ra
                failedHintMessage = GetWrongHintText(rule);
                return false;
            }
        }

        return true;
    }

    // HÀM CHUNG: Xử lý logic check của tất cả các luật
    private bool CheckSingleRule(DuckModel duck, DuckRequirementType_V2 ruleType)
    {
        switch (ruleType)
        {
            case DuckRequirementType_V2.AnySeat:
                return duck.currentSeat != null;

            case DuckRequirementType_V2.WindowSeat:
                return duck.currentSeat.isWindowSeat;

            case DuckRequirementType_V2.IsolatedSeat:
                return CheckNoAdjacentDucks(duck);

            case DuckRequirementType_V2.NextToFriend:
                return CheckSitNextToFriend(duck);

            // Các luật khác thêm ở đây (dùng chung các hàm Check xyz)
        }
        return true;
    }

    // ==========================================
    // CÁC HÀM CHECK CHUNG (REUSABLE CHECKERS)
    // Dùng chung cho nhiều rule có cơ chế giống nhau
    // ==========================================

    private bool CheckNoAdjacentDucks(DuckModel duck)
    {
        Vector2 pos = duck.currentSeat.gridPosition;
        
        // Bắn 4 hướng để tìm xem có vịt nào xung quanh không
        if (HasDuckInDirection(duck.currentSeat, Vector2.up, duck)) return false;
        if (HasDuckInDirection(duck.currentSeat, Vector2.down, duck)) return false;
        if (HasDuckInDirection(duck.currentSeat, Vector2.left, duck)) return false;
        if (HasDuckInDirection(duck.currentSeat, Vector2.right, duck)) return false;

        return true;
    }

    private bool CheckSitNextToFriend(DuckModel duck)
    {
        if (duck.targetFriendID == 0) return true; // Lỗi thiết kế (Game Designer quên kéo thả Friend), tạm bỏ qua luật này
        if (duck.currentSeat == null) return false;

        // Tìm cái ghế mà con bạn đang ngồi
        SeatModel friendSeat = null;
        foreach (var input in DuckInput_V2.AllDucks)
        {
            if (input.duckModel != null && input.duckModel.duckID == duck.targetFriendID)
            {
                friendSeat = input.duckModel.currentSeat;
                break;
            }
        }

        // Nếu con bạn chưa được ngồi vào cái ghế nào, thì chắc chắn là không thể thỏa mãn luật "ngồi cạnh"
        if (friendSeat == null) return false;

        // Kiểm tra xem ghế của bạn có nằm ở 1 trong 4 hướng sát nách không
        if (GetAdjacentSeat(duck.currentSeat, Vector2.up) == friendSeat) return true;
        if (GetAdjacentSeat(duck.currentSeat, Vector2.down) == friendSeat) return true;
        if (GetAdjacentSeat(duck.currentSeat, Vector2.left) == friendSeat) return true;
        if (GetAdjacentSeat(duck.currentSeat, Vector2.right) == friendSeat) return true;

        return false;
    }

    // Hàm tìm ra ghế GẦN NHẤT nằm ở 1 hướng cụ thể, TỰ ĐỘNG DỰA VÀO KÍCH THƯỚC GHẾ (Không dùng hằng số cố định)
    public SeatModel GetAdjacentSeat(SeatModel originSeat, Vector2 direction)
    {
        if (originSeat == null) return null;

        SeatModel closestSeat = null;
        Vector2 origin = originSeat.gridPosition;
        
        // Khoảng cách tối đa: Bằng 1.5 lần kích thước ghế (Đủ rộng để lọt 1 cái ghế sát bên, nhưng không đủ để lọt cái ghế thứ 2)
        float maxDist = (direction == Vector2.up || direction == Vector2.down) ? (originSeat.sizeY * 1.5f) : (originSeat.sizeX * 1.5f);
        float minDistance = maxDist;

        foreach (var seatView in SeatView_V2.AllSeats)
        {
            if (seatView.seatModel == null) continue;
            Vector2 seatPos = seatView.seatModel.gridPosition;

            // Bỏ qua ghế gốc
            if (Vector2.Distance(origin, seatPos) < 0.1f) continue;

            bool isInDirection = false;
            
            // So sánh toán học: Trục dọc (Y) thì X không được lệch quá nửa thân ghế, Trục ngang (X) thì Y không được lệch quá nửa thân ghế
            float offsetX = originSeat.sizeX * 0.5f;
            float offsetY = originSeat.sizeY * 0.5f;

            if (direction == Vector2.up && seatPos.y > origin.y && Mathf.Abs(seatPos.x - origin.x) < offsetX) isInDirection = true;
            else if (direction == Vector2.down && seatPos.y < origin.y && Mathf.Abs(seatPos.x - origin.x) < offsetX) isInDirection = true;
            else if (direction == Vector2.left && seatPos.x < origin.x && Mathf.Abs(seatPos.y - origin.y) < offsetY) isInDirection = true;
            else if (direction == Vector2.right && seatPos.x > origin.x && Mathf.Abs(seatPos.y - origin.y) < offsetY) isInDirection = true;

            if (isInDirection)
            {
                float dist = Vector2.Distance(origin, seatPos);
                // Nếu nằm trong cự ly cho phép và là đứa gần nhất
                if (dist <= maxDist && dist < minDistance + 0.01f)
                {
                    closestSeat = seatView.seatModel;
                    minDistance = dist;
                }
            }
        }
        
        return closestSeat;
    }

    private bool HasDuckInDirection(SeatModel originSeat, Vector2 direction, DuckModel ignoreDuck)
    {
        SeatModel adjSeat = GetAdjacentSeat(originSeat, direction);
        if (adjSeat != null && adjSeat.currentOccupant != null && adjSeat.currentOccupant != ignoreDuck)
        {
            return true;
        }
        return false;
    }

    // ==========================================
    // LẤY CÂU THOẠI TỰ ĐỘNG TỪ ĐA NGÔN NGỮ
    // ==========================================
    public string GetWrongHintText(DuckRequirementType_V2 ruleType)
    {
        string key = "hint_wrong_" + ruleType.ToString();
        var localizedStr = new UnityEngine.Localization.LocalizedString("Duck_Strings", key);
        
        if (localizedStr != null && !localizedStr.IsEmpty)
        {
            return localizedStr.GetLocalizedString();
        }
        
        return "Tui không chịu ngồi đây đâu!"; // Lời thoại fallback
    }

    public string GetNormalHintText(DuckRequirementType_V2 ruleType)
    {
        string key = "hint_normal_" + ruleType.ToString();
        var localizedStr = new UnityEngine.Localization.LocalizedString("Duck_Strings", key);
        
        if (localizedStr != null && !localizedStr.IsEmpty)
        {
            return localizedStr.GetLocalizedString();
        }
        
        return "Chỗ này cũng được."; // Lời thoại fallback
    }
}
