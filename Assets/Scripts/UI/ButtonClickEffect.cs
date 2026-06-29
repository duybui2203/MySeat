using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;
using UnityEngine.UI;

// Script này giúp TẤT CẢ các nút bấm trong game có hiệu ứng lún xuống/nảy lên (Juicy Effect)
// Chỉ cần kéo thả script này vào bất kỳ UI Button nào là xong!
public class ButtonClickEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Cài đặt Hiệu ứng")]
    [Tooltip("Tỷ lệ thu nhỏ khi bấm nút (Ví dụ: 0.9 = thu nhỏ 10%)")]
    public float pressedScale = 0.9f;
    [Tooltip("Tốc độ nảy của nút")]
    public float animationSpeed = 20f;

    private Vector3 originalScale;
    private Coroutine scaleCoroutine;
    private Button myButton;

    void Start()
    {
        // Lưu lại kích thước gốc của nút
        originalScale = transform.localScale;
        
        // Nếu object có sẵn component Button của Unity, ta có thể link thêm âm thanh vào đây sau
        myButton = GetComponent<Button>();
        if (myButton != null)
        {
            // Bỏ hiệu ứng đổi màu/mờ mặc định phèn phèn của Unity
            myButton.transition = Selectable.Transition.None;
        }
    }

    // Khi ngón tay vừa chạm/bấm vào nút
    public void OnPointerDown(PointerEventData eventData)
    {
        // Nếu nút đang bị khóa (interactable = false) thì không cho nảy
        if (myButton != null && !myButton.interactable) return;

        AnimateScale(originalScale * pressedScale);
        
        // --- CHỖ NÀY ĐỂ SAU NÀY BẠN THÊM ÂM THANH CLICK ---
        // SoundManager.Instance.PlaySFX("ButtonClick");
    }

    // Khi ngón tay thả ra khỏi nút
    public void OnPointerUp(PointerEventData eventData)
    {
        AnimateScale(originalScale);
    }

    // Khi ngón tay bấm vào nhưng lại trượt ra khỏi vùng của nút rồi mới thả
    public void OnPointerExit(PointerEventData eventData)
    {
        AnimateScale(originalScale);
    }

    private void AnimateScale(Vector3 targetScale)
    {
        if (scaleCoroutine != null)
        {
            StopCoroutine(scaleCoroutine);
        }
        scaleCoroutine = StartCoroutine(ScaleRoutine(targetScale));
    }

    private IEnumerator ScaleRoutine(Vector3 target)
    {
        while (Vector3.Distance(transform.localScale, target) > 0.01f)
        {
            transform.localScale = Vector3.Lerp(transform.localScale, target, Time.deltaTime * animationSpeed);
            yield return null;
        }
        transform.localScale = target;
    }
}
