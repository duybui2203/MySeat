using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TaxiMapView_V2 : MonoBehaviour
{
    [Header("--- TAXI SETTINGS ---")]
    public Transform taxiContainer;
    public GameObject doorClose;
    public GameObject doorOpen;
    public float taxiSlideDistance = 15f; 
    public float taxiSlideDuration = 1f;  
    public Transform carBody; 

    [Header("--- CHỐNG RUNG (TỰ ĐỘNG TÌM GHẾ & VỊT) ---")]
    public Transform[] nonShakingParts;
    
    private Vector3 taxiOriginalPos;
    private Vector3 carBodyOriginalLocalPos;
    private Coroutine vibrationCoroutine;

    void Start()
    {
        // 1. Tự động gom các thành phần (Ghế, Vịt) không được phép rung (nếu chưa gán)
        if (nonShakingParts == null || nonShakingParts.Length == 0)
        {
            List<Transform> parts = new List<Transform>();
            if (carBody != null)
            {
                foreach(Transform child in carBody)
                {
                    string childName = child.name.ToLower();
                    if (childName.Contains("seat") || childName.Contains("duck"))
                    {
                        parts.Add(child);
                    }
                }
            }
            nonShakingParts = parts.ToArray();
        }

        // 2. Lưu lại vị trí gốc
        if (taxiContainer != null) taxiOriginalPos = taxiContainer.position;
        if (carBody != null) carBodyOriginalLocalPos = carBody.localPosition;
        
        // 3. Đưa xe ra ngoài màn hình (để chuẩn bị trượt vào)
        if (taxiContainer != null) taxiContainer.position = taxiOriginalPos + Vector3.left * taxiSlideDistance;
        
        // 4. Mặc định ĐÓNG CỬA lúc xe đang chạy vào
        if (doorClose != null) doorClose.SetActive(true);
        if (doorOpen != null) doorOpen.SetActive(false);

        // 5. Lắng nghe sự kiện Thắng Game từ LevelManager_V2
        if (LevelManager_V2.Instance != null)
        {
            LevelManager_V2.Instance.OnLevelWon += OnLevelWon;
        }

        // 6. Chạy Intro (Trượt xe vào và mở cửa)
        StartCoroutine(LevelIntroRoutine());
        
        // 7. Bật động cơ rung rung
        if (carBody != null) 
        {
            vibrationCoroutine = StartCoroutine(CarEngineVibration());
        }
    }

    private void OnDestroy()
    {
        // Hủy lắng nghe sự kiện để tránh lỗi RAM rò rỉ
        if (LevelManager_V2.Instance != null)
        {
            LevelManager_V2.Instance.OnLevelWon -= OnLevelWon;
        }
    }

    private void OnLevelWon()
    {
        // Tắt cửa mở, bật cửa đóng khi đã chốt sổ xong bầy vịt
        if (doorOpen != null) doorOpen.SetActive(false);
        if (doorClose != null) doorClose.SetActive(true);
    }

    private IEnumerator LevelIntroRoutine()
    {
        yield return new WaitForSeconds(0.1f); // Đợi 1 chút khi scene vừa bật lên

        // Bước 1: Trượt chiếc Taxi từ ngoài rìa vào giữa màn hình
        if (taxiContainer != null)
        {
            float time = 0;
            Vector3 startTaxiPos = taxiContainer.position;
            while (time < taxiSlideDuration)
            {
                time += Time.deltaTime;
                float tTaxi = Mathf.Clamp01(time / taxiSlideDuration);
                tTaxi = 1f - (1f - tTaxi) * (1f - tTaxi); // Smooth ease out
                taxiContainer.position = Vector3.Lerp(startTaxiPos, taxiOriginalPos, tTaxi);
                yield return null;
            }
            taxiContainer.position = taxiOriginalPos; 
        }

        yield return new WaitForSeconds(0.2f); // Đợi xe đậu hẳn

        // Bước 2: Bật hiệu ứng mở cửa xe (giống hệt V1)
        if (doorClose != null && doorOpen != null)
        {
            float flipDuration = 0.15f;
            float time = 0;
            Vector3 closeOriginalScale = doorClose.transform.localScale;
            
            // Xẹp cửa đang đóng lại
            while (time < flipDuration)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / flipDuration);
                doorClose.transform.localScale = new Vector3(closeOriginalScale.x * (1f - t), closeOriginalScale.y, closeOriginalScale.z);
                yield return null;
            }
            
            doorClose.SetActive(false);
            doorOpen.SetActive(true);
            
            // Bung cửa đang mở ra
            Vector3 openOriginalScale = doorOpen.transform.localScale;
            doorOpen.transform.localScale = new Vector3(0, openOriginalScale.y, openOriginalScale.z);
            
            time = 0;
            while (time < flipDuration)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / flipDuration);
                float easeT = 1f - (1f - t) * (1f - t); 
                doorOpen.transform.localScale = new Vector3(openOriginalScale.x * easeT, openOriginalScale.y, openOriginalScale.z);
                yield return null;
            }
            doorOpen.transform.localScale = openOriginalScale;
            doorClose.transform.localScale = closeOriginalScale; // Trả lại Scale gốc cho doorClose phòng khi dùng lại
        }
    }

    // Hiệu ứng xe nhún nảy lặp đi lặp lại
    private IEnumerator CarEngineVibration()
    {
        Vector3[] safeWorldPositions = new Vector3[nonShakingParts.Length];
        
        while (true)
        {
            // Cứ mỗi frame, chép lại tọa độ thật (thế giới) của các Ghế/Vịt để tí nữa giữ chúng nó nằm im
            for (int i = 0; i < nonShakingParts.Length; i++)
            {
                if (nonShakingParts[i] != null)
                    safeWorldPositions[i] = nonShakingParts[i].position;
            }

            // Cho thân xe (carBody) nảy lên xuống bằng sóng Sin
            float yOffset = Mathf.Sin(Time.time * 30f) * 0.03f; 
            carBody.localPosition = carBodyOriginalLocalPos + new Vector3(0, yOffset, 0);

            // Gắn lại tọa độ thật cho Ghế/Vịt để chúng không bị nảy theo thân xe
            for (int i = 0; i < nonShakingParts.Length; i++)
            {
                if (nonShakingParts[i] != null)
                    nonShakingParts[i].position = safeWorldPositions[i];
            }
            
            yield return null;
        }
    }
}
