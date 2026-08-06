using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class DuckInput_V2 : MonoBehaviour
{
    // === TỐI ƯU HIỆU NĂNG (ĐĂNG KÝ DANH SÁCH TĨNH) ===
    public static System.Collections.Generic.List<DuckInput_V2> AllDucks = new System.Collections.Generic.List<DuckInput_V2>();

    private void OnEnable()
    {
        if (!AllDucks.Contains(this)) AllDucks.Add(this);

        EnhancedTouchSupport.Enable();
        Touch.onFingerDown += OnFingerDown;
        Touch.onFingerMove += OnFingerMove; // Dùng sự kiện Move giống code cũ của bạn
        Touch.onFingerUp += OnFingerUp;
    }

    private void OnDisable()
    {
        if (AllDucks.Contains(this)) AllDucks.Remove(this);
        Touch.onFingerDown -= OnFingerDown;
        Touch.onFingerMove -= OnFingerMove;
        Touch.onFingerUp -= OnFingerUp;
    }

    [Header("Giao diện (View)")]
    public DuckView_V2 duckView;

    [Header("Cảm giác Kéo (Game Feel)")]
    public Vector3 dragOffset = new Vector3(0f, 0.5f, 0f); 
    public Vector3 sitOffset = new Vector3(0f, -0.1f, 0f); // CHUẨN V1: Dịch xuống một tí (-0.1) để lún vào ghế
    public float dragThreshold = 20f; 
    public LayerMask duckLayer; // Thêm Layer để tối ưu tia Raycast
    
    [Header("Dữ liệu (Model)")]
    public DuckModel duckModel; // Bản thiết kế logic của vịt
    public System.Collections.Generic.List<DuckRequirementType_V2> requiredRules; // Danh sách thả xuống để chọn luật
    
    [Header("Luật Đặc Biệt (Bạn Bè)")]
    public DuckInput_V2 targetFriend; // (KÉO THẢ) Con vịt mà con vịt này bắt buộc phải ngồi cạnh

    [Header("Quét Ghế (Seat Detection)")]
    public float seatDetectRadius = 0.5f;
    public LayerMask seatLayer; // Thêm Layer để Physics tự động lọc màng lọc C++
    [Header("Trạng thái hiện tại (Đọc thôi)")]
    public SeatView_V2 currentHoveredSeat; 
    public bool isDragging = false; 
    private bool isTracking = false; 
    
    // Đánh dấu khi game đã thắng (khóa không cho kéo nữa)
    [HideInInspector] public bool hasWon = false;
    private Collider2D[] seatHits = new Collider2D[5]; // Mảng tái sử dụng (Tránh xả rác bộ nhớ Garbage Collection)
    
    private Vector3 startPos;
    private Camera cam;
    
    private Vector2 pointerDownPos;
    private Vector3 mouseDragOffset; 
    private Finger trackingFinger;
    
    private Vector3 targetPos;
    private Coroutine dragCoroutine;

    void Start()
    {
        cam = Camera.main;
        startPos = transform.position;
        
        // Sinh ra Model để quản lý dữ liệu cho con vịt này
        duckModel = new DuckModel(gameObject.GetInstanceID(), gameObject.name, startPos);
        
        // Nếu có khai báo bạn bè, lấy ngay ID của đứa bạn đó lưu vào Model
        if (targetFriend != null)
        {
            duckModel.targetFriendID = targetFriend.gameObject.GetInstanceID();
        }

        if (seatLayer.value == 0)
        {
            Debug.LogWarning("Chưa thiết lập seatLayer trong Inspector!");
        }
    }



    private void OnFingerDown(Finger finger)
    {
        // Nếu game đã báo thắng -> Cấm sờ vào Vịt nữa! (Kiểm tra cái này đầu tiên để khỏi dính warning UI)
        if (hasWon) 
        {
            return;
        }

        // KIỂM TRA BẤM XUYÊN UI: Nếu ngón tay đang bấm trúng một cái nút UI thì BỎ QUA không xét vịt nữa!
        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            // Kiểm tra Touch Index. (Warning của Unity có thể lờ đi vì nó vẫn chạy đúng ở frame trước)
            if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(finger.index))
            {
                return;
            }
        }

        if (isTracking || isDragging) return;

        Vector2 worldPos = cam.ScreenToWorldPoint(finger.screenPosition);
        
        // Cực kỳ TỐI ƯU: Chỉ quét những vật thể thuộc duckLayer, phớt lờ ghế và sàn nhà!
        var allHits = Physics2D.OverlapPointAll(worldPos, duckLayer);
        bool hitThisDuck = false;
        
        foreach (var c in allHits)
        {
            if (c.gameObject == this.gameObject)
            {
                hitThisDuck = true;
                break;
            }
        }
        
        if (hitThisDuck)
        {
            isTracking = true;
            trackingFinger = finger;
            pointerDownPos = finger.screenPosition;
            
            // Hiện mũi tên trên đầu đứa bạn (để báo hiệu)
            if (targetFriend != null && targetFriend.duckView != null)
            {
                targetFriend.duckView.ShowTargetArrow(true);
            }
        }
        else
        {
            // Tắt bong bóng nếu click ra ngoài con vịt này
            if (duckView != null) duckView.ToggleHintBubble(false);
        }
    }

    private void OnFingerMove(Finger finger)
    {
        if (isTracking && trackingFinger == finger)
        {
            Vector2 mousePos = finger.screenPosition;

            // Nếu ngón tay lết đi đủ xa -> Kích hoạt Bốc Vịt (Giống hệt DuckInputManager cũ)
            if (!isDragging)
            {
                if (Vector2.Distance(pointerDownPos, mousePos) > dragThreshold)
                {
                    isDragging = true;
                    
                    // Tính độ lệch ngay tại thời điểm nhấc bổng
                    Vector3 worldPos = cam.ScreenToWorldPoint(mousePos);
                    worldPos.z = 0f;
                    mouseDragOffset = transform.position - worldPos;
                    
                    if (duckView != null) 
                    {
                        duckView.OnPickedUp();
                        duckView.ToggleHintBubble(false); // Kéo vịt thì giấu gợi ý đi
                    }
                    
                    // Khởi động Coroutine chạy mỗi frame để làm mượt
                    if (dragCoroutine != null) StopCoroutine(dragCoroutine);
                    dragCoroutine = StartCoroutine(DragRoutine());
                }
            }
            // Ghi chú: Không cập nhật targetPos ở đây nữa, mà để Coroutine tự đọc Mouse.current
            // để vượt qua giới hạn bị chặn viền màn hình của Touch.onFingerMove
        }
    }

    // Luồng này chạy mỗi frame (giống Update) nhưng chỉ kích hoạt khi đang kéo vịt
    private System.Collections.IEnumerator DragRoutine()
    {
        while (isDragging && trackingFinger != null)
        {
            // Liên tục cập nhật worldPos dựa trên ngón tay hiện tại (Camera có di chuyển thì vịt vẫn bám ngón tay)
            Vector2 currentScreenPos = trackingFinger.screenPosition;
            Vector3 worldPos = cam.ScreenToWorldPoint(currentScreenPos);
            worldPos.z = 0f;
            
            targetPos = worldPos + mouseDragOffset + dragOffset;

            // Mượt hóa chuyển động: dịch chuyển dần từ vị trí hiện tại đến targetPos
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 25f);
            
            // Quét ghế bên dưới con vịt và highlight nó lên
            UpdateHoveredSeat();
            
            yield return null;
        }
    }

    private void UpdateHoveredSeat()
    {
        // TỐI ƯU HIỆU NĂNG: Dùng NonAlloc (không cấp phát mảng mới) và seatLayer (chỉ quét đúng ghế)
        int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, seatDetectRadius, seatHits, seatLayer);
        

        SeatView_V2 bestSeat = null;
        float closestDist = float.MaxValue;

        // Chỉ duyệt đúng số lượng ghế quét được (hitCount) thay vì toàn bộ mảng
        for (int i = 0; i < hitCount; i++)
        {
            SeatView_V2 seat = seatHits[i].GetComponent<SeatView_V2>();
            if (seat != null)
            {
                float dist = Vector2.Distance(transform.position, seat.transform.position);
                
                // Chống nhấp nháy (Snap bias - ưu tiên ghế đang chọn)
                if (seat == currentHoveredSeat) dist -= 0.15f; 
                
              //  Debug.Log($" -> Trúng: {seat.gameObject.name} | Cách: {dist}");
                
                if (dist < closestDist)
                {
                    closestDist = dist;
                    bestSeat = seat;
                }
            }
        }

        // Đổi màu nếu lết sang ghế khác
        if (bestSeat != currentHoveredSeat)
        {
            if (currentHoveredSeat != null) currentHoveredSeat.SetHighlight(false);
            currentHoveredSeat = bestSeat;
            if (currentHoveredSeat != null) currentHoveredSeat.SetHighlight(true);
        }
    }

    private void OnFingerUp(Finger finger)
    {
        if ((isTracking || isDragging) && trackingFinger == finger)
        {
            // Tắt mũi tên báo hiệu tình bạn
            if (targetFriend != null && targetFriend.duckView != null)
            {
                targetFriend.duckView.ShowTargetArrow(false);
            }

            // [MẸO CHO EDITOR] Nếu chuột bị rê lọt ra ngoài viền màn hình nhưng BẠN VẪN ĐANG GIỮ CHUỘT TRÁI
            // -> Chặn lại, không cho phép rớt vịt!
            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                return; 
            }

            if (isDragging)
            {
                if (currentHoveredSeat != null)
                {
                    // Lưu lại ghế cũ trước khi ngồi sang ghế mới để xíu nữa báo cho hàng xóm cũ biết
                    SeatModel oldSeat = duckModel.currentSeat;

                    // 1. Tắt màu ghế
                    currentHoveredSeat.SetHighlight(false);
                    
                    // 2. Tính toán vị trí ngồi
                    Vector3 sitPos = currentHoveredSeat.transform.position + sitOffset;
                    sitPos.z = -1f; // BẮT BUỘC: Ép Z = -1 lồi lên trên màn hình để sau này nhấp chuột không bị ghế che mất (Giống V1)
                    
                    transform.position = sitPos;
                    
                    // 3. Cập nhật startPos để lần sau nếu lỡ tay rớt ngoài sàn thì bay về cái ghế này (chứ ko phải chỗ lúc mới đẻ ra)
                    startPos = transform.position;

                    // 4. Ra lệnh cho View chuyển sang hoạt ảnh Ngồi
                    if (duckView != null) 
                    {
                        duckView.SitOnSeat(sitPos.y);
                    }
                    
                    // 5. CẬP NHẬT MVC LOGIC: Báo cho Model biết là tao vừa ngồi vào cái ghế này
                    if (duckModel != null && currentHoveredSeat.seatModel != null)
                    {
                        duckModel.SitOn(currentHoveredSeat.seatModel);
                        
                        // 6. KIỂM TRA LUẬT (RULES): Truyền danh sách luật vào cho Model tự đánh giá
                        duckModel.EvaluateHappiness(requiredRules);
                        
                        // 7. CẬP NHẬT MẶT: Báo cho View đổi nét mặt dựa trên trạng thái vui buồn
                        if (duckView != null) 
                        {
                            duckView.UpdateFaceExpression(duckModel.isHappy, duckModel.failedHintMessage);
                        }
                        
                        // 7.5 CỰC KỲ TỐI ƯU (KHÔNG DÙNG VẬT LÝ): Báo cho hàng xóm CŨ và hàng xóm MỚI
                        if (oldSeat != null && oldSeat != duckModel.currentSeat)
                        {
                            NotifyNeighbors(oldSeat); // Hàng xóm cũ thấy mình đi rồi thì mừng quá vui lại
                        }
                        NotifyNeighbors(duckModel.currentSeat); // Hàng xóm mới thấy mình tới thì kiểm tra lại xem có ghét không
                        
                        Debug.Log($"<color=cyan>[MVC LOGIC]</color> Vịt '{duckModel.duckName}' ngồi ghế ID: {currentHoveredSeat.seatModel.seatID} -> Vui: {duckModel.isHappy}");
                        if (!duckModel.isHappy) Debug.Log($"<color=red>[THÔNG BÁO UI]</color> Sắp hiển thị bong bóng: {duckModel.failedHintMessage}");

                        // 8. KIỂM TRA THẮNG THUA & TRỪ LƯỢT: Báo cho Trọng Tài biết là "tui vừa ngồi xong 1 nước đi"
                        if (LevelManager_V2.Instance != null)
                        {
                            LevelManager_V2.Instance.OnDuckPlaced();
                        }
                    }
                    else 
                    {
                        Debug.LogWarning("Chưa tìm thấy DuckModel hoặc SeatModel! Hãy kiểm tra lại code khởi tạo.");
                    }
                    
                    currentHoveredSeat = null; // Xóa trạng thái của Tương tác (UI)
                }
                else
                {
                    // Nếu rớt ra ngoài sàn (không trúng ghế nào) -> Bay về chỗ cũ
                    if (duckView != null) 
                    {
                        duckView.OnDropped();
                        duckView.ReturnToStartPos(startPos);
                    }
                    else 
                    {
                        transform.position = startPos;
                    }
                }
            }
            else if (!isDragging && isTracking)
            {
                // Người chơi CLICK (chạm nhẹ) vào Vịt chứ không kéo
                if (duckView != null && DuckRuleManager_V2.Instance != null && requiredRules.Count > 0)
                {
                    // Lấy TẤT CẢ các câu thoại gợi ý của các luật
                    var hints = new System.Collections.Generic.List<string>();
                    foreach (var rule in requiredRules)
                    {
                        hints.Add(DuckRuleManager_V2.Instance.GetNormalHintText(rule));
                    }
                    
                    // Nếu đang bật thì tắt, đang tắt thì bật (Toggle)
                    bool isCurrentlyActive = duckView.IsHintBubbleActive();
                    duckView.ToggleHintBubble(!isCurrentlyActive, hints);
                }
            }
            
            isDragging = false;
            isTracking = false;
            trackingFinger = null;
        }
    }

    // Hàm này dùng để bắt con vịt tự kiểm tra lại xem mình còn VUI không
    // (Được gọi khi có một con vịt khác vừa bay vào ngồi cạnh nó)
    public void ReEvaluate()
    {
        if (duckModel != null && duckModel.currentSeat != null && requiredRules != null && requiredRules.Count > 0)
        {
            duckModel.EvaluateHappiness(requiredRules);
            if (duckView != null) 
            {
                duckView.UpdateFaceExpression(duckModel.isHappy, duckModel.failedHintMessage);
            }
        }
    }

    // Hàm gọi các vịt hàng xóm (dựa vào 1 cái ghế làm tâm điểm)
    private void NotifyNeighbors(SeatModel centerSeat)
    {
        if (DuckRuleManager_V2.Instance == null || centerSeat == null) return;
        
        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        foreach (Vector2 dir in dirs)
        {
            // Lấy đúng cái ghế GẦN NHẤT ở hướng đó (bỏ qua khoảng trống)
            SeatModel adjSeat = DuckRuleManager_V2.Instance.GetAdjacentSeat(centerSeat, dir);
            
            // Nếu ghế đó có người ngồi
            if (adjSeat != null && adjSeat.currentOccupant != null)
            {
                // Tìm con vịt (DuckInput_V2) tương ứng để bắt nó tính toán lại
                foreach (var duckInput in AllDucks)
                {
                    if (duckInput.duckModel == adjSeat.currentOccupant)
                    {
                        duckInput.ReEvaluate();
                        break;
                    }
                }
            }
        }
    }
}
