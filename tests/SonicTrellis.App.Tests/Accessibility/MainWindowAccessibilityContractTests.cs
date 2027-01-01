using System.Collections.ObjectModel;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml.Linq;
using SonicTrellis.App;
using SonicTrellis.App.Models;
using Xunit;

namespace SonicTrellis.App.Tests.Accessibility;

public sealed class MainWindowAccessibilityContractTests
{
    private static readonly XNamespace Presentation =
        "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly XNamespace Xaml =
        "http://schemas.microsoft.com/winfx/2006/xaml";

    private static XDocument LoadWindowMarkup()
    {
        var path = Path.Combine(
            AppContext.BaseDirectory,
            "TestAssets",
            "MainWindow.xaml");

        Assert.True(File.Exists(path), $"The copied WPF markup fixture was not found: {path}");
        return XDocument.Load(path);
    }

    private static XElement FindNamedElement(XDocument document, string name)
    {
        return Assert.Single(document.Descendants().Where(element =>
            (string?)element.Attribute(Xaml + "Name") == name));
    }

    [Fact]
    public void WindowHasATitleAndAnExplicitAccessibleName()
    {
        var document = LoadWindowMarkup();
        var window = Assert.IsType<XElement>(document.Root);

        Assert.Equal("SonicTrellis - Audio Converter", (string?)window.Attribute("Title"));
        Assert.Equal(
            "SonicTrellis audio converter",
            (string?)window.Attribute("AutomationProperties.Name"));
        Assert.Equal("640", (string?)window.Attribute("MinWidth"));
        Assert.Equal("440", (string?)window.Attribute("MinHeight"));
    }

    [Fact]
    public void EveryQueueActionButtonHasAnExplicitNonEmptyAutomationName()
    {
        var document = LoadWindowMarkup();
        var buttons = document.Descendants(Presentation + "Button").ToArray();

        Assert.Equal(3, buttons.Length);

        foreach (var button in buttons)
        {
            var name = (string?)button.Attribute("AutomationProperties.Name");
            Assert.False(string.IsNullOrWhiteSpace(name));
            Assert.False(string.IsNullOrWhiteSpace(
                (string?)button.Attribute("AutomationProperties.HelpText")));
        }
    }

    [Fact]
    public void AddFilesButtonHasAUsefulNameAndHelpText()
    {
        var button = FindNamedElement(LoadWindowMarkup(), "AddFilesButton");

        Assert.Equal(
            "Add audio files to the queue",
            (string?)button.Attribute("AutomationProperties.Name"));
        Assert.Equal(
            "Opens a file picker. You can select more than one audio file.",
            (string?)button.Attribute("AutomationProperties.HelpText"));
        Assert.Equal("_Add audio files...", (string?)button.Attribute("Content"));
    }

    [Fact]
    public void RemoveAndClearButtonsHaveActionSpecificNames()
    {
        var document = LoadWindowMarkup();
        var remove = FindNamedElement(document, "RemoveSelectedButton");
        var clear = FindNamedElement(document, "ClearQueueButton");

        Assert.Equal(
            "Remove selected audio files from the queue",
            (string?)remove.Attribute("AutomationProperties.Name"));
        Assert.Equal(
            "Clear the audio conversion queue",
            (string?)clear.Attribute("AutomationProperties.Name"));
        Assert.Equal(
            "Removes the selected files from this queue. It does not delete the original files.",
            (string?)remove.Attribute("AutomationProperties.HelpText"));
        Assert.Equal(
            "Removes every file from this queue. It does not delete the original files.",
            (string?)clear.Attribute("AutomationProperties.HelpText"));
        Assert.Equal("False", (string?)remove.Attribute("IsEnabled"));
        Assert.Equal("False", (string?)clear.Attribute("IsEnabled"));
    }

    [Fact]
    public void QueueListIsNamedDescribedAndSupportsExtendedSelection()
    {
        var queue = FindNamedElement(LoadWindowMarkup(), "QueueList");

        Assert.Equal(
            "Audio conversion queue",
            (string?)queue.Attribute("AutomationProperties.Name"));
        Assert.Equal(
            "Use the arrow keys to review files. Hold Control or Shift to select multiple files.",
            (string?)queue.Attribute("AutomationProperties.HelpText"));
        Assert.Equal("Extended", (string?)queue.Attribute("SelectionMode"));
    }

    [Fact]
    public void QueueLabelTargetsTheActualQueueControl()
    {
        var label = Assert.Single(LoadWindowMarkup().Descendants(Presentation + "Label"));

        Assert.Equal(
            "{Binding ElementName=QueueList}",
            (string?)label.Attribute("Target"));
        Assert.Equal(
            "_Files waiting in the conversion queue:",
            (string?)label.Attribute("Content"));
    }

