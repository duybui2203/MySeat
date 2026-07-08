using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Spine.Unity; // Dùng thư viện Spine

public enum DuckRequirementType
{
    AnySeat,
    WindowSeat,
    IsolatedSeat
}

public class DuckDragController : MonoBehaviour
{
    [Header("--- CORE COMPONENTS ---")]
    public LevelIntroManager introManager;      // Kéo script LevelIntroManager vào đây để tắt thông báo khi kéo
    public SkeletonAnimation skeletonAnimation; // Kéo bộ Spine của con vịt vào đây
    public GameObject placeholderSquare;        // 1 cái ô vuông (Sprite) nhạt màu để lại gốc
    public GameObject infoBubble;               // Kéo cái InfoBubble (nằm trong con Vịt) vào đây
    public GameObject infoBubbleWrong;          // Kéo cái InfoBubbleWrong (mới tạo) vào đây
    public GameObject icHandDrag;               // Bàn tay lúc đang kéo 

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

    void Update()
    {
        if (hasWon) return; // Nếu đã thắng thì cấm bế vịt đi chỗ khác
        if (Pointer.current == null) return;

        // QUÉT: BẮT ĐẦU CHẠM VÀO MÀN HÌNH
        if (Pointer.current.press.wasPressedThisFrame)
        {
            Vector2 mousePos = Pointer.current.position.ReadValue();
            Vector2 worldPos = Camera.main.ScreenToWorldPoint(mousePos);
            
            // Check xem ngón tay có ấn trúng Collider của con Vịt nào không
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
            
            // Lọc ra con vịt nằm TRÊN CÙNG (Sorting Order cao nhất) để tránh 1 ngón tay bốc 2 con
            DuckDragController topDuck = null;
            int maxOrder = int.MinValue;

            foreach(var hit in hits)
            {
                DuckDragController duck = hit.GetComponent<DuckDragController>();
                if (duck != null && !duck.hasWon)
                {
                    MeshRenderer mr = duck.skeletonAnimation != null ? duck.skeletonAnimation.GetComponent<MeshRenderer>() : null;
                    int order = mr != null ? mr.sortingOrder : 0;
                    if (order > maxOrder)
                    {
                        maxOrder = order;
                        topDuck = duck;
                    }
                }
            }

            // Chỉ cho phép con Vịt nằm trên cùng nhận thao tác
            if (topDuck == this)
            {
                isPointerDown = true;
                pointerDownPos = mousePos;
            }
        }

        // QUÉT: ĐANG GIỮ NGÓN TAY NHƯNG CHƯA KÉO
        if (isPointerDown && !isDragging)
        {
            Vector2 mousePos = Pointer.current.position.ReadValue();
            // Nếu ngón tay rê đi đủ xa (> 20 pixel) thì mới xác nhận là hành động KÉO (Drag)
            if (Vector2.Distance(pointerDownPos, mousePos) > dragThreshold)
            {
                // KIỂM TRA QUYỀN KÉO TỪ QUẢN LÝ (Bắt buộc phải bấm vào Vịt 1 lần để xem gợi ý trước khi kéo)
                if (introManager != null && !introManager.CanDrag())
                {
                    // Lờ đi, không cho kéo
                }
                else
                {
                    StartDrag(mousePos);
                }
            }
        }

        // QUÉT: TRONG QUÁ TRÌNH KÉO RÊ THẬT SỰ
        if (isDragging)
        {
            Vector2 mousePos = Pointer.current.position.ReadValue();
            Vector2 worldPos = Camera.main.ScreenToWorldPoint(mousePos);
            transform.position = worldPos; // Bắt con vịt bay theo tay

            // Cập nhật bàn tay đi theo con vịt (ở đúng vị trí bạn đã setup trên Scene)
            if (icHandDrag != null)
            {
                icHandDrag.transform.position = transform.position + icHandDragOffset;
            }

            // --- TÍNH TOÁN VẬT LÝ QUÁN TÍNH ---
            float deltaX = mousePos.x - lastMousePosition.x;
            
            // Kéo sang trái (delta âm) -> nghiêng qua phải (góc dương) và ngược lại
            float tiltAngle = -deltaX * tiltMultiplier;
            tiltAngle = Mathf.Clamp(tiltAngle, -maxTiltAngle, maxTiltAngle);
            
            // Dùng Lerp xoay trục Z từ từ để tạo cảm giác nặng/lơ lửng
            targetRotation = new Vector3(0, 0, tiltAngle);
            transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(targetRotation), Time.deltaTime * 10f);

            lastMousePosition = mousePos;

            // --- HỆ THỐNG DÒ TÌM GHẾ BẰNG RAYCAST (Laser Béo) ---
            RaycastHit2D[] hits = Physics2D.CircleCastAll(worldPos, raycastThickness, Vector2.zero);
            SeatController bestSeat = null;
            float closestDist = float.MaxValue;
            
            int debugSeatCount = 0;
            string debugSeatNames = "";

            foreach (var hit in hits)
            {
                SeatController seat = hit.collider.GetComponent<SeatController>();
                if (seat != null)
                {
                    debugSeatCount++;
                    debugSeatNames += seat.gameObject.name + " ";

                    float dist = Vector2.Distance(worldPos, seat.transform.position);
                    
                    // CHỐNG NHẤP NHÁY GIỮA 2 GHẾ (SNAP BIAS):
                    // Thiên vị cái ghế đang được chọn bằng cách trừ đi một khoảng ảo (0.15f).
                    // Tức là ghế mới muốn "cướp" quyền phát sáng thì ngón tay phải thực sự nhích hẳn sang ghế mới.
                    if (seat == currentHoveredSeat)
                    {
                        dist -= 0.15f; 
                    }

                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        bestSeat = seat;
                    }
                }
            }

