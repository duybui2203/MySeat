using System.Collections;
using UnityEngine;

public partial class DuckDragController : MonoBehaviour
{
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

        // Bổ sung: Ép Bong bóng sai lên lớp trên (Dùng cho Canvas)
        Canvas canvas = infoBubbleWrong.GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100; // Đẩy hẳn lên 100 để đè vịt
        }
        else
        {
            // Dự phòng nếu không phải Canvas thì dùng SortingGroup
            UnityEngine.Rendering.SortingGroup sg = infoBubbleWrong.GetComponent<UnityEngine.Rendering.SortingGroup>();
            if (sg == null) sg = infoBubbleWrong.AddComponent<UnityEngine.Rendering.SortingGroup>();
            sg.sortingOrder = 100;
        }
        
        // SỬA LỖI Z-AXIS: Kéo Bong bóng nhô hẳn ra phía trước Camera để dứt điểm vụ bị đè
        Vector3 localPos = infoBubbleWrong.transform.localPosition;
        localPos.z = -5f; // Trục Z càng âm thì càng gần mặt người chơi
        infoBubbleWrong.transform.localPosition = localPos;
        infoBubbleWrong.SetActive(true);
        txt.gameObject.SetActive(true);
        
        // Hiển thị sẵn toàn bộ text ẩn để cố định khung Bubble không bị co dãn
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

    [Header("--- HÌNH MŨI TÊN ---")]
    public Sprite arrowWhite;
    public Sprite arrowRed;

    public void ShowPointer(bool isEnemy = false)
    {
        if (pointDuck != null)
        {
            pointDuck.SetActive(true);
            
            // Đổi hình ảnh mũi tên dựa vào việc chỉ bạn hay chỉ thù
            Transform arrowObj = pointDuck.transform.Find("arrow");
            if (arrowObj != null)
            {
                // Kiểm tra xem mũi tên đang dùng Image (UI) hay SpriteRenderer (2D)
                UnityEngine.UI.Image img = arrowObj.GetComponent<UnityEngine.UI.Image>();
                if (img != null)
                {
                    if (isEnemy && arrowRed != null) img.sprite = arrowRed;
                    else if (!isEnemy && arrowWhite != null) img.sprite = arrowWhite;
                }
                else
                {
                    SpriteRenderer sr = arrowObj.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        if (isEnemy && arrowRed != null) sr.sprite = arrowRed;
                        else if (!isEnemy && arrowWhite != null) sr.sprite = arrowWhite;
                    }
                }
            }

            if (bounceCoroutine != null) StopCoroutine(bounceCoroutine);
            bounceCoroutine = StartCoroutine(BouncingPointer());
        }
    }

    public void HidePointer()
    {
        if (pointDuck != null)
        {
            pointDuck.SetActive(false);
            if (bounceCoroutine != null) StopCoroutine(bounceCoroutine);
        }
    }

    private Coroutine bounceCoroutine;
    private IEnumerator BouncingPointer()
    {
        Vector3 startPos = pointDuck.transform.localPosition;
        float speed = 8f; // Tốc độ nhún
        float distance = 0.2f; // Quãng đường nhún

        // BÍ QUYẾT TẠI ĐÂY:
        // Thay vì dùng trục Y thẳng đứng, chúng ta sẽ lấy hướng đâm thẳng từ mũi tên vào con Vịt!
        // startPos.normalized chính là đường chéo nối từ vị trí bạn đặt mũi tên đến tâm con vịt.
        Vector3 bounceDirection = startPos.normalized;

        while (true)
        {
            float wave = Mathf.Sin(Time.time * speed) * distance;
            
            // Mũi tên sẽ trượt theo đúng đường chéo nối vào con vịt
            pointDuck.transform.localPosition = startPos + (bounceDirection * wave);
            yield return null;
        }
    }

    public void ToggleInfoBubble()
    {
        if (infoBubble != null)
        {
            bool isActive = infoBubble.activeSelf;
            infoBubble.SetActive(!isActive);

            if (!isActive) // Vừa được bật lên
            {
                // Bổ sung: Ép Bong bóng gợi ý lên lớp trên (Dùng cho Canvas)
                Canvas canvas = infoBubble.GetComponent<Canvas>();
                if (canvas != null)
                {
                    canvas.overrideSorting = true;
                    canvas.sortingOrder = 100;
                }
                else
                {
                    UnityEngine.Rendering.SortingGroup sg = infoBubble.GetComponent<UnityEngine.Rendering.SortingGroup>();
                    if (sg == null) sg = infoBubble.AddComponent<UnityEngine.Rendering.SortingGroup>();
                    sg.sortingOrder = 100;
                }
                
                // SỬA LỖI Z-AXIS: Kéo Bong bóng nhô hẳn ra phía trước Camera
                Vector3 localPos = infoBubble.transform.localPosition;
                localPos.z = -5f; // Kéo ra đằng trước
                infoBubble.transform.localPosition = localPos;

                // KIỂM TRA TRÀN MÀN HÌNH: Tính toán chính xác mép phải của bong bóng
                if (Camera.main != null)
                {
                    Transform bgImage = infoBubble.transform.Find("Bubble_Container/Background_Image");
                    RectTransform containerRect = infoBubble.transform.Find("Bubble_Container")?.GetComponent<RectTransform>();

                    if (bgImage != null && containerRect != null)
                    {
                        float flipOffset = 100f; // Khoảng cách muốn dịch thêm sang trái khi lật
                        float currentPosX = Mathf.Abs(containerRect.anchoredPosition.x); 
                        
                        // FIX LỖI CỘNG DỒN: Nếu trước đó bong bóng đã lật, currentPosX đang bị cộng thêm flipOffset
                        // Ta phải trừ nó ra để trả về tọa độ gốc ban đầu
                        if (bgImage.localScale.x < 0)
                        {
                            currentPosX -= flipOffset;
                        }
                        
                        // 1. Tạm thời set về bên phải (trạng thái gốc) để đo đạc
                        bgImage.localScale = new Vector3(1, 1, 1);
                        containerRect.anchoredPosition = new Vector2(currentPosX, containerRect.anchoredPosition.y);
                        
                        // Bắt buộc Canvas tính toán lại kích thước khung ngay lập tức
                        UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);

                        // 2. Lấy tọa độ 4 góc của Bubble_Container trong không gian
                        Vector3[] corners = new Vector3[4];
                        containerRect.GetWorldCorners(corners);
                        
                        // corners[2] là góc trên bên phải. Quy đổi góc này ra tọa độ màn hình
                        Vector3 topRightScreen = Camera.main.WorldToScreenPoint(corners[2]);

                        // 3. Nếu mép phải của bong bóng bị tràn ra khỏi màn hình (chừa 10 pixel an toàn)
                        if (topRightScreen.x > Screen.width - 10f)
                        {
                            // Lật ngược hình nền (cái đuôi bong bóng)
                            bgImage.localScale = new Vector3(-1, 1, 1);
                            // Đẩy cụm bong bóng sang trái và cộng thêm phần dịch chuyển (flipOffset)
                            containerRect.anchoredPosition = new Vector2(-currentPosX - flipOffset, containerRect.anchoredPosition.y);
                        }
                    }
                }

                // Tắt tất cả bong bóng và mũi tên của các con Vịt khác trước
                DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
                foreach (var duck in allDucks)
                {
                    if (duck != this && duck.infoBubble != null)
                    {
                        duck.infoBubble.SetActive(false);
                    }
                    duck.HidePointer(); // Tắt toàn bộ mũi tên trên sân
                }

                // Sau đó mới BẬT mũi tên của con bạn/kẻ thù lên
                if (targetFriend != null)
                {
                    targetFriend.ShowPointer(false);
                }
                if (targetFriend2 != null)
                {
                    targetFriend2.ShowPointer(false);
                }
                if (targetEnemy != null)
                {
                    targetEnemy.ShowPointer(true);
                }
            }
            else // Vừa bị tắt đi
            {
                if (targetFriend != null) targetFriend.HidePointer();
                if (targetFriend2 != null) targetFriend2.HidePointer();
                if (targetEnemy != null) targetEnemy.HidePointer();
            }

            // Luôn cập nhật icon check/cancel khi infoBubble đang bật
            if (!isActive)
            {
                UpdateHintCheckmarks();
            }

            // Báo cáo lại cho Quản lý (để tắt Text intro và bật Bàn tay kéo)
            if (introManager != null)
            {
                introManager.OnDuckTapped(this, !isActive);
            }
        }
    }

    public void UpdateHintCheckmarks()
    {
        if (infoBubble == null) return;
        
        Transform container = infoBubble.transform.Find("Bubble_Container");
        if (container == null) return;

        // BẮT BỆNH ĐÚNG CHỖ NÀY: Dùng duckRules thay vì requirementTypes cũ!
        int maxHints = (duckRules != null) ? duckRules.Count : 0;
        int profileIndex = 0;

        foreach (Transform child in container)
        {
            if (child.name.StartsWith("hint", System.StringComparison.OrdinalIgnoreCase))
            {
                if (profileIndex < maxHints)
                {
                    Transform checkbox = null;
                    foreach(Transform t in child) { if(t.name.ToLower().Contains("check")) { checkbox = t; break; } }
                    if (checkbox != null)
                    {
                        Transform icCheck = checkbox.Find("ic_check");
                        Transform icCancel = checkbox.Find("ic_cancel");

                        // Nếu vịt chưa có ghế -> Ẩn cả 2
                        if (currentSeat == null)
                        {
                            if (icCheck != null) icCheck.gameObject.SetActive(false);
                            if (icCancel != null) icCancel.gameObject.SetActive(false);
                        }
                        else
                        {
                            bool passed = CheckRequirement(profileIndex);
                            
                            // Thỏa mãn -> hiện check, tắt cancel. Không thỏa -> hiện cancel, tắt check
                            if (icCheck != null) icCheck.gameObject.SetActive(passed);
                            if (icCancel != null) icCancel.gameObject.SetActive(!passed);
                        }
                    }
                }
                profileIndex++;
            }
        }
    }

    public void UpdateFaceExpression()
    {
        Debug.Log($"[{gameObject.name}] 🎭 Đang tính toán lại Mặt và Điểm (UpdateFaceExpression)");
        if (skeletonAnimation == null) return;

        // Nếu ĐANG BỊ KÉO -> Xóa bỏ Track 1 (mặt) để Animation "Body_drag" được hiển thị nguyên vẹn (bao gồm cả mắt hốt hoảng)!
        if (isDragging)
        {
            skeletonAnimation.state.SetEmptyAnimation(1, 0f);
            SetSpineSkin(baseSkinName);
            if (skeletonAnimation != null) skeletonAnimation.skeleton.SetAttachment("shadow", null); // Kéo lên thì giấu bóng
            return;
        }

        // Nếu chưa có ghế (đang đứng ở vỉa hè chờ) -> Tắt Track 1 để mặt bình thường
        if (currentSeat == null)
        {
            skeletonAnimation.state.SetEmptyAnimation(1, 0f);
            SetSpineSkin(baseSkinName);
            if (skeletonAnimation != null) skeletonAnimation.skeleton.SetAttachment("shadow", "shadow"); // Vỉa hè thì bật bóng
            return;
        }

        // Nếu ĐÃ NGỒI VÀO GHẾ -> Kiểm tra điều kiện vui buồn
        bool isHappy = IsHappy();
        isCurrentlyHappy = isHappy;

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

        // TẮT BÓNG BẮT BUỘC: Vì SetSpineSkin ở trên sẽ gọi SetSlotsToSetupPose() làm cái bóng tự hiện lại!
        if (skeletonAnimation != null)
        {
            skeletonAnimation.skeleton.SetAttachment("shadow", null);
        }

        // Cập nhật checkmark live trên UI (Nếu bong bóng đang mở)
        if (infoBubble != null && infoBubble.activeSelf)
        {
            UpdateHintCheckmarks();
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

    public void UpdateAffectedArea(SeatController oldSeat, SeatController newSeat, bool showHint = false)
    {
        Debug.Log($"[{gameObject.name}] 📡 Đang phát sóng cập nhật (Ripple Effect). Có tính Show Hint: {showHint}");

        // 1. Cập nhật bản thân
        UpdateFaceExpression();
        if (showHint) CheckAndShowMyWrongHint();

        // 2. Cập nhật các con vịt có liên kết (Target)
        if (targetFriend != null) { targetFriend.UpdateFaceExpression(); if (showHint) targetFriend.CheckAndShowMyWrongHint(); }
        if (targetFriend2 != null) { targetFriend2.UpdateFaceExpression(); if (showHint) targetFriend2.CheckAndShowMyWrongHint(); }
        if (targetEnemy != null) { targetEnemy.UpdateFaceExpression(); if (showHint) targetEnemy.CheckAndShowMyWrongHint(); }

        // 3. Cập nhật hàng xóm ở ghế CŨ
        if (oldSeat != null)
        {
            var oldNeighbors = oldSeat.GetAdjacentSeats();
            foreach(var seat in oldNeighbors)
            {
                if (seat.currentOccupant != null) 
                {
                    seat.currentOccupant.UpdateFaceExpression();
                    if (showHint) seat.currentOccupant.CheckAndShowMyWrongHint();
                }
            }
        }

        // 4. Cập nhật hàng xóm ở ghế MỚI
        if (newSeat != null)
        {
            var newNeighbors = newSeat.GetAdjacentSeats();
            foreach(var seat in newNeighbors)
            {
                if (seat.currentOccupant != null) 
                {
                    seat.currentOccupant.UpdateFaceExpression();
                    if (showHint) seat.currentOccupant.CheckAndShowMyWrongHint();
                }
            }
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
