using System.Linq;
using ASCIIWallpaperStudio.App.ViewModels;
using Avalonia.Controls;
using Avalonia.Input;

namespace ASCIIWallpaperStudio.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        DragDrop.AddDragOverHandler(SourceImageBorder, OnSourceImageDragOver);
        DragDrop.AddDropHandler(SourceImageBorder, OnSourceImageDrop);
    }

    private void OnSourceImageDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.TryGetFiles()?.Any() == true ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private async void OnSourceImageDrop(object? sender, DragEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        var file = e.DataTransfer.TryGetFiles()?.FirstOrDefault();
        if (file is null)
        {
            return;
        }

        await viewModel.LoadImageAsync(file.Path.LocalPath);
    }
}
