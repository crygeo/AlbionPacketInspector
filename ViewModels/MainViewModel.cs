using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using AlbionPacketInspector.Handlers;
using AlbionPacketInspector.Models;
using LibAlbionProtocol.Parsing;
using LibNetWork.Networking;

namespace AlbionPacketInspector.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    // ── Storage ───────────────────────────────────────────────────────────────

    private readonly List<PacketEntry> _allPackets = new();
    private const int MaxPackets = 10_000;
    private const int TrimCount  = 500;

    public ObservableCollection<PacketEntry> Packets { get; } = new();

    // ── Filter ────────────────────────────────────────────────────────────────

    private string _nameFilter = "";
    private PacketTypeFilter _typeFilter = PacketTypeFilter.All;

    public string NameFilter
    {
        get => _nameFilter;
        set { _nameFilter = value; OnPropertyChanged(); RebuildView(); }
    }

    public bool FilterAll
    {
        get => _typeFilter == PacketTypeFilter.All;
        set { if (value) SetTypeFilter(PacketTypeFilter.All); }
    }

    public bool FilterEvents
    {
        get => _typeFilter == PacketTypeFilter.Events;
        set { if (value) SetTypeFilter(PacketTypeFilter.Events); }
    }

    public bool FilterRequests
    {
        get => _typeFilter == PacketTypeFilter.Requests;
        set { if (value) SetTypeFilter(PacketTypeFilter.Requests); }
    }

    public bool FilterResponses
    {
        get => _typeFilter == PacketTypeFilter.Responses;
        set { if (value) SetTypeFilter(PacketTypeFilter.Responses); }
    }

    private void SetTypeFilter(PacketTypeFilter f)
    {
        _typeFilter = f;
        OnPropertyChanged(nameof(FilterAll));
        OnPropertyChanged(nameof(FilterEvents));
        OnPropertyChanged(nameof(FilterRequests));
        OnPropertyChanged(nameof(FilterResponses));
        RebuildView();
    }

    // ── Selection & detail ────────────────────────────────────────────────────

    private PacketEntry? _selectedPacket;

    public PacketEntry? SelectedPacket
    {
        get => _selectedPacket;
        set
        {
            _selectedPacket = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ParameterDetail));
            ((RelayCommand)SaveCommand).RaiseCanExecuteChanged();
        }
    }

    public string ParameterDetail => _selectedPacket is { } p
        ? $"[{p.Time:HH:mm:ss.fff}]  {p.PacketType}  {p.Code}  {p.Name}\n\n{p.ParameterText}"
        : "";

    // ── Status & auto-scroll ──────────────────────────────────────────────────

    private bool _isCapturing;
    private int  _totalReceived;
    private bool _autoScroll = true;

    public bool IsCapturing
    {
        get => _isCapturing;
        private set
        {
            _isCapturing = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
            ((RelayCommand)StartCommand).RaiseCanExecuteChanged();
            ((RelayCommand)StopCommand).RaiseCanExecuteChanged();
        }
    }

    public bool AutoScroll
    {
        get => _autoScroll;
        set { _autoScroll = value; OnPropertyChanged(); }
    }

    public string StatusText => IsCapturing
        ? $"Capturando  ·  {_totalReceived:N0} recibidos  ·  {Packets.Count:N0} visibles"
        : $"Detenido  ·  {_totalReceived:N0} recibidos  ·  {Packets.Count:N0} visibles";

    // ── Player profile ────────────────────────────────────────────────────────

    public PlayerViewModel PlayerViewModel { get; } = new();

    // ── Network ───────────────────────────────────────────────────────────────

    private NetworkManager? _networkManager;

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand StartCommand { get; }
    public ICommand StopCommand  { get; }
    public ICommand ClearCommand { get; }
    public ICommand SaveCommand  { get; }

    // ── Constructor ───────────────────────────────────────────────────────────

    public MainViewModel()
    {
        StartCommand = new RelayCommand(StartCapture, () => !IsCapturing);
        StopCommand  = new RelayCommand(StopCapture,  () => IsCapturing);
        ClearCommand = new RelayCommand(ClearPackets);
        SaveCommand  = new RelayCommand(SaveSelected, () => SelectedPacket != null);
    }

    // ── Capture lifecycle ─────────────────────────────────────────────────────

    private void StartCapture()
    {
        var parser = new AlbionParser();

        parser.AddHandler(new UiEventHandler(PushPacket));
        parser.AddHandler(new UiRequestHandler(PushPacket));
        parser.AddHandler(new UiResponseHandler(PushPacket));

        var provider = new SharpPcapPacketProvider(parser, new AlbionServerFilter());
        _networkManager = new NetworkManager(provider);
        _networkManager.Start();

        IsCapturing = true;
    }

    private void StopCapture()
    {
        _networkManager?.Stop();
        _networkManager = null;
        IsCapturing = false;
    }

    // ── Packet ingestion (called from network thread) ─────────────────────────

    private void PushPacket(PacketEntry entry)
    {
        Application.Current.Dispatcher.InvokeAsync(() =>
        {
            if (_allPackets.Count >= MaxPackets)
                _allPackets.RemoveRange(0, TrimCount);

            _allPackets.Add(entry);
            _totalReceived++;

            // Join RSP (code 2) → actualizar perfil del jugador
            if (entry.PacketType == "RSP" && entry.Code == 2)
                PlayerViewModel.UpdateFromJoin(entry.RawParameters);

            if (Matches(entry))
            {
                if (Packets.Count >= MaxPackets)
                    Packets.RemoveAt(0);

                Packets.Add(entry);
            }

            OnPropertyChanged(nameof(StatusText));
        });
    }

    // ── Filtering ─────────────────────────────────────────────────────────────

    private bool Matches(PacketEntry e)
    {
        if (_typeFilter == PacketTypeFilter.Events    && e.PacketType != "EVT") return false;
        if (_typeFilter == PacketTypeFilter.Requests  && e.PacketType != "REQ") return false;
        if (_typeFilter == PacketTypeFilter.Responses && e.PacketType != "RSP") return false;

        if (!string.IsNullOrWhiteSpace(_nameFilter))
        {
            var filter = _nameFilter.Trim();
            if (!e.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                !e.Code.ToString().Contains(filter))
                return false;
        }

        return true;
    }

    private void RebuildView()
    {
        Packets.Clear();
        foreach (var entry in _allPackets.Where(Matches))
            Packets.Add(entry);

        OnPropertyChanged(nameof(StatusText));
    }

    // ── Clear ─────────────────────────────────────────────────────────────────

    private void ClearPackets()
    {
        _allPackets.Clear();
        Packets.Clear();
        _totalReceived = 0;
        SelectedPacket = null;
        OnPropertyChanged(nameof(StatusText));
    }

    // ── Save ──────────────────────────────────────────────────────────────────

    private void SaveSelected()
    {
        if (SelectedPacket is not { } entry) return;

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title       = "Guardar paquete",
            FileName    = $"{entry.PacketType}_{entry.Code}_{entry.Name}_{entry.Time:yyyyMMdd_HHmmss}",
            DefaultExt  = ".json",
            Filter      = "JSON (*.json)|*.json|Texto (*.txt)|*.txt|Todos (*.*)|*.*"
        };

        if (dialog.ShowDialog() != true) return;

        var ext = System.IO.Path.GetExtension(dialog.FileName).ToLowerInvariant();

        if (ext == ".txt")
        {
            File.WriteAllText(dialog.FileName,
                $"[{entry.Time:yyyy-MM-dd HH:mm:ss.fff}]  {entry.PacketType}  {entry.Code}  {entry.Name}\n\n" +
                entry.ParameterText);
        }
        else
        {
            var data = new
            {
                time       = entry.Time.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                type       = entry.PacketType,
                code       = entry.Code,
                name       = entry.Name,
                parameters = entry.RawParameters.ToDictionary(
                    kv => kv.Key.ToString(),
                    kv => PacketFormatHelper.FormatValue(kv.Value))
            };

            var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(dialog.FileName, json);
        }
    }

    // ── INotifyPropertyChanged ────────────────────────────────────────────────

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
