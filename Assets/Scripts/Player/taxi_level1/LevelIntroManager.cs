using System.Collections;
using UnityEngine;

public class LevelIntroManager : BaseLevelManager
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

    protected override void Start()
    {
        // Setup Taxi
        if (nonShakingParts == null || nonShakingParts.Length == 0)
        {
            System.Collections.Generic.List<Transform> parts = new System.Collections.Generic.List<Transform>();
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

        if (taxiContainer != null) taxiOriginalPos = taxiContainer.position;
        if (carBody != null) carBodyOriginalLocalPos = carBody.localPosition;
        
        if (taxiContainer != null) taxiContainer.position = taxiOriginalPos + Vector3.left * taxiSlideDistance;
        
        if (doorClose != null) doorClose.SetActive(true);
        if (doorOpen != null) doorOpen.SetActive(false);

        // Gọi Start của BaseLevelManager (nó sẽ hiện UI, gọi LevelIntroRoutine...)
        base.Start();
        
        if (carBody != null) StartCoroutine(CarEngineVibration());
    }

    protected override IEnumerator LevelIntroRoutine()
    {
        yield return new WaitForSeconds(0.1f);

        if (taxiContainer != null)
        {
            float time = 0;
            Vector3 startTaxiPos = taxiContainer.position;
            while (time < taxiSlideDuration)
            {
                time += Time.deltaTime;
                float tTaxi = Mathf.Clamp01(time / taxiSlideDuration);
                tTaxi = 1f - (1f - tTaxi) * (1f - tTaxi); 
                taxiContainer.position = Vector3.Lerp(startTaxiPos, taxiOriginalPos, tTaxi);
                yield return null;
            }
            taxiContainer.position = taxiOriginalPos; 
        }

        yield return new WaitForSeconds(0.2f);

        if (doorClose != null && doorOpen != null)
        {
            float flipDuration = 0.15f;
            float time = 0;
            Vector3 closeOriginalScale = doorClose.transform.localScale;
            while (time < flipDuration)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / flipDuration);
                doorClose.transform.localScale = new Vector3(closeOriginalScale.x * (1f - t), closeOriginalScale.y, closeOriginalScale.z);
                yield return null;
            }
            
            doorClose.SetActive(false);
            doorOpen.SetActive(true);
            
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
            doorClose.transform.localScale = closeOriginalScale; 
        }

        yield return new WaitForSeconds(0.1f);

        // Gọi hiệu ứng màn hình Hard và Vịt nảy lên (Dùng chung từ BaseLevelManager)
        yield return StartCoroutine(PlayHardPanelAndDuckPopUp());

        // Gọi hàm dùng chung ở Base để thả TopBar và hiện chữ
        yield return StartCoroutine(ShowSharedUIIntro());
    }
    
    protected override IEnumerator PlaySpecificWinSequence()
    {
        if (doorOpen != null) doorOpen.SetActive(false);
        if (doorClose != null) doorClose.SetActive(true);
        yield return null;
    }

    IEnumerator CarEngineVibration()
    {
        Vector3[] safeWorldPositions = new Vector3[nonShakingParts.Length];
        while (true)
        {
            for (int i = 0; i < nonShakingParts.Length; i++)
            {
                if (nonShakingParts[i] != null)
                    safeWorldPositions[i] = nonShakingParts[i].position;
            }

            float yOffset = Mathf.Sin(Time.time * 30f) * 0.03f; 
            carBody.localPosition = carBodyOriginalLocalPos + new Vector3(0, yOffset, 0);

            for (int i = 0; i < nonShakingParts.Length; i++)
            {
                if (nonShakingParts[i] != null)
                    nonShakingParts[i].position = safeWorldPositions[i];
            }
            yield return null;
        }
    }
}
