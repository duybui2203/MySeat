using UnityEngine;

public class SeatController : MonoBehaviour
{
    [Header("--- SEAT LOGIC ---")]
    public bool isWindowSeat = false; // Tích vào nếu là ghế sát cửa sổ
    public bool isRow1 = false;       // Tích vào nếu đây là hàng ghế số 1
    public bool isRow2 = false;       // Tích vào nếu đây là hàng ghế số 2
    public bool isRow3 = false;       // Tích vào nếu đây là hàng ghế số 3
    
    [HideInInspector]
    public DuckDragController currentOccupant; // Ghi nhớ con vịt nào đang ngồi đây

    private SpriteRenderer spriteRenderer;

    [Header("--- COLORS ---")]
    public Color normalColor = Color.white;
    public Color highlightColor = new Color(0.5f, 0.8f, 1f, 1f); // Xanh dương nhạt

    [HideInInspector] public float adjacentDistanceX = 3.5f;
    [HideInInspector] public float adjacentDistanceY = 3.5f;

    void Awake()
    {
        // Lấy component SpriteRenderer của cái ghế
        spriteRenderer = GetComponent<SpriteRenderer>();

        // TÍNH TOÁN VÀ LƯU TRỮ SẴN KÍCH THƯỚC (Cache) để tối ưu hiệu năng
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            Vector2 size = col.bounds.size;
            adjacentDistanceX = size.x * 1.5f;
            adjacentDistanceY = size.y * 1.5f;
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
}
