using ASCIIWallpaperStudio.Core.Interfaces;
using ASCIIWallpaperStudio.Core.Models;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ASCIIWallpaperStudio.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IAsciiPipeline _pipeline;
    private readonly IStorageProvider _storageProvider;

    [ObservableProperty]
    private Bitmap? _sourceImage;

    [ObservableProperty]
    private Bitmap? _asciiPreview;

    [ObservableProperty]
    private string _statusMessage = "Open an image to generate an ASCII wallpaper preview.";

    [ObservableProperty]
    private bool _isBusy;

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

        await ConvertAsync(files[0].Path.LocalPath);
    }

    private async Task ConvertAsync(string path)
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Converting...";

            SourceImage = new Bitmap(path);

            var pngBytes = await _pipeline.RunAsync(path, PipelineOptions.Default);

            using var stream = new MemoryStream(pngBytes);
            AsciiPreview = new Bitmap(stream);

            StatusMessage = $"Done ({PipelineOptions.Default.Columns} columns, {PipelineOptions.Default.CharacterSet.Name} charset).";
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
}
