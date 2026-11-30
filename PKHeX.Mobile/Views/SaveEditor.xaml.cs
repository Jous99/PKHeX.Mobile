using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using PKHeX.Core;
using PKHeX.Core.AutoMod;
using PKHeX.Drawing;
using PKHeX.Mobile.Logic;
using PKHeX.Mobile.Models;
using PKHeX.ViewModels;
using SkiaSharp;

namespace PKHeX.Mobile.Views
{
    public partial class SaveEditor : ContentPage, IGamepadAware
    {
        private enum Tab { Box, Party, Cheats }

        private readonly SaveFileViewModel VM = new();
        private readonly ImageButton[] BoxSlots = new ImageButton[30];
        private readonly ImageButton[] PartySlots = new ImageButton[6];

        private Tab _tab = Tab.Box;
        private int _focusedSlot = -1;   // hueco con el foco de la cruceta
        private bool _focusedParty;
        private int _renderVersion;      // descarta renders de cajas que ya no están en pantalla
        private bool _busy;

        public string GamepadHelp =>
            "L1/R1: caja anterior/siguiente · A: acciones del hueco\n" +
            "X: copiar hueco al panel · Y: colocar panel en el hueco\n" +
            "Select: Caja/Equipo/Trucos · Start: guardar · B: salir";

        public SaveEditor(SaveFile sav)
        {
            InitializeComponent();
            BuildSlots();
            BoxArea.SizeChanged += (_, _) => ResizeBoxSlots();
            BindingContext = VM;
            VM.PropertyChanged += OnVMPropertyChanged;
            VM.Initialize(sav);
            SetupHeader(sav);
            if (!sav.HasBox)
                ShowTab(Tab.Party);
            else
                ShowTab(Tab.Box);
            RenderParty();
            RenderPane();
        }

        private void SetupHeader(SaveFile sav)
        {
            Theme.ApplyGame(sav.Version);
            var color = Theme.GetGameColor(sav.Version);
            GameTile.BackgroundColor = color;
            L_GameCode.Text = Theme.GetGameCode(sav.Version);
            L_GameCode.TextColor = Theme.GetOnColor(color);
            L_Game.Text = GameInfo.GetVersionName(sav.Version);
            L_Trainer.Text = $"{sav.OT} · {sav.PlayTimeString} · Gen {sav.Generation}";
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (VM.SAV != null)
                Theme.ApplyGame(VM.SAV.Version);
            CompanionScreen.SetHelp(GamepadHelp);
            ShowPaneOnCompanion();
            // Al abrir la partida, el foco empieza en el primer hueco (con mando no hay que buscarlo).
            if (_focusedSlot < 0)
            {
                var first = _tab == Tab.Box ? BoxSlots[0] : PartySlots[0];
                Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(250), () => FocusUtil.Focus(first));
            }
            // Al volver del editor, el foco regresa al hueco en el que estabas.
            else
            {
                var slots = _focusedParty ? PartySlots : BoxSlots;
                if (_focusedSlot < slots.Length && slots[_focusedSlot].IsVisible)
                    Dispatcher.Dispatch(() => FocusUtil.Focus(slots[_focusedSlot]));
            }
        }

        #region Construcción de huecos

        private void BuildSlots()
        {
            for (int c = 0; c < 6; c++)
                G_Box.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            for (int r = 0; r < 5; r++)
                G_Box.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            for (int i = 0; i < BoxSlots.Length; i++)
            {
                var slot = CreateSlot(i, false);
                BoxSlots[i] = slot;
                G_Box.Add(slot, i % 6, i / 6);
            }

            for (int c = 0; c < 3; c++)
                G_Party.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            G_Party.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            G_Party.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (int i = 0; i < PartySlots.Length; i++)
            {
                var slot = CreateSlot(i, true);
                slot.WidthRequest = 102;
                slot.HeightRequest = 84;
                PartySlots[i] = slot;
                G_Party.Add(slot, i % 3, i / 3);
            }
        }

        private double _slotHeight;

