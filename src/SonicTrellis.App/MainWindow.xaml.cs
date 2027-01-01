using System.IO;
using System.Collections.ObjectModel;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using Microsoft.Win32;
using SonicTrellis.App.Models;

namespace SonicTrellis.App;

public partial class MainWindow : System.Windows.Window
{
    private readonly ObservableCollection<QueuedAudioFile> _queue = [];

    public MainWindow()
    {
        InitializeComponent();
        QueueList.ItemsSource = _queue;
        UpdateActionStates();
    }

    private void AddFiles_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        AddFiles();
    }

    private void Open_Executed(object sender, System.Windows.Input.ExecutedRoutedEventArgs e)
    {
        AddFiles();
    }

    private void AddFiles()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Add audio files to SonicTrellis",
            Filter = "Audio files|*.aac;*.ac3;*.aif;*.aiff;*.alac;*.ape;*.caf;*.dff;*.dsf;*.flac;*.m4a;*.m4b;*.mka;*.mp2;*.mp3;*.mpc;*.oga;*.ogg;*.opus;*.tta;*.wav;*.wma;*.wv|All files|*.*",
            FilterIndex = 1,
            CheckFileExists = true,
            Multiselect = true
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var knownPaths = new HashSet<string>(
            _queue.Select(item => item.FullPath),
            StringComparer.OrdinalIgnoreCase);

        var addedCount = 0;
        var skippedCount = 0;

        foreach (var selectedPath in dialog.FileNames)
        {
            try
            {
                var item = new QueuedAudioFile(selectedPath);
                if (!knownPaths.Add(item.FullPath))
                {
                    skippedCount++;
                    continue;
                }

                _queue.Add(item);
                addedCount++;
            }
            catch (Exception exception) when (
                exception is ArgumentException
                or IOException
                or NotSupportedException
                or System.Security.SecurityException)
            {
                skippedCount++;
            }
        }

        UpdateActionStates();

        var status = addedCount == 1
            ? "Added 1 audio file."
            : $"Added {addedCount} audio files.";

        if (skippedCount > 0)
        {
            status += $" Skipped {skippedCount} duplicate or inaccessible selection(s).";
        }

        status += $" The queue now contains {_queue.Count} file(s).";
        AnnounceStatus(status);
    }

    private void RemoveSelected_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var selectedItems = QueueList.SelectedItems
            .Cast<QueuedAudioFile>()
            .ToArray();

        foreach (var item in selectedItems)
        {
            _queue.Remove(item);
        }

        UpdateActionStates();
        AnnounceStatus(
            selectedItems.Length == 1
                ? "Removed 1 audio file from the queue."
                : $"Removed {selectedItems.Length} audio files from the queue. Queue contains {_queue.Count} file(s).");
    }

    private void ClearQueue_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        var removedCount = _queue.Count;
        _queue.Clear();
        UpdateActionStates();
        AnnounceStatus($"Cleared the queue. Removed {removedCount} file(s).");
    }

    private void QueueList_SelectionChanged(
        object sender,
        System.Windows.Controls.SelectionChangedEventArgs e)
    {
        UpdateActionStates();
    }

    private void UpdateActionStates()
    {
        RemoveSelectedButton.IsEnabled = QueueList.SelectedItems.Count > 0;
        ClearQueueButton.IsEnabled = _queue.Count > 0;
    }

    private void AnnounceStatus(string message)
    {
        StatusText.Text = message;

        var peer = UIElementAutomationPeer.FromElement(StatusText)
            ?? UIElementAutomationPeer.CreatePeerForElement(StatusText);

        peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    private void Exit_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        Close();
    }
}
