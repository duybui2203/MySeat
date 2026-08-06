using UnityEngine;
[System.Serializable] 
public class SeatModel
{
    public int seatID;           // ID định danh của ghế (ví dụ: 1, 2, 3...)
    public Vector2 gridPosition; // Tọa độ thật của ghế (để tí nữa ta tính khoảng cách Distance Check)
    public float sizeX = 2.5f;   // Chiều ngang thực tế của ghế
    public float sizeY = 2.5f;   // Chiều dọc thực tế của ghế
    
    // Các thuộc tính của ghế để xét điều kiện
    public bool isWindowSeat;
public int rowIndex; 
    public bool isDirty;
    public bool isBright;
    // Con vịt nào đang ngồi trên ghế này? (Nếu chưa có ai ngồi thì nó sẽ = null)
    public DuckModel currentOccupant; 
    // Hàm khởi tạo (Constructor) để đẻ ra 1 cái ghế mới
    public SeatModel(int id, Vector2 pos)
    {
        this.seatID = id;
        this.gridPosition = pos;
        this.currentOccupant = null; // Ghế mới sinh ra thì dĩ nhiên là trống
    }
    // Hàm tiện ích hỏi xem ghế có trống không
    public bool IsEmpty()
    {
        return currentOccupant == null;
    }
}