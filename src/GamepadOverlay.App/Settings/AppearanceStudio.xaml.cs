using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GamepadOverlay.App.Controls;
using GamepadOverlay.Core.Appearance;
using Microsoft.Win32;

namespace GamepadOverlay.App.Settings;

public partial class AppearanceStudio : UserControl
{
    private readonly ObservableCollection<IndicatorKind> _orderItems = new();
    private AppearanceSettings? _settings;
    private bool _loading = true;

    public AppearanceStudio()
    {
        InitializeComponent();

        FontFamilyBox.ItemsSource = Fonts.SystemFontFamilies
            .Select(family => family.Source)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        PresetList.ItemsSource = AppearancePresets.Names;
        OrderList.ItemsSource = _orderItems;

        BindSlider(OverlayOpacityField, static (appearance, value) => appearance.OverlayOpacity = value);
        BindSlider(WidthField, static (appearance, value) => appearance.Width = value);
        BindSlider(HeightField, static (appearance, value) => appearance.Height = value);
        BindSlider(ScaleField, static (appearance, value) => appearance.Scale = value);
        BindSlider(BackgroundOpacityField, static (appearance, value) => appearance.BackgroundOpacity = value);
        BindSlider(BorderThicknessField, static (appearance, value) => appearance.BorderThickness = value);
        BindSlider(CornerRadiusField, static (appearance, value) => appearance.CornerRadius = value);
        BindSlider(ShadowOpacityField, static (appearance, value) => appearance.ShadowOpacity = value);
        BindSlider(ShadowBlurField, static (appearance, value) => appearance.ShadowBlur = value);
        BindSlider(ShadowDepthField, static (appearance, value) => appearance.ShadowDepth = value);
        BindSlider(FontSizeField, static (appearance, value) => appearance.FontSize = value);
        BindSlider(TextOpacityField, static (appearance, value) => appearance.TextOpacity = value);
        BindSlider(PaddingField, static (appearance, value) => appearance.Padding = value);
        BindSlider(SpacingField, static (appearance, value) => appearance.Spacing = value);

        BindColor(AccentColorField, static (appearance, color) => appearance.AccentColor = color);
        BindColor(PrimaryTextColorField, static (appearance, color) => appearance.PrimaryTextColor = color);
        BindColor(SecondaryTextColorField, static (appearance, color) => appearance.SecondaryTextColor = color);
        BindColor(FillColorField, static (appearance, color) => appearance.FillColor = color);
        BindColor(IndicatorBackgroundColorField, static (appearance, color) => appearance.IndicatorBackgroundColor = color);
        BindColor(BackgroundColorField, static (appearance, color) => appearance.BackgroundColor = color);
        BindColor(BorderColorField, static (appearance, color) => appearance.BorderColor = color);
        BindColor(ShadowColorField, static (appearance, color) => appearance.ShadowColor = color);
        BindColor(DisconnectedTextColorField, static (appearance, color) => appearance.DisconnectedTextColor = color);

        BindCombo<OverlayOrientation>(
            OrientationCombo,
            static (appearance, value) => appearance.OverlayOrientation = value);
        BindCombo<ContentAlignment>(
            ContentAlignmentCombo,
            static (appearance, value) => appearance.ContentAlignment = value);
        BindCombo<TextAlign>(
            TextAlignCombo,
            static (appearance, value) => appearance.TextAlign = value);
        BindCombo<FontWeightOption>(
            FontWeightCombo,
            static (appearance, value) => appearance.FontWeight = value);

        BindCheck(ShadowEnabledCheck, static (appearance, value) => appearance.ShadowEnabled = value);
        BindCheck(ShowLabelsCheck, static (appearance, value) => appearance.ShowLabels = value);
        BindCheck(ShowPercentagesCheck, static (appearance, value) => appearance.ShowPercentages = value);

        NoControllerTextBox.TextChanged += OnNoControllerTextChanged;
        NoValueTextBox.TextChanged += OnNoValueTextChanged;

        FontFamilyBox.SelectionChanged += OnFontFamilyCommitted;
        FontFamilyBox.LostFocus += OnFontFamilyCommitted;
        FontFamilyBox.KeyDown += OnFontFamilyKeyDown;

        ThrottleEditor.IndicatorChanged += OnIndicatorChanged;
        BrakeEditor.IndicatorChanged += OnIndicatorChanged;
        SteeringEditor.IndicatorChanged += OnIndicatorChanged;

        LayoutThrottleVisibleCheck.Checked += OnLayoutVisibilityChanged;
        LayoutThrottleVisibleCheck.Unchecked += OnLayoutVisibilityChanged;
        LayoutBrakeVisibleCheck.Checked += OnLayoutVisibilityChanged;
        LayoutBrakeVisibleCheck.Unchecked += OnLayoutVisibilityChanged;
        LayoutSteeringVisibleCheck.Checked += OnLayoutVisibilityChanged;
        LayoutSteeringVisibleCheck.Unchecked += OnLayoutVisibilityChanged;

        OrderList.SelectionChanged += (_, _) => UpdateOrderButtons();
        PresetList.SelectionChanged += OnPresetSelectionChanged;
        CustomProfileList.SelectionChanged += OnCustomSelectionChanged;
    }

