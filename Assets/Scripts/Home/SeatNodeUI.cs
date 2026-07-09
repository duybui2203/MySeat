using UnityEngine;
using UnityEngine.UI;
using TMPro; // Bỏ dòng này nếu bạn xài Text UI cũ của Unity thay vì TextMeshPro

public class SeatNodeUI : MonoBehaviour
{
    [Header("--- Kéo thả UI vào đây ---")]
    public Image seatImage;     // Kéo Image của cái ghế vào đây
    public GameObject lineUpObj; // Kéo Game Object chứa cái đường nối (LineUp) vào đây
    public TextMeshProUGUI levelText; 

    [Header("--- Kéo thả Ảnh Vàng/Xám vào đây ---")]
    public Sprite seatUnlocked; // Hình ghế vàng
    public Sprite seatLocked;   // Hình ghế xám
    public Sprite seatHard;     // Hình ghế đỏ (ic_seat_red) cho màn khó
    [Header("--- Màu sắc Đường nối (Line) ---")]
    public Color activeLineColor = new Color(58f/255f, 58f/255f, 58f/255f); // #3A3A3A
    public Color inactiveLineColor = new Color(217f/255f, 217f/255f, 217f/255f); // #D9D9D9

    /// <summary>
    /// Hàm này để MapController gọi và nhét Data vào ghế
    /// </summary>
    public void SetupNode(int levelNumber, bool isCurrentLevel, bool isTopLevel = false)
    {
        // 1. Cập nhật Số Level
        if (levelText != null)
        {
            levelText.text = levelNumber.ToString("00");
        }

        // 2. Ẩn đường dây nối nếu đây là Level cao nhất (Trần nhà)
        if (lineUpObj != null)
        {
            lineUpObj.SetActive(!isTopLevel);
        }

        // 3. Cập nhật Ghế và Đường Nối
        if (isCurrentLevel)
        {
            if (seatImage != null) 
            {
                if (levelNumber == 6 && seatHard != null) seatImage.sprite = seatHard;
                else seatImage.sprite = seatUnlocked;
            }
            
            if (lineUpObj != null) 
            {
                Image lineImg = lineUpObj.GetComponent<Image>();
                if (lineImg != null) lineImg.color = activeLineColor;
            }
        }
        else
        {
            if (seatImage != null) 
            {
                // Nếu muốn màn chưa mở khóa cũng hiện màu đỏ cho ngầu thì dùng dòng này:
                if (levelNumber == 6 && seatHard != null) seatImage.sprite = seatHard;
                else seatImage.sprite = seatLocked;
            }
            
            if (lineUpObj != null) 
            {
                Image lineImg = lineUpObj.GetComponent<Image>();
                if (lineImg != null) lineImg.color = inactiveLineColor;
            }
        }
    }
}
