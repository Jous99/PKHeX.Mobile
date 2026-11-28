using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using PKHeX.Mobile.Models;

namespace PKHeX.Mobile.Controls
{
    /// <summary>
    /// Ficha de un Pokémon: sprite, tipos, datos, movimientos y estadísticas.
    /// </summary>
    public partial class PokemonCard : ContentView
    {
        public PokemonCard()
        {
            InitializeComponent();
            BindingContext = PokemonSummary.Empty;
        }

        public void Show(PokemonSummary summary)
        {
            BindingContext = summary ?? PokemonSummary.Empty;
            SetLegality(null);
            BuildMoves(summary);
        }

        /// <summary> null = sin analizar / vacío. </summary>
        public void SetLegality(bool? legal)
        {
            if (legal == null)
            {
                L_Legal.Text = string.Empty;
                return;
            }
            L_Legal.Text = legal.Value ? "Legal" : "Ilegal";
            L_Legal.TextColor = (Color)Application.Current.Resources[legal.Value ? "Good" : "Bad"];
        }

        private void BuildMoves(PokemonSummary summary)
        {
            G_Moves.Children.Clear();
            if (summary == null)
                return;
            var surface = (Color)Application.Current.Resources["Surface2"];
            for (int i = 0; i < summary.Moves.Count; i++)
            {
                var m = summary.Moves[i];
                var cell = new Border
                {
                    BackgroundColor = surface,
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 8 },
                    Padding = new Thickness(10, 8),
                    Content = new Grid
                    {
                        ColumnDefinitions = { new ColumnDefinition(4), new ColumnDefinition(GridLength.Star) },
                        ColumnSpacing = 10,
                        Children =
                        {
                            new BoxView { Color = m.Color, CornerRadius = 2, HeightRequest = 16, VerticalOptions = LayoutOptions.Center },
                        },
                    },
                };
                var label = new Label { Text = m.Name, FontSize = 13, LineBreakMode = LineBreakMode.TailTruncation, VerticalOptions = LayoutOptions.Center };
                ((Grid)cell.Content).Add(label, 1);
                G_Moves.Add(cell, i % 2, i / 2);
            }
        }
    }
}