    [Fact]
    public void QueueColumnsHaveReadableHeadingsAndBindToTheCorrectFileProperties()
    {
        var columns = LoadWindowMarkup()
            .Descendants(Presentation + "GridViewColumn")
            .ToArray();

        Assert.Equal(3, columns.Length);
        Assert.Collection(
            columns,
            column =>
            {
                Assert.Equal("File name", (string?)column.Attribute("Header"));
                Assert.Equal("{Binding FileName}", (string?)column.Attribute("DisplayMemberBinding"));
            },
            column =>
            {
                Assert.Equal("Format", (string?)column.Attribute("Header"));
                Assert.Equal("{Binding Format}", (string?)column.Attribute("DisplayMemberBinding"));
            },
            column =>
            {
                Assert.Equal("Folder", (string?)column.Attribute("Header"));
                Assert.Equal("{Binding Folder}", (string?)column.Attribute("DisplayMemberBinding"));
            });
    }

    [Fact]
    public void StatusTextIsNamedAndConfiguredAsAPoliteLiveRegion()
    {
        var status = FindNamedElement(LoadWindowMarkup(), "StatusText");

        Assert.Equal(
            "Queue status",
            (string?)status.Attribute("AutomationProperties.Name"));
        Assert.Equal(
            "Polite",
            (string?)status.Attribute("AutomationProperties.LiveSetting"));
        Assert.Equal("The queue is empty.", (string?)status.Attribute("Text"));
    }

    [Fact]
    public void FileMenuAndItsActionsHaveKeyboardMnemonics()
    {
        var document = LoadWindowMarkup();
        var menu = Assert.Single(document.Descendants(Presentation + "Menu"));
        var menuItems = document.Descendants(Presentation + "MenuItem")
            .Select(element => (string?)element.Attribute("Header"))
            .ToArray();

        Assert.Equal("Application menu", (string?)menu.Attribute("AutomationProperties.Name"));
        Assert.Contains("_File", menuItems);
        Assert.Contains("_Add audio files...", menuItems);
        Assert.Contains("E_xit", menuItems);
    }

    [Fact]
    public void CtrlOAndTheFileMenuUseTheSameOpenCommand()
    {
        var document = LoadWindowMarkup();
        var keyBinding = Assert.Single(document.Descendants(Presentation + "KeyBinding"));

        Assert.Equal("O", (string?)keyBinding.Attribute("Key"));
        Assert.Equal("Control", (string?)keyBinding.Attribute("Modifiers"));
        Assert.Contains("ApplicationCommands.Open", (string?)keyBinding.Attribute("Command"));

        var addMenuItem = Assert.Single(document.Descendants(Presentation + "MenuItem")
            .Where(element => (string?)element.Attribute("Header") == "_Add audio files..."));
        Assert.Contains(
            "ApplicationCommands.Open",
            (string?)addMenuItem.Attribute("Command"));
    }

    [Fact]
    public void InteractiveControlsAreNotExplicitlyRemovedFromKeyboardTabNavigation()
    {
        var document = LoadWindowMarkup();
        var interactive = document.Descendants()
            .Where(element => element.Name.LocalName is "Button" or "ListView");

        Assert.NotEmpty(interactive);
        Assert.All(interactive, element =>
            Assert.NotEqual("False", (string?)element.Attribute("IsTabStop")));
    }

    [Fact]
    public void MainWindowExposesRealAutomationPeersAndQueueActionsWork()
    {
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            try
            {
                RunWpfAssertions();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        })
        {
            IsBackground = true,
            Name = "SonicTrellis WPF accessibility test"
        };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        Assert.True(
            thread.Join(TimeSpan.FromSeconds(15)),
            "The WPF smoke test did not finish within 15 seconds. A dispatcher or window may be stuck.");

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private static void RunWpfAssertions()
    {
        var application = new App
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown
        };
        application.InitializeComponent();

        MainWindow? window = null;

