using UnityEngine;

namespace Curlaway.UI
{
    public enum ScreenId
    {
        Home,
        Levels,
        Game,
        Settings,
        Styles,
        Shop,
    }

    // Exactly one screen is active at a time; the board world is active only behind the Game screen.
    public sealed class ScreenRouter : MonoBehaviour
    {
        [SerializeField] GameObject home;
        [SerializeField] GameObject levels;
        [SerializeField] GameObject game;
        [SerializeField] GameObject settings;
        [SerializeField] GameObject styles;
        [SerializeField] GameObject shop;
        [SerializeField] GameObject gameWorld;

        public ScreenId Current { get; private set; } = ScreenId.Home;

        public void Show(ScreenId id)
        {
            Current = id;
            home.SetActive(id == ScreenId.Home);
            levels.SetActive(id == ScreenId.Levels);
            game.SetActive(id == ScreenId.Game);
            settings.SetActive(id == ScreenId.Settings);
            styles.SetActive(id == ScreenId.Styles);
            shop.SetActive(id == ScreenId.Shop);
            gameWorld.SetActive(id == ScreenId.Game);
        }
    }
}
