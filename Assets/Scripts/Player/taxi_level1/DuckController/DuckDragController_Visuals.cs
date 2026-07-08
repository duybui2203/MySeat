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

    public void ShowPointer()
    {
        if (pointDuck != null)
        {
            pointDuck.SetActive(true);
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
        float speed = 6f; // Tốc độ nhún nhảy
        float height = 0.3f; // Độ cao nhún nhảy

        while (true)
        {
            float newY = startPos.y + Mathf.Sin(Time.time * speed) * height;
            pointDuck.transform.localPosition = new Vector3(startPos.x, newY, startPos.z);
            yield return null;
        }
    }

    private void ToggleInfoBubble()
    {
        if (infoBubble != null)
        {
            bool isActive = infoBubble.activeSelf;
            infoBubble.SetActive(!isActive);

            // Bật/Tắt mũi tên trỏ vào người bạn thân
            if (targetFriend != null)
            {
                if (!isActive) // Vừa được bật lên
                    targetFriend.ShowPointer();
                else
                    targetFriend.HidePointer();
            }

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
                    if (duck != this)
                    {
                        if (duck.infoBubble != null) duck.infoBubble.SetActive(false);
                        if (duck.targetFriend != null) duck.targetFriend.HidePointer();
                    }
                }
            }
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