    public event EventHandler? AppearanceChanged;

    public void Load(AppearanceSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        ReloadAll();
    }

    private void ReloadAll()
    {
        if (_settings is null)
        {
            return;
        }

        _loading = true;
        try
        {
            OverlayAppearance appearance = _settings.Current;

            OverlayOpacityField.Value = appearance.OverlayOpacity;
            WidthField.Value = appearance.Width;
            HeightField.Value = appearance.Height;
            ScaleField.Value = appearance.Scale;
            BackgroundOpacityField.Value = appearance.BackgroundOpacity;
            BorderThicknessField.Value = appearance.BorderThickness;
            CornerRadiusField.Value = appearance.CornerRadius;
            ShadowEnabledCheck.IsChecked = appearance.ShadowEnabled;
            ShadowOpacityField.Value = appearance.ShadowOpacity;
            ShadowBlurField.Value = appearance.ShadowBlur;
            ShadowDepthField.Value = appearance.ShadowDepth;
            NoControllerTextBox.Text = appearance.NoControllerText;
            NoValueTextBox.Text = appearance.NoValueText;
            DisconnectedTextColorField.Value = appearance.DisconnectedTextColor;

            AccentColorField.Value = appearance.AccentColor;
            PrimaryTextColorField.Value = appearance.PrimaryTextColor;
            SecondaryTextColorField.Value = appearance.SecondaryTextColor;
            FillColorField.Value = appearance.FillColor;
            IndicatorBackgroundColorField.Value = appearance.IndicatorBackgroundColor;
            BackgroundColorField.Value = appearance.BackgroundColor;
            BorderColorField.Value = appearance.BorderColor;
            ShadowColorField.Value = appearance.ShadowColor;

            FontFamilyBox.Text = appearance.FontFamily;
            FontSizeField.Value = appearance.FontSize;
            FontWeightCombo.SelectedItem = appearance.FontWeight;
            TextOpacityField.Value = appearance.TextOpacity;
            TextAlignCombo.SelectedItem = appearance.TextAlign;
            ShowLabelsCheck.IsChecked = appearance.ShowLabels;
            ShowPercentagesCheck.IsChecked = appearance.ShowPercentages;

            OrientationCombo.SelectedItem = appearance.OverlayOrientation;
            ContentAlignmentCombo.SelectedItem = appearance.ContentAlignment;
            PaddingField.Value = appearance.Padding;
            SpacingField.Value = appearance.Spacing;

            _orderItems.Clear();
            foreach (IndicatorKind kind in appearance.IndicatorOrder)
            {
                _orderItems.Add(kind);
            }

            OrderList.SelectedIndex = _orderItems.Count > 0 ? 0 : -1;

            LayoutThrottleVisibleCheck.IsChecked = appearance.Throttle.Visible;
            LayoutBrakeVisibleCheck.IsChecked = appearance.Brake.Visible;
            LayoutSteeringVisibleCheck.IsChecked = appearance.Steering.Visible;

            ThrottleEditor.SetIndicator(IndicatorKind.Throttle, appearance.Throttle);
            BrakeEditor.SetIndicator(IndicatorKind.Brake, appearance.Brake);
            SteeringEditor.SetIndicator(IndicatorKind.Steering, appearance.Steering);

            RefreshProfileLists();
        }
        finally
        {
            _loading = false;
        }

        UpdateOrderButtons();
        AppearanceChanged?.Invoke(this, EventArgs.Empty);
    }

    private void BindSlider(SliderField field, Action<OverlayAppearance, double> setter)
    {
        field.ValueChanged += (_, _) =>
        {
            if (_loading || _settings is null)
            {
                return;
            }

            setter(_settings.Current, field.Value);
            NotifyEdited();
        };
    }

