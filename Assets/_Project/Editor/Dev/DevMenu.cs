using Curlaway.App;
using UnityEditor;

namespace Curlaway.Editor.Dev
{
    // Development switches for playing in the editor; none of them reach a build.
    public static class DevMenu
    {
        // Heavy Test Level: every level you open shows Levels/Dev/heavy.json instead (clears still count for the opened level).
        const string UnlockAllStylesItem = "Curlaway/Dev/Unlock All Styles";

        [MenuItem(UnlockAllStylesItem)]
        static void ToggleUnlockAllStyles()
        {
            EditorPrefs.SetBool(DevPrefs.UnlockAllStyles, !EditorPrefs.GetBool(DevPrefs.UnlockAllStyles, false));
        }

        [MenuItem(UnlockAllStylesItem, true)]
        static bool ToggleUnlockAllStylesValidate()
        {
            Menu.SetChecked(UnlockAllStylesItem, EditorPrefs.GetBool(DevPrefs.UnlockAllStyles, false));
            return true;
        }

        const string HeavyLevelItem = "Curlaway/Dev/Heavy Test Level";

        [MenuItem(HeavyLevelItem)]
        static void ToggleHeavyLevel()
        {
            EditorPrefs.SetBool(DevPrefs.HeavyLevel, !EditorPrefs.GetBool(DevPrefs.HeavyLevel, false));
        }

        [MenuItem(HeavyLevelItem, true)]
        static bool ToggleHeavyLevelValidate()
        {
            Menu.SetChecked(HeavyLevelItem, EditorPrefs.GetBool(DevPrefs.HeavyLevel, false));
            return true;
        }
    }
}
