using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using PKHeX.Mobile.Logic;

namespace PKHeX.Mobile.Controls
{
    /// <summary>
    /// Explorador de carpetas navegable con el mando.
    /// A: entrar · B: subir un nivel (o cancelar en la raíz) · Start / Y: usar esta carpeta · L1/R1: cambiar de almacenamiento.
    /// </summary>
    public sealed class FolderPickerPage : ContentPage, IGamepadAware
    {
        private sealed record Entry(string Name, string Path, bool IsUp);

        private readonly TaskCompletionSource<string> _tcs = new();
        private readonly IReadOnlyList<FolderNames.StorageRoot> _roots;
        private readonly List<Button> _rootButtons = new();
        private readonly ListView _list;
        private readonly Label _path;
        private readonly Label _hint;
        private readonly Label _empty;
        private Button _use;
        private string _current;
        private int _rootIndex;

        public Task<string> Result => _tcs.Task;

        public string GamepadHelp => "A: entrar · B: subir · Start/Y: usar esta carpeta · L1/R1: almacenamiento";

        public FolderPickerPage(string startPath = null)
        {
            NavigationPage.SetHasNavigationBar(this, false);
            var res = Application.Current.Resources;
            _roots = FolderNames.GetRoots();

            // ===== Cabecera =====
            var back = new Button { Style = (Style)res["Ghost"], ImageSource = Icons.Back, WidthRequest = 44, Padding = 0 };
            back.Clicked += (_, _) => Finish(null);
            var title = new Label { Text = "Elegir carpeta", Style = (Style)res["H2"], VerticalOptions = LayoutOptions.Center };
            var use = _use = new Button { Text = "Usar esta carpeta", Style = (Style)res["Primary"], ImageSource = Icons.Check, VerticalOptions = LayoutOptions.Center };
            use.Clicked += (_, _) => { if (_use.IsEnabled) Finish(_current); };
            var header = new Grid
            {
                ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) },
                ColumnSpacing = 14,
            };
            header.Add(back, 0);
            header.Add(title, 1);
            header.Add(use, 2);

            // ===== Almacenamiento =====
            var rootsRow = new HorizontalStackLayout { Spacing = 2 };
            for (int i = 0; i < _roots.Count; i++)
            {
                int index = i;
                var b = new Button { Text = _roots[i].Name, Style = (Style)res["Seg"] };
                b.Clicked += (_, _) => SelectRoot(index);
                _rootButtons.Add(b);
                rootsRow.Add(b);
            }
            var rootsBox = new Border { Padding = 3, StrokeShape = new RoundRectangle { CornerRadius = 10 }, HorizontalOptions = LayoutOptions.Start, Content = rootsRow };

            // ===== Ruta actual =====
            _path = new Label { Style = (Style)res["Mono"], FontSize = 13, TextColor = (Color)res["TextPrimary"], LineBreakMode = LineBreakMode.HeadTruncation };
            _hint = new Label { Style = (Style)res["Secondary"] };
            var pathBox = new VerticalStackLayout { Spacing = 2, Children = { _path, _hint } };