        /// <summary>
        /// Ajusta el tamaño de los 30 huecos al alto disponible (mantiene la proporción 68:56 de los sprites),
        /// para que la caja quepa entera sea cual sea la densidad de pantalla.
        /// </summary>
        private void ResizeBoxSlots()
        {
            var h = BoxArea.Height;
            if (h <= 0)
                return;
            const double pad = 8, spacing = 2;
            var slotH = Math.Floor((h - pad - (4 * spacing)) / 5);
            slotH = Math.Clamp(slotH, 36, 84);
            if (Math.Abs(slotH - _slotHeight) < 0.5)
                return;
            _slotHeight = slotH;
            var slotW = Math.Floor(slotH * 68 / 56);
            foreach (var slot in BoxSlots)
            {
                slot.HeightRequest = slotH;
                slot.WidthRequest = slotW;
            }
            PB_Wallpaper.HeightRequest = (5 * slotH) + (4 * spacing) + pad;
            PB_Wallpaper.WidthRequest = (6 * slotW) + (5 * spacing) + pad;
        }

        private ImageButton CreateSlot(int index, bool party)
        {
            var slot = new ImageButton { Style = (Style)Application.Current.Resources["Slot"] };
            slot.Clicked += async (_, _) => await OnSlotClicked(index, party);
            slot.Focused += (_, _) =>
            {
                _focusedSlot = index;
                _focusedParty = party;
                var pk = GetSlotData(index, party);
                if (pk != null && pk.Species != 0)
                    CompanionScreen.ShowPokemon($"{(party ? "Equipo" : VM.BoxNames.ElementAtOrDefault(VM.CurrentBox)?.Text)} · {index + 1}", pk.Sprite(), ShowdownParsing.GetShowdownText(pk));
                else
                    CompanionScreen.ShowText($"Hueco {index + 1}", "(vacío)\n\nY: colocar aquí el Pokémon activo.");
            };
            return slot;
        }

        #endregion

        #region Render

