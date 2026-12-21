using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using MuseDesktop.Core.Models;
using MuseDesktop.Core.Services;

namespace MuseDesktop.App.Views;

public sealed record ProfileEditorResult(
    ServiceId ServiceId,
    string Name,
    string AccentColor);

// Modal dialog untuk menambahkan profil akun Muse baru atau mengedit nama & warna badge profil yang ada.
public sealed partial class ProfileEditorWindow : Window
{
    private readonly List<(string Hex, Button Button)> _swatchButtons = [];
    private string _selectedColor;

    public ProfileEditorWindow()
        : this(existingProfile: null)
    {
    }

    public ProfileEditorWindow(AccountProfile? existingProfile = null)
    {
        InitializeComponent();

        var isEditMode = existingProfile is not null;
        _selectedColor = ProfileColorPalette.NormalizeColor(existingProfile?.AccentColor, ServiceId.Muse);

        if (isEditMode && existingProfile is not null)
        {
            Title = "Edit Muse Account";
            TitleText.Text = "Edit Muse Account";
            SubtitleText.Text = $"Update label or badge color for Muse ({existingProfile.FolderName}).";
            HeaderIcon.IconName = "pencil-edit-01";
            SaveButtonText.Text = "Save Changes";
            ProfileNameTextBox.Text = existingProfile.Name;
        }
        else
        {
            Title = "Add Muse Account";
            TitleText.Text = "Add Muse Account";
            SubtitleText.Text = "Each Muse account gets an isolated WebView2 profile under data\\profiles\\.";
            HeaderIcon.IconName = "add-01";
            SaveButtonText.Text = "Create Profile";
        }

        BuildColorSwatches();
        UpdateColorSelectionVisuals();

        Opened += (_, _) =>
        {
            ProfileNameTextBox.Focus();
            ProfileNameTextBox.SelectAll();
        };
    }

    private void BuildColorSwatches()
    {
        ColorSwatchPanel.Children.Clear();
        _swatchButtons.Clear();

        foreach (var hex in ProfileColorPalette.Swatches)
        {
            var swatchBrush = new SolidColorBrush(Color.Parse(hex));
            var dot = new Border
            {
                Width = 18,
                Height = 18,
                CornerRadius = new CornerRadius(9),
                Background = swatchBrush
            };

            var btn = new Button
            {
                Width = 28,
                Height = 28,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(14),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(2),
                BorderBrush = Brushes.Transparent,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Cursor = new Cursor(StandardCursorType.Hand),
                Content = dot
            };
            ToolTip.SetTip(btn, hex);

            var capturedHex = hex;
            btn.Click += (_, _) =>
            {
                _selectedColor = capturedHex;
                UpdateColorSelectionVisuals();
            };

            _swatchButtons.Add((hex, btn));
            ColorSwatchPanel.Children.Add(btn);
        }
    }

    private void UpdateColorSelectionVisuals()
    {
        var selectedRing = new SolidColorBrush(Color.Parse("#e6edf3"));
        foreach (var (hex, btn) in _swatchButtons)
        {
            btn.BorderBrush = hex.Equals(_selectedColor, StringComparison.OrdinalIgnoreCase)
                ? selectedRing
                : Brushes.Transparent;
        }
    }

    private void OnHeaderPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginMoveDrag(e);
    }

    private void OnNameTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            TrySubmit();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Close(null);
        }
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e) => TrySubmit();

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(null);

    private void TrySubmit()
    {
        try
        {
            var normalized = ProfileStore.NormalizeAndValidateName(ProfileNameTextBox.Text);
            ValidationErrorText.IsVisible = false;
            Close(new ProfileEditorResult(ServiceId.Muse, normalized, _selectedColor));
        }
        catch (ArgumentException ex)
        {
            ValidationErrorText.Text = ex.Message;
            ValidationErrorText.IsVisible = true;
            ProfileNameTextBox.Focus();
        }
    }
}
