using UnityEngine;

[System.Serializable]
public class DuckModel
{
    public int duckID;           // ID của con vịt
    public string duckName;      // Tên hiển thị (ví dụ: "Vịt Điếc")
    
    // Tọa độ gốc trên vỉa hè lúc đầu game (để lỡ kéo trượt thì bay về đây)
    public Vector2 originalPosition; 

    // Con vịt đang ngồi ở ghế nào? (Nếu đang đứng vỉa hè thì = null)
    public SeatModel currentSeat; 

    // Trạng thái cảm xúc hiện tại của con vịt
    public bool isHappy; 
    
    // Câu thoại sẽ hiển thị nếu con vịt này buồn (sai luật nào đó)
    public string failedHintMessage;

    // ID của con vịt bạn (chỉ dùng cho luật NextToFriend)
    public int targetFriendID = 0;

    // Hàm khởi tạo (Constructor)
    public DuckModel(int id, string name, Vector2 startPos)
    {
        this.duckID = id;
        this.duckName = name;
        this.originalPosition = startPos;
        
        this.currentSeat = null; // Mới vào game thì chưa có ghế
        this.isHappy = false;    // Mới vào game chưa được ngồi nên chưa vui
    }

    // Hành động: Ngồi vào một cái ghế
    public void SitOn(SeatModel seat)
    {
        // Nhấc mông khỏi ghế cũ (nếu có)
        if (this.currentSeat != null)
        {
            this.currentSeat.currentOccupant = null; 
        }

        // Chuyển sang ghế mới
        this.currentSeat = seat;
        if (seat != null)
        {
            seat.currentOccupant = this; // Khẳng định chủ quyền cái ghế này là của mình
        }
    }

    // Kiểm tra các điều kiện để xem vịt có vui không
    public void EvaluateHappiness(System.Collections.Generic.List<DuckRequirementType_V2> requiredRules)
    {
        // Nếu không truyền luật gì vào, mặc định vui
        if (requiredRules == null || requiredRules.Count == 0)
        {
            isHappy = true;
            failedHintMessage = "";
            return;
        }

        if (DuckRuleManager_V2.Instance != null)
        {
            // Ủy thác toàn bộ việc check luật và lấy thoại chửi bới cho Manager trung tâm!
            isHappy = DuckRuleManager_V2.Instance.EvaluateDuck(this, requiredRules, out failedHintMessage);
        }
        else
        {
            isHappy = true;
            failedHintMessage = "";
        }
    }
}
