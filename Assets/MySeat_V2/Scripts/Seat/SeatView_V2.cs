using UnityEngine;

public class SeatView_V2 : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Color normalColor = Color.white;
    public Color highlightColor = new Color(0.5f, 0.8f, 1f, 1f); // Xanh dương nhạt

    [Header("Dữ liệu (Model)")]
    public SeatModel seatModel; // Mỗi cái ghế sẽ ôm 1 Model chứa dữ liệu logic

    // Quản lý danh sách toàn bộ ghế trên màn hình để tối ưu thuật toán (Không dùng Raycast)
    public static System.Collections.Generic.List<SeatView_V2> AllSeats = new System.Collections.Generic.List<SeatView_V2>();

    private void OnEnable()
    {
        if (!AllSeats.Contains(this)) AllSeats.Add(this);
    }
    
    private void OnDisable()
    {
        if (AllSeats.Contains(this)) AllSeats.Remove(this);
    }

    void Awake()
    {
        // 1. Nếu chưa có model thì tạo mới, có rồi thì chỉ cập nhật ID và Position để giữ nguyên dữ liệu từ Inspector (như isWindowSeat)
        if (seatModel == null) seatModel = new SeatModel(gameObject.GetInstanceID(), transform.position);
        else
        {
            seatModel.seatID = gameObject.GetInstanceID();
            seatModel.gridPosition = transform.position;
            seatModel.currentOccupant = null;
        }

        // 2. Lấy hình ảnh
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            normalColor = spriteRenderer.color; // Lưu lại màu gốc trên Inspector
            
            // Lấy chính xác kích thước ngang dọc của ghế dựa vào hình ảnh thật
            if (seatModel != null)
            {
                seatModel.sizeX = spriteRenderer.bounds.size.x;
                seatModel.sizeY = spriteRenderer.bounds.size.y;
            }
        }
    }

    // Đổi màu khi con vịt bay ngang qua
    public void SetHighlight(bool isHighlighted)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = isHighlighted ? highlightColor : normalColor;
        }
    }
}
