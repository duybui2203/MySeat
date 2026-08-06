using UnityEngine;
using Spine.Unity; // Thư viện bắt buộc để điều khiển Spine
using System.Collections;

public class DuckView_V2 : MonoBehaviour
{
    [Header("Spine Components")]
    public SkeletonAnimation skeletonAnimation;
    public GameObject ic_hand_drag; 
    
    [Header("UI Components")]
    public GameObject infoBubbleWrong; // Bong bóng báo lỗi khi xếp sai
    public TMPro.TextMeshProUGUI wrongHintText; // Chữ bên trong bong bóng lỗi
    
    public GameObject infoBubbleHint; // Bong bóng gợi ý luật chơi
    public GameObject hintPrefab; // (KÉO THẢ) Vật mẫu "hint" chứa checkbox và title
    public Transform hintContainer; // (KÉO THẢ) "Bubble_Container" chứa các hint
    public GameObject targetArrow; // (KÉO THẢ) Mũi tên chỉ xuống để báo hiệu tình bạn
    
    private MeshRenderer meshRenderer;
    private int originalSortingOrder;
    private string initialAnimationName;
    private Coroutine returnCoroutine;
    private Coroutine typingCoroutine; // Coroutine cho hiệu ứng gõ chữ

    void Start()
    {
        // Tự động tìm và lưu lại các thông số gốc của file Spine
        if (skeletonAnimation != null)
        {
            meshRenderer = skeletonAnimation.GetComponent<MeshRenderer>();
            if (meshRenderer != null) originalSortingOrder = meshRenderer.sortingOrder;
            initialAnimationName = skeletonAnimation.AnimationName;
        }

        if (ic_hand_drag != null) ic_hand_drag.SetActive(false);
        if (targetArrow != null) targetArrow.SetActive(false); // Mặc định ẩn mũi tên
    }

    // ==========================================
    // NHỮNG HÀM NÀY ĐỂ CHO CONTROLLER RA LỆNH
    // ==========================================

    public void ShowTargetArrow(bool show)
    {
        if (targetArrow != null) targetArrow.SetActive(show);
    }

    public void OnPickedUp()
    {
        // Dừng việc bay lượn nếu đang bay lở dở
        if (returnCoroutine != null) StopCoroutine(returnCoroutine);
        
        // Hiện bàn tay chỉ đạo
        if (ic_hand_drag != null) ic_hand_drag.SetActive(true);

        if (skeletonAnimation != null)
        {
            // 1. Đổi Animation Spine sang trạng thái "Bị nắm đầu"
            skeletonAnimation.AnimationState.SetAnimation(0, "Body/Body_drag", true);
            
            // 2. Ẩn cái bóng mờ dưới chân
            skeletonAnimation.skeleton.SetAttachment("shadow", null);
            
            // 3. Đẩy vịt lên lớp trên cùng (100) để đè lên mọi thứ khác
            if (meshRenderer != null) meshRenderer.sortingOrder = 100;
        }
    }

    public void OnDropped()
    {
        // Tắt bàn tay
        if (ic_hand_drag != null) ic_hand_drag.SetActive(false);

        if (skeletonAnimation != null)
        {
            // Dọn dẹp sạch sẽ Animation cũ (Giống hệt cách làm của code cũ)
            skeletonAnimation.skeleton.SetToSetupPose();
            skeletonAnimation.AnimationState.ClearTracks();

            // 1. Trả về trạng thái thở bình thường ban đầu (nếu lúc Start() không bắt được thì ép cứng)
            string idleAnim = !string.IsNullOrEmpty(initialAnimationName) ? initialAnimationName : "Body/Body_stand_idle";
            skeletonAnimation.AnimationState.SetAnimation(0, idleAnim, true);
            
            // 2. Hiện lại bóng dưới chân (Lưu ý: Tên attachment bóng tuỳ file Spine)
            skeletonAnimation.skeleton.SetAttachment("shadow", "shadow");
            
            // 3. Trả lại lớp (Layer) ban đầu
            if (meshRenderer != null) meshRenderer.sortingOrder = originalSortingOrder;
        }
    }

    public void SitOnSeat(float yPosition)
    {
        // Tắt bàn tay
        if (ic_hand_drag != null) ic_hand_drag.SetActive(false);

        if (skeletonAnimation != null)
        {
            skeletonAnimation.skeleton.SetToSetupPose();
            skeletonAnimation.AnimationState.ClearTracks();

            // Chạy hiệu ứng ngồi xuống (Đã kiểm tra lại code cũ của bạn: tên chính xác là "Body/Body_sitdown_true")
            skeletonAnimation.AnimationState.SetAnimation(0, "Body/Body_sitdown_true", false);
            
            // 2. Ẩn bóng mờ dưới chân vì đang ngồi trên ghế
            skeletonAnimation.skeleton.SetAttachment("shadow", null);
            
            // 3. Logic V1: Đứa ngồi hàng ghế DƯỚI (Y thấp) sẽ đè lên đứa hàng ghế TRÊN (Y cao)
            if (meshRenderer != null) 
            {
                int newSortingOrder = originalSortingOrder + 50 - Mathf.RoundToInt(yPosition * 10f);
                meshRenderer.sortingOrder = newSortingOrder;
                
                // Cập nhật luôn lớp của các Bong bóng thoại để không bị đè
                UpdateBubbleSortingOrder(infoBubbleWrong, newSortingOrder + 5);
                UpdateBubbleSortingOrder(infoBubbleHint, newSortingOrder + 5);
            }
        }
    }

