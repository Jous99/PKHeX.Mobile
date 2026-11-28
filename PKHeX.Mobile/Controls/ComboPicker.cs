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

        private static readonly Color FlagColor = Color.FromArgb("#FF4655");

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

        public ComboPicker()
        {
            _button = new Button { LineBreakMode = LineBreakMode.TailTruncation };
            _button.Clicked += OnClicked;
            Content = _button;
            UpdateText();
        }

        private void OnSelectedValueChanged(int value)
        {
            UpdateText();
            ValueChanged?.Invoke(this, value);
        }

        private void UpdateText()
        {
            if (_button == null)
                return;
            var text = ItemsSource?.FirstOrDefault(z => z.Value == SelectedValue)?.Text;
            _button.Text = string.IsNullOrEmpty(text) ? "—" : text;
        }

        private void UpdateFlag(bool flagged)
        {
            if (flagged)
                _button.TextColor = FlagColor;
            else
                _button.ClearValue(Button.TextColorProperty); // vuelve al color del estilo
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
