using UnityEngine;
using System.Collections;

public class TutorialView_V2 : MonoBehaviour
{
    [Header("Các thành phần UI (Nằm trong Duck_Player)")]
    public GameObject ic_hand_pick;
    public GameObject ic_hand_drag;
    
    [Header("Hiệu ứng gõ (Pick)")]
    public Vector3 pressDirection = new Vector3(-1f, -1f, 0f); 
    public float pressDepth = 0.3f;

    [Header("Điểm thả tới")]
    public Transform targetSeat;
    public float dragSpeed = 2f;
    [Header("Độ cong vòng sang phải")]
    public float curveAmount = 0.5f; // Tên biến mới để ép Unity xóa số 1.5 cũ trong Inspector
    
    private Coroutine pickCoroutine;
    private Vector3 originalHandDragLocalPos;

    void Start()
    {
        // Nếu không được gán targetSeat (nghĩa là ở Level 2 trở đi không có tutorial) -> Tắt luôn rảnh nợ!
        if (targetSeat == null)
        {
            if (ic_hand_drag != null) 
            {
                originalHandDragLocalPos = ic_hand_drag.transform.localPosition;
                ic_hand_drag.SetActive(false);
            }
            return;
        }

        if (ic_hand_pick != null) 
        {
            ic_hand_pick.SetActive(true);
            pickCoroutine = StartCoroutine(AnimatePickTimer());
        }
        if (ic_hand_drag != null) 
        {
            originalHandDragLocalPos = ic_hand_drag.transform.localPosition;
            ic_hand_drag.SetActive(false);
        }
    }

    private IEnumerator AnimatePickTimer()
    {
        Vector3 startPos = ic_hand_pick.transform.localPosition;
        while (true)
        {
            float offset = Mathf.Abs(Mathf.Sin(Time.time * 8f)) * pressDepth; 
            ic_hand_pick.transform.localPosition = startPos + (pressDirection.normalized * offset);
            yield return null; 
        }
    }

    public void SwitchToDragAnimation()
    {
        if (targetSeat == null) return; // Không có targetSeat thì không làm gì cả

        if (pickCoroutine != null) StopCoroutine(pickCoroutine);
        if (ic_hand_pick != null) ic_hand_pick.SetActive(false);
        
        if (ic_hand_drag != null)
        {
            ic_hand_drag.SetActive(true);
            StartCoroutine(AnimateDragTimer());
        }
    }

    private IEnumerator AnimateDragTimer()
    {
        // 1. Giữ nguyên vị trí chính xác bạn đã căn chỉnh trên Scene (Không lấy tâm vịt nữa)
        Vector3 startPos = ic_hand_drag.transform.position; 
        Vector3 endPos = targetSeat.position;
        Vector3 originalScale = ic_hand_drag.transform.localScale;

        // Tính toán điểm neo (Control Point) để uốn cong bằng Bezier
        Vector3 direction = endPos - startPos;
        
        // Hướng vuông góc đẩy sang BÊN PHẢI (y, -x)
        Vector3 perpendicularRight = new Vector3(direction.y, -direction.x, 0f).normalized; 
        
        // Điểm bẻ cong (Nằm ở giữa đoạn đường, nhô sang phải một khoảng bằng curveAmount)
        Vector3 controlPoint = startPos + (direction * 0.5f) + (perpendicularRight * curveAmount);

        while (true)
        {
            ic_hand_drag.transform.position = startPos;
            ic_hand_drag.transform.localScale = originalScale;
            yield return new WaitForSeconds(0.3f); 

            float actionTime = 0.15f;
            float t = 0;
            while (t < actionTime)
            {
                t += Time.deltaTime;
                ic_hand_drag.transform.localScale = Vector3.Lerp(originalScale, originalScale * 0.8f, t / actionTime);
                yield return null;
            }
            yield return new WaitForSeconds(0.2f); 

            // 3. Kéo thả sang cái ghế VỚI ĐƯỜNG CONG BEZIER
            float dragDuration = 1.2f / dragSpeed; 
            t = 0;
            while (t < dragDuration)
            {
                t += Time.deltaTime;
                float ease = Mathf.SmoothStep(0f, 1f, t / dragDuration);
                
                // Thuật toán Bezier bậc 2 (Mượt mà và thật hơn rất nhiều so với dùng hình Sin)
                Vector3 m1 = Vector3.Lerp(startPos, controlPoint, ease);
                Vector3 m2 = Vector3.Lerp(controlPoint, endPos, ease);
                ic_hand_drag.transform.position = Vector3.Lerp(m1, m2, ease);
                
                yield return null;
            }

            // 4. Phóng to Scale về như cũ để tạo cảm giác "Thả tay ra" (Tốn 0.15s)
            t = 0;
            while (t < actionTime)
            {
                t += Time.deltaTime;
                ic_hand_drag.transform.localScale = Vector3.Lerp(originalScale * 0.8f, originalScale, t / actionTime);
                yield return null;
            }

            // 5. Chờ 1 nhịp rồi lặp lại
            yield return new WaitForSeconds(0.2f);
            ic_hand_drag.SetActive(false); // Chớp tắt tạo cảm giác reset
            yield return new WaitForSeconds(0.5f);
            ic_hand_drag.SetActive(true);
        }
    }

    public void EndTutorialAndDestroy()
    {
        if (ic_hand_pick != null) Destroy(ic_hand_pick);
        
        // Trả lại ic_hand_drag cho DuckView_V2 xài, phục hồi đúng tọa độ bạn đã căn chỉnh bằng tay
        if (ic_hand_drag != null) 
        {
            ic_hand_drag.SetActive(false);
            ic_hand_drag.transform.localPosition = originalHandDragLocalPos;
            ic_hand_drag.transform.localScale = Vector3.one;
        }
        
        Destroy(this); 
    }
}
