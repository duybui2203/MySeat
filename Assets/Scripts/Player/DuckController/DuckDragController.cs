using UnityEngine;
using Spine.Unity;

public enum DuckRequirementType
{
    AnySeat,
    WindowSeat,
    IsolatedSeat,
    NextToFriend,
    PlaysLoudMusic, // Con vịt này nghe nhạc lớn (Không ảnh hưởng đến nó, nhưng làm phiền hàng xóm)
    HatesLoudMusic, // Con vịt này ghét nhạc lớn, nếu cạnh nó có ai PlaysLoudMusic thì nó sẽ không vui
    NotNextToEnemy, // Con vịt này không muốn ngồi cạnh kẻ thù
    Row1Seat,       // Yêu cầu bắt buộc: Phải ngồi ở hàng ghế số 1
    Row2Seat,       // Yêu cầu bắt buộc: Phải ngồi ở hàng ghế số 2
    Row3Seat,       // Yêu cầu bắt buộc: Phải ngồi ở hàng ghế số 3
    SmellsBad,      // Tính chất: Chưa tắm (Gây mùi hôi)
    HatesBadSmell,  // Điều kiện: Không chịu được mùi hôi, ghét ngồi cạnh con mang tính chất SmellsBad
    WearsPerfume,   // Tính chất: Thích dùng nhiều nước hoa
    LikesPerfume,   // Điều kiện: Bắt buộc phải ngồi cạnh ít nhất 1 con mang tính chất WearsPerfume
    HatesDirtySeat, // Điều kiện: Không muốn ngồi ghế bẩn
    WantsBrightSeat,// Điều kiện: Muốn ngồi chỗ có đèn sáng (Công viên)
    WantsDarkSeat,  // Điều kiện: Muốn ngồi chỗ bóng tối (Công viên)
    NextToTwoFriends// Điều kiện: Ngồi cạnh cả 2 người bạn cùng lúc
}

public partial class DuckDragController : MonoBehaviour
{
    // --- CACHE TỐI ƯU HÓA TOÀN CỤC ---
    public static System.Collections.Generic.List<DuckDragController> AllDucks = new System.Collections.Generic.List<DuckDragController>();
    public static Camera CachedCamera;

    void OnEnable()
    {
        if (!AllDucks.Contains(this)) AllDucks.Add(this);
        if (CachedCamera == null) CachedCamera = Camera.main;
    }

    void OnDisable()
    {
        if (AllDucks.Contains(this)) AllDucks.Remove(this);
    }

    void OnDestroy()
    {
        if (skeletonAnimation != null)
        {
            skeletonAnimation.UpdateLocal -= OnSkeletonAnimationUpdateLocal;
        }
    }

    [Header("--- CORE COMPONENTS ---")]
    public BaseLevelManager introManager;      // Kéo script Quản lý màn chơi (LevelIntroManager hoặc SubwayLevelManager) vào đây
    public SkeletonAnimation skeletonAnimation; // Kéo bộ Spine của con vịt vào đây
    public GameObject swapHighlightSquare;      // Ô vuông (màu xanh) dùng để highlight đổi chỗ
    [HideInInspector] public Vector3 squareInitialLocalPos; // Lưu offset local của ô vuông
    public GameObject infoBubble;               // Kéo cái InfoBubble (nằm trong con Vịt) vào đây
    public GameObject infoBubbleWrong;          // Kéo cái InfoBubbleWrong (mới tạo) vào đây
    public GameObject icHandDrag;               // Bàn tay lúc đang kéo 
    public DuckDragController targetFriend;     // Đối tượng bạn bè cần ngồi cạnh (Dành cho luật NextToFriend)
    public DuckDragController targetFriend2;    // Đối tượng bạn bè THỨ 2 cần ngồi cạnh (Dành cho luật NextToTwoFriends)
    public DuckDragController targetEnemy;      // Đối tượng kẻ thù không muốn ngồi cạnh (Dành cho luật NotNextToEnemy)
    public GameObject pointDuck;                // Mũi tên chỉ vào đầu con vịt này (Dành cho hiệu ứng chỉ điểm)

    [HideInInspector] // Giữ lại tạm thời để migrate data
    public System.Collections.Generic.List<HintProfile> hintProfiles = new System.Collections.Generic.List<HintProfile>();
    [Header("--- DRAG PHYSICS ---")]
    public float tiltMultiplier = 3f;           // Độ nhạy nghiêng lắc của vịt
    public float maxTiltAngle = 45f;            // Nghiêng tối đa 45 độ
    public float snapBackSpeed = 8f;            // Tốc độ bay về gốc
    public float raycastThickness = 0.05f;      // Độ béo của tia Laser (Giúp bù trừ độ rung của xe)

    [Header("--- VỊ TRÍ & OFFSET ---")]
    [Tooltip("Khoảng cách nâng con vịt lên khi kéo để không bị ngón tay che khuất.")]
    public Vector3 dragOffset = new Vector3(0f, 0.5f, 0f);
    public Vector3 icHandDragOffset = new Vector3(0.2f, 0.8f, 0f); // Chỉnh trên Inspector cho chuẩn
    [Tooltip("Điều chỉnh độ lún của vịt khi ngồi vào ghế. Số âm càng lớn, vịt càng lún sâu xuống đệm.")]
    public Vector3 sitOffset = new Vector3(0f, -0.1f, 0f); 