        try
        {
            window = new MainWindow();
            window.Show();
            window.UpdateLayout();

            Assert.Equal(
                "SonicTrellis audio converter",
                AutomationProperties.GetName(window));

            var addButton = Assert.IsType<Button>(window.FindName("AddFilesButton"));
            var removeButton = Assert.IsType<Button>(window.FindName("RemoveSelectedButton"));
            var clearButton = Assert.IsType<Button>(window.FindName("ClearQueueButton"));
            var queueList = Assert.IsType<ListView>(window.FindName("QueueList"));
            var statusText = Assert.IsType<TextBlock>(window.FindName("StatusText"));

            Assert.Equal("Add audio files to the queue", AutomationProperties.GetName(addButton));
            Assert.Equal("Remove selected audio files from the queue", AutomationProperties.GetName(removeButton));
            Assert.Equal("Clear the audio conversion queue", AutomationProperties.GetName(clearButton));
            Assert.Equal(
                "Removes the selected files from this queue. It does not delete the original files.",
                AutomationProperties.GetHelpText(removeButton));
            Assert.Equal(
                "Removes every file from this queue. It does not delete the original files.",
                AutomationProperties.GetHelpText(clearButton));
            Assert.Equal("Audio conversion queue", AutomationProperties.GetName(queueList));
            Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(statusText));

            var addPeer = Assert.IsAssignableFrom<FrameworkElementAutomationPeer>(
                UIElementAutomationPeer.CreatePeerForElement(addButton));
            var queuePeer = Assert.IsAssignableFrom<FrameworkElementAutomationPeer>(
                UIElementAutomationPeer.CreatePeerForElement(queueList));

            Assert.Equal(AutomationControlType.Button, addPeer.GetAutomationControlType());
            Assert.IsAssignableFrom<IInvokeProvider>(addPeer.GetPattern(PatternInterface.Invoke));
            Assert.Equal(AutomationControlType.List, queuePeer.GetAutomationControlType());
            var selectionProvider = Assert.IsAssignableFrom<ISelectionProvider>(
                queuePeer.GetPattern(PatternInterface.Selection));
            Assert.True(selectionProvider.CanSelectMultiple);
            Assert.False(selectionProvider.IsSelectionRequired);

            var openBinding = Assert.Single(window.InputBindings.OfType<KeyBinding>()
                .Where(binding =>
                    binding.Key == Key.O && binding.Modifiers == ModifierKeys.Control));
            Assert.Same(ApplicationCommands.Open, openBinding.Command);
            Assert.Contains(window.CommandBindings, binding =>
                binding.Command == ApplicationCommands.Open);

            Assert.False(removeButton.IsEnabled);
            Assert.False(clearButton.IsEnabled);
            Assert.Equal("The queue is empty.", statusText.Text);

            var queueField = typeof(MainWindow).GetField(
                "_queue",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(queueField);

            var queue = Assert.IsType<ObservableCollection<QueuedAudioFile>>(
                queueField!.GetValue(window));

            var first = new QueuedAudioFile(Path.Combine(
                Path.GetTempPath(),
                "SonicTrellis UI smoke",
                "first track.mp3"));
            var second = new QueuedAudioFile(Path.Combine(
                Path.GetTempPath(),
                "SonicTrellis UI smoke",
                "second track.flac"));
            var third = new QueuedAudioFile(Path.Combine(
                Path.GetTempPath(),
                "SonicTrellis UI smoke",
                "third track.opus"));

            queue.Add(first);
            queue.Add(second);
            queue.Add(third);
            window.UpdateLayout();

            Assert.Equal(3, queueList.Items.Count);
            Assert.True(clearButton.IsEnabled);
            Assert.False(removeButton.IsEnabled);

            queueList.SelectedItems.Add(first);
            queueList.SelectedItems.Add(second);

            Assert.Equal(2, queueList.SelectedItems.Count);
            Assert.True(removeButton.IsEnabled);
            Assert.Equal(2, selectionProvider.GetSelection().Length);

            Assert.Same(addButton, Keyboard.Focus(addButton));
            Assert.True(addButton.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)));
            Assert.Same(removeButton, Keyboard.FocusedElement);
            Assert.True(removeButton.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)));
            Assert.Same(clearButton, Keyboard.FocusedElement);
            Assert.True(clearButton.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)));
            Assert.Same(queueList, Keyboard.FocusedElement);

            removeButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.Single(queue);
            Assert.Same(third, queue[0]);
            Assert.Empty(selectionProvider.GetSelection());
            Assert.Contains("Removed 2 audio files", statusText.Text);
            Assert.True(clearButton.IsEnabled);

            queueList.UnselectAll();
            Assert.False(removeButton.IsEnabled);

            clearButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.Empty(queue);
            Assert.Empty(queueList.Items);
            Assert.Contains("Cleared the queue. Removed 1 file", statusText.Text);
            Assert.False(clearButton.IsEnabled);
            Assert.False(removeButton.IsEnabled);
        }
        finally
        {
            window?.Close();
            application.Shutdown();
        }
    }
}
