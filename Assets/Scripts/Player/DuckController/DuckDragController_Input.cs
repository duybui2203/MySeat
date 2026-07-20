using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Spine.Unity;

public partial class DuckDragController : MonoBehaviour
{
    // Removed grabOffset to allow duck to always snap to dragOffset above finger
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
                // removed grabOffset calculation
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
            // Bắt con vịt bay theo tay, giữ nguyên khoảng cách dragOffset (luôn cao hơn ngón tay)
            transform.position = (Vector3)worldPos + dragOffset; 

            // Cập nhật bàn tay đi theo con vịt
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

            // --- HỆ THỐNG DÒ TÌM GHẾ BẰNG RAYCAST (Laser Béo) - Bắn từ tâm con vịt thay vì ngón tay ---
            RaycastHit2D[] hits = Physics2D.CircleCastAll(transform.position, raycastThickness, Vector2.zero);
            SeatController bestSeat = null;
            float closestDist = float.MaxValue;
            
            foreach (var hit in hits)
            {
                SeatController seat = hit.collider.GetComponent<SeatController>();
                if (seat != null)
                {
                    float dist = Vector2.Distance(transform.position, seat.transform.position);
                    
                    // CHỐNG NHẤP NHÁY GIỮA 2 GHẾ (SNAP BIAS):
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
                RaycastHit2D[] safeHits = Physics2D.CircleCastAll(transform.position, raycastThickness + 0.3f, Vector2.zero);
                foreach (var hit in safeHits)
                {
                    if (hit.collider.GetComponent<SeatController>() == currentHoveredSeat)
                    {
                        bestSeat = currentHoveredSeat; // Cứu lại! Vẫn đang ở mép ghế, không tắt màu!
                        break;
                    }
                }
            }

            // Cập nhật Highlight ghế
            if (bestSeat != currentHoveredSeat)
            {
                if (currentHoveredSeat != null) 
                {
                    currentHoveredSeat.SetHighlight(false); // Tắt ghế cũ
                }
                
                foreach(var seat in currentAffectedSeats)
                {
                    seat.SetAffectedHighlight(false); // Tắt highlight hồng
                }
                currentAffectedSeats.Clear();

                currentHoveredSeat = bestSeat;
                
                if (currentHoveredSeat != null) 
                {
                    currentHoveredSeat.SetHighlight(true); // Bật ghế mới
                    
                    // Lấy các ghế lân cận (bị ảnh hưởng) và bật highlight hồng
                    currentAffectedSeats = currentHoveredSeat.GetAdjacentSeats();
                    foreach (var seat in currentAffectedSeats)
                    {
                        seat.SetAffectedHighlight(true);
                    }
                }
            }

            // --- TÌM KIẾM VỊT TRÊN VỈA HÈ ĐỂ ĐỔI CHỖ VÀ VỀ CHỖ CŨ ---
            DuckDragController bestHoveredDuck = null;
            bool isHoveringOwnOrigin = false;

            if (bestSeat == null) // Chỉ dò vịt/chỗ cũ nếu không ở gần ghế
            {
                // Dò dựa trên khoảng cách tới vị trí gốc (originalPosition) thay vì Collider,
                // để bắt được cả những ô vuông của vịt đang ngồi trên ghế.
                DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
                float minDistance = 1.0f; // Khoảng cách bắt dính
                
                foreach (var duck in allDucks)
                {
                    float dist = Vector2.Distance(transform.position, duck.originalPosition);
                    if (dist < minDistance)
                    {
                        if (duck == this)
                        {
                            isHoveringOwnOrigin = true;
                            bestHoveredDuck = null;
                        }
                        else
                        {
                            // TỰ DO ĐỔI CHỖ Ở 9 VỊ TRÍ GỐC
                            bestHoveredDuck = duck;
                            isHoveringOwnOrigin = false;
                        }
                        minDistance = dist;
                    }
                }
            }

            // Xử lý highlight cho vịt khác
            if (bestHoveredDuck != currentHoveredDuck)
            {
                if (currentHoveredDuck != null)
                {
                    currentHoveredDuck.SetSwapHighlight(false, true); // Trả về màu nhạt
                }
                currentHoveredDuck = bestHoveredDuck;
                if (currentHoveredDuck != null)
                {
                    currentHoveredDuck.SetSwapHighlight(true, true); // Highlight màu đậm
                }
            }

            // Xử lý highlight cho chính ô vuông của mình
            if (isHoveringOwnOrigin != hoveringOwnOrigin)
            {
                hoveringOwnOrigin = isHoveringOwnOrigin;
                SetSwapHighlight(hoveringOwnOrigin, true);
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

    void LateUpdate()
    {
        // Phải cập nhật vị trí ở LateUpdate để đảm bảo nó khóa chặt sau khi con vịt (parent) di chuyển
        if (swapHighlightSquare != null && swapHighlightSquare.activeSelf)
        {
            Vector3 idealPos = originalPosition + new Vector3(squareInitialLocalPos.x * transform.localScale.x, squareInitialLocalPos.y * transform.localScale.y, 0);
            swapHighlightSquare.transform.position = idealPos;
            swapHighlightSquare.transform.rotation = Quaternion.identity;
        }
    }

    // Lưu lại cái ghế cũ trước khi bị nhấc bổng
    private SeatController previousSeat = null;
    private DuckDragController currentHoveredDuck = null;
    private bool hoveringOwnOrigin = false;
    private System.Collections.Generic.List<SeatController> currentAffectedSeats = new System.Collections.Generic.List<SeatController>();

    public void SetSwapHighlight(bool isHighlighted, bool isVisible)
    {
        if (swapHighlightSquare != null)
        {
            swapHighlightSquare.SetActive(isVisible);

            // Bắt buộc ô vuông phải nằm ở vị trí gốc trên vỉa hè, cộng với tọa độ offset bạn đã kéo trong Inspector
            Vector3 idealPos = originalPosition + new Vector3(squareInitialLocalPos.x * transform.localScale.x, squareInitialLocalPos.y * transform.localScale.y, 0);
            swapHighlightSquare.transform.position = idealPos;
            swapHighlightSquare.transform.rotation = Quaternion.identity;

            SpriteRenderer sr = swapHighlightSquare.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                // Màu xanh nhạt khi chưa kéo vào, màu xanh đậm khi highlight
                sr.color = isHighlighted ? new Color(0.1f, 0.5f, 1f, 1f) : new Color(0.6f, 0.8f, 1f, 0.8f);
                // Đảm bảo ô vuông luôn nằm ngay sát dưới con vịt để không bị chìm xuống dưới đường
                sr.sortingOrder = originalSortingOrder - 1;
            }
        }
    }

    void StartDrag(Vector2 screenMousePos)
    {
        isDragging = true;
        lastMousePosition = screenMousePos;

        // Lưu lại cái ghế mình đang ngồi (nếu có)
        previousSeat = currentSeat;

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

        // Ẩn tất cả bong bóng chat và mũi tên của các con vịt khác khi bắt đầu kéo
        DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
        foreach (var duck in allDucks)
        {
            if (duck.infoBubble != null) duck.infoBubble.SetActive(false);
            duck.HidePointer();

            // Hiển thị ô vuông cho tất cả các con vịt khác (bất kể đang ngồi ghế hay đứng vỉa hè)
            if (duck != this)
            {
                duck.SetSwapHighlight(false, true);
            }
        }

        // Hiện luôn ô vuông cho vị trí gốc của chính con vịt đang kéo (bất kể trước đó ngồi ở đâu)
        SetSwapHighlight(false, true);
        hoveringOwnOrigin = false;

        // Gọi Spine: Vào trạng thái bị nhấc bổng
        SetSpineAnimation("Body/Body_drag", true);

        // Tắt cái bóng dưới chân đi khi nhấc lên
        if (skeletonAnimation != null)
        {
            skeletonAnimation.skeleton.SetAttachment("shadow", null);
        }

        // Bật icon bàn tay
        if (icHandDrag != null) icHandDrag.SetActive(true);
    }

    void EndDrag()
    {
        isDragging = false;
        
        // Tắt tất cả ô vuông đổi chỗ của TẤT CẢ các vịt (bao gồm cả mình)
        DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
        foreach (var duck in allDucks)
        {
            duck.SetSwapHighlight(false, false);
        }
        currentHoveredDuck = null;
        
        // Tắt highlight hồng
        foreach (var seat in currentAffectedSeats)
        {
            seat.SetAffectedHighlight(false);
        }
        currentAffectedSeats.Clear();
        
        // Tắt bàn tay
        if (icHandDrag != null) icHandDrag.SetActive(false);

        // Nếu lúc thả tay ra, đít con vịt đang nằm lọt trong cái ghế
        if (currentHoveredSeat != null)
        {
            if (currentHoveredSeat.currentOccupant != null && currentHoveredSeat.currentOccupant != this)
            {
                DuckDragController oldOccupant = currentHoveredSeat.currentOccupant;
                
                // KIỂM TRA: Mình được nhấc từ ĐÂU vào cái ghế này?
                if (this.previousSeat != null)
                {
                    // Trưởng hợp 1: Mình cũng đến từ 1 cái ghế!
                    // -> Nhét thằng cũ sang cái ghế cũ của mình (BAY SANG GHẾ ĐÓ)
                    oldOccupant.StartCoroutine(oldOccupant.FlyToSeat(this.previousSeat));
                }
                else
                {
                    // Trường hợp 2: Mình được bốc từ vỉa hè lên!
                    // -> Đổi chỗ vị trí đứng gốc (vỉa hè) cho nhau và đá thằng cũ về vỉa hè
                    Vector3 tempPos = this.originalPosition;
                    this.originalPosition = oldOccupant.originalPosition;
                    oldOccupant.originalPosition = tempPos;

                    // Bật con vịt cũ về vị trí vỉa hè mới của nó
                    oldOccupant.StartCoroutine(oldOccupant.SnapBackToOrigin());
                }
            }

            // Mình chính thức cướp ghế mới
            SitOnSeat(currentHoveredSeat);
        }
        else
        {
            // KIỂM TRA ĐỔI CHỖ VỚI VỊT KHÁC (Dựa trên originalPosition)
            DuckDragController targetDuck = null;
            bool droppedOnOwnOrigin = false;
            
            float minDistance = 1.0f;
            
            foreach (var duck in allDucks)
            {
                float dist = Vector2.Distance(transform.position, duck.originalPosition);
                if (dist < minDistance)
                {
                    if (duck == this) 
                    {
                        droppedOnOwnOrigin = true;
                        targetDuck = null; // Ưu tiên rớt vào ô của chính mình
                    }
                    else 
                    {
                        // TỰ DO HOÁN ĐỔI TẠI 9 VỊ TRÍ ĐỨNG (Bất kể vịt kia đang ở đâu)
                        targetDuck = duck;
                        droppedOnOwnOrigin = false;
                    }
                    minDistance = dist;
                }
            }

            if (targetDuck != null)
            {
                if (targetDuck.currentSeat == null)
                {
                    // Vịt B đang ở vỉa hè
                    if (this.previousSeat != null)
                    {
                        // Mình đang từ GHẾ bị kéo ra và ném lên người 1 con vịt ở vỉa hè
                        // -> Con vịt vỉa hè sẽ bay lên chiếm ghế cũ của mình, còn mình thay chỗ nó ở vỉa hè
                        this.originalPosition = targetDuck.originalPosition;
                        targetDuck.StartCoroutine(targetDuck.FlyToSeat(this.previousSeat));
                        StartCoroutine(this.SnapBackToOrigin());
                    }
                    else
                    {
                        // Cả 2 đều từ vỉa hè -> Tráo đổi vị trí gốc trên vỉa hè
                        Vector3 tempPos = this.originalPosition;
                        this.originalPosition = targetDuck.originalPosition;
                        targetDuck.originalPosition = tempPos;

                        // Bắt con kia nhường chỗ và bay sang chỗ mới
                        targetDuck.StartCoroutine(targetDuck.SnapBackToOrigin());
                        StartCoroutine(this.SnapBackToOrigin());
                    }
                }
                else
                {
                    // Vịt B ĐANG NGỒI TRÊN GHẾ (Vị trí gốc của nó đang trống)
                    // Vịt A sẽ chiếm chỗ gốc của Vịt B.
                    // Vịt B sẽ nhận chỗ gốc cũ của Vịt A làm chỗ gốc mới (để sau này về).
                    // Và Vịt B VẪN NGỒI YÊN TRÊN GHẾ!
                    Vector3 tempPos = this.originalPosition;
                    this.originalPosition = targetDuck.originalPosition;
                    targetDuck.originalPosition = tempPos;

                    this.previousSeat = null; // Quên ghế cũ đi
                    StartCoroutine(this.SnapBackToOrigin());
                }
            }
            else
            {
                // Thả trượt ra ngoài, không trúng ghế cũng không trúng vịt nào trên vỉa hè
                if (droppedOnOwnOrigin)
                {
                    // Cố tình thả về chỗ gốc của mình ở vỉa hè
                    this.previousSeat = null; // Quên ghế cũ đi
                    StartCoroutine(SnapBackToOrigin());
                }
                else if (this.previousSeat != null)
                {
                    // Nếu trước đó đang ngồi ghế -> Quay về ghế đó!
                    StartCoroutine(FlyToSeat(this.previousSeat));
                }
                else
                {
                    // Nếu trước đó đứng ở vỉa hè -> Bật ngược về chỗ gốc (vỉa hè)
                    StartCoroutine(SnapBackToOrigin());
                }
            }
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

    // Coroutine dùng để bay mượt mà từ ghế này sang ghế kia khi bị cướp chỗ
    public IEnumerator FlyToSeat(SeatController targetSeat)
    {
        // Xóa logic ghế hiện tại (nếu có)
        if (currentSeat != null && currentSeat.currentOccupant == this)
        {
            currentSeat.currentOccupant = null;
            currentSeat = null;
        }

        // Ép vào trạng thái bay
        SetSpineAnimation("Body/Body_drag", true);
        if (skeletonAnimation != null) skeletonAnimation.skeleton.SetAttachment("shadow", null);

        // Nâng Sorting Order lên để lúc bay không bị chìm
        if (skeletonAnimation != null)
        {
            MeshRenderer mr = skeletonAnimation.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 100;
        }

        float time = 0;
        Vector3 startPos = transform.position;
        Vector3 targetPos = targetSeat.transform.position + sitOffset;
        Quaternion startRot = transform.rotation;

        while (time < 1f)
        {
            time += Time.deltaTime * snapBackSpeed;
            float t = Mathf.Clamp01(time);
            float ease = 1f - (1f - t) * (1f - t); 
            
            transform.position = Vector3.Lerp(startPos, targetPos, ease);
            transform.rotation = Quaternion.Lerp(startRot, Quaternion.identity, ease);
            
            if (t >= 1f) break;
            yield return null;
        }
        
        // Bay tới nơi thì hạ cánh và chiếm ghế
        SitOnSeat(targetSeat);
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

        foreach (var s in currentAffectedSeats)
        {
            s.SetAffectedHighlight(false);
        }
        currentAffectedSeats.Clear();

        // Đặt con vịt khít vào tọa độ của cái ghế cộng thêm offset
        transform.position = seat.transform.position + sitOffset;
        transform.rotation = Quaternion.identity; // Dựng thẳng đứng
        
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

        // KIỂM TRA NẾU NGỒI SAI THÌ HIỆN THÔNG BÁO BONG BÓNG (Kiểm tra cho TẤT CẢ con Vịt trên bàn)
        // Vì hành động của con Vịt này (ví dụ Ồn ào) có thể làm con Vịt khác đang vui thành buồn!
        DuckDragController[] allDucksForHint = FindObjectsOfType<DuckDragController>();
        foreach(var duck in allDucksForHint)
        {
            duck.CheckAndShowMyWrongHint();
        }
    }

    public void CheckAndShowMyWrongHint()
    {
        if (currentSeat == null || IsHappy()) return;

        int failedIndex = GetFailedRequirementIndex();
        if (failedIndex != -1)
        {
            string msg = "";

            if (hintProfiles != null && failedIndex < hintProfiles.Count && hintProfiles[failedIndex] != null)
            {
                msg = hintProfiles[failedIndex].wrongHint;
            }
            else 
            {
                if (requirementTypes != null && failedIndex < requirementTypes.Count)
                {
                    var failedReq = requirementTypes[failedIndex];
                    if (failedReq == DuckRequirementType.WindowSeat)
                        msg = "có phải cạnh cửa sổ đâu";
                    else if (failedReq == DuckRequirementType.IsolatedSeat)
                        msg = "Tôi muốn ngồi 1 mình";
                    else if (failedReq == DuckRequirementType.NextToFriend)
                    {
                        string friendName = targetFriend != null ? targetFriend.GetDuckName() : "bạn";
                        msg = friendName + ", bạn đâu rồi ?"; 
                    }
                    else if (failedReq == DuckRequirementType.NotNextToEnemy)
                    {
                        string enemyName = targetEnemy != null ? targetEnemy.GetDuckName() : "người đó";
                        msg = "Tôi đã bảo không ngồi cạnh " + enemyName + " mà!"; 
                    }
                    else if (failedReq == DuckRequirementType.HatesLoudMusic)
                        msg = "Ồn ào quá!";
                    else if (failedReq == DuckRequirementType.Row1Seat)
                        msg = "Đây không phải hàng số 1";
                    else if (failedReq == DuckRequirementType.Row2Seat)
                        msg = "Đây không phải hàng số 2";
                    else if (failedReq == DuckRequirementType.Row3Seat)
                        msg = "Đây không phải hàng số 3";
                    else if (failedReq == DuckRequirementType.HatesBadSmell)
                        msg = "Hôi quá!";
                    else if (failedReq == DuckRequirementType.LikesPerfume)
                        msg = "Ở đây không có mùi nước hoa";
                    else if (failedReq == DuckRequirementType.HatesDirtySeat)
                        msg = "Ghế dơ quá, tôi không ngồi đâu!";
                    else if (failedReq == DuckRequirementType.WantsBrightSeat)
                        msg = "Tối quá, tôi muốn ngồi chỗ có đèn!";
                    else if (failedReq == DuckRequirementType.WantsDarkSeat)
                        msg = "Chói mắt quá, tôi muốn ngồi chỗ tối!";
                    else if (failedReq == DuckRequirementType.NextToTwoFriends)
                    {
                        string f1 = targetFriend != null ? targetFriend.GetDuckName() : "bạn thứ nhất";
                        string f2 = targetFriend2 != null ? targetFriend2.GetDuckName() : "bạn thứ hai";
                        msg = "Cho tôi ngồi cạnh " + f1 + " hoặc " + f2 + " đi!";
                    }
                }
            }

            if (!string.IsNullOrEmpty(msg) && targetFriend != null)
            {
                msg = msg.Replace("{friend}", targetFriend.GetDuckName());
            }
            if (!string.IsNullOrEmpty(msg) && targetEnemy != null)
            {
                msg = msg.Replace("{enemy}", targetEnemy.GetDuckName());
            }

            // Trỏ mũi tên nếu lỗi liên quan đến bạn bè
            if (requirementTypes != null && failedIndex >= 0 && failedIndex < requirementTypes.Count)
            {
                var failedReq = requirementTypes[failedIndex];
                if (failedReq == DuckRequirementType.NextToFriend && targetFriend != null)
                {
                    targetFriend.ShowPointer();
                }
                else if (failedReq == DuckRequirementType.NextToTwoFriends)
                {
                    if (targetFriend != null) targetFriend.ShowPointer();
                    if (targetFriend2 != null) targetFriend2.ShowPointer();
                }
            }

            if (!string.IsNullOrEmpty(msg) && infoBubbleWrong != null)
            {
                if (typingCoroutine != null) StopCoroutine(typingCoroutine);
                typingCoroutine = StartCoroutine(TypewriterEffect(msg));
            }
        }
    }
}