    private void BindColor(ColorField field, Action<OverlayAppearance, RgbaColor> setter)
    {
        field.ValueChanged += (_, _) =>
        {
            if (_loading || _settings is null)
            {
                return;
            }

            setter(_settings.Current, field.Value);
            NotifyEdited();
        };
    }

    private void BindCombo<T>(ComboBox combo, Action<OverlayAppearance, T> setter)
        where T : struct, Enum
    {
        combo.ItemsSource = Enum.GetValues<T>();
        combo.SelectionChanged += (_, _) =>
        {
            if (_loading || _settings is null || combo.SelectedItem is not T value)
            {
                return;
            }

            setter(_settings.Current, value);
            NotifyEdited();
        };
    }

    private void BindCheck(CheckBox check, Action<OverlayAppearance, bool> setter)
    {
        check.Checked += (_, _) => ApplyCheck(check, setter);
        check.Unchecked += (_, _) => ApplyCheck(check, setter);
    }

    private void ApplyCheck(CheckBox check, Action<OverlayAppearance, bool> setter)
    {
        if (_loading || _settings is null)
        {
            return;
        }

        setter(_settings.Current, check.IsChecked == true);
        NotifyEdited();
    }

    private void OnNoControllerTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || _settings is null)
        {
            return;
        }

        _settings.Current.NoControllerText = NoControllerTextBox.Text;
        NotifyEdited();
    }

    private void OnNoValueTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || _settings is null)
        {
            return;
        }

        _settings.Current.NoValueText = NoValueTextBox.Text;
        NotifyEdited();
    }

    private void OnFontFamilyCommitted(object sender, RoutedEventArgs e)
    {
        CommitFontFamily();
    }

    private void OnFontFamilyKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
        {
            return;
        }

        e.Handled = true;
        CommitFontFamily();
    }

    private void CommitFontFamily()
    {
        if (_loading || _settings is null)
        {
            return;
        }

        string fontFamily = (FontFamilyBox.Text ?? string.Empty).Trim();
        if (fontFamily.Length == 0)
        {
            fontFamily = "Segoe UI";
        }

        if (string.Equals(_settings.Current.FontFamily, fontFamily, StringComparison.Ordinal))
        {
            return;
        }

        _settings.Current.FontFamily = fontFamily;
        NotifyEdited();
    }

    private void OnIndicatorChanged(object? sender, EventArgs e)
    {
        if (_loading || _settings is null)
        {
            return;
        }

        bool loading = _loading;
        _loading = true;
        try
        {
            LayoutThrottleVisibleCheck.IsChecked = _settings.Current.Throttle.Visible;
            LayoutBrakeVisibleCheck.IsChecked = _settings.Current.Brake.Visible;
            LayoutSteeringVisibleCheck.IsChecked = _settings.Current.Steering.Visible;
        }
        finally
        {
            _loading = loading;
        }

        NotifyEdited();
    }

    private void OnLayoutVisibilityChanged(object sender, RoutedEventArgs e)
    {
        if (_loading || _settings is null)
        {
            return;
        }

        bool throttle = LayoutThrottleVisibleCheck.IsChecked == true;
        bool brake = LayoutBrakeVisibleCheck.IsChecked == true;
        bool steering = LayoutSteeringVisibleCheck.IsChecked == true;

        _settings.Current.Throttle.Visible = throttle;
        _settings.Current.Brake.Visible = brake;
        _settings.Current.Steering.Visible = steering;

        bool loading = _loading;
        _loading = true;
        try
        {
            ThrottleEditor.SetVisibleSilently(throttle);
            BrakeEditor.SetVisibleSilently(brake);
            SteeringEditor.SetVisibleSilently(steering);
        }
        finally
        {
            _loading = loading;
        }

        NotifyEdited();
    }

    private void OnOrderUpClick(object sender, RoutedEventArgs e) => MoveOrder(-1);

    private void OnOrderDownClick(object sender, RoutedEventArgs e) => MoveOrder(1);

    private void MoveOrder(int delta)
    {
        if (_loading || _settings is null)
        {
            return;
        }

        int index = OrderList.SelectedIndex;
        int target = index + delta;
        if (index < 0 || target < 0 || target >= _orderItems.Count)
        {
            return;
        }

        (_orderItems[index], _orderItems[target]) = (_orderItems[target], _orderItems[index]);
        OrderList.SelectedIndex = target;
        _settings.Current.IndicatorOrder = _orderItems.ToList();
        NotifyEdited();
    }

    private void UpdateOrderButtons()
    {
        int index = OrderList.SelectedIndex;
        OrderUpButton.IsEnabled = index > 0;
        OrderDownButton.IsEnabled = index >= 0 && index < _orderItems.Count - 1;
    }

    private void NotifyEdited()
    {
        if (_settings is null)
        {
            return;
        }

        _settings.MarkCurrentEdited();
        UpdateActiveProfileLabel();
        AppearanceChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RefreshProfileLists()
    {
        if (_settings is null)
        {
            return;
        }

        string? active = _settings.ActiveProfileName;
        List<string> customNames = _settings.CustomProfiles
            .Where(profile => profile is not null && !string.IsNullOrWhiteSpace(profile.Name))
            .Select(profile => profile.Name)
            .ToList();

        CustomProfileList.ItemsSource = customNames;

        string? presetSelection = active is not null && AppearancePresets.IsBuiltInName(active)
            ? AppearancePresets.Names.FirstOrDefault(
                name => string.Equals(name, active, StringComparison.OrdinalIgnoreCase))
            : null;
        string? customSelection = active is null
            ? null
            : customNames.FirstOrDefault(
                name => string.Equals(name, active, StringComparison.OrdinalIgnoreCase));

        PresetList.SelectedItem = presetSelection;
        CustomProfileList.SelectedItem = customSelection;
        ProfileNameBox.Text = active ?? string.Empty;
        UpdateActiveProfileLabel();
    }

    private void UpdateActiveProfileLabel()
    {
        ActiveProfileText.Text = $"Active: {_settings?.ActiveProfileName ?? "Custom"}";
    }

    private void OnPresetSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || PresetList.SelectedItem is not string name)
        {
            return;
        }

        ProfileNameBox.Text = name;
        if (CustomProfileList.SelectedItem is not null)
        {
            bool loading = _loading;
            _loading = true;
            try
            {
                CustomProfileList.SelectedItem = null;
            }
            finally
            {
                _loading = loading;
            }
        }
    }

    private void OnCustomSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || CustomProfileList.SelectedItem is not string name)
        {
            return;
        }

        ProfileNameBox.Text = name;
        if (PresetList.SelectedItem is not null)
        {
            bool loading = _loading;
            _loading = true;
            try
            {
                PresetList.SelectedItem = null;
            }
            finally
            {
                _loading = loading;
            }
        }
    }

    private void OnApplyPresetClick(object sender, RoutedEventArgs e)
    {
        if (PresetList.SelectedItem is not string name)
        {
            ShowError("Choose a built-in preset first.");
            return;
        }

        ApplyNamedProfile(name);
    }

    private void OnApplyCustomClick(object sender, RoutedEventArgs e)
    {
        if (CustomProfileList.SelectedItem is not string name)
        {
            ShowError("Choose a custom profile first.");
            return;
        }

        ApplyNamedProfile(name);
    }

    private void ApplyNamedProfile(string name)
    {
        if (_settings is null)
        {
            return;
        }

        if (!_settings.ApplyProfile(name, out string error))
        {
            ShowError(error);
            return;
        }

        ReloadAll();
        ShowStatus($"Applied '{name}'.");
    }

    private void OnSaveProfileClick(object sender, RoutedEventArgs e)
    {
        if (_settings is null)
        {
            return;
        }

        string name = ProfileNameBox.Text.Trim();
        if (name.Length == 0)
        {
            ShowError("Enter a profile name.");
            ProfileNameBox.Focus();
            return;
        }

        if (name.Length > AppearanceProfile.MaxNameLength)
        {
            ShowError($"Profile names cannot be longer than {AppearanceProfile.MaxNameLength} characters.");
            ProfileNameBox.Focus();
            return;
        }

        AppearanceProfile profile;
        if (AppearancePresets.IsBuiltInName(name))
        {
            profile = _settings.CreateProfile(name);
        }
        else
        {
            profile = new AppearanceProfile
            {
                Name = name,
                Appearance = _settings.Current.Clone(),
                IsBuiltIn = false,
            };
            profile.Appearance.Normalize();
        }

        if (!_settings.AddOrReplaceProfile(profile, out string error))
        {
            ShowError(error);
            return;
        }

        _settings.ActiveProfileName = profile.Name;
        ReloadAll();
        ShowStatus($"Saved '{profile.Name}'.");
    }

    private void OnRenameProfileClick(object sender, RoutedEventArgs e)
    {
        if (_settings is null)
        {
            return;
        }

        if (CustomProfileList.SelectedItem is not string oldName)
        {
            ShowError("Select a custom profile to rename.");
            return;
        }

        string newName = ProfileNameBox.Text.Trim();
        if (!_settings.RenameProfile(oldName, newName, out string error))
        {
            ShowError(error);
            return;
        }

        ReloadAll();
        ShowStatus($"Renamed '{oldName}' to '{newName}'.");
    }

    private void OnDeleteProfileClick(object sender, RoutedEventArgs e)
    {
        if (_settings is null)
        {
            return;
        }

        if (CustomProfileList.SelectedItem is not string name)
        {
            ShowError("Select a custom profile to delete.");
            return;
        }

        MessageBoxResult result = MessageBox.Show(
            Window.GetWindow(this),
            $"Delete appearance profile '{name}'?",
            "GamepadOverlay",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        if (!_settings.RemoveProfile(name, out string error))
        {
            ShowError(error);
            return;
        }

        ReloadAll();
        ShowStatus($"Deleted '{name}'.");
    }

    private void OnRestoreDefaultClick(object sender, RoutedEventArgs e)
    {
        if (_settings is null)
        {
            return;
        }

        _settings.RestoreDefault();
        ReloadAll();
        ShowStatus("Restored the default appearance. Custom profiles were kept.");
    }

    private void OnImportProfileClick(object sender, RoutedEventArgs e)
    {
        if (_settings is null)
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "Import appearance profile",
            Filter = "Appearance profile (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false,
        };

        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
        {
            return;
        }

        string json;
        try
        {
            json = File.ReadAllText(dialog.FileName, Encoding.UTF8);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            ShowError($"Could not read '{Path.GetFileName(dialog.FileName)}'.");
            return;
        }

        if (!_settings.TryImportProfileJson(json, out AppearanceProfile? profile, out string error))
        {
            ShowError(error);
            return;
        }

        if (profile is null ||
            !_settings.AddOrReplaceProfile(profile, out error))
        {
            ShowError(profile is null ? "Profile JSON did not contain a profile." : error);
            return;
        }

        _settings.ApplyProfile(profile.Name, out string applyError);
        ReloadAll();
        if (!string.IsNullOrEmpty(applyError))
        {
            ShowError(applyError);
            return;
        }

        ShowStatus($"Imported '{profile.Name}'.");
    }

    private void OnExportProfileClick(object sender, RoutedEventArgs e)
    {
        if (_settings is null)
        {
            return;
        }

        string? name = CustomProfileList.SelectedItem as string
            ?? PresetList.SelectedItem as string
            ?? _settings.ActiveProfileName;

        string json;
        string suggestedName;
        if (name is not null &&
            _settings.TryExportProfileJson(name, out json, out _))
        {
            suggestedName = name;
        }
        else
        {
            AppearanceProfile current = _settings.CreateProfile(ProfileNameBox.Text);
            json = _settings.ExportProfileJson(current);
            suggestedName = current.Name;
        }

        var dialog = new SaveFileDialog
        {
            Title = "Export appearance profile",
            Filter = "Appearance profile (*.json)|*.json|All files (*.*)|*.*",
            DefaultExt = ".json",
            AddExtension = true,
            FileName = SanitizeFileName(suggestedName) + ".json",
        };

        if (dialog.ShowDialog(Window.GetWindow(this)) != true)
        {
            return;
        }

        try
        {
            File.WriteAllText(dialog.FileName, json, new UTF8Encoding(false));
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            ShowError($"Could not write '{Path.GetFileName(dialog.FileName)}'.");
            return;
        }

        ShowStatus($"Exported '{Path.GetFileName(dialog.FileName)}'.");
    }

    private void ShowStatus(string message)
    {
        PresetStatusText.Foreground = Brushes.DimGray;
        PresetStatusText.Text = message;
    }

    private void ShowError(string message)
    {
        PresetStatusText.Foreground = Brushes.Firebrick;
        PresetStatusText.Text = message;
    }

    private static string SanitizeFileName(string name)
    {
        string trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return "appearance-profile";
        }

        char[] invalid = Path.GetInvalidFileNameChars();
        var builder = new StringBuilder(trimmed.Length);
        foreach (char character in trimmed)
        {
            builder.Append(invalid.Contains(character) ? '_' : character);
        }

        string result = builder.ToString().Trim();
        return result.Length == 0 ? "appearance-profile" : result;
    }
}