        private void OnVMPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(SaveFileViewModel.BoxData):
                    RenderBox();
                    break;
                case nameof(SaveFileViewModel.PartyData):
                    RenderParty();
                    break;
                case nameof(SaveFileViewModel.Pane):
                    RenderPane();
                    break;
            }
        }

        /// <summary>
        /// Genera los sprites (y el análisis de legalidad de cada hueco) en segundo plano: antes se
        /// hacía en el hilo de la UI y cambiar de caja bloqueaba la app.
        /// </summary>
        private void RenderBox()
        {
            var version = Interlocked.Increment(ref _renderVersion);
            var data = VM.BoxData.ToArray();
            var sav = VM.SAV;
            int box = VM.CurrentBox;
            bool flag = AppSettings.FlagIllegal;
            PB_Wallpaper.Source = ImageSourceUtil.ToSource(sav.WallpaperSKBitmap(box), 1);

            _ = Task.Run(() =>
            {
                var sprites = new SKBitmap[data.Length];
                for (int i = 0; i < data.Length; i++)
                {
                    if (version != _renderVersion)
                        return;
                    sprites[i] = SafeSprite(data[i], sav, box, i, flag);
                }
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (version != _renderVersion)
                        return;
                    for (int i = 0; i < BoxSlots.Length; i++)
                        ApplySlot(BoxSlots[i], i < data.Length ? data[i] : null, i < sprites.Length ? sprites[i] : null);
                });
            });
        }

        private void RenderParty()
        {
            var data = VM.PartyData.ToArray();
            var sav = VM.SAV;
            bool flag = AppSettings.FlagIllegal;
            _ = Task.Run(() =>
            {
                var sprites = data.Select(pk => SafeSprite(pk, sav, -1, -1, flag)).ToArray();
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    for (int i = 0; i < PartySlots.Length; i++)
                        ApplySlot(PartySlots[i], i < data.Length ? data[i] : null, i < sprites.Length ? sprites[i] : null);
                });
            });
        }

        private int _paneVersion;

        private void RenderPane()
        {
            var pk = VM.Pane;
            Card.Show(PokemonSummary.From(pk));
            ShowPaneOnCompanion();

            // Legalidad de la ficha, en segundo plano.
            var version = ++_paneVersion;
            if (pk == null || pk.Species == 0)
                return;
            var clone = pk.Clone();
            clone.RefreshChecksum();
            _ = Task.Run(() =>
            {
                bool legal;
                try { legal = new LegalityAnalysis(clone).Valid; }
                catch (Exception) { return; }
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (version == _paneVersion)
                        Card.SetLegality(legal);
                });
            });
        }

        private void ShowPaneOnCompanion()
        {
            var pk = VM.Pane;
            if (pk == null || pk.Species == 0)
                CompanionScreen.ShowText("Pokémon activo", "(vacío)");
            else
                CompanionScreen.ShowPokemon("Pokémon activo", pk.Sprite(), VM.ShowdownText);
        }

        private static SKBitmap SafeSprite(PKM pk, SaveFile sav, int box, int slot, bool flag)
        {
            try
            {
                if (pk == null || pk.Species == 0 || !pk.Valid)
                    return null;
                return pk.Sprite(sav, box, slot, flag);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static readonly Microsoft.Maui.Graphics.Color BadEgg = Microsoft.Maui.Graphics.Color.FromArgb("#40F2555A");
        private static readonly Microsoft.Maui.Graphics.Color Empty = Microsoft.Maui.Graphics.Color.FromArgb("#0FFFFFFF");

        private static void ApplySlot(ImageButton img, PKM pk, SKBitmap sprite)
        {
            if (pk != null && pk.Species != 0 && !pk.Valid)
                img.BackgroundColor = BadEgg;
            else
                img.BackgroundColor = Empty;
            img.Source = ImageSourceUtil.ToSource(sprite, 2);
        }

        #endregion

        #region Pestañas y mando

        private void ShowTab(Tab tab)
        {
            _tab = tab;
            bool hasBox = VM.SAV?.HasBox == true;
            BoxNav.IsVisible = BoxFrame.IsVisible = tab == Tab.Box && hasBox;
            PartyArea.IsVisible = tab == Tab.Party;
            CheatsArea.IsVisible = tab == Tab.Cheats;
            TabBox.IsVisible = hasBox;

            var on = (Style)Application.Current.Resources["SegOn"];
            var off = (Style)Application.Current.Resources["Seg"];
            TabBox.Style = tab == Tab.Box ? on : off;
            TabParty.Style = tab == Tab.Party ? on : off;
            TabCheats.Style = tab == Tab.Cheats ? on : off;
        }

        private void OnTabBox(object sender, EventArgs e) => ShowTab(Tab.Box);
        private void OnTabParty(object sender, EventArgs e) => ShowTab(Tab.Party);
        private void OnTabCheats(object sender, EventArgs e) => ShowTab(Tab.Cheats);

        private void OnPrevBox(object sender, EventArgs e) => VM.CurrentBox--;
        private void OnNextBox(object sender, EventArgs e) => VM.CurrentBox++;

        public bool OnGamepadButton(GamepadButton button)
        {
            switch (button)
            {
                case GamepadButton.L1 when _tab == Tab.Box:
                    VM.CurrentBox--;
                    return true;
                case GamepadButton.R1 when _tab == Tab.Box:
                    VM.CurrentBox++;
                    return true;
                case GamepadButton.Select:
                {
                    var next = _tab switch { Tab.Box => Tab.Party, Tab.Party => Tab.Cheats, _ => VM.SAV.HasBox ? Tab.Box : Tab.Party };
                    ShowTab(next);
                    (next == Tab.Box ? BoxSlots[0] : next == Tab.Party ? PartySlots[0] : (VisualElement)TabCheats).Focus();
                    return true;
                }
                case GamepadButton.Start:
                    OnSaveMenu(this, EventArgs.Empty);
                    return true;
                case GamepadButton.X when _focusedSlot >= 0:
                    PopToPane(_focusedSlot, _focusedParty);
                    return true;
                case GamepadButton.Y when _focusedSlot >= 0:
                    SetFromPane(_focusedSlot, _focusedParty);
                    return true;
                default:
                    return false;
            }
        }

        #endregion

        #region Acciones de hueco

        private PKM GetSlotData(int index, bool party)
        {
            var arr = party ? (IList<PKM>)VM.PartyData : VM.BoxData;
            return (uint)index < arr.Count ? arr[index] : null;
        }

        private void SetSlotData(int index, bool party, PKM pk)
        {
            if (party)
            {
                VM.PartyData[index] = pk;
                ApplySlot(PartySlots[index], pk, SafeSprite(pk, VM.SAV, -1, -1, AppSettings.FlagIllegal));
            }
            else
            {
                VM.BoxData[index] = pk;
                ApplySlot(BoxSlots[index], pk, SafeSprite(pk, VM.SAV, VM.CurrentBox, index, AppSettings.FlagIllegal));
            }
            VM.Dirty = true;
        }

        private void PopToPane(int index, bool party)
        {
            var pk = GetSlotData(index, party);
            if (pk == null || pk.Species == 0)
                return;
            VM.Pane = pk.Clone();
        }

        private void SetFromPane(int index, bool party)
        {
            if (VM.Pane == null || VM.Pane.Species == 0)
                return;
            var pk = VM.Pane.Clone();
            pk.RefreshChecksum();
            SetSlotData(index, party, pk);
        }

        private async Task OnSlotClicked(int index, bool party)
        {
            if (_busy)
                return;
            var pk = GetSlotData(index, party);
            if (pk == null)
                return;

            _busy = true;
            try
            {
                bool empty = pk.Species == 0;
                var title = empty ? $"Hueco {index + 1} (vacío)" : $"{pk.Nickname} [Hueco {index + 1}]";
                bool hasPane = VM.Pane != null && VM.Pane.Species != 0;
                var options = empty
                    ? (hasPane ? new[] { "Crear Pokémon nuevo", "Colocar Pokémon activo aquí" } : new[] { "Crear Pokémon nuevo" })
                    : new[] { "Editar", "Copiar al panel activo", "Colocar Pokémon activo aquí", "Ver legalidad", "Legalizar", "Código QR", "Copiar al portapapeles", "Borrar" };
                var choice = await Dialogs.Choose(title, options);
                if (choice < 0)
                    return;

                switch (options[choice])
                {
                    case "Editar":
                        await EditSlot(index, party);
                        break;
                    case "Crear Pokémon nuevo":
                        await CreateInSlot(index, party);
                        break;
                    case "Copiar al panel activo":
                        PopToPane(index, party);
                        break;
                    case "Colocar Pokémon activo aquí":
                        SetFromPane(index, party);
                        break;
                    case "Ver legalidad":
                        await DisplayLegality(pk);
                        break;
                    case "Legalizar":
                    {
                        var legal = await Legalize(pk);
                        if (legal != null)
                            SetSlotData(index, party, legal);
                        break;
                    }
                    case "Código QR":
                        await Navigation.PushAsync(new QRView(pk));
                        break;
                    case "Copiar al portapapeles":
                        await ExportToClipboard(pk);
                        break;
                    case "Borrar":
                        if (await Dialogs.Confirm("Borrar", $"¿Borrar {pk.Nickname} del hueco {index + 1}?"))
                            SetSlotData(index, party, VM.SAV.BlankPKM);
                        break;
                }
            }
            finally
            {
                _busy = false;
            }
        }

        /// <summary> Elige especie (solo las del juego de la partida), la genera y abre el editor. </summary>
        private async Task CreateInSlot(int index, bool party)
        {
            var sav = VM.SAV;
            var species = GameInfo.FilteredSources.Species
                .Where(z => z.Value > 0 && GameFilter.IsAllowed(sav, (ushort)z.Value, 0))
                .ToList();
            var picker = new Controls.SearchPickerPage("Especie", species, -1);
            await Navigation.PushModalAsync(picker, false);
            var choice = await picker.Result;
            if (choice == null || choice.Value <= 0)
                return;

            CompanionScreen.ShowText("Creando Pokémon", $"Generando {choice.Text} legal para {GameInfo.GetVersionName(sav.Version)}…");
            bool legal = false;
            var pk = await Task.Run(() => LegalizeUtil.Create(sav, (ushort)choice.Value, out legal));
            SetSlotData(index, party, pk);
            if (!legal)
                await Dialogs.Alert($"No se pudo generar {choice.Text} legal automáticamente. Se ha creado uno básico (nivel 5) con tus datos de entrenador; revísalo en el editor.");
            await EditSlot(index, party);
        }

        /// <summary> Edita una copia del hueco y la escribe de vuelta al salir del editor. </summary>
        private async Task EditSlot(int index, bool party)
        {
            var pk = GetSlotData(index, party)?.Clone();
            if (pk == null)
                return;
            var editor = new PKMEditor(new PKMViewModel(pk, VM.SAV));
            editor.Closed += (_, vm) =>
            {
                if (vm.Modified)
                    SetSlotData(index, party, vm.Data);
            };
            await Navigation.PushAsync(editor, true);
        }

        #endregion

        #region Panel activo

        private async void B_EditPanePKM_Click(object sender, EventArgs e)
        {
            var editor = new PKMEditor(new PKMViewModel(VM.Pane, VM.SAV));
            editor.Closed += (_, _) => VM.UpdatePaneSprite();
            await Navigation.PushAsync(editor, true);
        }

        private async void B_Legalize_Click(object sender, EventArgs e)
        {
            var legal = await Legalize(VM.Pane);
            if (legal != null)
                VM.Pane = legal;
        }

        private async void B_Legality_Click(object sender, EventArgs e) => await DisplayLegality(VM.Pane);

        private async void B_ImportQR_Click(object sender, EventArgs e)
        {
            var pkm = await QRUtil.ImportFromImage(VM.SAV);
            if (pkm != null)
                VM.Pane = pkm;
        }

        private async void B_ImportPKM_Click(object sender, EventArgs e)
        {
            var pkm = await ImportFromClipboard();
            if (pkm != null)
                VM.Pane = pkm;
        }

        private async void B_ImportShowdownPKM_Click(object sender, EventArgs e)
        {
            var pkm = await ShowdownImportFromClipboard(VM.Pane);
            if (pkm != null)
                VM.Pane = pkm;
        }

        private async void B_ExportPKM_Click(object sender, EventArgs e) => await ExportToClipboard(VM.Pane);

        private async void B_ExportQR_Click(object sender, EventArgs e) => await Navigation.PushAsync(new QRView(VM.Pane));

        private async void B_ExportShowdownPKM_Click(object sender, EventArgs e)
            => await DataUtil.SetClipboardText(ShowdownParsing.GetShowdownText(VM.Pane), "Set Showdown copiado al portapapeles.");

        #endregion

        #region Trucos

        private async void B_Money_Max_Click(object sender, EventArgs e)
        {
            var sav = VM.SAV;
            int max = sav.MaxMoney;
            if (max <= 0)
                return;
            var current = sav.Money;
            sav.Money = (uint)max;
            VM.Dirty = true;
            await Dialogs.Alert($"Dinero anterior: {current:N0}\nDinero nuevo: {max:N0}", "Actualizado");
        }

        private async void B_Inventory_All_Click(object sender, EventArgs e)
        {
            var sav = VM.SAV;
            var bag = sav.Inventory;
            if (bag.Pouches.Count == 0)
            {
                await Dialogs.Alert("Esta partida no tiene un inventario editable.");
                return;
            }

            var types = new[]
            {
                InventoryType.Items, InventoryType.Balls, InventoryType.BattleItems,
                InventoryType.Berries, InventoryType.Candy, InventoryType.MailItems,
            };
            foreach (var pouch in bag.Pouches.Where(z => types.Contains(z.Type)))
                pouch.GiveAllItems(bag);
            bag.CopyTo(sav);
            VM.Dirty = true;
            await Dialogs.Alert("Se han dado todos los objetos (donde corresponde).", "Actualizado");
        }

        private async void B_HealParty_Click(object sender, EventArgs e)
        {
            foreach (var pk in VM.PartyData.Where(z => z.Species != 0))
            {
                pk.Heal();
                pk.RefreshChecksum();
            }
            VM.Dirty = true;
            await Dialogs.Alert("Equipo curado (PS, PP y estado).", "Actualizado");
        }

        #endregion

        #region Guardado y salida

        private async void OnSaveMenu(object sender, EventArgs e)
        {
            if (_busy)
                return;
            _busy = true;
            try
            {
                bool inPlace = SaveIO.CanSaveInPlace(VM.SAV);
                var options = inPlace
                    ? new[] { "Guardar (sobrescribir original + copia de seguridad)", "Exportar copia a /PKHeX/exports" }
                    : new[] { "Exportar copia a /PKHeX/exports" };
                var choice = await Dialogs.Choose("Guardar partida", options);
                if (choice < 0)
                    return;

                VM.FinalizeExport();
                bool ok = inPlace && choice == 0
                    ? await SaveIO.SaveInPlace(VM.SAV)
                    : await SaveIO.ExportCopy(VM.SAV);
                if (ok)
                    VM.Dirty = false;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void OnBack(object sender, EventArgs e)
        {
            if (VM.Dirty)
                OnBackButtonPressed(); // pregunta si guardar
            else
                await Navigation.PopAsync();
        }

        protected override bool OnBackButtonPressed()
        {
            if (!VM.Dirty)
                return base.OnBackButtonPressed();

            Dispatcher.Dispatch(async () =>
            {
                var choice = await Dialogs.Choose("Hay cambios sin guardar", "Guardar ahora", "Salir sin guardar");
                if (choice == 0)
                {
                    OnSaveMenu(this, EventArgs.Empty);
                    return;
                }
                if (choice == 1)
                {
                    VM.Dirty = false;
                    await Navigation.PopAsync();
                }
            });
            return true;
        }

        #endregion

        #region Utilidades

        private static async Task DisplayLegality(PKM pk)
        {
            if (pk == null || pk.Species == 0)
                return;
            var report = await Task.Run(() => new LegalityAnalysis(pk).Report(GameInfo.CurrentLanguage));
            CompanionScreen.ShowPokemon($"Legalidad: {pk.Nickname}", pk.Sprite(), report);
            await Dialogs.Alert(report, $"Legalidad de {pk.Nickname}");
        }

        private async Task<PKM> Legalize(PKM pk)
        {
            if (pk == null || pk.Species == 0)
                return null;
            string message = null;
            var result = await Task.Run(() => LegalizeUtil.TryLegalize(pk, VM.SAV, out message));
            if (result == null && message != null)
                await Dialogs.Alert(message);
            return result;
        }

        private static Task ExportToClipboard(PKM pk)
        {
            var data = new byte[pk.SIZE_PARTY];
            pk.WriteDecryptedDataParty(data);
            return DataUtil.SetClipboardText(Convert.ToBase64String(data), "Datos del PKM copiados al portapapeles (base64).");
        }

        private async Task<PKM> ImportFromClipboard()
        {
            var txt = await DataUtil.GetClipboardText();
            if (txt == null)
                return null;
            try
            {
                var data = Convert.FromBase64String(txt.Trim());
                var pkm = EntityFormat.GetFromBytes(data, VM.SAV.Context);
                if (pkm == null)
                {
                    await Dialogs.Alert("El portapapeles no contiene un PKM válido.");
                    return null;
                }
                var converted = EntityConverter.ConvertToType(pkm, VM.SAV.PKMType, out var c);
                if (converted == null)
                {
                    await Dialogs.Alert($"No se puede convertir a esta partida: {c}");
                    return null;
                }
                if (!GameFilter.Check(VM.SAV, converted, out var why))
                {
                    await Dialogs.Alert(why);
                    return null;
                }
                return converted;
            }
            catch (FormatException)
            {
                await Dialogs.Alert("El portapapeles no contiene un PKM válido (base64).");
                return null;
            }
        }

        private async Task<PKM> ShowdownImportFromClipboard(PKM template)
        {
            var txt = await DataUtil.GetClipboardText();
            if (txt == null)
                return null;

            var set = new ShowdownSet(txt);
            if (set.Species == 0)
            {
                await Dialogs.Alert("No se encontró un set de Showdown válido en el portapapeles.");
                return null;
            }

            var pkm = template.Clone();
            pkm.ApplySetDetails(set);
            pkm.RefreshChecksum();
            if (!GameFilter.Check(VM.SAV, pkm, out var why))
            {
                await Dialogs.Alert(why);
                return null;
            }
            return pkm;
        }

        #endregion
    }
}
