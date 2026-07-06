using UnityEngine;

public class SeatController : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;

    [Header("--- COLORS ---")]
    public Color normalColor = Color.white;
    public Color highlightColor = new Color(0.5f, 0.8f, 1f, 1f); // Xanh dương nhạt

    void Awake()
    {
        // Lấy component SpriteRenderer của cái ghế
        spriteRenderer = GetComponent<SpriteRenderer>();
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
