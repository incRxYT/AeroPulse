using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using AeroPulse.Models;
using AeroPulse.Services;
using AeroPulse.ViewModels;
using Microsoft.Win32;

namespace AeroPulse;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private readonly MediaSessionService _mediaSessionService = new();
    private readonly AudioVisualizerService _audioVisualizerService = new();
    private readonly LocalPlaybackService _localPlaybackService = new();
    private readonly VolumeService _volumeService = new();
    private DoubleAnimation? _diskSpinAnimation;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _mediaSessionService.SnapshotChanged += MediaSessionService_SnapshotChanged;
        _audioVisualizerService.LevelsChanged += AudioVisualizerService_LevelsChanged;
        _localPlaybackService.SnapshotChanged += LocalPlaybackService_SnapshotChanged;

        ApplyTheme(_viewModel.SelectedTheme);
        _viewModel.VolumePercent = _volumeService.GetVolumePercent();

        try
        {
            _audioVisualizerService.Start();
        }
        catch (Exception ex)
        {
            _viewModel.StatusMessage = $"Currently playing: visualizer unavailable ({ex.Message})";
        }

        try
        {
            await _mediaSessionService.InitializeAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"AeroPulse could not initialize the media session watcher.\n\n{ex.Message}", "AeroPulse");
        }
    }

    private void AudioVisualizerService_LevelsChanged(object? sender, IReadOnlyList<double> e)
    {
        Dispatcher.Invoke(() => _viewModel.UpdateVisualizer(e));
    }

    private void MediaSessionService_SnapshotChanged(object? sender, TrackSnapshot e)
    {
        if (_localPlaybackService.IsActive)
        {
            return;
        }

        Dispatcher.Invoke(() =>
        {
            _viewModel.Apply(e);
            UpdateDiskSpin(e.IsPlaying);
        });
    }

    private void LocalPlaybackService_SnapshotChanged(object? sender, TrackSnapshot e)
    {
        Dispatcher.Invoke(() =>
        {
            _viewModel.Apply(e);
            _viewModel.ReplaceRecentTracks(_localPlaybackService.TrackDisplayNames);
            UpdateDiskSpin(e.IsPlaying);
        });
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _mediaSessionService.Dispose();
        _audioVisualizerService.Dispose();
        _localPlaybackService.Dispose();
        _volumeService.Dispose();
    }

    private async void PreviousButton_Click(object sender, RoutedEventArgs e)
    {
        if (_localPlaybackService.IsActive)
        {
            _localPlaybackService.PlayPrevious();
            return;
        }

        await _mediaSessionService.PreviousAsync();
    }

    private async void PlayPauseButton_Click(object sender, RoutedEventArgs e)
    {
        if (_localPlaybackService.IsActive)
        {
            _localPlaybackService.TogglePlayPause();
            return;
        }

        await _mediaSessionService.TogglePlayPauseAsync();
    }

    private async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        if (_localPlaybackService.IsActive)
        {
            _localPlaybackService.PlayNext();
            return;
        }

        await _mediaSessionService.NextAsync();
    }

    private async void UploadButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Multiselect = true,
            Filter = "Audio Files|*.mp3;*.wav;*.flac;*.ogg;*.m4a;*.aac;*.wma|All Files|*.*"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        _viewModel.ClearRecentTracks();
        _localPlaybackService.LoadFiles(dialog.FileNames);
        await _mediaSessionService.RefreshAsync();
    }

    private async void RefreshText_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_localPlaybackService.IsActive)
        {
            _localPlaybackService.Refresh();
            return;
        }

        await _mediaSessionService.RefreshAsync();
    }

    private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded)
        {
            return;
        }

        _volumeService.SetVolumePercent(e.NewValue);
        _viewModel.VolumePercent = _volumeService.GetVolumePercent();
    }

    private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || ThemeComboBox.SelectedItem is not string theme)
        {
            return;
        }

        _viewModel.SelectedTheme = theme;
        ApplyTheme(theme);
    }

    private void ApplyTheme(string theme)
    {
        var palette = theme switch
        {
            "Ocean" => new ThemePalette("#122C3B", "#1A2D33", "#5C9AB5", "#39A8D6", "#7DDEFF", "#5CC8E8", "#38E0FF"),
            "Sunset" => new ThemePalette("#3B1F12", "#33241D", "#B5755C", "#D66C39", "#FFC37D", "#E8995C", "#FFB438"),
            _ => new ThemePalette("#253B12", "#2A311F", "#749B5C", "#26A62B", "#84FF79", "#6AE664", "#1CFF1C")
        };

        SetBrush("WindowBaseBrush", palette.WindowBase);
        SetBrush("OuterFrameBrush", palette.OuterFrame);
        SetBrush("OuterBorderBrush", palette.OuterBorder);
        SetBrush("AccentBorderBrush", palette.AccentBorder);
        SetBrush("AccentFillBrush", palette.AccentFill);
        SetBrush("AccentHighlightBrush", palette.AccentHighlight);
        SetBrush("AccentLowBrush", palette.AccentLow);
        SetBrush("VisualizerBrush", palette.Visualizer);
    }

    private void SetBrush(string key, string color)
    {
        Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    }

    private void UpdateDiskSpin(bool isPlaying)
    {
        if (isPlaying)
        {
            _diskSpinAnimation ??= new DoubleAnimation
            {
                From = 0,
                To = 360,
                Duration = TimeSpan.FromSeconds(2.2),
                RepeatBehavior = RepeatBehavior.Forever
            };

            DiskRotateTransform.BeginAnimation(RotateTransform.AngleProperty, _diskSpinAnimation);
            return;
        }

        DiskRotateTransform.BeginAnimation(RotateTransform.AngleProperty, null);
    }

    private sealed record ThemePalette(
        string WindowBase,
        string OuterFrame,
        string OuterBorder,
        string AccentBorder,
        string AccentHighlight,
        string AccentLow,
        string Visualizer)
    {
        public string AccentFill => AccentBorder;
    }
}
