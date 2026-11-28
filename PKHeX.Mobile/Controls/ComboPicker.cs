using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using PKHeX.Core;

namespace PKHeX.Mobile.Controls
{
    /// <summary>
    /// Botón que muestra el valor actual y abre <see cref="SearchPickerPage"/> al pulsarlo (táctil o A).
    /// </summary>
    public sealed class ComboPicker : ContentView
    {
        public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
            nameof(ItemsSource), typeof(IReadOnlyList<ComboItem>), typeof(ComboPicker),
            propertyChanged: (b, _, _) => ((ComboPicker)b).UpdateText());

        public static readonly BindableProperty SelectedValueProperty = BindableProperty.Create(
            nameof(SelectedValue), typeof(int), typeof(ComboPicker), 0, BindingMode.TwoWay,
            propertyChanged: (b, _, n) => ((ComboPicker)b).OnSelectedValueChanged((int)n));

        public static readonly BindableProperty TitleProperty = BindableProperty.Create(
            nameof(Title), typeof(string), typeof(ComboPicker), string.Empty);

        public static readonly BindableProperty IsFlaggedProperty = BindableProperty.Create(
            nameof(IsFlagged), typeof(bool), typeof(ComboPicker), false,
            propertyChanged: (b, _, n) => ((ComboPicker)b).UpdateFlag((bool)n));

        private static readonly Color FlagColor = Color.FromArgb("#F2555A");

        private readonly Button _button;
        private bool _opening;

        public event EventHandler<int> ValueChanged;

        public IReadOnlyList<ComboItem> ItemsSource
        {
            get => (IReadOnlyList<ComboItem>)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public int SelectedValue
        {
            get => (int)GetValue(SelectedValueProperty);
            set => SetValue(SelectedValueProperty, value);
        }

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        /// <summary> Resalta el campo en rojo (p. ej. movimiento ilegal). </summary>
        public bool IsFlagged
        {
            get => (bool)GetValue(IsFlaggedProperty);
            set => SetValue(IsFlaggedProperty, value);
        }

        private readonly Label _label;

        /// <summary>
        /// Aspecto de campo de formulario (texto a la izquierda y flecha), con un botón transparente encima
        /// que recibe el foco de la cruceta y muestra el borde de acento.
        /// </summary>
        public ComboPicker()
        {
            _label = new Label
            {
                FontSize = 14,
                LineBreakMode = LineBreakMode.TailTruncation,
                VerticalOptions = LayoutOptions.Center,
                TextColor = (Color)Application.Current.Resources["TextPrimary"],
            };
            var chevron = new Image
            {
                Source = Logic.Icons.Down,
                WidthRequest = 16,
                HeightRequest = 16,
                Opacity = 0.5,
                VerticalOptions = LayoutOptions.Center,
            };
            var field = new Border
            {
                BackgroundColor = (Color)Application.Current.Resources["Surface2"],
                Stroke = (Color)Application.Current.Resources["Hairline"],
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                Padding = new Thickness(12, 0, 10, 0),
                Content = new Grid
                {
                    ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                    ColumnSpacing = 8,
                    Children = { _label },
                },
            };
            ((Grid)field.Content).Add(chevron, 1);

            _button = new Button { Style = (Style)Application.Current.Resources["FieldOverlay"] };
            _button.Clicked += OnClicked;

            Content = new Grid { HeightRequest = 42, Children = { field, _button } };
            UpdateText();
        }

        private void OnSelectedValueChanged(int value)
        {
            UpdateText();
            ValueChanged?.Invoke(this, value);
        }

        private void UpdateText()
        {
            if (_label == null)
                return;
            var text = ItemsSource?.FirstOrDefault(z => z.Value == SelectedValue)?.Text;
            _label.Text = string.IsNullOrEmpty(text) ? "—" : text;
        }

        private void UpdateFlag(bool flagged)
        {
            _label.TextColor = flagged ? FlagColor : (Color)Application.Current.Resources["TextPrimary"];
        }

        private async void OnClicked(object sender, EventArgs e)
        {
            if (_opening || ItemsSource == null || ItemsSource.Count == 0)
                return;
            _opening = true;
            try
            {
                var page = new SearchPickerPage(Title, ItemsSource, SelectedValue);
                await Navigation.PushModalAsync(page, false);
                var result = await page.Result;
                if (result != null)
                    SelectedValue = result.Value;
                _button.Focus();
            }
            finally
            {
                _opening = false;
            }
        }
    }
}
