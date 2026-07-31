using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ASCIIWallpaperStudio.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private const int DebounceMilliseconds = 200;

    private readonly IAsciiPipeline _pipeline;
    private readonly IStorageProvider _storageProvider;

    private string? _currentImagePath;
    private CancellationTokenSource? _pendingCts;

    [ObservableProperty]
    private Bitmap? _sourceImage;

    [ObservableProperty]
    private Bitmap? _asciiPreview;

    [ObservableProperty]
    private string _statusMessage = "Open an image to generate an ASCII wallpaper preview.";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private int _columns = PipelineOptions.Default.Columns;

    [ObservableProperty]
    private float _contrast = PipelineOptions.Default.Contrast;

    [ObservableProperty]
    private float _brightness = PipelineOptions.Default.Brightness;

    [ObservableProperty]
    private float _gamma = PipelineOptions.Default.Gamma;

    [ObservableProperty]
    private float _sharpenAmount = PipelineOptions.Default.SharpenAmount;

    [ObservableProperty]
    private AsciiCharacterSet _selectedCharacterSet = AsciiCharacterSet.Classic;

    [ObservableProperty]
    private Color _textColor = Colors.White;

    [ObservableProperty]
    private Color _backgroundColor = Colors.Black;

    public IReadOnlyList<AsciiCharacterSet> CharacterSetPresets => AsciiCharacterSet.Presets;

    public MainWindowViewModel(IAsciiPipeline pipeline, IStorageProvider storageProvider)
    {
        _pipeline = pipeline;
        _storageProvider = storageProvider;
    }

    [RelayCommand]
    private async Task PickImageAsync()
    {
        if (IsBusy)
        {
            return;
        }

        var files = await _storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose an image",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Images") { Patterns = ["*.png", "*.jpg", "*.jpeg"] }],
        });

        if (files.Count == 0)
        {
            return;
        }

        var path = files[0].Path.LocalPath;

        _pendingCts?.Cancel();
        _pendingCts?.Dispose();
        _pendingCts = null;

        try
        {
            SourceImage = new Bitmap(path);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to load image: {ex.Message}";
            return;
        }

        _currentImagePath = path;
        await ConvertAsync(path, CancellationToken.None);
    }

    partial void OnColumnsChanged(int value) => ScheduleConversion();

    partial void OnContrastChanged(float value) => ScheduleConversion();

    partial void OnBrightnessChanged(float value) => ScheduleConversion();

    partial void OnGammaChanged(float value) => ScheduleConversion();

    partial void OnSharpenAmountChanged(float value) => ScheduleConversion();

    partial void OnSelectedCharacterSetChanged(AsciiCharacterSet value) => ScheduleConversion();

    partial void OnTextColorChanged(Color value) => ScheduleConversion();

    partial void OnBackgroundColorChanged(Color value) => ScheduleConversion();

    private void ScheduleConversion()
    {
        if (_currentImagePath is null)
        {
            return;
        }

        _pendingCts?.Cancel();
        _pendingCts?.Dispose();
        var cts = new CancellationTokenSource();
        _pendingCts = cts;

        _ = DebounceAndConvertAsync(_currentImagePath, cts.Token);
    }

    private async Task DebounceAndConvertAsync(string path, CancellationToken token)
    {
        try
        {
            await Task.Delay(DebounceMilliseconds, token);
            await ConvertAsync(path, token);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer change — not a failure.
        }
    }

    private async Task ConvertAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Converting...";

            var options = BuildOptions();
            var pngBytes = await _pipeline.RunAsync(path, options, cancellationToken);

            using var stream = new MemoryStream(pngBytes);
            AsciiPreview = new Bitmap(stream);

            StatusMessage = $"Done ({options.Columns} columns, {options.CharacterSet.Name} charset).";
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer change — not a failure, leave StatusMessage as-is.
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private PipelineOptions BuildOptions() => PipelineOptions.Default with
    {
        Columns = Columns,
        CharacterSet = SelectedCharacterSet,
        Contrast = Contrast,
        Brightness = Brightness,
        Gamma = Gamma,
        SharpenAmount = SharpenAmount,
        TextColor = new RgbaColor(TextColor.R, TextColor.G, TextColor.B, TextColor.A),
        BackgroundColor = new RgbaColor(BackgroundColor.R, BackgroundColor.G, BackgroundColor.B, BackgroundColor.A),
    };
}
