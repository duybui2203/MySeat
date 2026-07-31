using UnityEngine;

public class DuckAligner : MonoBehaviour
{
    [Header("Khoảng cách giữa các con vịt (World Units)")]
    public float duckSpacing = 2f;

    void Start()
    {
        AlignDucks();
    }

    // Nút bấm này sẽ xuất hiện trong Inspector (nhấn chuột phải vào script) để test thử
    [ContextMenu("Xếp Vịt Ngay Lập Tức (Test)")]
    public void AlignDucks()
    {
        int duckCount = transform.childCount;
        if (duckCount == 0) return;

        // Tìm điểm chính giữa màn hình theo trục X
        Camera cam = DuckDragController.CachedCamera != null ? DuckDragController.CachedCamera : Camera.main;
        float zDepth = Mathf.Abs(cam.transform.position.z);
        float centerX = cam.ScreenToWorldPoint(new Vector3(Screen.width / 2f, 0, zDepth)).x;

        // Tính tổng chiều dài của cả bầy vịt (từ con đầu đến con cuối)
        float totalGroupWidth = (duckCount - 1) * duckSpacing;

        // Tọa độ của con vịt đầu tiên (ngoài cùng bên trái) để CẢ BẦY nằm ngay giữa màn hình
        float startX = centerX - (totalGroupWidth / 2f);

        for (int i = 0; i < duckCount; i++)
        {
            Transform duck = transform.GetChild(i);
            
            // Xếp từng con cách nhau một khoảng duckSpacing
            float targetX = startX + (i * duckSpacing);
            
            // Giữ nguyên trục Y và Z ban đầu của con vịt
            duck.position = new Vector3(targetX, duck.position.y, duck.position.z);

            UpdateOriginalPosition(duck);
        }
    }

    private void UpdateOriginalPosition(Transform duck)
    {
        // Báo cho script DuckDragController biết vị trí gốc mới vừa được xếp lại
        DuckDragController dragController = duck.GetComponent<DuckDragController>();
        if (dragController != null)
        {
            dragController.originalPosition = duck.position;
        }
    }
}
