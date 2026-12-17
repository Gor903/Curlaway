using Curlaway.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // A caption that always shows the current language's string for its key.
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;

        Text text;

        void OnEnable()
        {
            Strings.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Strings.LanguageChanged -= Refresh;
        }

        void Refresh()
        {
            if (text == null) text = GetComponent<Text>();
            text.text = Strings.Get(key);
        }
    }
}
