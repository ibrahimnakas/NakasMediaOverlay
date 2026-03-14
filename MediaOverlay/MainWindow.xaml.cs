using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
using Windows.Storage.Streams;
using NAudio.CoreAudioApi;
using Microsoft.Win32;
using System.Windows.Media.Animation;
namespace MediaOverlay
    
{
    public partial class MainWindow : Window
    {
        private System.Windows.Threading.DispatcherTimer fadeTimer = new System.Windows.Threading.DispatcherTimer();
        public MainWindow()
        {
            InitializeComponent();
            SetStartup();
            SetupMediaWatcher();
            SetupVolumeWatcher();
        }

        private void SetStartup()
        {
            try
            {
                using RegistryKey? rk = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                string? exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                if (rk != null && exePath != null)
                {
                    rk.SetValue("MediaOverlay", exePath);
                }
            }
            catch { }
        }


        private async void SetupMediaWatcher()
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();

           
            await UpdateMediaInfo();

            
            var currentSession = manager.GetCurrentSession();
            if (currentSession != null)
            {
                currentSession.MediaPropertiesChanged += async (s, e) => await UpdateMediaInfo();
                currentSession.PlaybackInfoChanged += async (s, e) => await UpdateMediaInfo();
            }

            
            manager.CurrentSessionChanged += async (s, e) =>
            {
                var session = manager.GetCurrentSession();
                if (session != null)
                {
                    await UpdateMediaInfo();
                    
                    session.MediaPropertiesChanged += async (sender, args) => await UpdateMediaInfo();
                    session.PlaybackInfoChanged += async (sender, args) => await UpdateMediaInfo();
                }
            };
        }

        private MMDeviceEnumerator deviceEnumerator = new MMDeviceEnumerator();

        private void SetupVolumeWatcher()
        {
            
            var device = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

            
            UpdateVolumeUI(device.AudioEndpointVolume.MasterVolumeLevelScalar);

            
            device.AudioEndpointVolume.OnVolumeNotification += (data) =>
            {
                
                float currentVolume = device.AudioEndpointVolume.MasterVolumeLevelScalar;
                Dispatcher.Invoke(() => UpdateVolumeUI(currentVolume));
            };
        }

        private void UpdateVolumeUI(float volumeLevel)
        {
            int volInt = (int)(volumeLevel * 100);
            VolumeText.Text = $"{volInt}%";
            VolumeBar.Value = volInt;
            ShowOverlay();
        }



        private async Task UpdateMediaInfo()
        {
           
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            var session = manager.GetCurrentSession();

            if (session != null)
            {
                
                var props = await session.TryGetMediaPropertiesAsync();

                
                var playbackInfo = session.GetPlaybackInfo();
                string statusText = playbackInfo.PlaybackStatus switch
                {
                    GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing => "▶ Oynatılıyor",
                    GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused => "II Duraklatıldı",
                    _ => ""
                };

               
                BitmapImage? bitmapArt = null;
                if (props?.Thumbnail != null)
                {
                    try
                    {
                        using (var stream = await props.Thumbnail.OpenReadAsync())
                        {
                            bitmapArt = new BitmapImage();
                            bitmapArt.BeginInit();
                            bitmapArt.StreamSource = stream.AsStream();
                            bitmapArt.CacheOption = BitmapCacheOption.OnLoad;
                            bitmapArt.EndInit();
                            bitmapArt.Freeze();
                        }
                    }
                    catch {  }
                }

                Dispatcher.Invoke(() =>
                {
                   
                    string artist = props?.Artist ?? "Bilinmeyen Sanatçı";
                    string title = props?.Title ?? "Bilinmeyen Şarkı";

                    ArtistName.Text = string.IsNullOrEmpty(statusText) ? artist : $"{artist} - {statusText}";
                    SongTitle.Text = title;

                    if (bitmapArt != null)
                    {
                        AlbumArt.Source = bitmapArt;
                    }

                    ShowOverlay();
                });
            }
        }

       
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var hwnd = new WindowInteropHelper(this).Handle;
            int extendedStyle = GetWindowLong(hwnd, -20);
            SetWindowLong(hwnd, -20, extendedStyle | 0x80000 | 0x20);
        }

        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);


        private void ShowOverlay()
        {
            Dispatcher.Invoke(() =>
            {
               
                fadeTimer.Stop();

               
                this.Topmost = false;
                this.Topmost = true;

               
                DoubleAnimation fadeIn = new DoubleAnimation(1, TimeSpan.FromSeconds(0.3));
                MainBorder.BeginAnimation(OpacityProperty, fadeIn);

               
                fadeTimer.Interval = TimeSpan.FromSeconds(5);

                
                fadeTimer.Tick -= FadeTimer_Tick;
                fadeTimer.Tick += FadeTimer_Tick;

                fadeTimer.Start();
            });
        }

        
        private void FadeTimer_Tick(object? sender, EventArgs e)
        {
            HideOverlay();
            fadeTimer.Stop();
        }

        private void HideOverlay()
        {
           
            DoubleAnimation fadeOut = new DoubleAnimation(0, TimeSpan.FromSeconds(0.8));
            MainBorder.BeginAnimation(OpacityProperty, fadeOut);
        }

    }
}