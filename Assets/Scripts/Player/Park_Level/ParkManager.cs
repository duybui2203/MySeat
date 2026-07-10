using UnityEngine;
using System.Collections;

public class ParkManager : BaseLevelManager
{
    [HideInInspector] public GameObject introTurnOnLamp;
    [HideInInspector] public Transform introArrow;

    protected override void Start()
    {
        base.Start();
        if (PlaySceneUI.Instance != null)
        {
            introTurnOnLamp = PlaySceneUI.Instance.introTurnOnLamp;
            introArrow = PlaySceneUI.Instance.introArrow;
        }
    }

    private Coroutine arrowBounceCoroutine;
    private bool hasTappedLamp = false;
    private Vector3 originalArrowPos;

    protected override IEnumerator LevelIntroRoutine()
    {
        // Ẩn bảng intro đèn trước đề phòng đang bật sẵn trong Scene
        if (introTurnOnLamp != null) introTurnOnLamp.SetActive(false);

        // Chạy logic intro gốc (Vịt pop lên kích thước thật, vv)
        yield return StartCoroutine(base.LevelIntroRoutine());

        // Nếu người chơi chưa lanh tay bấm đèn trước khi intro xong
        if (!hasTappedLamp && introTurnOnLamp != null)
        {
            introTurnOnLamp.SetActive(true);
            
            if (introArrow != null)
            {
                originalArrowPos = introArrow.localPosition;
                arrowBounceCoroutine = StartCoroutine(BounceArrowRoutine());
            }
        }
    }

    private IEnumerator BounceArrowRoutine()
    {
        while (true)
        {
            // Hiệu ứng nảy lên xuống, dùng Mathf.Sin
            float wave = Mathf.Sin(Time.time * 6f) * 15f; 
            introArrow.localPosition = originalArrowPos + new Vector3(0, wave, 0);
            yield return null;
        }
    }

    public void HideLampIntro()
    {
        hasTappedLamp = true; // Đánh dấu là đã bấm rồi
        if (introTurnOnLamp != null)
        {
            introTurnOnLamp.SetActive(false);
            if (arrowBounceCoroutine != null)
            {
                StopCoroutine(arrowBounceCoroutine);
                arrowBounceCoroutine = null;
            }
        }

        // Đưa tất cả các đèn về lại order 1 và 2 (do trước đó cố tình set > 100 để đè lên UI)
        LampController[] allLamps = FindObjectsOfType<LampController>();
        foreach (var lamp in allLamps)
        {
            lamp.ResetSortingOrder();
        }
    }
}
