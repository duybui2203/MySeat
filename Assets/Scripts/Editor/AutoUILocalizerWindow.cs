using UnityEngine;
using UnityEditor;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEditor.Localization;
using UnityEditor.Events;
using TMPro;
using System.Text.RegularExpressions;
using UnityEngine.Events;
using System.Reflection;
using UnityEngine.Networking;
using System.Collections.Generic;

public class AutoUILocalizerWindow : EditorWindow
{
    private bool isTranslating = false;
    private Queue<string> translationQueue = new Queue<string>();
    private StringTable viTable;
    private StringTable enTable;
    private UnityWebRequest currentRequest;
    private string currentKey;
    private int totalTranslations = 0;

    [MenuItem("MySeat/Auto UI Localizer & Translator")]
    public static void ShowWindow()
    {
        GetWindow<AutoUILocalizerWindow>("Auto Localizer");
    }

    private void OnGUI()
    {
        GUILayout.Label("Công cụ Đa Ngôn Ngữ Tự Động", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        if (GUILayout.Button("1. Quét & Gắn Localization cho toàn bộ UI (An toàn)", GUILayout.Height(40)))
        {
            ScanAndMigrateUI();
        }

        EditorGUILayout.Space();

        if (GUILayout.Button("2. Tự động dịch Tiếng Việt -> Tiếng Anh (Google Translate)", GUILayout.Height(40)))
        {
            if (!isTranslating)
            {
                StartAutoTranslation();
            }
        }

        if (isTranslating)
        {
            EditorGUILayout.Space();
            int remaining = translationQueue.Count;
            int done = totalTranslations - remaining;
            float progress = totalTranslations > 0 ? (float)done / totalTranslations : 0;
            EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), progress, $"Đang dịch... ({done}/{totalTranslations})");
        }
    }

    private void ScanAndMigrateUI()
    {
        var collection = LocalizationEditorSettings.GetStringTableCollection("Duck_Strings");
        if (collection == null) return;

        StringTable viTableLocal = null;
        foreach (var table in collection.StringTables)
        {
            if (table.LocaleIdentifier.Code.StartsWith("vi")) viTableLocal = table as StringTable;
        }
        if (viTableLocal == null) return;

        int count = 0;
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        
        for (int i = 0; i < guids.Length; i++)
        {
            EditorUtility.DisplayProgressBar("Đang quét Prefabs", $"Xử lý {i}/{guids.Length}...", (float)i / guids.Length);
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            try
            {
                using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
                {
                    var root = scope.prefabContentsRoot;
                    if (ProcessGameObject(root, collection, viTableLocal)) count++;
                }
            }
            catch (System.Exception)
            {
                // Bỏ qua các prefab lỗi hoặc read-only
            }
        }

        var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var rootObjects = activeScene.GetRootGameObjects();
        bool sceneModified = false;
        foreach (var root in rootObjects)
        {
            if (ProcessGameObject(root, collection, viTableLocal)) sceneModified = true;
        }

        if (sceneModified)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(activeScene);
            count++;
        }

        EditorUtility.SetDirty(collection.SharedData);
        EditorUtility.SetDirty(viTableLocal);
        AssetDatabase.SaveAssets();
        
        EditorUtility.ClearProgressBar();
        Debug.Log($"<color=cyan><b>Hoàn tất quét UI! Cập nhật {count} Prefab/Scene.</b></color>");
    }

    private bool ProcessGameObject(GameObject go, StringTableCollection collection, StringTable viTableLocal)
    {
        bool isModified = false;
        TMP_Text[] texts = go.GetComponentsInChildren<TMP_Text>(true);

        foreach (var txt in texts)
        {
            string content = txt.text.Trim();
            // Bỏ qua nếu chỉ là số hoặc ký tự đặc biệt, bắt buộc phải có chữ cái
            if (string.IsNullOrEmpty(content) || !Regex.IsMatch(content, @"[a-zA-ZáàảãạăắằẳẵặâấầẩẫậéèẻẽẹêếềểễệíìỉĩịóòỏõọôốồổỗộơớờởỡợúùủũụưứừửữựýỳỷỹỵđĐ]"))
            {
                continue;
            }

            if (txt.GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>() != null) continue;

            string safeStr = Regex.Replace(content, @"[^a-zA-Z0-9]", "_");
            if (safeStr.Length > 20) safeStr = safeStr.Substring(0, 20);
            string key = "ui_" + safeStr.ToLower();

            while (collection.SharedData.Contains(key) && viTableLocal.GetEntry(key)?.LocalizedValue != content)
            {
                key += "_" + Random.Range(10, 99);
            }

            if (!collection.SharedData.Contains(key))
            {
                collection.SharedData.AddKey(key);
                viTableLocal.AddEntry(key, content);
            }

            var localizeEvent = txt.gameObject.AddComponent<UnityEngine.Localization.Components.LocalizeStringEvent>();
            localizeEvent.StringReference = new LocalizedString { TableReference = "Duck_Strings", TableEntryReference = key };

            MethodInfo methodInfo = typeof(TMP_Text).GetProperty("text").GetSetMethod();
            UnityAction<string> action = (UnityAction<string>)System.Delegate.CreateDelegate(typeof(UnityAction<string>), txt, methodInfo);
            UnityEventTools.AddPersistentListener(localizeEvent.OnUpdateString, action);

            EditorUtility.SetDirty(txt.gameObject);
            isModified = true;
        }

        return isModified;
    }

    private void StartAutoTranslation()
    {
        var collection = LocalizationEditorSettings.GetStringTableCollection("Duck_Strings");
        if (collection == null) return;

        viTable = null;
        enTable = null;
        foreach (var table in collection.StringTables)
        {
            if (table.LocaleIdentifier.Code.StartsWith("vi")) viTable = table as StringTable;
            if (table.LocaleIdentifier.Code.StartsWith("en")) enTable = table as StringTable;
        }

        if (viTable == null || enTable == null) return;

        translationQueue.Clear();
        foreach (var entry in viTable.Values)
        {
            // Nếu tiếng Anh chưa có hoặc rỗng
            var enEntry = enTable.GetEntry(entry.KeyId);
            if (enEntry == null || string.IsNullOrEmpty(enEntry.LocalizedValue))
            {
                translationQueue.Enqueue(collection.SharedData.GetEntry(entry.KeyId).Key);
            }
        }

        totalTranslations = translationQueue.Count;
        if (totalTranslations > 0)
        {
            isTranslating = true;
            EditorApplication.update += TranslationUpdate;
        }
        else
        {
            Debug.Log("Không có từ nào cần dịch!");
        }
    }

    private void TranslationUpdate()
    {
        if (currentRequest == null)
        {
            if (translationQueue.Count == 0)
            {
                // Hoàn tất
                isTranslating = false;
                EditorApplication.update -= TranslationUpdate;
                EditorUtility.SetDirty(enTable);
                AssetDatabase.SaveAssets();
                Debug.Log($"<color=green><b>Dịch hoàn tất {totalTranslations} cụm từ sang Tiếng Anh!</b></color>");
                return;
            }

            currentKey = translationQueue.Dequeue();
            string textToTranslate = viTable.GetEntry(currentKey).LocalizedValue;
            
            string url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl=vi&tl=en&dt=t&q={UnityWebRequest.EscapeURL(textToTranslate)}";
            currentRequest = UnityWebRequest.Get(url);
            currentRequest.SendWebRequest();
        }
        else
        {
            if (currentRequest.isDone)
            {
                if (currentRequest.result == UnityWebRequest.Result.Success)
                {
                    string json = currentRequest.downloadHandler.text;
                    // Lấy ra phần dịch từ JSON (dạng [[[ "Hello", "Xin chào" ]]])
                    var match = Regex.Match(json, @"\[\[\[""(.*?)""");
                    if (match.Success)
                    {
                        string translated = match.Groups[1].Value.Replace("\\\"", "\"").Replace("\\n", "\n");
                        enTable.AddEntry(currentKey, translated);
                    }
                }
                currentRequest.Dispose();
                currentRequest = null;
            }
        }
    }
}
