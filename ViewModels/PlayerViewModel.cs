using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace AlbionPacketInspector.ViewModels;

public sealed class PlayerViewModel : INotifyPropertyChanged
{
    // ── Player data ───────────────────────────────────────────────────────────

    private string _playerName = "";
    private string _guildName  = "";

    public string PlayerName
    {
        get => _playerName;
        private set
        {
            _playerName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Initials));
            OnPropertyChanged(nameof(AvatarBrush));
            OnPropertyChanged(nameof(HasPlayer));
            OnPropertyChanged(nameof(PlayerVisibility));
            OnPropertyChanged(nameof(NoPlayerVisibility));
        }
    }

    public string GuildName
    {
        get => _guildName;
        private set
        {
            _guildName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasGuild));
            OnPropertyChanged(nameof(GuildVisibility));
            OnPropertyChanged(nameof(NoGuildVisibility));
        }
    }

    // ── Derived display properties ────────────────────────────────────────────

    public bool HasPlayer => !string.IsNullOrEmpty(_playerName);
    public bool HasGuild  => !string.IsNullOrEmpty(_guildName);

    public Visibility PlayerVisibility   => HasPlayer ? Visibility.Visible   : Visibility.Collapsed;
    public Visibility NoPlayerVisibility => HasPlayer ? Visibility.Collapsed : Visibility.Visible;
    public Visibility GuildVisibility    => HasGuild  ? Visibility.Visible   : Visibility.Collapsed;
    public Visibility NoGuildVisibility  => HasPlayer && !HasGuild ? Visibility.Visible : Visibility.Collapsed;

    public string Initials => string.IsNullOrEmpty(_playerName) ? "?" : _playerName[0].ToString().ToUpper();

    public SolidColorBrush AvatarBrush
    {
        get
        {
            if (string.IsNullOrEmpty(_playerName))
                return new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44));

            Color[] palette =
            [
                Color.FromRgb(0xC0, 0x39, 0x2B),
                Color.FromRgb(0xE6, 0x7E, 0x22),
                Color.FromRgb(0x27, 0xAE, 0x60),
                Color.FromRgb(0x1A, 0xBC, 0x9C),
                Color.FromRgb(0x29, 0x80, 0xB9),
                Color.FromRgb(0x8E, 0x44, 0xAD),
                Color.FromRgb(0xD3, 0x54, 0x00),
                Color.FromRgb(0x16, 0xA0, 0x85),
            ];

            var index = Math.Abs(_playerName.GetHashCode()) % palette.Length;
            return new SolidColorBrush(palette[index]);
        }
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    public RelayCommand DestinyBoardCommand { get; }
    public RelayCommand DeathsCommand       { get; }
    public RelayCommand StatsCommand        { get; }

    // ── Constructor ───────────────────────────────────────────────────────────

    public PlayerViewModel()
    {
        DestinyBoardCommand = new RelayCommand(OpenDestinyBoard, () => HasPlayer);
        DeathsCommand       = new RelayCommand(() => { }, () => false);
        StatsCommand        = new RelayCommand(() => { }, () => false);
    }

    // ── Update from Join RSP (code 2) ─────────────────────────────────────────

    /// <summary>
    /// Extracts player name (key 2) and guild name (key 58) from the Join response.
    /// Called when a RSP packet with code 2 is received.
    /// </summary>
    public void UpdateFromJoin(Dictionary<byte, object> parameters)
    {
        PlayerName = parameters.TryGetValue(2, out var name) && name is string n && n.Length > 0
            ? n : "";

        GuildName = parameters.TryGetValue(58, out var guild) && guild is string g && g.Length > 0
            ? g : "";

        DestinyBoardCommand.RaiseCanExecuteChanged();
    }

    // ── Actions ───────────────────────────────────────────────────────────────

    private void OpenDestinyBoard()
    {
        // TODO: abrir DestinyBoard (ya implementado en Albion-App)
    }

    // ── INotifyPropertyChanged ────────────────────────────────────────────────

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