            // ===== Lista de carpetas =====
            _list = new ListView(ListViewCachingStrategy.RecycleElement)
            {
                SelectionMode = ListViewSelectionMode.None,
                BackgroundColor = Colors.Transparent,
                SeparatorColor = (Color)res["Hairline"],
                RowHeight = 52,
                ItemTemplate = new DataTemplate(() =>
                {
                    var icon = new Image { WidthRequest = 20, HeightRequest = 20, Opacity = 0.7, VerticalOptions = LayoutOptions.Center };
                    icon.SetBinding(Image.SourceProperty, new Binding(nameof(Entry.IsUp), converter: new UpIconConverter()));
                    var name = new Label { FontSize = 15, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.TailTruncation, TextColor = (Color)res["TextPrimary"] };
                    name.SetBinding(Label.TextProperty, nameof(Entry.Name));
                    var row = new Grid
                    {
                        ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) },
                        ColumnSpacing = 14,
                        Padding = new Thickness(16, 0),
                    };
                    row.Add(icon, 0);
                    row.Add(name, 1);
                    return new ViewCell { View = row };
                }),
            };
            _list.ItemTapped += (_, e) =>
            {
                if (e.Item is Entry entry)
                    Navigate(entry.Path);
            };
            _empty = new Label
            {
                Style = (Style)res["Secondary"],
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center,
                IsVisible = false,
            };
            var listCard = new Border { Style = (Style)res["Card"], Padding = 0, Content = new Grid { Children = { _list, _empty } } };

            var root = new Grid
            {
                Padding = new Thickness(24, 14, 24, 12),
                RowSpacing = 14,
                RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star) },
            };
            root.Add(header, 0, 0);
            root.Add(rootsBox, 0, 1);
            root.Add(pathBox, 0, 2);
            root.Add(listCard, 0, 3);
            Content = root;

            // Carpeta inicial: la indicada (si existe) o la memoria interna.
            var start = !string.IsNullOrEmpty(startPath) && Directory.Exists(startPath) ? startPath : _roots[0].Path;
            _rootIndex = Math.Max(0, _roots.ToList().FindIndex(r => start == r.Path || start.StartsWith(r.Path + "/", StringComparison.Ordinal)));
            Navigate(start);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            CompanionScreen.SetHelp(GamepadHelp);
            FocusUtil.Focus(_list);
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            if (!Navigation.NavigationStack.Contains(this))
                _tcs.TrySetResult(null);
        }

        protected override bool OnBackButtonPressed()
        {
            // B sube un nivel; en la raíz del almacenamiento, cancela.
            var parent = GetParent(_current);
            if (parent != null)
                Navigate(parent);
            else
                Finish(null);
            return true;
        }

        public bool OnGamepadButton(GamepadButton button)
        {
            switch (button)
            {
                case GamepadButton.Start:
                case GamepadButton.Y:
                    if (_use.IsEnabled) Finish(_current);
                    return true;
                case GamepadButton.L1:
                    SelectRoot((_rootIndex + _roots.Count - 1) % _roots.Count);
                    return true;
                case GamepadButton.R1:
                    SelectRoot((_rootIndex + 1) % _roots.Count);
                    return true;
                default:
                    return false;
            }
        }

        private void SelectRoot(int index)
        {
            _rootIndex = index;
            Navigate(_roots[index].Path);
            FocusUtil.Focus(_list);
        }

        /// <summary> Carpeta padre, o null si ya estamos en la raíz de un almacenamiento. </summary>
        private string GetParent(string path)
        {
            if (_roots.Any(r => r.Path == path))
                return null;
            return System.IO.Path.GetDirectoryName(path);
        }

        private void Navigate(string path)
        {
            _current = path;
            var res = Application.Current.Resources;
            for (int i = 0; i < _rootButtons.Count; i++)
                _rootButtons[i].Style = (Style)res[i == _rootIndex ? "SegOn" : "Seg"];

            _path.Text = FolderNames.Friendly(path);

            var entries = new List<Entry>();
            var parent = GetParent(path);
            if (parent != null)
                entries.Add(new Entry("Subir un nivel", parent, true));

            string error = null;
            int candidates = 0;
            try
            {
                var dirs = new DirectoryInfo(path).EnumerateDirectories()
                    .Where(d => !d.Name.StartsWith(".", StringComparison.Ordinal))
                    .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase);
                entries.AddRange(dirs.Select(d => new Entry(d.Name, d.FullName, false)));
                candidates = new DirectoryInfo(path).EnumerateFiles().Count(SaveIO.IsCandidate);
            }
            catch (Exception)
            {
                error = "No se puede abrir esta carpeta (Android restringe Android/data y Android/obb).";
            }

            _hint.Text = error ?? (candidates switch
            {
                0 => "Sin archivos de partida aquí (la búsqueda también revisa las subcarpetas).",
                1 => "1 posible partida en esta carpeta.",
                _ => $"{candidates} posibles partidas en esta carpeta.",
            });
            _hint.TextColor = (Color)res[error != null ? "Bad" : candidates > 0 ? "Good" : "TextSecondary"];

            _list.ItemsSource = entries;
            if (_use != null)
            {
                _use.IsEnabled = error == null;
                _use.Opacity = error == null ? 1 : 0.4;
            }
            bool onlyUp = entries.Count == (parent != null ? 1 : 0);
            _empty.Text = error != null ? string.Empty : "No hay subcarpetas.";
            _empty.IsVisible = onlyUp && error == null && parent == null;
            if (entries.Count != 0)
                _list.ScrollTo(entries[0], ScrollToPosition.Start, false);
        }

        private async void Finish(string path)
        {
            if (_tcs.Task.IsCompleted)
                return;
            _tcs.TrySetResult(path);
            if (Navigation.NavigationStack.Contains(this))
                await Navigation.PopAsync(false);
        }

        private sealed class UpIconConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
                => value is true ? Icons.Back : Icons.Folder;

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
                => throw new NotSupportedException();
        }
    }
}