            // CHỐNG NHẤP NHÁY (HYSTERESIS): Nếu lỡ trượt ra ngoài, ta quét 1 vòng to hơn để xem có phải do xe rung không.
            if (bestSeat == null && currentHoveredSeat != null)
            {
                RaycastHit2D[] safeHits = Physics2D.CircleCastAll(worldPos, raycastThickness + 0.3f, Vector2.zero);
                foreach (var hit in safeHits)
                {
                    if (hit.collider.GetComponent<SeatController>() == currentHoveredSeat)
                    {
                        bestSeat = currentHoveredSeat; // Cứu lại! Vẫn đang ở mép ghế, không tắt màu!
                    //    Debug.Log("[CHỐNG RUNG] Đã cứu lại ghế do xe rung làm trượt raycast!");
                        break;
                    }
                }
            }

            // // IN LOG ĐỂ BẮT BỆNH
            // if (bestSeat != null)
            // {
            //     Debug.Log($"[KẾT QUẢ RAYCAST] Quét thấy {debugSeatCount} ghế ({debugSeatNames}). ĐÃ CHỐT GHẾ: {bestSeat.gameObject.name}");
            // }
            // else
            // {
            //     Debug.Log($"[KẾT QUẢ RAYCAST] Bắn hụt toàn bộ! (Ngón tay đang ở ngoài không khí)");
            // }

