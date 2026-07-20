using UnityEngine;
using System.Collections.Generic;

public class SeatController : MonoBehaviour
{
    [Header("--- SEAT LOGIC ---")]
    public bool isWindowSeat = false; // Tích vào nếu là ghế sát cửa sổ
    public bool isRow1 = false;       // Tích vào nếu đây là hàng ghế số 1
    public bool isRow2 = false;       // Tích vào nếu đây là hàng ghế số 2
    public bool isRow3 = false;       // Tích vào nếu đây là hàng ghế số 3
    public bool isDirty = false;      // Tích vào nếu ghế này bị bẩn
    
    [HideInInspector]
    public DuckDragController currentOccupant; // Ghi nhớ con vịt nào đang ngồi đây

    private SpriteRenderer spriteRenderer;

    [Header("--- COLORS ---")]
    public Color normalColor = Color.white;
    public Color highlightColor = new Color(0.5f, 0.8f, 1f, 1f); // Xanh dương nhạt
    public Color affectedColor = new Color(1f, 0.5f, 0.8f, 1f);  // Màu hồng cho ghế bị ảnh hưởng

    [HideInInspector] public float adjacentDistanceX = 3.5f;
    [HideInInspector] public float adjacentDistanceY = 3.5f;

    // ----- LOGIC CÔNG VIÊN (ĐÈN SÁNG/TỐI) -----
    private int activeLampCount = 0;
    
    // Thuộc tính kiểm tra xem ghế này có đang nằm dưới ánh đèn hay không
    public bool isBright 
    {
        get { return activeLampCount > 0; }
    }

    public void AddLamp()
    {
        activeLampCount++;
    }

    public void RemoveLamp()
    {
        activeLampCount--;
        if (activeLampCount < 0) activeLampCount = 0;
    }
    // ------------------------------------------

    [Header("--- THÔNG SỐ QUÉT TIA (TÌM GHẾ LÂN CẬN) ---")]
    [Tooltip("Hệ số chiều dài tia quét. Taxi (ghế hở) = 1.5. Cinema (ghế sát, có lối đi) = 1.1")]
    public float raycastMultiplier = 1.5f;

    void Awake()
    {
        // Lấy component SpriteRenderer của cái ghế
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            // Tự động lấy màu hiện tại của ghế (trong Inspector) làm màu gốc
            // Giúp tránh việc khi di chuột ra xa bị đổi thành màu trắng cục mịch!
            normalColor = spriteRenderer.color;
        }

        // TÍNH TOÁN VÀ LƯU TRỮ SẴN KÍCH THƯỚC (Cache) để tối ưu hiệu năng
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            Vector2 size = col.bounds.size;
            // Nhân với hệ số để người dùng tự do tinh chỉnh cho từng loại ghế!
            // Taxi: Ghế cách xa nhau -> Cần tia dài (1.5)
            // Cinema: Ghế có lối đi -> Cần tia ngắn để không xuyên lối đi (1.1)
            adjacentDistanceX = size.x * raycastMultiplier;
            adjacentDistanceY = size.y * raycastMultiplier;
        }
    }

    // Hàm này sẽ được con Vịt gọi tới khi kéo lướt qua cái ghế
    public void SetHighlight(bool isHighlighted)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = isHighlighted ? highlightColor : normalColor;
        }
    }

    public void SetAffectedHighlight(bool isAffected)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = isAffected ? affectedColor : normalColor;
        }
    }

    public List<SeatController> GetAdjacentSeats()
    {
        List<SeatController> adjacentSeats = new List<SeatController>();

        // Bắn tia ra 4 hướng để lấy ghế lân cận
        CheckDirection(Vector2.up, adjacentDistanceY, adjacentSeats);
        CheckDirection(Vector2.down, adjacentDistanceY, adjacentSeats);
        CheckDirection(Vector2.left, adjacentDistanceX, adjacentSeats);
        CheckDirection(Vector2.right, adjacentDistanceX, adjacentSeats);

        return adjacentSeats;
    }

    private void CheckDirection(Vector2 dir, float dist, List<SeatController> list)
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, dir, dist);
        foreach (var hit in hits)
        {
            SeatController seat = hit.collider.GetComponent<SeatController>();
            if (seat != null && seat != this)
            {
                list.Add(seat);
                break; // Chỉ lấy ghế đầu tiên trúng tia ở hướng đó
            }
        }
    }
}