    private void UpdateBubbleSortingOrder(GameObject bubble, int order)
    {
        if (bubble != null)
        {
            Canvas canvas = bubble.GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.overrideSorting = true;
                canvas.sortingOrder = order;
            }
            else
            {
                // Nếu người dùng xài SpriteRenderer thay vì Canvas cho nền bong bóng
                var srs = bubble.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (var sr in srs) sr.sortingOrder = order;
                
                // TextMeshProUGUI nếu không nằm trong Canvas có Sorting thì sẽ dùng MeshRenderer
                var meshes = bubble.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var m in meshes) m.sortingOrder = order + 1; // Chữ phải nổi lên trên nền
            }
        }
    }

    // Biểu diễn nét mặt dựa trên trạng thái vui/buồn từ Model
    public void UpdateFaceExpression(bool isHappy, string hintMessage)
    {
        if (skeletonAnimation != null)
        {
            // Bật Track 1 (Chỉ chứa khuôn mặt đè lên Body)
            string faceAnim = isHappy ? "Face/Face_happy" : "Face/Face_sad";
            skeletonAnimation.AnimationState.SetAnimation(1, faceAnim, true);
        }

        // Bật/tắt bong bóng thoại BÁO LỖI
        if (infoBubbleWrong != null)
        {
            if (!isHappy && !string.IsNullOrEmpty(hintMessage))
            {
                infoBubbleWrong.SetActive(true);
                if (wrongHintText != null)
                {
                    if (typingCoroutine != null) StopCoroutine(typingCoroutine);
                    typingCoroutine = StartCoroutine(TypeText(wrongHintText, hintMessage));
                }
            }
            else
            {
                infoBubbleWrong.SetActive(false);
            }
        }
    }

    // Hiệu ứng gõ chữ (Typewriter)
    private System.Collections.IEnumerator TypeText(TMPro.TextMeshProUGUI textUI, string message)
    {
        textUI.text = "";
        foreach (char c in message.ToCharArray())
        {
            textUI.text += c;
            yield return new WaitForSeconds(0.015f); // Tốc độ gõ rất nhanh
        }
        
        // Đợi 1 giây sau khi gõ xong
        yield return new WaitForSeconds(1f);
        
        // Tự động tắt bong bóng
        if (infoBubbleWrong != null)
        {
            infoBubbleWrong.SetActive(false);
        }
    }

    public bool IsHintBubbleActive()
    {
        return infoBubbleHint != null && infoBubbleHint.activeSelf;
    }

    // Hàm để Controller yêu cầu bật/tắt Bong bóng GỢI Ý (khi click vào Vịt)
    public void ToggleHintBubble(bool show, System.Collections.Generic.List<string> messages = null)
    {
        if (infoBubbleHint != null)
        {
            infoBubbleHint.SetActive(show);
            if (show && messages != null && hintPrefab != null && hintContainer != null)
            {
                // Xóa các dòng hint cũ (đã nhân bản từ lần trước)
                foreach (Transform child in hintContainer)
                {
                    // Chú ý: Chỉ xóa những cái được nhân bản (có chữ Clone), không xóa bản gốc và Header
                    if (child.gameObject != hintPrefab && child.name.Contains("(Clone)"))
                    {
                        Destroy(child.gameObject);
                    }
                }
                
                // Ẩn vật mẫu gốc
                hintPrefab.SetActive(false);

                // Nhân bản dòng hint cho từng yêu cầu
                foreach (string msg in messages)
                {
                    GameObject newHint = Instantiate(hintPrefab, hintContainer);
                    newHint.SetActive(true);
                    
                    // Tìm Object tên là "title" bên trong dòng hint vừa tạo
                    Transform titleObj = newHint.transform.Find("title");
                    if (titleObj != null)
                    {
                        var textComponent = titleObj.GetComponent<TMPro.TextMeshProUGUI>();
                        if (textComponent != null) textComponent.text = msg;
                    }
                }
            }
        }
    }

    // Lệnh yêu cầu View diễn hoạt cảnh "Bay về chỗ cũ"
    public void ReturnToStartPos(Vector3 startPos)
    {
        if (returnCoroutine != null) StopCoroutine(returnCoroutine);
        returnCoroutine = StartCoroutine(GlideToPos(startPos));
    }

    private IEnumerator GlideToPos(Vector3 targetPos)
    {
        Vector3 currentPos = transform.position;
        float t = 0;
        float duration = 0.2f; // Bay về cực nhanh trong 0.2 giây
        
        while (t < duration)
        {
            t += Time.deltaTime;
            // Dùng SmoothStep để lúc đáp xuống vỉa hè trông êm ái hơn
            float ease = Mathf.SmoothStep(0f, 1f, t / duration);
            transform.position = Vector3.Lerp(currentPos, targetPos, ease);
            yield return null;
        }
        transform.position = targetPos;
    }
}