            // Cập nhật Highlight
            if (bestSeat != currentHoveredSeat)
            {
                if (currentHoveredSeat != null) 
                {
                    currentHoveredSeat.SetHighlight(false); // Tắt ghế cũ
                }
                
                currentHoveredSeat = bestSeat;
                
                if (currentHoveredSeat != null) 
                {
                    currentHoveredSeat.SetHighlight(true); // Bật ghế mới
                }
            }
        }

        // QUÉT: KHI NHẢ TAY RA (Phải nằm ngoài khối isDragging để thả tay lúc nào cũng nhận)
        if (Pointer.current.press.wasReleasedThisFrame)
        {
            if (isDragging)
            {
                EndDrag();
            }
            else if (isPointerDown)
            {
                // Nếu chỉ bấm (Tap) mà chưa kéo đủ xa -> Mở/Tắt Info Bubble!
                ToggleInfoBubble();
            }
            isPointerDown = false; // Reset trạng thái
        }
    }

    private void ToggleInfoBubble()
    {
        if (infoBubble != null)
        {
            bool isActive = infoBubble.activeSelf;
            infoBubble.SetActive(!isActive);

            // Báo cáo lại cho Quản lý (để tắt Text intro và bật Bàn tay kéo)
            if (introManager != null)
            {
                introManager.OnDuckTapped(this, !isActive);
            }

            // Tắt bong bóng của mấy con Vịt khác (nếu đang mở) để màn hình không bị rối
            if (!isActive)
            {
                DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
                foreach (var duck in allDucks)
                {
                    if (duck != this && duck.infoBubble != null)
                    {
                        duck.infoBubble.SetActive(false);
                    }
                }
            }
        }
    }

    void StartDrag(Vector2 screenMousePos)
    {
        isDragging = true;
        lastMousePosition = screenMousePos;

        // Nâng sorting order lên cao nhất để không bị đè nhấp nháy (Z-fighting)
        if (skeletonAnimation != null)
        {
            MeshRenderer mr = skeletonAnimation.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 100;
        }

        // 1. Nhấc mông ra khỏi ghế (nếu có)
        if (currentSeat != null)
        {
            if (currentSeat.currentOccupant == this) currentSeat.currentOccupant = null;
            currentSeat = null;
        }

        // Gọi các con vịt khác check lại mặt mũi (vì lỡ mình rời đi làm đứa khác vui/buồn)
        NotifyAllDucksToUpdateFace();

        // Ép tắt cái thông báo và cái bàn tay hướng dẫn
        if (introManager != null) introManager.ForceHideTutorial();

        // Gọi Spine: Vào trạng thái bị nhấc bổng
        SetSpineAnimation("Body/Body_drag", true);

        // Tắt cái bóng dưới chân đi khi nhấc lên
        if (skeletonAnimation != null)
        {
            skeletonAnimation.skeleton.SetAttachment("shadow", null);
        }

        // Bật cái khung hình vuông mờ mờ để lại chỗ gốc
        if (placeholderSquare != null)
        {
            placeholderSquare.transform.position = originalPosition;
            placeholderSquare.SetActive(true);
        }

        // Bật icon bàn tay
        if (icHandDrag != null) icHandDrag.SetActive(true);
    }

    void EndDrag()
    {
        isDragging = false;
        
        // Tắt bàn tay
        if (icHandDrag != null) icHandDrag.SetActive(false);

        // Nếu lúc thả tay ra, đít con vịt đang nằm lọt trong cái ghế
        if (currentHoveredSeat != null)
        {
            if (currentHoveredSeat.currentOccupant != null && currentHoveredSeat.currentOccupant != this)
            {
                DuckDragController oldOccupant = currentHoveredSeat.currentOccupant;
                
                // Đổi chỗ vị trí đứng gốc (vỉa hè) cho nhau
                Vector3 tempPos = this.originalPosition;
                this.originalPosition = oldOccupant.originalPosition;
                oldOccupant.originalPosition = tempPos;

                // Bật con vịt cũ về vị trí vỉa hè mới của nó
                oldOccupant.StartCoroutine(oldOccupant.SnapBackToOrigin());
            }

            // Mình chính thức cướp ghế
            SitOnSeat(currentHoveredSeat);
        }
        else
        {
            // KIỂM TRA ĐỔI CHỖ VỚI VỊT KHÁC TRÊN VỈA HÈ
            Collider2D[] hits = Physics2D.OverlapPointAll(transform.position);
            DuckDragController targetDuck = null;
            foreach (var hit in hits)
            {
                DuckDragController duck = hit.GetComponent<DuckDragController>();
                if (duck != null && duck != this && duck.currentSeat == null)
                {
                    targetDuck = duck;
                    break;
                }
            }

            if (targetDuck != null)
            {
                // Tráo đổi vị trí gốc trên vỉa hè
                Vector3 tempPos = this.originalPosition;
                this.originalPosition = targetDuck.originalPosition;
                targetDuck.originalPosition = tempPos;

                // Bắt con kia nhường chỗ và bay sang chỗ mới
                targetDuck.StartCoroutine(targetDuck.SnapBackToOrigin());
            }

            // Thả trượt ra ngoài -> Bật ngược về chỗ gốc (vỉa hè)
            StartCoroutine(SnapBackToOrigin());
        }
    }

    public IEnumerator SnapBackToOrigin()
    {
        // Đảm bảo xóa logic ghế, tránh việc ngồi ở vỉa hè mà vẫn nghĩ mình đang trên xe
        if (currentSeat != null)
        {
            if (currentSeat.currentOccupant == this) currentSeat.currentOccupant = null;
            currentSeat = null;
        }

        // Trả lại Sorting Order ban đầu (Dùng Y để tính toán Z-Order 3D giả lập, cộng thêm 50 để chống bị chìm dưới ghế)
        if (skeletonAnimation != null)
        {
            MeshRenderer mr = skeletonAnimation.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = originalSortingOrder + 50 - Mathf.RoundToInt(originalPosition.y * 10f);

            // Reset dáng đứng ban đầu (vỉa hè)
            skeletonAnimation.skeleton.SetToSetupPose();
            skeletonAnimation.state.ClearTracks();
            
            // Ưu tiên dùng tên lấy từ Inspector, nếu rỗng thì ép cứng luôn là stand_idle
            string idleAnim = !string.IsNullOrEmpty(initialAnimationName) ? initialAnimationName : "Body/Body_stand_idle";
            skeletonAnimation.state.SetAnimation(0, idleAnim, true);
        }

        // Tắt ô vuông gốc
        if (placeholderSquare != null) placeholderSquare.SetActive(false);

        float time = 0;
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        // Bay mượt về vị trí cũ (Cả tọa độ lẫn góc nghiêng)
        while (time < 1f)
        {
            time += Time.deltaTime * snapBackSpeed;
            float t = Mathf.Clamp01(time);
            
            // Ease Out Back/Quad
            float ease = 1f - (1f - t) * (1f - t); 
            
            transform.position = Vector3.Lerp(startPos, originalPosition, ease);
            transform.rotation = Quaternion.Lerp(startRot, Quaternion.identity, ease);
            
            if (t >= 1f) break;
            yield return null;
        }
        transform.position = originalPosition;
        transform.rotation = Quaternion.identity;

        // Bật lại cái bóng dưới chân khi đã VỀ ĐÚNG CHỖ GỐC
        if (skeletonAnimation != null)
        {
            skeletonAnimation.skeleton.SetAttachment("shadow", "shadow");
        }

        // Gọi check lại mặt
        UpdateFaceExpression();
    }

    // Hàm gọi khi thả trúng ghế
    void SitOnSeat(SeatController seat)
    {
        currentSeat = seat;
        seat.currentOccupant = this;

        // Trả lại Sorting Order ban đầu khi đã thả tay
        if (skeletonAnimation != null)
        {
            MeshRenderer mr = skeletonAnimation.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = originalSortingOrder;
        }
        
        // Dọn dẹp UI
        seat.SetHighlight(false);
        currentHoveredSeat = null;
        if (placeholderSquare != null) placeholderSquare.SetActive(false);

        // Đặt con vịt khít vào tọa độ của cái ghế cộng thêm offset
        transform.position = seat.transform.position + sitOffset;
        transform.rotation = Quaternion.identity; // Dựng thẳng đứng
        
        Debug.Log($"[SIT LOG] Tọa độ ghế ({seat.gameObject.name}): {seat.transform.position} | Tọa độ đít vịt ({gameObject.name}): {transform.position}");

        // Tự động phân lớp Z-Order: Con nào ngồi ghế DƯỚI (Y nhỏ) sẽ đè lên con ngồi ghế TRÊN (Y lớn). Cộng 50 để ko bao giờ bị lún xuống gầm ghế.
        if (skeletonAnimation != null)
        {
            MeshRenderer mr = skeletonAnimation.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = originalSortingOrder + 50 - Mathf.RoundToInt(transform.position.y * 10f);
        }

        // Chắc chắn tắt cái bóng khi ngồi vào xe
        if (skeletonAnimation != null)
        {
            skeletonAnimation.skeleton.SetAttachment("shadow", null);
            // Track 0: Chạy hiệu ứng ngồi xuống
            skeletonAnimation.state.SetAnimation(0, "Body/Body_sitdown_true", false);
        }

        // Cập nhật lại biểu cảm của TẤT CẢ các con vịt
        NotifyAllDucksToUpdateFace();

        // ------------------------------------
        // KIỂM TRA ĐIỀU KIỆN CHIẾN THẮNG (WIN) VÀ LƯỢT ĐI
        // ------------------------------------
        bool isWin = CheckGlobalWinCondition();
        if (introManager != null)
        {
            if (isWin)
            {
                introManager.PlayWinSequence();
            }
            // Trừ đi 1 lượt Moves (Bên trong sẽ tự bắt trường hợp hết lượt -> Lose)
            introManager.OnDuckPlaced(); 
        }

        // KIỂM TRA NẾU NGỒI SAI THÌ HIỆN THÔNG BÁO BONG BÓNG (Hiệu ứng gõ chữ)
        if (!IsHappy() && currentSeat != null)
        {
            string msg = "";
            if (requirementType == DuckRequirementType.WindowSeat)
                msg = "có phải cạnh cửa sổ đâu";
            else if (requirementType == DuckRequirementType.IsolatedSeat)
                msg = "Tôi muốn ngồi 1 mình";

            if (!string.IsNullOrEmpty(msg) && infoBubbleWrong != null)
            {
                if (typingCoroutine != null) StopCoroutine(typingCoroutine);
                typingCoroutine = StartCoroutine(TypewriterEffect(msg));
            }
        }
    }

    private Coroutine typingCoroutine;

    private IEnumerator TypewriterEffect(string message)
    {
        // Tự động tìm TextMeshPro bên trong infoBubbleWrong (Dùng TMP_Text để hỗ trợ cả 3D Text và UI Text)
        TMPro.TMP_Text txt = infoBubbleWrong.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (txt == null)
        {
            Debug.LogWarning("Chưa có TextMeshPro bên trong infoBubbleWrong!");
            yield break;
        }

        infoBubbleWrong.SetActive(true);
        txt.gameObject.SetActive(true);
        
        // CÁCH MỚI: Hiển thị sẵn toàn bộ text ẩn để cố định khung Bubble không bị co dãn
        txt.text = message;
        txt.maxVisibleCharacters = 0;

        // Hiệu ứng gõ từng chữ bằng cách hiện dần các ký tự từ trái qua phải
        for (int i = 0; i <= message.Length; i++)
        {
            txt.maxVisibleCharacters = i;
            yield return new WaitForSeconds(0.04f); // Tốc độ gõ chữ
        }

        // Đợi 1 giây sau khi gõ xong
        yield return new WaitForSeconds(1.0f);

        // Ẩn đi và Reset
        infoBubbleWrong.SetActive(false);
        txt.maxVisibleCharacters = 99999; 
    }

    private bool CheckGlobalWinCondition()
    {
        DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();

        // 1. Kiểm tra xem TẤT CẢ vịt đã ngồi và đã vui chưa?
        foreach (var duck in allDucks)
        {
            if (duck.currentSeat == null || !duck.IsHappy())
            {
                return false; // Có 1 đứa buồn hoặc chưa có ghế -> Dừng lại, chưa thắng
            }
        }

        // 2. TẤT CẢ ĐỀU VUI! -> CHIẾN THẮNG
        foreach (var duck in allDucks)
        {
            duck.hasWon = true; // Khóa lại, không cho nhấc lên nữa
        }

        return true;
    }

    // Hàm kiểm tra nhanh xem con vịt có đang vui với chỗ ngồi hiện tại không
    public bool IsHappy()
    {
        if (currentSeat == null) return false;

        switch (requirementType)
        {
            case DuckRequirementType.WindowSeat:
                return currentSeat.isWindowSeat;
            case DuckRequirementType.IsolatedSeat:
                return CheckIsolatedSeatByRaycast();
            case DuckRequirementType.AnySeat:
            default:
                return true;
        }
    }

    public void UpdateFaceExpression()
    {
        if (skeletonAnimation == null) return;

        // Nếu ĐANG BỊ KÉO -> Xóa bỏ Track 1 (mặt) để Animation "Body_drag" được hiển thị nguyên vẹn (bao gồm cả mắt hốt hoảng)!
        if (isDragging)
        {
            skeletonAnimation.state.SetEmptyAnimation(1, 0f);
            SetSpineSkin(baseSkinName);
            return;
        }

        // Nếu chưa có ghế (đang đứng ở vỉa hè chờ) -> Tắt Track 1 để mặt bình thường
        if (currentSeat == null)
        {
            skeletonAnimation.state.SetEmptyAnimation(1, 0f);
            SetSpineSkin(baseSkinName);
            return;
        }

        // Nếu ĐÃ NGỒI VÀO GHẾ -> Kiểm tra điều kiện vui buồn
        bool isHappy = IsHappy();

        // Track 1: Mặt vui/buồn chỉ hiện lên KHI ĐANG NGỒI TRÊN GHẾ
        string faceAnim = isHappy ? "Face/Face_happy" : "Face/Face_sad";
        skeletonAnimation.state.SetAnimation(1, faceAnim, true);

        // ĐỔI SKIN: Nếu buồn thì gắn thêm _purple, nếu vui thì trả về Skin gốc
        if (!isHappy)
        {
            SetSpineSkin(baseSkinName + "_purple");
        }
        else
        {
            SetSpineSkin(baseSkinName);
        }
    }

    private void SetSpineSkin(string skinName)
    {
        if (string.IsNullOrEmpty(skinName) || skeletonAnimation == null) return;
        
        // Bỏ qua nếu Skin hiện tại đã đúng
        if (skeletonAnimation.Skeleton != null && skeletonAnimation.Skeleton.Skin != null && skeletonAnimation.Skeleton.Skin.Name == skinName) return;

        try
        {
            skeletonAnimation.Skeleton.SetSkin(skinName);
            skeletonAnimation.Skeleton.SetSlotsToSetupPose();
            skeletonAnimation.LateUpdate(); // Force cập nhật hình ảnh ngay
        }
        catch (System.Exception)
        {
            // Bỏ qua nếu Spine không có Skin này (chống lỗi đỏ màn hình)
        }
    }

    private bool CheckIsolatedSeatByRaycast()
    {
        if (currentSeat == null) return true;

        // 4 hướng chuẩn xác: Lên, Xuống, Trái, Phải
        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        
        string logMsg = $"[ISOLATED CHECK] '{gameObject.name}' đang kiểm tra từ ghế {currentSeat.gameObject.name}:\n";

        foreach (Vector2 dir in directions)
        {
            // Bắn Laser (dài 10f bao trọn xe) theo 4 hướng từ TÂM CỦA CÁI GHẾ
            RaycastHit2D[] hits = Physics2D.RaycastAll(currentSeat.transform.position, dir, 10.0f);
            
            SeatController closestSeat = null;
            float minDistance = float.MaxValue;

            // Lọc ra cái ghế GẦN NHẤT trúng tia (Chính là ghế sát vách ở hướng đó)
            foreach (var hit in hits)
            {
                SeatController seat = hit.collider.GetComponent<SeatController>();
                if (seat != null && seat != currentSeat)
                {
                    float dist = Vector2.Distance(currentSeat.transform.position, seat.transform.position);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        closestSeat = seat;
                    }
                }
            }

            // Nếu hướng này TỒN TẠI 1 cái ghế bên cạnh
            if (closestSeat != null)
            {
                logMsg += $"- Hướng {dir} có ghế sát cạnh: '{closestSeat.gameObject.name}' | Có người ngồi: {closestSeat.currentOccupant != null}\n";
                
                // Kiểm tra xem ghế liền kề đó có người ngồi không
                if (closestSeat.currentOccupant != null)
                {
                    logMsg += $"==> BỊ LÀM PHIỀN BỞI {closestSeat.currentOccupant.gameObject.name}! Vịt BUỒN.\n";
                    Debug.Log(logMsg);
                    return false;
                }
            }
        }
        
        logMsg += $"==> 4 BỀ TRỐNG TRẢI! Vịt VUI.\n";
        Debug.Log(logMsg);
        return true; // Ngồi 1 mình -> Vui
    }

    private void NotifyAllDucksToUpdateFace()
    {
        DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
        foreach (var duck in allDucks)
        {
            duck.UpdateFaceExpression();
        }
    }

    // Hàm phụ trợ để đổi Spine Animation an toàn
    private void SetSpineAnimation(string animName, bool loop)
    {
        if (skeletonAnimation != null)
        {
            if (skeletonAnimation.AnimationName != animName)
            {
                skeletonAnimation.state.SetAnimation(0, animName, loop);
            }
        }
    }
}
