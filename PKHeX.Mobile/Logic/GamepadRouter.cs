using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Controls;

namespace PKHeX.Mobile.Logic
{
    public enum GamepadButton
    {
        None,
        L1,
        R1,
        L2,
        R2,
        Start,
        Select,
        X,
        Y,
    }

    /// <summary>
    /// Página que reacciona a botones del mando sin función nativa en Android.
    /// A = confirmar, B = atrás y la cruceta/stick mueven el foco de forma nativa.
    /// </summary>
    public interface IGamepadAware
    {
        bool OnGamepadButton(GamepadButton button);

        /// <summary> Leyenda que se muestra en la pantalla inferior. </summary>
        string GamepadHelp { get; }
    }

    public static class GamepadRouter
    {
        private static readonly HashSet<GamepadButton> Handled = new();

        public static Page CurrentPage
        {
            get
            {
                var root = Application.Current?.Windows.FirstOrDefault()?.Page;
                if (root == null)
                    return null;

                var modal = root.Navigation.ModalStack.LastOrDefault();
                var page = modal ?? root;
                while (true)
                {
                    switch (page)
                    {
                        case NavigationPage np when np.CurrentPage != null:
                            page = np.CurrentPage;
                            continue;
                        case Shell sh when sh.CurrentPage != null:
                            page = sh.CurrentPage;
                            continue;
                    }
                    return page;
                }
            }
        }

        public static bool Dispatch(GamepadButton button)
        {
            var handled = CurrentPage is IGamepadAware g && g.OnGamepadButton(button);
            if (handled)
                Handled.Add(button);
            else
                Handled.Remove(button);
            return handled;
        }

        /// <summary> Para tragar el KeyUp del mismo botón si su KeyDown se gestionó. </summary>
        public static bool IsHandled(GamepadButton button) => Handled.Remove(button);
    }
}
