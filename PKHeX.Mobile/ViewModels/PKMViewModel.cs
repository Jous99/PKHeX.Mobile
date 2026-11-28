using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using PKHeX.Core;
using PKHeX.Drawing;
using PKHeX.Mobile.Logic;

namespace PKHeX.ViewModels
{
    /// <summary>
    /// Editor de un Pokémon. Sin Fody: cada propiedad notifica explícitamente y el análisis de
    /// legalidad se recalcula en segundo plano (con retardo) en vez de en cada lectura del binding.
    /// </summary>
    public class PKMViewModel : BaseViewModel
    {
        public static readonly IReadOnlyList<ComboItem> PPUpsList = Enumerable.Range(0, 4).Select(i => new ComboItem(i.ToString(), i)).ToList();

        private CancellationTokenSource _legalityCts;

        public PKMViewModel(PKM pkm, SaveFile sav)
        {
            Title = "Editor de Pokémon";
            SAV = sav;
            Data = pkm;
            Source = new ComboSource();
            FeatureFlags = new FeatureFlags(pkm);

            level = Data.CurrentLevel;
            gameGroup = GameUtil.GetMetLocationVersionGroup(Data.Version);
            RefreshMetLocations();
            RefreshAbilities();
            RefreshForms();
            ScheduleLegality(0);
        }

        public SaveFile SAV { get; }
        public PKM Data { get; }
        public ComboSource Source { get; }
        public FeatureFlags FeatureFlags { get; }

        /// <summary> Se marca al tocar cualquier campo. </summary>
        public bool Modified { get; private set; }

        public void MarkModified() => Modified = true;

        public IReadOnlyList<ComboItem> MetLocations { get; private set; }
        public IReadOnlyList<ComboItem> EggLocations { get; private set; }
        public IReadOnlyList<ComboItem> Abilities { get; private set; }
        public IReadOnlyList<ComboItem> Forms { get; private set; }
        public IReadOnlyList<ComboItem> PPUps => PPUpsList;

        public bool HasForms => Forms.Count > 1;

        #region Legalidad

        private bool legal = true;
        private string legalText = "Analizando…";
        private string legalityReport = string.Empty;
        private readonly bool[] moveFlags = new bool[4];

        public bool IsLegal { get => legal; private set => SetProperty(ref legal, value); }
        public string LegalText { get => legalText; private set => SetProperty(ref legalText, value); }
        public string LegalityReport { get => legalityReport; private set => SetProperty(ref legalityReport, value); }

        public bool Move1Illegal => moveFlags[0];
        public bool Move2Illegal => moveFlags[1];
        public bool Move3Illegal => moveFlags[2];
        public bool Move4Illegal => moveFlags[3];

        public event EventHandler LegalityUpdated;

