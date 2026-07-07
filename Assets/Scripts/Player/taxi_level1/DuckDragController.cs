using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Spine.Unity; // Dùng thư viện Spine

public class DuckDragController : MonoBehaviour
{
    [Header("--- CORE COMPONENTS ---")]
    public LevelIntroManager introManager;      // Kéo script LevelIntroManager vào đây để tắt thông báo khi kéo
    public SkeletonAnimation skeletonAnimation; // Kéo bộ Spine của con vịt vào đây
    public GameObject placeholderSquare;        // 1 cái ô vuông (Sprite) nhạt màu để lại gốc
    public GameObject icHandDrag;               // Bàn tay lúc đang kéo 
    public ParticleSystem winFireworks;         // Hạt pháo hoa chúc mừng

    [Header("--- DRAG PHYSICS ---")]
    public float tiltMultiplier = 3f;           // Độ nhạy nghiêng lắc của vịt
    public float maxTiltAngle = 45f;            // Nghiêng tối đa 45 độ
    public float snapBackSpeed = 8f;            // Tốc độ bay về gốc
    public float raycastThickness = 0.05f;      // Độ béo của tia Laser (Giúp bù trừ độ rung của xe)

    private Vector3 originalPosition;
    private bool isDragging = false;
    private bool hasWon = false;
    
    private Vector3 icHandDragOffset; // Lưu vị trí tay do user tự đặt trên màn hình
    
    // Phân biệt Tap và Drag
    private bool isPointerDown = false;
    private Vector2 pointerDownPos;
    private float dragThreshold = 20f; // Ngón tay phải di chuyển 20 pixel mới tính là kéo

    // Tính toán lực quán tính
    private Vector2 lastMousePosition;
    private Vector3 targetRotation = Vector3.zero;

    // Tương tác với ghế
    private SeatController currentHoveredSeat;

    void Start()
    {
        // Lưu lại vị trí xuất phát
        originalPosition = transform.position;

        // Giấu các UI hỗ trợ
        if (placeholderSquare != null) placeholderSquare.SetActive(false);
        if (icHandDrag != null) 
        {
            // Tự động đo khoảng cách từ bàn tay đến con vịt trên Scene để giữ nguyên vị trí đó lúc kéo
            icHandDragOffset = icHandDrag.transform.position - transform.position;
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
            
            // Check xem ngón tay có ấn trúng Collider của con Vịt không
            Collider2D hit = Physics2D.OverlapPoint(worldPos);
            if (hit != null && hit.gameObject == gameObject)
            {
                isPointerDown = true;
                pointerDownPos = mousePos;
                // LƯU Ý: Không gọi StartDrag() ở đây, tránh bị nhầm với việc Bấm để mở thông báo!
            }
        }

        // QUÉT: ĐANG GIỮ NGÓN TAY NHƯNG CHƯA KÉO
        if (isPointerDown && !isDragging)
        {
            Vector2 mousePos = Pointer.current.position.ReadValue();
            // Nếu ngón tay rê đi đủ xa (> 20 pixel) thì mới xác nhận là hành động KÉO (Drag)
            if (Vector2.Distance(pointerDownPos, mousePos) > dragThreshold)
            {
                StartDrag(mousePos);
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
                        Debug.Log("[CHỐNG RUNG] Đã cứu lại ghế do xe rung làm trượt raycast!");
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
            isPointerDown = false; // Reset trạng thái
        }
    }

    void StartDrag(Vector2 screenMousePos)
    {
        isDragging = true;
        lastMousePosition = screenMousePos;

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
            WinGame(currentHoveredSeat);
        }
        else
        {
            // Thả trượt ra ngoài -> Bật ngược về chỗ cũ
            StartCoroutine(SnapBackToOrigin());
        }
    }

    IEnumerator SnapBackToOrigin()
    {
        // Tắt ô vuông gốc
        if (placeholderSquare != null) placeholderSquare.SetActive(false);

        // Đổi trạng thái Spine về đứng chờ
        SetSpineAnimation("Body/Body_stand_idle", true);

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
    }

    void WinGame(SeatController seat)
    {
        hasWon = true;
        
        // Dọn dẹp UI
        seat.SetHighlight(false);
        if (placeholderSquare != null) placeholderSquare.SetActive(false);
        
        // Đặt con vịt khít vào tọa độ của cái ghế
        transform.position = seat.transform.position;
        transform.rotation = Quaternion.identity; // Dựng thẳng đứng

        // Bắn pháo hoa
        if (winFireworks != null) winFireworks.Play();

        // Chắc chắn tắt cái bóng khi ngồi vào xe
        if (skeletonAnimation != null)
        {
            skeletonAnimation.skeleton.SetAttachment("shadow", null);
        }

        // Kịch bản Spine: Ngồi xuống xong nhảy múa ăn mừng
        if (skeletonAnimation != null)
        {
            // Track 0: Chạy hiệu ứng ngồi xuống 1 lần
            skeletonAnimation.state.SetAnimation(0, "Body/Body_sitdown_true", false);
            
            // Random chọn 1 trong 3 điệu nhảy
         //   int randomDance = Random.Range(1, 4); // Random ra số 1, 2, hoặc 3
            string faceAnim = $"Face/Face_happy";

            // Ngồi xuống xong thì quẩy luôn
            skeletonAnimation.state.AddAnimation(0, faceAnim, true, 0f);
        }

        // Gọi kịch bản Đóng Cửa Xe và chuyển màn hình Win
        if (introManager != null)
        {
            introManager.PlayWinSequence();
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
