using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using SonarDistributorApp.Services;
using SonarDistributorApp;

namespace SonarDistributorApp.Helpers;

public static class BlobImageBehavior
{
    public static readonly DependencyProperty CoverIdProperty =
        DependencyProperty.RegisterAttached(
            "CoverId",
            typeof(int),
            typeof(BlobImageBehavior),
            new PropertyMetadata(0, OnCoverIdChanged));

    public static int GetCoverId(DependencyObject obj)
    {
        return (int)obj.GetValue(CoverIdProperty);
    }

    public static void SetCoverId(DependencyObject obj, int value)
    {
        obj.SetValue(CoverIdProperty, value);
    }

    public static readonly DependencyProperty BlobServiceProperty =
        DependencyProperty.RegisterAttached(
            "BlobService",
            typeof(BlobService),
            typeof(BlobImageBehavior),
            new PropertyMetadata(null));

    public static BlobService? GetBlobService(DependencyObject obj)
    {
        return (BlobService?)obj.GetValue(BlobServiceProperty);
    }

    public static void SetBlobService(DependencyObject obj, BlobService? value)
    {
        obj.SetValue(BlobServiceProperty, value);
    }

    private static void OnCoverIdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not System.Windows.Controls.Image image)
        {
            return;
        }

        var coverId = (int)e.NewValue;
        if (coverId <= 0)
        {
            image.Source = null;
            return;
        }

        var blobService = GetBlobService(image);
        if (blobService == null)
        {
            // Try to get from App if available
            blobService = App.BlobServiceInstance;
        }

        if (blobService == null)
        {
            return;
        }

        // Try to get from cache synchronously first
        var cachedSource = blobService.GetImageSource(coverId);
        if (cachedSource != null)
        {
            image.Source = cachedSource;
            return;
        }

        // Load asynchronously
        _ = LoadImageAsync(image, coverId, blobService);
    }

    private static async Task LoadImageAsync(System.Windows.Controls.Image image, int coverId, BlobService blobService)
    {
        try
        {
            var imagePath = await blobService.GetImagePathAsync(coverId);
            if (imagePath != null && File.Exists(imagePath))
            {
                // Check if the image control still has the same CoverId
                if (GetCoverId(image) == coverId)
                {
                    image.Dispatcher.Invoke(() =>
                    {
                        try
                        {
                            var bitmap = new BitmapImage();
                            bitmap.BeginInit();
                            bitmap.CacheOption = BitmapCacheOption.OnLoad;
                            bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
                            bitmap.EndInit();
                            bitmap.Freeze();
                            image.Source = bitmap;
                        }
                        catch (Exception ex)
                        {
                            LogService.LogError($"Ошибка загрузки изображения {imagePath}: {ex.Message}", ex);
                        }
                    });
                }
            }
        }
        catch (Exception ex)
        {
            LogService.LogError($"Ошибка асинхронной загрузки изображения {coverId}: {ex.Message}", ex);
        }
    }
}