        public void ScheduleLegality(int delayMs = 300)
        {
            _legalityCts?.Cancel();
            var cts = _legalityCts = new CancellationTokenSource();
            var clone = Data.Clone(); // se analiza una copia: la UI puede seguir editando
            clone.RefreshChecksum();
            _ = Task.Run(async () =>
            {
                try
                {
                    if (delayMs > 0)
                        await Task.Delay(delayMs, cts.Token);
                    var la = new LegalityAnalysis(clone);
                    var report = la.Report(GameInfo.CurrentLanguage);
                    var moves = Enumerable.Range(0, 4).Select(i => i < la.Info.Moves.Length && !la.Info.Moves[i].Valid).ToArray();
                    if (cts.IsCancellationRequested)
                        return;
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (cts.IsCancellationRequested)
                            return;
                        IsLegal = la.Valid;
                        LegalText = la.Valid ? "✔ Legal" : "✖ Ilegal";
                        LegalityReport = report;
                        moves.CopyTo(moveFlags, 0);
                        OnPropertyChanged(nameof(Move1Illegal));
                        OnPropertyChanged(nameof(Move2Illegal));
                        OnPropertyChanged(nameof(Move3Illegal));
                        OnPropertyChanged(nameof(Move4Illegal));
                        LegalityUpdated?.Invoke(this, EventArgs.Empty);
                    });
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    MainThread.BeginInvokeOnMainThread(() => LegalText = $"Error de análisis: {ex.Message}");
                }
            });
        }

        #endregion

        public string PKMTitle
        {
            get
            {
                var str = Data.Nickname;
                if (!string.IsNullOrWhiteSpace(str))
                    return str;
                int lang = GameLanguage.GetLanguageIndex(GameInfo.CurrentLanguage);
                if (lang <= 0)
                    lang = (int)LanguageID.English;
                return SpeciesName.GetSpeciesName(Data.Species, lang);
            }
        }

        public ImageSource SpriteSource => ImageSourceUtil.ToSource(Data.Sprite(), 2);
        public ImageSource BallSprite => ImageSourceUtil.ToSource(SpriteUtil.GetBallSprite(Data.Ball), 2);

        private void Changed(bool sprite = false)
        {
            Modified = true;
            if (sprite)
                OnPropertyChanged(nameof(SpriteSource));
            ScheduleLegality();
        }

        private void Set(int value, Func<PKM, int> get, Action<PKM, int> set, bool sprite = false, [CallerMemberName] string name = "")
        {
            if (get(Data) == value)
                return;
            set(Data, value);
            OnPropertyChanged(name);
            Changed(sprite);
        }

        #region Principal

        private int level;

        public int Species
        {
            get => Data.Species;
            set
            {
                if (Data.Species == value || value <= 0)
                    return;
                bool nicknamed = Data.IsNicknamed;
                Data.Species = (ushort)value;
                if (!nicknamed)
                    Data.SetDefaultNickname();
                RefreshForms();
                if (Data.Form >= Forms.Count)
                    Data.Form = 0;
                RefreshAbilities();
                if (Abilities.Count != 0)
                    Data.RefreshAbility(Math.Min(AbilityIndex, Abilities.Count - 1));
                Data.CurrentLevel = (byte)level; // la experiencia depende de la curva de crecimiento
                OnPropertyChanged();
                OnPropertyChanged(nameof(Forms));
                OnPropertyChanged(nameof(HasForms));
                OnPropertyChanged(nameof(Form));
                OnPropertyChanged(nameof(Abilities));
                OnPropertyChanged(nameof(AbilityIndex));
                OnPropertyChanged(nameof(Nickname));
                OnPropertyChanged(nameof(PKMTitle));
                Changed(true);
            }
        }

        public int Form
        {
            get => Data.Form;
            set
            {
                if (Data.Form == value)
                    return;
                Data.Form = (byte)value;
                RefreshAbilities();
                if (Abilities.Count != 0)
                    Data.RefreshAbility(Math.Min(AbilityIndex, Abilities.Count - 1));
                Data.CurrentLevel = (byte)level;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Abilities));
                OnPropertyChanged(nameof(AbilityIndex));
                Changed(true);
            }
        }

        public int AbilityIndex
        {
            get => Math.Max(0, Data.AbilityNumber >> 1);
            set
            {
                if (AbilityIndex == value || value < 0)
                    return;
                Data.RefreshAbility(value);
                OnPropertyChanged();
                Changed();
            }
        }

        public int CurrentLevel
        {
            get => level;
            set
            {
                if (level == value)
                    return;
                level = value;
                Data.CurrentLevel = (byte)value;
                OnPropertyChanged();
                Changed();
            }
        }

        public int Friendship { get => Data.CurrentFriendship; set => Set(value, p => p.CurrentFriendship, (p, v) => p.CurrentFriendship = (byte)v); }
        public int Item { get => Data.HeldItem; set => Set(value, p => p.HeldItem, (p, v) => p.HeldItem = v, true); }
        public int Nature { get => (int)Data.Nature; set => Set(value, p => (int)p.Nature, (p, v) => p.Nature = (Nature)v); }

        public string Nickname
        {
            get => Data.Nickname;
            set
            {
                if (Data.Nickname == value)
                    return;
                Data.SetNickname(value);
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsNicknamed));
                OnPropertyChanged(nameof(PKMTitle));
                Changed();
            }
        }

        public bool IsNicknamed
        {
            get => Data.IsNicknamed;
            set
            {
                if (Data.IsNicknamed == value)
                    return;
                if (!value)
                    Data.SetDefaultNickname();
                else
                    Data.IsNicknamed = true;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Nickname));
                OnPropertyChanged(nameof(PKMTitle));
                Changed();
            }
        }

        public bool IsShiny
        {
            get => Data.IsShiny;
            set
            {
                if (Data.IsShiny == value)
                    return;
                Data.SetIsShiny(value);
                OnPropertyChanged();
                Changed(true);
            }
        }

        #endregion

        #region Encuentro

        private GameVersion gameGroup;

        public int Version
        {
            get => (int)Data.Version;
            set
            {
                if ((int)Data.Version == value)
                    return;
                Data.Version = (GameVersion)value;
                OnPropertyChanged();
                var group = GameUtil.GetMetLocationVersionGroup((GameVersion)value);
                if (group != gameGroup)
                {
                    gameGroup = group;
                    RefreshMetLocations();
                    OnPropertyChanged(nameof(MetLocations));
                    OnPropertyChanged(nameof(EggLocations));
                    if (MetLocations.All(z => z.Value != Data.MetLocation) && MetLocations.Count != 0)
                        MetLocation = MetLocations[0].Value;
                    if (EggLocations.All(z => z.Value != Data.EggLocation) && EggLocations.Count != 0)
                        EggLocation = EggLocations[0].Value;
                }
                Changed();
            }
        }

        public int Ball
        {
            get => Data.Ball;
            set
            {
                if (Data.Ball == value)
                    return;
                Data.Ball = (byte)value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(BallSprite));
                Changed();
            }
        }

        public int MetLevel { get => Data.MetLevel; set => Set(value, p => p.MetLevel, (p, v) => p.MetLevel = (byte)v); }
        public int MetLocation { get => Data.MetLocation; set => Set(value, p => p.MetLocation, (p, v) => p.MetLocation = (ushort)v); }
        public int EggLocation { get => Data.EggLocation; set => Set(value, p => p.EggLocation, (p, v) => p.EggLocation = (ushort)v); }

        public DateTime MetDate
        {
            get => Data.MetDate?.ToDateTime(TimeOnly.MinValue) ?? new DateTime(2000, 1, 1);
            set
            {
                var d = DateOnly.FromDateTime(value);
                if (d == Data.MetDate)
                    return;
                Data.MetDate = d;
                OnPropertyChanged();
                Changed();
            }
        }

        public DateTime EggMetDate
        {
            get => Data.EggMetDate?.ToDateTime(TimeOnly.MinValue) ?? new DateTime(2000, 1, 1);
            set
            {
                var d = DateOnly.FromDateTime(value);
                if (d == Data.EggMetDate)
                    return;
                Data.EggMetDate = d;
                OnPropertyChanged();
                Changed();
            }
        }

        #endregion

        #region Movimientos

        public int Move1 { get => Data.Move1; set => Set(value, p => p.Move1, (p, v) => p.Move1 = (ushort)v); }
        public int Move2 { get => Data.Move2; set => Set(value, p => p.Move2, (p, v) => p.Move2 = (ushort)v); }
        public int Move3 { get => Data.Move3; set => Set(value, p => p.Move3, (p, v) => p.Move3 = (ushort)v); }
        public int Move4 { get => Data.Move4; set => Set(value, p => p.Move4, (p, v) => p.Move4 = (ushort)v); }

        public int PPUps1 { get => Data.Move1_PPUps; set => Set(value, p => p.Move1_PPUps, (p, v) => p.Move1_PPUps = v); }
        public int PPUps2 { get => Data.Move2_PPUps; set => Set(value, p => p.Move2_PPUps, (p, v) => p.Move2_PPUps = v); }
        public int PPUps3 { get => Data.Move3_PPUps; set => Set(value, p => p.Move3_PPUps, (p, v) => p.Move3_PPUps = v); }
        public int PPUps4 { get => Data.Move4_PPUps; set => Set(value, p => p.Move4_PPUps, (p, v) => p.Move4_PPUps = v); }

        public void SetAllPPUps(int value)
        {
            PPUps1 = PPUps2 = PPUps3 = PPUps4 = value;
        }

        #endregion

        #region Estadísticas

        public int MaxIV => Data.MaxIV;
        public int MaxEV => Data.MaxEV;

        public int IV_HP { get => Data.IV_HP; set => Set(value, p => p.IV_HP, (p, v) => p.IV_HP = v); }
        public int IV_ATK { get => Data.IV_ATK; set => Set(value, p => p.IV_ATK, (p, v) => p.IV_ATK = v); }
        public int IV_DEF { get => Data.IV_DEF; set => Set(value, p => p.IV_DEF, (p, v) => p.IV_DEF = v); }
        public int IV_SPA { get => Data.IV_SPA; set => Set(value, p => p.IV_SPA, (p, v) => p.IV_SPA = v); }
        public int IV_SPD { get => Data.IV_SPD; set => Set(value, p => p.IV_SPD, (p, v) => p.IV_SPD = v); }
        public int IV_SPE { get => Data.IV_SPE; set => Set(value, p => p.IV_SPE, (p, v) => p.IV_SPE = v); }

        public int EV_HP { get => Data.EV_HP; set => Set(value, p => p.EV_HP, (p, v) => p.EV_HP = v); }
        public int EV_ATK { get => Data.EV_ATK; set => Set(value, p => p.EV_ATK, (p, v) => p.EV_ATK = v); }
        public int EV_DEF { get => Data.EV_DEF; set => Set(value, p => p.EV_DEF, (p, v) => p.EV_DEF = v); }
        public int EV_SPA { get => Data.EV_SPA; set => Set(value, p => p.EV_SPA, (p, v) => p.EV_SPA = v); }
        public int EV_SPD { get => Data.EV_SPD; set => Set(value, p => p.EV_SPD, (p, v) => p.EV_SPD = v); }
        public int EV_SPE { get => Data.EV_SPE; set => Set(value, p => p.EV_SPE, (p, v) => p.EV_SPE = v); }

        public void MaxIVs()
        {
            var m = MaxIV;
            IV_HP = IV_ATK = IV_DEF = IV_SPA = IV_SPD = IV_SPE = m;
        }

        public void ClearEVs()
        {
            EV_HP = EV_ATK = EV_DEF = EV_SPA = EV_SPD = EV_SPE = 0;
        }

        #endregion

        #region Entrenador

        public string OT_Name
        {
            get => Data.OriginalTrainerName;
            set
            {
                if (Data.OriginalTrainerName == value)
                    return;
                Data.OriginalTrainerName = value;
                OnPropertyChanged();
                Changed();
            }
        }

        public string HT_Name
        {
            get => Data.HandlingTrainerName;
            set
            {
                if (Data.HandlingTrainerName == value)
                    return;
                Data.HandlingTrainerName = value;
                OnPropertyChanged();
                Changed();
            }
        }

        public int TID { get => Data.TID16; set => Set(value, p => p.TID16, (p, v) => p.TID16 = (ushort)v, true); }
        public int SID { get => Data.SID16; set => Set(value, p => p.SID16, (p, v) => p.SID16 = (ushort)v, true); }

        #endregion

        /// <summary> Llamar al salir del editor. </summary>
        public void Commit()
        {
            _legalityCts?.Cancel();
            Data.Heal();
            Data.RefreshChecksum();
        }

        private void RefreshForms()
        {
            var list = FormConverter.GetFormList(Data.Species, GameInfo.Strings.types, GameInfo.Strings.forms, GameInfo.GenderSymbolASCII, Data.Context);
            // Solo las formas que existen en el juego de la partida (más la actual, para no perderla).
            Forms = list.Length == 0
                ? new List<ComboItem> { new("(Normal)", 0) }
                : list.Select((z, i) => new ComboItem(string.IsNullOrWhiteSpace(z) ? "(Normal)" : z, i))
                      .Where(c => c.Value == Data.Form || GameFilter.IsAllowed(SAV, Data.Species, (byte)c.Value))
                      .ToList();
        }

        private void RefreshAbilities()
        {
            var list = GameInfo.FilteredSources.GetAbilityList(Data.PersonalInfo);
            Abilities = list.Select((z, i) => new ComboItem(z.Text, i)).ToList();
        }

        private void RefreshMetLocations()
        {
            MetLocations = GameInfo.GetLocationList(Data.Version, Data.Context).ToList();
            EggLocations = GameInfo.GetLocationList(Data.Version, Data.Context, true).ToList();
        }
    }
}
