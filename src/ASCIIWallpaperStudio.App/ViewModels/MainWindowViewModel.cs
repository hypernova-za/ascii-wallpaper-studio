using System.Reflection;
using ASCIIWallpaperStudio.App.Imaging;
using ASCIIWallpaperStudio.App.Services;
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

    public string VersionText { get; } = $"v{Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0"}";

    public string CopyrightText { get; } = $"© {DateTime.Now.Year} n5x";

    private readonly IAsciiPipeline _pipeline;
    private readonly IStorageProvider _storageProvider;
    private readonly IImageLoader _imageLoader;
    private readonly IPreviewWindowService _previewWindowService;

    private string? _currentImagePath;
    private CancellationTokenSource? _pendingCts;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSourceImageEmpty))]
    private Bitmap? _sourceImage;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ShowPreviewCommand))]
    private Bitmap? _asciiPreview;

    [ObservableProperty]
    private string _statusMessage = "Open an image to generate an ASCII wallpaper preview.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveImageCommand))]
    [NotifyCanExecuteChangedFor(nameof(ShowPreviewCommand))]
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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsMonochromeMode))]
    private ColorMode _selectedColorMode = ColorMode.Rgb;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWallpaperModeActive))]
    [NotifyPropertyChangedFor(nameof(IsCustomResolution))]
    [NotifyPropertyChangedFor(nameof(IsManualCropActive))]
    [NotifyPropertyChangedFor(nameof(EffectiveTargetWidth))]
    [NotifyPropertyChangedFor(nameof(EffectiveTargetHeight))]
    [NotifyPropertyChangedFor(nameof(EffectiveTargetAspectRatio))]
    private WallpaperResolution _selectedResolution = WallpaperResolution.None;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EffectiveTargetWidth))]
    [NotifyPropertyChangedFor(nameof(EffectiveTargetAspectRatio))]
    private int _customWidth = 1920;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EffectiveTargetHeight))]
    [NotifyPropertyChangedFor(nameof(EffectiveTargetAspectRatio))]
    private int _customHeight = 1080;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsManualCropActive))]
    private CropMode _selectedCropMode = CropMode.Fill;

    [ObservableProperty]
    private NormalizedRect _manualCropRect = NormalizedRect.FullFrame;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveImageCommand))]
    private byte[]? _lastRenderedPng;

    public IReadOnlyList<AsciiCharacterSet> CharacterSetPresets => AsciiCharacterSet.Presets;

    public IReadOnlyList<WallpaperResolution> ResolutionOptions { get; } =
        [WallpaperResolution.None, .. WallpaperResolution.Presets, WallpaperResolution.Custom];

    public IReadOnlyList<CropMode> CropModeOptions { get; } = Enum.GetValues<CropMode>();

    public IReadOnlyList<ColorMode> ColorModeOptions { get; } = Enum.GetValues<ColorMode>();

    public bool IsSourceImageEmpty => SourceImage is null;

    public bool IsMonochromeMode => SelectedColorMode == ColorMode.Monochrome;

    public bool IsWallpaperModeActive => SelectedResolution != WallpaperResolution.None;

    public bool IsCustomResolution => SelectedResolution == WallpaperResolution.Custom;

    public bool IsManualCropActive => IsWallpaperModeActive && SelectedCropMode == CropMode.Manual;

    public int EffectiveTargetWidth => IsCustomResolution ? CustomWidth : SelectedResolution.Width;

    public int EffectiveTargetHeight => IsCustomResolution ? CustomHeight : SelectedResolution.Height;

    public double EffectiveTargetAspectRatio => EffectiveTargetHeight > 0 ? (double)EffectiveTargetWidth / EffectiveTargetHeight : 1.0;

    public MainWindowViewModel(IAsciiPipeline pipeline, IStorageProvider storageProvider, IImageLoader imageLoader, IPreviewWindowService previewWindowService)
    {
        _pipeline = pipeline;
        _storageProvider = storageProvider;
        _imageLoader = imageLoader;
        _previewWindowService = previewWindowService;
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
            FileTypeFilter = [new FilePickerFileType("Images") { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.bmp", "*.gif", "*.webp", "*.tif", "*.tiff"] }],
        });

        if (files.Count == 0)
        {
            return;
        }

        await LoadImageAsync(files[0].Path.LocalPath);
    }

    [RelayCommand(CanExecute = nameof(CanSaveImage))]
    private async Task SaveImageAsync()
    {
        var file = await _storageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save ASCII Wallpaper",
            SuggestedFileName = "ascii-wallpaper.png",
            DefaultExtension = "png",
            FileTypeChoices = [new FilePickerFileType("PNG Image") { Patterns = ["*.png"] }],
        });

        if (file is null)
        {
            return;
        }

        try
        {
            await File.WriteAllBytesAsync(file.Path.LocalPath, LastRenderedPng!);
            StatusMessage = $"Saved to {file.Path.LocalPath}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to save: {ex.Message}";
        }
    }

    private bool CanSaveImage => LastRenderedPng is not null && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanShowPreview))]
    private void ShowPreview() => _previewWindowService.ShowPreview(AsciiPreview!, BackgroundColor);

    private bool CanShowPreview => AsciiPreview is not null && !IsBusy;

    [RelayCommand]
    private void ResetSettings()
    {
        Columns = PipelineOptions.Default.Columns;
        Contrast = PipelineOptions.Default.Contrast;
        Brightness = PipelineOptions.Default.Brightness;
        Gamma = PipelineOptions.Default.Gamma;
        SharpenAmount = PipelineOptions.Default.SharpenAmount;
        SelectedCharacterSet = AsciiCharacterSet.Classic;
        TextColor = Colors.White;
        BackgroundColor = Colors.Black;
        SelectedColorMode = ColorMode.Rgb;
        SelectedResolution = WallpaperResolution.None;
        CustomWidth = 1920;
        CustomHeight = 1080;
        SelectedCropMode = CropMode.Fill;
        ManualCropRect = NormalizedRect.FullFrame;
    }

    /// <summary>Loads an image from disk into both the Source Image preview and the pipeline. Shared by the
    /// file picker and drag-and-drop so neither duplicates the cancel/preview/reseed/convert sequence.</summary>
    public async Task LoadImageAsync(string path)
    {
        if (IsBusy)
        {
            return;
        }

        _pendingCts?.Cancel();
        _pendingCts?.Dispose();
        _pendingCts = null;

        try
        {
            SourceImage = await LoadPreviewBitmapAsync(path);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to load image: {ex.Message}";
            return;
        }

        if (SelectedCropMode == CropMode.Manual)
        {
            ReseedManualCropRect();
        }

        _currentImagePath = path;
        await ConvertAsync(path, CancellationToken.None);
    }

    private async Task<Bitmap> LoadPreviewBitmapAsync(string path)
    {
        try
        {
            return new Bitmap(path); // fast path: covers PNG/JPEG/BMP/GIF/WEBP via SkiaSharp's SKCodec
        }
        catch (Exception)
        {
            // SKCodec has no TIFF support even though ImageSharp (and therefore the pipeline itself) decodes
            // it fine -- fall back to the same loader the pipeline uses.
            var decoded = await _imageLoader.LoadAsync(path);
            return DecodedImageBitmapFactory.ToWriteableBitmap(decoded);
        }
    }

    partial void OnColumnsChanged(int value) => ScheduleConversion();

    partial void OnContrastChanged(float value) => ScheduleConversion();

    partial void OnBrightnessChanged(float value) => ScheduleConversion();

    partial void OnGammaChanged(float value) => ScheduleConversion();

    partial void OnSharpenAmountChanged(float value) => ScheduleConversion();

    partial void OnSelectedCharacterSetChanged(AsciiCharacterSet value) => ScheduleConversion();

    partial void OnTextColorChanged(Color value) => ScheduleConversion();

    partial void OnBackgroundColorChanged(Color value) => ScheduleConversion();

    partial void OnSelectedColorModeChanged(ColorMode value) => ScheduleConversion();

    partial void OnSelectedResolutionChanged(WallpaperResolution value)
    {
        if (SelectedCropMode == CropMode.Manual)
        {
            ReseedManualCropRect();
        }

        ScheduleConversion();
    }

    partial void OnCustomWidthChanged(int value)
    {
        if (SelectedCropMode == CropMode.Manual)
        {
            ReseedManualCropRect();
        }

        ScheduleConversion();
    }

    partial void OnCustomHeightChanged(int value)
    {
        if (SelectedCropMode == CropMode.Manual)
        {
            ReseedManualCropRect();
        }

        ScheduleConversion();
    }

    partial void OnSelectedCropModeChanged(CropMode value)
    {
        if (value == CropMode.Manual)
        {
            ReseedManualCropRect();
        }

        ScheduleConversion();
    }

    partial void OnManualCropRectChanged(NormalizedRect value) => ScheduleConversion();

    /// <summary>Resets the manual crop selection to a centered rect matching the current target aspect ratio.
    /// Normalized coordinates are relative to the source image's own (usually non-square) pixel dimensions, so
    /// the locked width/height ratio in normalized space isn't the target aspect ratio directly -- it's that
    /// ratio adjusted by the source's own aspect ratio (mirrored by CropOverlay's drag-resize math).</summary>
    private void ReseedManualCropRect()
    {
        if (SourceImage is null || EffectiveTargetWidth <= 0 || EffectiveTargetHeight <= 0)
        {
            ManualCropRect = NormalizedRect.FullFrame;
            return;
        }

        var sourceAspect = (double)SourceImage.PixelSize.Width / SourceImage.PixelSize.Height;
        var lockRatio = EffectiveTargetAspectRatio / sourceAspect;

        var (normWidth, normHeight) = lockRatio >= 1.0
            ? (1.0, 1.0 / lockRatio)
            : (lockRatio, 1.0);

        ManualCropRect = new NormalizedRect((1.0 - normWidth) / 2.0, (1.0 - normHeight) / 2.0, normWidth, normHeight);
    }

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
            var result = await _pipeline.RunAsync(path, options, cancellationToken);

            using var stream = new MemoryStream(result.Png);
            AsciiPreview = new Bitmap(stream);
            LastRenderedPng = result.Png;

            StatusMessage = result.ContentOverflowedTarget
                ? $"Done ({options.Columns} columns, {options.CharacterSet.Name} charset). Content exceeded the target resolution and was center-cropped — lower Columns or pick a larger resolution to see it all."
                : $"Done ({options.Columns} columns, {options.CharacterSet.Name} charset).";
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

    private PipelineOptions BuildOptions()
    {
        var targetResolution = SelectedResolution == WallpaperResolution.None
            ? WallpaperResolution.None
            : IsCustomResolution
                ? new WallpaperResolution("Custom", CustomWidth, CustomHeight)
                : SelectedResolution;

        return PipelineOptions.Default with
        {
            Columns = Columns,
            CharacterSet = SelectedCharacterSet,
            Contrast = Contrast,
            Brightness = Brightness,
            Gamma = Gamma,
            SharpenAmount = SharpenAmount,
            TextColor = new RgbaColor(TextColor.R, TextColor.G, TextColor.B, TextColor.A),
            BackgroundColor = new RgbaColor(BackgroundColor.R, BackgroundColor.G, BackgroundColor.B, BackgroundColor.A),
            ColorMode = SelectedColorMode,
            TargetResolution = targetResolution,
            CropMode = SelectedCropMode,
            ManualCropRect = ManualCropRect,
        };
    }
}
