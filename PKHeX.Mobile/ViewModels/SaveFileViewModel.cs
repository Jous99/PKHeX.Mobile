using System.Collections.Generic;
using System.Linq;
using PKHeX.Core;
using PKHeX.Mobile.Logic;

namespace PKHeX.ViewModels
{
    public class SaveFileViewModel : BaseViewModel
    {
        private PKM pane;
        private int c_box = -1;
        private int p_box = -1;

        public SaveFile SAV { get; private set; }

        /// <summary> Hay cambios sin guardar. </summary>
        public bool Dirty { get; set; }

        public List<ComboItem> BoxNames { get; private set; } = new();

        /// <summary> Contenido de la caja actual (se vuelca a la partida al cambiar de caja o guardar). </summary>
        public PKM[] BoxData { get; private set; } = System.Array.Empty<PKM>();

        public List<PKM> PartyData { get; private set; } = new();

        public void Initialize(SaveFile s)
        {
            SAV = s;
            Title = InfoUtil.GetProgramTitle(s);
            GameInfo.FilteredSources = new FilteredGameDataSource(s, GameInfo.Sources);
            PKHeX.Drawing.SpriteUtil.Initialize(s); // sprites "artwork" en Escarlata/Púrpura y Z-A

            if (s.HasBox)
            {
                // Lista nueva + notificación: el selector de caja se enlaza antes de Initialize.
                BoxNames = Enumerable.Range(0, s.BoxCount).Select(i =>
                {
                    // Algunas partidas traen nombres con bytes de relleno (\0, ￿...) que no se ven.
                    var raw = s is IBoxDetailNameRead r ? r.GetBoxName(i) : null;
                    var name = new string((raw ?? string.Empty)
                        .Where(c => !char.IsControl(c) && c != '￿' && c != '￾' && !char.IsSurrogate(c)).ToArray()).Trim();
                    return new ComboItem(name.Length == 0 ? $"Caja {i + 1}" : name, i);
                }).ToList();
                OnPropertyChanged(nameof(BoxNames));
                int box = s.CurrentBox;
                CurrentBox = box <= 0 ? 0 : box % s.BoxCount;
            }

            var party = s.PartyData.ToList();
            while (party.Count < 6)
                party.Add(s.BlankPKM);
            PartyData = party;
            OnPropertyChanged(nameof(PartyData));

            // Panel activo: el primer Pokémon del equipo, o uno de ejemplo.
            var first = party.FirstOrDefault(z => z.Species != 0);
            if (first != null)
            {
                Pane = first.Clone();
            }
            else
            {
                var pk = s.BlankPKM;
                pk.Species = 25;
                pk.Language = (byte)LanguageID.English;
                pk.CurrentLevel = 5;
                pk.Move1 = 84; // Impactrueno
                pk.PID = Util.Rand32();
                pk.SetDefaultNickname();
                pk.Heal();
                pk.RefreshChecksum();
                Pane = pk;
            }
        }

        public PKM Pane
        {
            get => pane;
            set
            {
                pane = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ShowdownText));
            }
        }

        public void UpdatePaneSprite()
        {
            OnPropertyChanged(nameof(Pane));
            OnPropertyChanged(nameof(ShowdownText));
        }

        public string ShowdownText => pane == null || pane.Species == 0 ? "(vacío)" : ShowdownParsing.GetShowdownText(pane);

        public int CurrentBox
        {
            get => c_box;
            set
            {
                if (SAV == null || !SAV.HasBox)
                    return;
                var count = SAV.BoxCount;
                value = ((value % count) + count) % count; // con vuelta
                if (!SetProperty(ref c_box, value))
                    return;
                ChangeBox(value);
            }
        }

        private void ChangeBox(int index)
        {
            if (p_box >= 0)
                SAV.SetBoxData(BoxData, p_box);
            SAV.CurrentBox = p_box = index;
            BoxData = SAV.GetBoxData(index);
            OnPropertyChanged(nameof(BoxData));
        }

        public void FinalizeExport()
        {
            if (p_box >= 0)
                SAV.SetBoxData(BoxData, p_box);
            if (SAV.HasParty)
                SAV.PartyData = PartyData;
        }
    }
}
