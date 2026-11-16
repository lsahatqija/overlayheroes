using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OverlayHeroes.Editor
{
    [InitializeOnLoad]
    static class Phase7UiAssets
    {
        const string Path = "Assets/Resources/UI Toolkit/OverlayPanelSettings.asset";

        static Phase7UiAssets()
        {
            if (AssetDatabase.LoadAssetAtPath<PanelSettings>(Path) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<PanelSettings>(), Path);
            AssetDatabase.SaveAssets();
        }
    }
}