    [HideInInspector] public Vector3 originalPosition;
    private int originalSortingOrder = 0;
    private string initialAnimationName;
    private string baseSkinName;
    [HideInInspector] public bool isCurrentlyHappy = false;
    [HideInInspector] public bool isDragging = false;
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
    
    [Header("--- SỞ THÍCH CHỖ NGỒI (RULES & HINTS) ---")]
    [Tooltip("Kéo thả các file Asset Điều Kiện vào đây")]
    public System.Collections.Generic.List<DuckRequirementData> duckRules = new System.Collections.Generic.List<DuckRequirementData>();

    [HideInInspector] // Giữ lại tạm thời để migrate data
    public System.Collections.Generic.List<DuckRequirementType> requirementTypes = new System.Collections.Generic.List<DuckRequirementType>();

    void Start()
    {
        // Tự động tìm Quản lý Level nếu Designer quên kéo thả trong Inspector
        if (introManager == null)
        {
            introManager = FindObjectOfType<BaseLevelManager>();
        }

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

            // Phóng to bóng dưới chân vịt vì nó hơi nhỏ
            skeletonAnimation.UpdateLocal += OnSkeletonAnimationUpdateLocal;
        }

        // Tự động tìm ô vuông nếu bạn quên kéo thả vào Inspector
        if (swapHighlightSquare == null)
        {
            Transform found = transform.Find("SwapHighlight");
            if (found != null) swapHighlightSquare = found.gameObject;
        }

        // Tắt ô vuông mặc định và lưu vị trí offset
        if (swapHighlightSquare != null)
        {
            squareInitialLocalPos = swapHighlightSquare.transform.localPosition;
            swapHighlightSquare.SetActive(false); 
        }

        // Giấu các UI hỗ trợ
        if (infoBubble != null) infoBubble.SetActive(false);
        if (infoBubbleWrong != null) infoBubbleWrong.SetActive(false);
        if (icHandDrag != null) 
        {
            icHandDrag.SetActive(false);
        }

        // ÁP DỤNG KỊCH BẢN THOẠI VÀO UI CỦA CON VỊT NÀY
        ApplyHintProfile();
    }

    private void OnSkeletonAnimationUpdateLocal(ISkeletonAnimation anim)
    {
        var shadowBone = anim.Skeleton.FindBone("shadow");
        if (shadowBone != null)
        {
            shadowBone.ScaleX = 1.2f;
            shadowBone.ScaleY = 1.2f;
        }
    }

    private void ApplyHintProfile()
    {
        if (infoBubble != null)
        {
            Transform container = infoBubble.transform.Find("Bubble_Container");
            if (container != null)
            {
                int profileIndex = 0;
                int maxHints = (duckRules != null) ? duckRules.Count : 0;

                // Duyệt qua TẤT CẢ các UI con bên trong Bubble_Container
                foreach (Transform child in container)
                {
                    if (child.name.StartsWith("hint", System.StringComparison.OrdinalIgnoreCase))
                    {
                        if (profileIndex < maxHints && duckRules[profileIndex] != null)
                        {
                            Transform titleObj = child.Find("title");
                            if (titleObj == null) titleObj = child.Find("Text (TMP)"); // Fallback for old name
                            TMPro.TMP_Text txtNormal = titleObj?.GetComponent<TMPro.TMP_Text>();
                            if (txtNormal != null)
                            {
                                string text = duckRules[profileIndex].GetNormalHintText(this);
                                if (!string.IsNullOrEmpty(text))
                                {
                                    txtNormal.text = text;
                                    child.gameObject.SetActive(true);
                                }
                                else
                                {
                                    child.gameObject.SetActive(false);
                                }
                            }
                            profileIndex++;
                        }
                        else
                        {
                            child.gameObject.SetActive(false);
                        }
                    }
                }
            }
        }
    }

    public string GetDuckName()
    {
        if (infoBubble != null)
        {
            Transform titleNameTrans = infoBubble.transform.Find("Bubble_Container/Header/title_name");
            if (titleNameTrans != null)
            {
                TMPro.TMP_Text nameTxt = titleNameTrans.GetComponent<TMPro.TMP_Text>();
                if (nameTxt != null && !string.IsNullOrEmpty(nameTxt.text))
                {
                    return nameTxt.text; // Trả về tên thực tế hiển thị trên UI
                }
            }
        }
        // Fallback nếu không tìm thấy UI thì lấy tên GameObject
        return gameObject.name.Replace("_Player", "").Replace("(Clone)", "").Trim();
    }

    public bool HasTrait(DuckRequirementType targetTrait)
    {
        if (duckRules == null) return false;
        foreach (var rule in duckRules)
        {
            if (rule != null && rule.requirementType == targetTrait)
            {
                return true;
            }
        }
        return false;
    }
}
