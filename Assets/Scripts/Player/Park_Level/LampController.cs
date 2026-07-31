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

    // Update() đã được gỡ bỏ để tối ưu hóa. Việc lắng nghe thao tác chạm sẽ do ParkManager đảm nhận.

    public void ToggleLight()
    {
        Debug.Log($"<color=cyan>[LampController]</color> Đèn <b>'{gameObject.name}'</b> vừa được click! Trạng thái chuyển từ {isOn} sang {!isOn}");
        
        isOn = !isOn;
        UpdateLightEffect();

        // Ẩn bảng hướng dẫn Intro (nếu có) khi người chơi bấm vào bất kỳ cái đèn nào
        ParkManager parkManager = FindObjectOfType<ParkManager>();
        if (parkManager != null)
        {
            parkManager.HideLampIntro();
        }

        // Cập nhật trạng thái sáng/tối cho các ghế bị ảnh hưởng
        Debug.Log($"<color=cyan>[LampController]</color> Đèn <b>'{gameObject.name}'</b> bắt đầu cập nhật {affectedSeats.Count} ghế bị ảnh hưởng...");
        foreach(var seat in affectedSeats)
        {
            if (seat != null)
            {
                Debug.Log($"  -> Đang {(isOn ? "bật" : "tắt")} sáng cho ghế: <b>'{seat.gameObject.name}'</b> (Ghế này đang nằm trong cụm cha: <b>'{seat.transform.parent.name}'</b>)");
                if (isOn) seat.AddLamp();
                else seat.RemoveLamp();
            }
        }

        // --- BÁO CHO CÁC VỊT BỊ ẢNH HƯỞNG ĐÁNH GIÁ LẠI ---
        bool anyDuckAffected = false;
        foreach (var seat in affectedSeats)
        {
            if (seat != null && seat.currentOccupant != null)
            {
                seat.currentOccupant.ReEvaluateFaceAndHint();
                anyDuckAffected = true;
            }
        }
        
        // --- KIỂM TRA ĐIỀU KIỆN THẮNG SAU KHI ĐỔI ĐÈN ---
        // Chỉ gọi kiểm tra nếu có ít nhất 1 con vịt bị ảnh hưởng (tránh gọi dư thừa)
        if (anyDuckAffected)
        {
            DuckDragController[] allDucks = FindObjectsOfType<DuckDragController>(); // Hoặc dùng DuckDragController.AllDucks nếu bạn có cache tĩnh
            if (allDucks.Length > 0)
            {
                allDucks[0].CheckWinConditionAfterLampToggled();
            }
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
