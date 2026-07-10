using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class LampController : MonoBehaviour
{
    [Header("--- THIẾT LẬP ĐÈN ---")]
    public bool isOn = true;
    public GameObject lightObject; // Cái Sprite/hiệu ứng ánh sáng (để ẩn/hiện)
    
    [Header("--- LIÊN KẾT GHẾ ---")]
    [Tooltip("Kéo những cái ghế (Row/Seat) nằm dưới ánh sáng của đèn này vào đây")]
    public List<SeatController> affectedSeats = new List<SeatController>();

    void Start()
    {
        // Khởi tạo trạng thái ban đầu cho ghế và đèn
        UpdateLightEffect();
        if (isOn)
        {
            foreach(var seat in affectedSeats)
            {
                if (seat != null) seat.AddLamp();
            }
        }
    }

    void Update()
    {
        // Kiểm tra người chơi chạm/click vào cái đèn
        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            Vector2 mousePos = Pointer.current.position.ReadValue();
            Vector2 worldPos = Camera.main.ScreenToWorldPoint(mousePos);
            
            // Dùng Physics2D quét xem có chạm trúng BoxCollider2D nào không
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
            foreach(var hit in hits)
            {
                // Nếu bấm trúng chính object này HOẶC bấm trúng các object con (như lamp_park_0 có chứa collider)
                if (hit != null && (hit.gameObject == this.gameObject || hit.transform.IsChildOf(this.transform)))
                {
                    ToggleLight();
                    break; // Bấm trúng rồi thì thoát vòng lặp luôn
                }
            }
        }
    }

    private void ToggleLight()
    {
        isOn = !isOn;
        UpdateLightEffect();

        // Ẩn bảng hướng dẫn Intro (nếu có) khi người chơi bấm vào bất kỳ cái đèn nào
        ParkManager parkManager = FindObjectOfType<ParkManager>();
        if (parkManager != null)
        {
            parkManager.HideLampIntro();
        }
        else
        {
            Debug.LogWarning("Không tìm thấy ParkManager trong Scene! Hãy kiểm tra xem GameManager đã được gắn script ParkManager chưa.");
        }

        // Cập nhật trạng thái sáng/tối cho các ghế bị ảnh hưởng
        foreach(var seat in affectedSeats)
        {
            if (seat != null)
            {
                if (isOn) seat.AddLamp();
                else seat.RemoveLamp();
            }
        }

        // --- BÁO CHO TẤT CẢ VỊT ĐÁNH GIÁ LẠI SỰ HÀI LÒNG ---
        // (Bởi vì đổi đèn có thể làm vịt đang vui thành buồn, hoặc ngược lại)
        DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>();
        foreach(var duck in allDucks)
        {
            duck.ReEvaluateFaceAndHint(); 
        }
        
        // --- KIỂM TRA ĐIỀU KIỆN THẮNG SAU KHI ĐỔI ĐÈN ---
        // Nếu ngẫu nhiên bật đèn xong thỏa mãn điều kiện con cuối cùng -> Thắng luôn!
        if (allDucks.Length > 0)
        {
            allDucks[0].CheckWinConditionAfterLampToggled();
        }
    }

    private void UpdateLightEffect()
    {
        if (lightObject != null)
        {
            lightObject.SetActive(isOn);
        }
    }

    public void ResetSortingOrder()
    {
        // Tự động tìm tất cả SpriteRenderer nằm trong cột đèn này
        SpriteRenderer[] srs = GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var sr in srs)
        {
            if (lightObject != null && sr.gameObject == lightObject)
            {
                sr.sortingOrder = 2; // Đèn sáng order = 2
            }
            else
            {
                sr.sortingOrder = 1; // Cột đèn order = 1
            }
        }
    }
}
