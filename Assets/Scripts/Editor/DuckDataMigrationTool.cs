using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public static class DuckDataMigrationTool
{
    [MenuItem("Tools/1-Click Migrate Duck Rules Data")]
    public static void RunMigration()
    {
        GenerateRuleDataAssets();
        MigrateAllDucks();
    }

    private static void GenerateRuleDataAssets()
    {
        string folder = "Assets/Data/Rules";
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Data", "Rules");

        // Hàng xóm
        CreateData(folder, "HatesBadSmell", DuckRequirementType.HatesBadSmell, "Tôi không thích mùi hôi", "Hôi quá!");
        CreateData(folder, "LikesPerfume", DuckRequirementType.LikesPerfume, "Tôi muốn ngồi gần ai có mùi nước hoa", "Ở đây không có mùi nước hoa");
        CreateData(folder, "NextToFriend", DuckRequirementType.NextToFriend, "Tôi muốn ngồi cạnh {friend}", "Tôi muốn ngồi cạnh {friend}!");
        CreateData(folder, "NextToTwoFriends", DuckRequirementType.NextToTwoFriends, "Tôi muốn ngồi cạnh 2 người bạn", "Cho tôi ngồi cạnh bạn đi!");
        CreateData(folder, "NotNextToEnemy", DuckRequirementType.NotNextToEnemy, "Tôi không muốn ở cùng {enemy}", "Tôi đã bảo không ngồi cạnh {enemy} mà!");
        CreateData(folder, "HatesLoudMusic", DuckRequirementType.HatesLoudMusic, "Tôi không chịu được nhạc lớn", "Ồn ào quá!");
        
        // Bản thân (Traits)
        CreateData(folder, "WearsPerfume", DuckRequirementType.WearsPerfume, "Tôi thích dùng nhiều nước hoa", "");
        CreateData(folder, "PlaysLoudMusic", DuckRequirementType.PlaysLoudMusic, "Tôi đang mở nhạc lớn", "");
        CreateData(folder, "SmellsBad", DuckRequirementType.SmellsBad, "Người tôi có mùi hôi", "");
        CreateData(folder, "AnySeat", DuckRequirementType.AnySeat, "Tôi ngồi đâu cũng được", "");
        CreateData(folder, "IsolatedSeat", DuckRequirementType.IsolatedSeat, "Tôi muốn ngồi 1 mình", "Cho tôi ngồi 1 mình đi!");

        // Ghế
        CreateData(folder, "WindowSeat", DuckRequirementType.WindowSeat, "Tôi muốn ngồi cạnh cửa sổ", "có phải cạnh cửa sổ đâu");
        CreateData(folder, "Row1Seat", DuckRequirementType.Row1Seat, "Tôi muốn ngồi hàng 1", "Đây không phải hàng số 1");
        CreateData(folder, "Row2Seat", DuckRequirementType.Row2Seat, "Tôi muốn ngồi hàng 2", "Đây không phải hàng số 2");
        CreateData(folder, "Row3Seat", DuckRequirementType.Row3Seat, "Tôi muốn ngồi hàng 3", "Đây không phải hàng số 3");
        CreateData(folder, "HatesDirtySeat", DuckRequirementType.HatesDirtySeat, "Tôi không thích ngồi ghế bẩn", "Ghế dơ quá, tôi không ngồi đâu!");
        CreateData(folder, "WantsBrightSeat", DuckRequirementType.WantsBrightSeat, "Tôi muốn ngồi chỗ sáng", "Tối quá, tôi muốn ngồi chỗ có đèn!");
        CreateData(folder, "WantsDarkSeat", DuckRequirementType.WantsDarkSeat, "Tôi muốn ngồi chỗ tối", "Chói mắt quá, tôi muốn ngồi chỗ tối!");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("✅ Đã tạo/cập nhật xong tất cả các file Data Rule!");
    }

    private static void CreateData(string path, string name, DuckRequirementType req, string normal, string wrong)
    {
        string fullPath = $"{path}/RuleData_{name}.asset";
        DuckRequirementData asset = AssetDatabase.LoadAssetAtPath<DuckRequirementData>(fullPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<DuckRequirementData>();
            AssetDatabase.CreateAsset(asset, fullPath);
        }
        asset.requirementType = req;
        asset.normalHintText = normal;
        asset.wrongHintText = wrong;
        EditorUtility.SetDirty(asset);
    }

    private static void MigrateAllDucks()
    {
        int count = 0;

        // 1. Migrate Prefabs
        string[] guids = AssetDatabase.FindAssets("t:GameObject");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject obj = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (obj != null)
            {
                DuckDragController[] ducks = obj.GetComponentsInChildren<DuckDragController>(true);
                foreach (var duck in ducks)
                {
                    if (MigrateDuck(duck))
                    {
                        EditorUtility.SetDirty(obj);
                        count++;
                    }
                }
            }
        }

        // 2. Migrate Scene Objects
        DuckDragController[] sceneDucks = Object.FindObjectsOfType<DuckDragController>(true);
        foreach (var duck in sceneDucks)
        {
            if (MigrateDuck(duck))
            {
                EditorUtility.SetDirty(duck.gameObject);
                count++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"✅ Đã Migrate thành công {count} con vịt (bao gồm cả Prefab và trên Scene hiện tại)!");
    }

    private static bool MigrateDuck(DuckDragController duck)
    {
        bool changed = false;

        // Nếu duck.requirementTypes có data cũ, chuyển đổi sang duckRules
        if (duck.requirementTypes != null && duck.requirementTypes.Count > 0)
        {
            List<DuckRequirementData> newRules = new List<DuckRequirementData>();

            for (int i = 0; i < duck.requirementTypes.Count; i++)
            {
                var req = duck.requirementTypes[i];
                string assetName = $"RuleData_{req}";
                DuckRequirementData ruleAsset = AssetDatabase.LoadAssetAtPath<DuckRequirementData>($"Assets/Data/Rules/{assetName}.asset");

                if (ruleAsset != null)
                {
                    newRules.Add(ruleAsset); // Add without checking Contains because a duck might have duplicates, though rare
                }
            }

            if (newRules.Count > 0)
            {
                duck.duckRules = newRules;
                duck.requirementTypes.Clear();
                changed = true;
            }
        }

        // Xóa sạch HintProfiles cũ để UI bắt buộc đọc từ duckRules
        if (duck.hintProfiles != null && duck.hintProfiles.Count > 0)
        {
            duck.hintProfiles.Clear();
            changed = true;
        }

        return changed;
    }
}
