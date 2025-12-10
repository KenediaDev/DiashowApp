using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MessageBox = System.Windows.MessageBox;

namespace DiashowApp.Services
{
    public partial class ImageService : ObservableObject
    {
        private static string _orientationQuery = "System.Photo.Orientation";

        private readonly string[] _imageExtensions = [".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff", ".webp"];
        private readonly Dictionary<int, ImageSource> _cache = [];

        public bool Shuffle { get; private set; }

        [ObservableProperty]
        private int _index = -1;

        [ObservableProperty]
        private ObservableCollection<string> _files = [];

        public void ChooseFolderAndLoad(bool shuffle)
        {
            Shuffle = shuffle;
            using var dlg = new FolderBrowserDialog
            {
                Description = "Wähle einen Ordner mit Bildern (Unterordner werden durchsucht).",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = false
            };

            var res = dlg.ShowDialog();
            if (res == System.Windows.Forms.DialogResult.OK)
            {
                LoadFolder(dlg.SelectedPath);
            }
        }

        public async void LoadFolder(string folder)
        {
            try
            {
                Files = Shuffle ?
                     [.. Directory
                    .EnumerateFiles(folder, "*.*", SearchOption.AllDirectories)
                    .Where(f => _imageExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .Shuffle()]

                    : [.. Directory
                    .EnumerateFiles(folder, "*.*", SearchOption.AllDirectories)
                    .Where(f => _imageExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))];

                if (Files.Count == 0)
                {
                    MessageBox.Show("Keine Bilder im ausgewählten Ordner gefunden.", "Info", System.Windows.MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                Index = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fehler beim Laden: " + ex.Message);
            }
        }

        public async Task<ImageSource?> GetImageAtIndexAsync(int newIndex)
        {
            ImageSource? imageSource = null;

            if (Files == null || Files.Count == 0) return null;
            if (newIndex < 0) newIndex = 0;
            if (newIndex >= Files.Count) newIndex = Files.Count - 1;
            Index = newIndex;

            // try get from cache
            if (_cache.TryGetValue(Index, out var bmp))
            {
                imageSource = bmp;
            }
            else
            {
                imageSource = LoadImageFile(Files[Index]);
                _cache[Index] = imageSource;
            }

            // Preload neighbors (async, fire-and-forget)
            _ = PreloadAsync(Index + 1);
            _ = PreloadAsync(Index - 1);

            // Keep cache small
            TrimCache();

            return imageSource;
        }

        private async Task PreloadAsync(int idx)
        {
            if (Files == null) return;
            if (idx < 0 || idx >= Files.Count) return;
            if (_cache.ContainsKey(idx)) return;

            var img = LoadImageFile(Files[idx]);
            if (img != null)
            {
                _cache[idx] = img;
                TrimCache();
            }
        }

        private void TrimCache()
        {
            // keep only current, +/-1 in cache
            var keep = new HashSet<int> { Index - 1, Index, Index + 1 };
            var keys = _cache.Keys.ToList();
            foreach (int k in keys)
            {
                if (!keep.Contains(k))
                    _cache.Remove(k);
            }
        }

        private static BitmapSource LoadImageFile(string path)
        {
            Rotation rotation = Rotation.Rotate0;
            using (var fileStream = new FileStream(path, FileMode.Open, FileAccess.Read))
            {
                var bitmapFrame = BitmapFrame.Create(fileStream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                var bitmapMetadata = bitmapFrame.Metadata as BitmapMetadata;

                if ((bitmapMetadata != null) && bitmapMetadata.ContainsQuery(_orientationQuery))
                {
                    object o = bitmapMetadata.GetQuery(_orientationQuery);

                    if (o != null)
                    {
                        switch ((ushort)o)
                        {
                            case 6:
                                {
                                    rotation = Rotation.Rotate90;
                                }

                                break;
                            case 3:
                                {
                                    rotation = Rotation.Rotate180;
                                }

                                break;
                            case 8:
                                {
                                    rotation = Rotation.Rotate270;
                                }

                                break;
                        }
                    }
                }
            }

            var _image = new BitmapImage();
            _image.BeginInit();
            _image.UriSource = new Uri(path);
            _image.Rotation = rotation;
            _image.EndInit();
            _image.Freeze();

            return _image;
        }

        public int GetNextIndex()
        {
            int newIndex = (Index + 1) % Files.Count;
            return newIndex;
        }
    }
}
