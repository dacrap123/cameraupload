using System;
using System.IO;
using System.Windows.Media.Imaging;
using PhotoCardImporter.Core;
using PhotoCardImporter.Models;

namespace PhotoCardImporter.ViewModels;

public sealed class MediaItemViewModel : ObservableObject
{
    private readonly MediaItem _item;
    private bool _isSelected = true;
    private BitmapImage? _thumbnail;
    private bool _thumbnailLoaded;

    public MediaItemViewModel(MediaItem item)
    {
        _item = item;
    }

    public MediaItem Item => _item;

    public string FileName => Path.GetFileName(_item.SourcePath);
    public string FolderName => Path.GetDirectoryName(_item.SourcePath) ?? "";
    public long SizeBytes => _item.SizeBytes;
    public DateTime CaptureDate => _item.CaptureDate;
    public bool IsPhoto => _item.Kind == MediaKind.Photo;
    public bool IsVideo => _item.Kind == MediaKind.Video;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public BitmapImage? Thumbnail
    {
        get
        {
            if (_thumbnailLoaded)
                return _thumbnail;

            _thumbnailLoaded = true;
            if (!IsPhoto)
                return null;

            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 220;
                bitmap.UriSource = new Uri(_item.SourcePath);
                bitmap.EndInit();
                bitmap.Freeze();
                _thumbnail = bitmap;
            }
            catch
            {
                _thumbnail = null;
            }

            return _thumbnail;
        }
    }
}

