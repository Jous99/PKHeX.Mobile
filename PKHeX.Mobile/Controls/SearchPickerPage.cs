using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using PKHeX.Core;
using PKHeX.Mobile.Logic;

namespace PKHeX.Mobile.Controls
{
    /// <summary>
    /// Lista modal con buscador. Usa ListView nativo de Android, que se recorre con la cruceta
    /// y se elige con A. Y = escribir en el buscador, X = borrar búsqueda, B = cancelar.
    /// </summary>
    public sealed class SearchPickerPage : ContentPage, IGamepadAware
    {
        private static readonly CompareInfo Compare = CultureInfo.InvariantCulture.CompareInfo;

        private readonly IReadOnlyList<ComboItem> _all;
        private readonly TaskCompletionSource<ComboItem> _tcs = new();
        private readonly ListView _list;
        private readonly Entry _search;
        private readonly ComboItem _initial;

        public Task<ComboItem> Result => _tcs.Task;

        public string GamepadHelp => "A: elegir · B: cancelar · Y: buscar · X: borrar búsqueda";

        public SearchPickerPage(string title, IReadOnlyList<ComboItem> items, int selectedValue)
        {
            Title = title;
            _all = items ?? Array.Empty<ComboItem>();
            _initial = _all.FirstOrDefault(z => z.Value == selectedValue);
            BackgroundColor = (Color)Application.Current.Resources["Bg"];
            NavigationPage.SetHasNavigationBar(this, false);

            _search = new Entry
            {
                Placeholder = $"Buscar {title?.ToLowerInvariant()}…",
                ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
                IsVisible = _all.Count > 12,
                ReturnType = ReturnType.Search,
                BackgroundColor = Colors.Transparent,
                VerticalOptions = LayoutOptions.Center,
            };
            var searchBox = new Border
            {
                BackgroundColor = (Color)Application.Current.Resources["Surface2"],
                Stroke = (Color)Application.Current.Resources["Hairline"],
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                Padding = new Thickness(10, 0),
                HeightRequest = 44,
                IsVisible = _search.IsVisible,
                Content = _search,
            };
            _search.TextChanged += (_, e) => Filter(e.NewTextValue);
            _search.Completed += (_, _) => _list.Focus();

            _list = new ListView(ListViewCachingStrategy.RecycleElement)
            {
                ItemsSource = _all,
                SelectionMode = ListViewSelectionMode.None, // sin el naranja de selección por defecto
                BackgroundColor = Colors.Transparent,
                SeparatorColor = (Color)Application.Current.Resources["Hairline"],
                RowHeight = 48,
                ItemTemplate = new DataTemplate(() =>
                {
                    var label = new Label
                    {
                        TextColor = (Color)Application.Current.Resources["TextPrimary"],
                        FontSize = 15,
                        VerticalOptions = LayoutOptions.Center,
                        Margin = new Thickness(16, 0),
                    };
                    label.SetBinding(Label.TextProperty, nameof(ComboItem.Text));
                    // Opción actual: color de acento y negrita.
                    var current = new DataTrigger(typeof(Label)) { Binding = new Binding(nameof(ComboItem.Value)), Value = selectedValue };
                    current.Setters.Add(new Setter { Property = Label.TextColorProperty, Value = Application.Current.Resources["Accent"] });
                    current.Setters.Add(new Setter { Property = Label.FontFamilyProperty, Value = "sans-serif-medium" });
                    label.Triggers.Add(current);
                    return new ViewCell { View = label };
                }),
            };
            _list.ItemTapped += (_, e) => Finish(e.Item as ComboItem);

            var header = new Label
            {
                Text = title,
                Style = (Style)Application.Current.Resources["H2"],
                VerticalTextAlignment = TextAlignment.Center,
            };
            var cancel = new Button { Text = "Cancelar", Style = (Style)Application.Current.Resources["Ghost"], HorizontalOptions = LayoutOptions.End };
            cancel.Clicked += (_, _) => Finish(null);

            var top = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                ColumnSpacing = 12,
            };
            top.Add(header, 0);
            top.Add(cancel, 1);

            Content = new Grid
            {
                Padding = new Thickness(24, 14, 24, 12),
                RowSpacing = 12,
                RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
                Children = { top },
            };
            ((Grid)Content).Add(searchBox, 0, 1);
            ((Grid)Content).Add(_list, 0, 2);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            CompanionScreen.SetHelp(GamepadHelp);
            if (_initial != null)
            {
                _list.ScrollTo(_initial, ScrollToPosition.Center, false);
            }
            _list.Focus();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _tcs.TrySetResult(null);
        }

        protected override bool OnBackButtonPressed()
        {
            Finish(null);
            return true;
        }

        public bool OnGamepadButton(GamepadButton button)
        {
            switch (button)
            {
                case GamepadButton.Y when _search.IsVisible:
                    _search.Focus();
                    return true;
                case GamepadButton.X when _search.IsVisible:
                    _search.Text = string.Empty;
                    _list.Focus();
                    return true;
                default:
                    return false;
            }
        }

        private void Filter(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                _list.ItemsSource = _all;
                return;
            }
            const CompareOptions opt = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            _list.ItemsSource = _all.Where(z => z.Text != null && Compare.IndexOf(z.Text, query.Trim(), opt) >= 0).ToList();
        }

        private async void Finish(ComboItem item)
        {
            if (_tcs.Task.IsCompleted)
                return;
            _tcs.TrySetResult(item);
            if (Navigation.ModalStack.Contains(this))
                await Navigation.PopModalAsync(false);
        }
    }
}
