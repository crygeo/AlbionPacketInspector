using System.Collections.Specialized;
using System.Windows;
using AlbionPacketInspector.Models;
using AlbionPacketInspector.ViewModels;

namespace AlbionPacketInspector;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    public MainWindow()
    {
        InitializeComponent();
        _vm = (MainViewModel)DataContext;

        // Auto-scroll: whenever a new packet is added, scroll to it if enabled
        _vm.Packets.CollectionChanged += OnPacketsChanged;
    }

    private void OnPacketsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_vm.AutoScroll) return;
        if (e.Action != NotifyCollectionChangedAction.Add) return;
        if (e.NewItems?[^1] is not PacketEntry last) return;

        PacketGrid.ScrollIntoView(last);
    }
}
