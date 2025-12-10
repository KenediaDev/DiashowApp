using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiashowApp.Services;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Wpf.Ui;
using Wpf.Ui.Controls;
using MessageBox = System.Windows.MessageBox;

namespace DiashowApp
{
    [ObservableObject]
    public partial class MainWindow : Window
    {
        private readonly string[] _imageExtensions = [".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff", ".webp"];
        private System.Windows.Threading.DispatcherTimer _autoTimer;
        private bool _autoMode = false;
        private DateTime _lastInput = DateTime.Now;

        public MainWindow(ISnackbarService snackbarService, ImageService imageService)
        {
            DataContext = this;
            InitializeComponent();

            SnackbarService = snackbarService;
            ImageService = imageService;

            snackbarService.SetSnackbarPresenter(SnackbarPresenter);

            var result = System.Windows.Forms.MessageBox.Show(
                "Möchten Sie die Bilder in zufälliger Reihenfolge laden?",
                "Diashow App",
                System.Windows.Forms.MessageBoxButtons.YesNo,
                System.Windows.Forms.MessageBoxIcon.Question);

            RandomMode = result == System.Windows.Forms.DialogResult.Yes;
            TimerIntervall = 3;

            _autoTimer = new System.Windows.Threading.DispatcherTimer();
            _autoTimer.Interval = TimeSpan.FromSeconds(1);
            _autoTimer.Tick += AutoTimer_Tick;
            _autoTimer.Start();

            ImageService.ChooseFolderAndLoad(RandomMode);
            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Activate();
             await SetImageSourceToIndex(0);
        }

        public ISnackbarService SnackbarService { get; }

        public ImageService ImageService { get; }

        [ObservableProperty]
        private long _timerIntervall = 3;

        [ObservableProperty]
        private bool _randomMode = false;

        private async void AutoTimer_Tick(object? sender, EventArgs e)
        {
            // 1. Wenn 30 Sekunden keine Eingabe → AutoMode einschalten
            if (!_autoMode && (DateTime.Now - _lastInput).TotalSeconds > 30)
            {
                _autoMode = true;
                _autoTimer.Interval = TimeSpan.FromSeconds(TimerIntervall); // 5 Sekunden pro Bild
            }

            // 2. Wenn AutoMode aktiv → Bild weiterschalten
            if (_autoMode)
            {
                await SetImageSourceToIndex(ImageService.GetNextIndex());
            }
        }

        private async void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Right or Key.PageDown:
                    await SetImageSourceToIndex((ImageService.Index + 1) % ImageService.Files.Count);

                    _lastInput = DateTime.Now;
                    _autoMode = false;
                    _autoTimer.Interval = TimeSpan.FromSeconds(1);

                    break;

                case Key.Left or Key.PageUp:
                    int prev = (ImageService.Index - 1 + ImageService.Files.Count) % ImageService.Files.Count;
                    await SetImageSourceToIndex(prev);

                    _lastInput = DateTime.Now;
                    _autoMode = false;
                    _autoTimer.Interval = TimeSpan.FromSeconds(1);
                    break;

                case Key.Escape:
                    if (WindowStyle == WindowStyle.None && WindowState == WindowState.Maximized)
                    {
                        // Exit fullscreen
                        ToggleFullscreen();
                        break;
                    }

                    // Exit fullscreen / close app
                    Close();
                    break;

                case Key.Home:
                    await SetImageSourceToIndex(0);

                    _lastInput = DateTime.Now;
                    _autoMode = false;
                    _autoTimer.Interval = TimeSpan.FromSeconds(1);
                    break;

                case Key.End:
                    await SetImageSourceToIndex(ImageService.Files.Count - 1);

                    _lastInput = DateTime.Now;
                    _autoMode = false;
                    _autoTimer.Interval = TimeSpan.FromSeconds(1);
                    break;

                case Key.F11 or Key.Enter:
                    ToggleFullscreen();
                    break;

                case Key.O:
                    // O für Ordner öffnen
                    ImageService.ChooseFolderAndLoad(RandomMode);
                    break;

                case Key.Add:
                    Faster();
                    break;

                case Key.Subtract:
                    Slower();
                    break;

                case Key.Down:
                    _autoMode = true;
                    _autoTimer.Interval = TimeSpan.FromSeconds(TimerIntervall);
                    break;
            }
        }

        private void Window_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                string[] items = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                if (items.Length > 0)
                {
                    string first = items[0];
                    if (Directory.Exists(first))
                    {
                        ImageService.LoadFolder(first);
                    }
                    else if (File.Exists(first))
                    {
                        string? folder = Path.GetDirectoryName(first);

                        if (folder != null)
                        {
                            ImageService.LoadFolder(folder);
                        }
                    }
                }
            }
        }

        private void ToggleFullscreen()
        {
            if (WindowStyle == WindowStyle.None && WindowState == WindowState.Maximized)
            {
                // leave fullscreen -> close app for simplicity or restore
                WindowStyle = WindowStyle.SingleBorderWindow;
                WindowState = WindowState.Normal;
                Topmost = false;
            }
            else
            {
                WindowStyle = WindowStyle.None;
                WindowState = WindowState.Maximized;
                Topmost = true;
            }
        }

        private async Task SetImageSourceToIndex(int index)
        {           
            ImageControl.Source = await ImageService.GetImageAtIndexAsync(index);
            InfoText.Text = $"{index + 1} / {ImageService.Files.Count}";
        }

        [RelayCommand]
        private void Slower()
        {
            TimerIntervall++;

            _autoTimer.Interval = TimeSpan.FromSeconds(TimerIntervall);
            SnackbarService.Show("Intervall erhöht.", $"Intervall {TimerIntervall} Sekunden", ControlAppearance.Info, null, TimeSpan.FromSeconds(2));
        }

        [RelayCommand]
        private void Faster()
        {
            TimerIntervall--;
            if (TimerIntervall < 1)
                TimerIntervall = 1;

            _autoTimer.Interval = TimeSpan.FromSeconds(TimerIntervall);
            SnackbarService.Show("Intervall reduziert.", $"Intervall {TimerIntervall} Sekunden", ControlAppearance.Info, null, TimeSpan.FromSeconds(2));
        }

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
        }
    }
}
