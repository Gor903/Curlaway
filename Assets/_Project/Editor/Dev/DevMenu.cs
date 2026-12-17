using Curlaway.App;
using UnityEditor;

namespace Curlaway.Editor.Dev
{
    // Development switches for playing in the editor; none of them reach a build.
    public static class DevMenu
    {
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
    }
}
