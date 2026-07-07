using UnityEngine;
using System.Collections;
using System;

public class UICoinAnimator : MonoBehaviour
{
    public float minDuration = 0.6f;
    public float maxDuration = 1.0f;
    public float spreadRadius = 100f; // Độ tỏa ra lúc mới nổ
    
    public void BurstCoin(Vector3 startPos)
    {
        StartCoroutine(BurstRoutine(startPos));
    }

    public void FlyToTarget(RectTransform targetIcon, Action onComplete)
    {
        StartCoroutine(FlyRoutine(targetIcon, onComplete));
    }

    private IEnumerator BurstRoutine(Vector3 startPos)
    {
        RectTransform rt = GetComponent<RectTransform>();
        
        // BƯỚC 1: Nổ tung tóe lên trên cái ghế
        // QUAN TRỌNG: Phải nhân với lossyScale để quy đổi 100 pixel ra đúng hệ World Space của Camera
        float scaleFactor = rt.lossyScale.x;
        float actualSpread = spreadRadius * scaleFactor;

        // Vị trí rơi cuối cùng (Rải rác xung quanh tâm ghế)
        Vector3 randomOffset = new Vector3(UnityEngine.Random.Range(-actualSpread, actualSpread), UnityEngine.Random.Range(-actualSpread * 0.5f, actualSpread * 0.5f), 0f);
        Vector3 burstPos = startPos + randomOffset;
        
        float burstTime = 0.4f; // Cho bay lâu hơn 1 tí để thấy rõ đường cong
        float time = 0;
        
        rt.position = startPos;
        rt.localScale = Vector3.zero;

        // Độ cao nảy lên của đài phun nước (Khoảng 200 pixel)
        float jumpHeight = 200f * scaleFactor;

        while (time < burstTime)
        {
            time += Time.deltaTime;
            float t = time / burstTime;
            
            // Bay ngang và rơi xuống theo đường thẳng
            Vector3 basePos = Vector3.Lerp(startPos, burstPos, t);
            
            // CỘNG THÊM HÌNH PARABOL LÊN TRỤC Y: Bay lên cao rồi rớt xuống
            basePos.y += Mathf.Sin(t * Mathf.PI) * jumpHeight;
            
            rt.position = basePos;
            
            // Phóng to từ 0 lên 1
            rt.localScale = Vector3.Lerp(Vector3.zero, Vector3.one, t);
            yield return null;
        }
        
        rt.position = burstPos;
        rt.localScale = Vector3.one;
    }

    private IEnumerator FlyRoutine(RectTransform targetIcon, Action onComplete)
    {
        RectTransform rt = GetComponent<RectTransform>();
        
        // BƯỚC 2: Bay hút vào TopBar bằng Bezier Curve
        float flyDuration = UnityEngine.Random.Range(minDuration, maxDuration);
        float time = 0;
        
        Vector3 flyStart = rt.position;
        // Điểm bẻ cong (Control point)
        float scaleFactor = rt.lossyScale.x;
        Vector3 controlPoint = flyStart + new Vector3(UnityEngine.Random.Range(-200f * scaleFactor, 200f * scaleFactor), 200f * scaleFactor, 0f);

        while (time < flyDuration)
        {
            time += Time.deltaTime;
            float t = time / flyDuration;
            // Càng về cuối bay càng nhanh (Ease In)
            float ease = t * t * t; 

            Vector3 targetPos = targetIcon.position;

            // Toán học Bezier bậc 2
            Vector3 m1 = Vector3.Lerp(flyStart, controlPoint, ease);
            Vector3 m2 = Vector3.Lerp(controlPoint, targetPos, ease);
            rt.position = Vector3.Lerp(m1, m2, ease);

            // Thu nhỏ dần khi gần tới đích
            rt.localScale = Vector3.Lerp(Vector3.one, Vector3.one * 0.5f, ease);

            yield return null;
        }

        // BƯỚC 3: Xong nhiệm vụ (Ẩn đi để cất vào kho Object Pool thay vì Destroy)
        onComplete?.Invoke();
        gameObject.SetActive(false);
    }
}
