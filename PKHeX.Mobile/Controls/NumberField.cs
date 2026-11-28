using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace PKHeX.Mobile.Controls
{
    /// <summary>
    /// Campo numérico con botones − / + (usables con cruceta + A, sin teclado en pantalla).
    /// </summary>
    public sealed class NumberField : ContentView
    {
        public static readonly BindableProperty ValueProperty = BindableProperty.Create(
            nameof(Value), typeof(int), typeof(NumberField), 0, BindingMode.TwoWay,
            coerceValue: (b, v) => ((NumberField)b).Clamp((int)v),
            propertyChanged: (b, _, _) => ((NumberField)b).UpdateText());

        public static readonly BindableProperty MinimumProperty = BindableProperty.Create(
            nameof(Minimum), typeof(int), typeof(NumberField), 0, propertyChanged: (b, _, _) => ((NumberField)b).Recoerce());

        public static readonly BindableProperty MaximumProperty = BindableProperty.Create(
            nameof(Maximum), typeof(int), typeof(NumberField), 65535, propertyChanged: (b, _, _) => ((NumberField)b).Recoerce());

        public static readonly BindableProperty StepProperty = BindableProperty.Create(
            nameof(Step), typeof(int), typeof(NumberField), 1);

        public static readonly BindableProperty ShowButtonsProperty = BindableProperty.Create(
            nameof(ShowButtons), typeof(bool), typeof(NumberField), true,
            propertyChanged: (b, _, n) => ((NumberField)b).SetButtons((bool)n));

        private readonly Entry _entry;
        private readonly Button _minus;
        private readonly Button _plus;

        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public int Minimum { get => (int)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
        public int Maximum { get => (int)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
        public int Step { get => (int)GetValue(StepProperty); set => SetValue(StepProperty, value); }
        public bool ShowButtons { get => (bool)GetValue(ShowButtonsProperty); set => SetValue(ShowButtonsProperty, value); }

        public NumberField()
        {
            _minus = new Button { Text = "−", WidthRequest = 48, Padding = 0 };
            _plus = new Button { Text = "+", WidthRequest = 48, Padding = 0 };
            _entry = new Entry
            {
                Keyboard = Keyboard.Numeric,
                HorizontalTextAlignment = TextAlignment.Center,
                MinimumWidthRequest = 72,
            };

            _minus.Clicked += (_, _) => Value = Clamp(Value - Math.Max(1, Step));
            _plus.Clicked += (_, _) => Value = Clamp(Value + Math.Max(1, Step));
            _entry.Completed += (_, _) => Commit();
            _entry.Unfocused += (_, _) => Commit();

            var grid = new Grid
            {
                ColumnSpacing = 4,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                },
            };
            grid.Add(_minus, 0);
            grid.Add(_entry, 1);
            grid.Add(_plus, 2);
            Content = grid;
            UpdateText();
        }

        private int Clamp(int v) => Math.Max(Minimum, Math.Min(Maximum, v));

        private void Recoerce() => Value = Clamp(Value);

        private void Commit()
        {
            if (int.TryParse(_entry.Text, out var v))
                Value = Clamp(v);
            UpdateText();
        }

        private void UpdateText()
        {
            if (_entry != null)
                _entry.Text = Value.ToString();
        }

        private void SetButtons(bool show)
        {
            _minus.IsVisible = show;
            _plus.IsVisible = show;
        }
    }
}
