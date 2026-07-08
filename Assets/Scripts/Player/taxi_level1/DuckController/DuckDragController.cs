using UnityEngine;
using Spine.Unity;

public enum DuckRequirementType
{
    AnySeat,
    WindowSeat,
    IsolatedSeat,
    NextToFriend
}

public partial class DuckDragController : MonoBehaviour
{
    [Header("--- CORE COMPONENTS ---")]
    public LevelIntroManager introManager;      // Kéo script LevelIntroManager vào đây để tắt thông báo khi kéo
    public SkeletonAnimation skeletonAnimation; // Kéo bộ Spine của con vịt vào đây
    public GameObject placeholderSquare;        // 1 cái ô vuông (Sprite) nhạt màu để lại gốc
    public GameObject infoBubble;               // Kéo cái InfoBubble (nằm trong con Vịt) vào đây
    public GameObject infoBubbleWrong;          // Kéo cái InfoBubbleWrong (mới tạo) vào đây
    public GameObject icHandDrag;               // Bàn tay lúc đang kéo 
    public DuckDragController targetFriend;     // Đối tượng bạn bè cần ngồi cạnh (Dành cho luật NextToFriend)
    public GameObject pointDuck;                // Mũi tên chỉ vào đầu con vịt này (Dành cho hiệu ứng chỉ điểm)

    [Header("--- DRAG PHYSICS ---")]
    public float tiltMultiplier = 3f;           // Độ nhạy nghiêng lắc của vịt
    public float maxTiltAngle = 45f;            // Nghiêng tối đa 45 độ
    public float snapBackSpeed = 8f;            // Tốc độ bay về gốc
    public float raycastThickness = 0.05f;      // Độ béo của tia Laser (Giúp bù trừ độ rung của xe)

    [Header("--- VỊ TRÍ & OFFSET ---")]
    public Vector3 icHandDragOffset = new Vector3(0.5f, 0.5f, 0f); // Chỉnh trên Inspector cho chuẩn
    [Tooltip("Điều chỉnh độ lún của vịt khi ngồi vào ghế. Số âm càng lớn, vịt càng lún sâu xuống đệm.")]
    public Vector3 sitOffset = new Vector3(0f, -0.1f, 0f); 

    private Vector3 originalPosition;
    private int originalSortingOrder = 0;
    private string initialAnimationName;
    private string baseSkinName;
    private bool isDragging = false;
    [HideInInspector] public bool hasWon = false;
    
    // Phân biệt Tap và Drag
    private bool isPointerDown = false;
    private Vector2 pointerDownPos;
    private float dragThreshold = 20f; // Ngón tay phải di chuyển 20 pixel mới tính là kéo

    // Tính toán lực quán tính
    private Vector2 lastMousePosition;
    private Vector3 targetRotation = Vector3.zero;

    // Tương tác với ghế
    private SeatController currentHoveredSeat;
    [HideInInspector] public SeatController currentSeat; // Ghế đang ngồi
    
    [Header("--- SỞ THÍCH CHỖ NGỒI ---")]
    public DuckRequirementType requirementType = DuckRequirementType.AnySeat;

    void Start()
    {
        // Lưu lại vị trí xuất phát
        originalPosition = transform.position;

        if (skeletonAnimation != null)
        {
            MeshRenderer mr = skeletonAnimation.GetComponent<MeshRenderer>();
            if (mr != null) originalSortingOrder = mr.sortingOrder;
            
            // Lưu lại tên Animation gốc (thường là Idle)
            initialAnimationName = skeletonAnimation.AnimationName;

            // Lưu lại tên Skin gốc (ví dụ: Skin_03)
            baseSkinName = skeletonAnimation.initialSkinName;
            if (string.IsNullOrEmpty(baseSkinName) && skeletonAnimation.Skeleton != null && skeletonAnimation.Skeleton.Skin != null)
            {
                baseSkinName = skeletonAnimation.Skeleton.Skin.Name;
            }
        }

        // Giấu các UI hỗ trợ
        if (placeholderSquare != null) placeholderSquare.SetActive(false);
        if (infoBubble != null) infoBubble.SetActive(false);
        if (infoBubbleWrong != null) infoBubbleWrong.SetActive(false);
        if (icHandDrag != null) 
        {
            icHandDrag.SetActive(false);
        }
    }
}
