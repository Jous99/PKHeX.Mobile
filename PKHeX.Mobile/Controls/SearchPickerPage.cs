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
            BackgroundColor = Colors.Black;

            _search = new Entry
            {
                Placeholder = $"Buscar {title?.ToLowerInvariant()}…",
                ClearButtonVisibility = ClearButtonVisibility.WhileEditing,
                IsVisible = _all.Count > 12,
                ReturnType = ReturnType.Search,
            };
            _search.TextChanged += (_, e) => Filter(e.NewTextValue);
            _search.Completed += (_, _) => _list.Focus();

            _list = new ListView(ListViewCachingStrategy.RecycleElement)
            {
                ItemsSource = _all,
                SelectionMode = ListViewSelectionMode.Single,
                BackgroundColor = Colors.Black,
                SeparatorColor = Color.FromArgb("#222222"),
                RowHeight = 52,
                ItemTemplate = new DataTemplate(() =>
                {
                    var cell = new TextCell { TextColor = Color.FromArgb("#EEEEEE") };
                    cell.SetBinding(TextCell.TextProperty, nameof(ComboItem.Text));
                    return cell;
                }),
            };
            _list.ItemTapped += (_, e) => Finish(e.Item as ComboItem);

            var header = new Label
            {
                Text = title,
                FontSize = 20,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#FF4655"),
                VerticalTextAlignment = TextAlignment.Center,
            };
            var cancel = new Button { Text = "Cancelar", HorizontalOptions = LayoutOptions.End };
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
                Padding = new Thickness(16, 12),
                RowSpacing = 8,
                RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
                Children = { top },
            };
            ((Grid)Content).Add(_search, 0, 1);
            ((Grid)Content).Add(_list, 0, 2);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            CompanionScreen.SetHelp(GamepadHelp);
            if (_initial != null)
            {
                _list.SelectedItem = _initial;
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
