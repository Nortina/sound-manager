using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Windows;
using System.Windows.Data;
using System.Windows.Forms;

namespace SoundManager
{
    public partial class MainWindow : Window, IMMNotificationClient
    {
        public NotifyIcon _notifyIcon;
        private bool _isExit = false;

        public string DefaultRenderDeviceId = "";
        public string DefaultCaptureDeviceId = "";
        public string DefaultRenderCommunicationsDeviceId = "";
        public string DefaultCaptureCommunicationsDeviceId = "";

        public readonly MMDeviceEnumerator Enumerator = new MMDeviceEnumerator();
        public MMDevice DefaultRenderDevice => Enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

        public ObservableCollection<Item> Items { get; } = new();
        public ICollectionView View => CollectionViewSource.GetDefaultView(Items);

        public readonly DeviceConfig Config = new DeviceConfig();

        public MainWindow()
        {
            InitializeComponent();

            DataContext = this;

            View.SortDescriptions.Add(new SortDescription(nameof(Item.Flow), ListSortDirection.Ascending));
            View.SortDescriptions.Add(new SortDescription(nameof(Item.Name), ListSortDirection.Ascending));

            Enumerator.RegisterEndpointNotificationCallback(this);

            _notifyIcon = new NotifyIcon
            {
                Icon = new Icon(SystemIcons.Application, 40, 40),
                Visible = true,
                Text = "Tray App"
            };

            _notifyIcon.ContextMenuStrip = new ContextMenuStrip();
            _notifyIcon.ContextMenuStrip.Items.Add("열기", null, (s, e) => ShowWindow());
            _notifyIcon.ContextMenuStrip.Items.Add("종료", null, (s, e) => ExitApp());

            _notifyIcon.DoubleClick += (s, e) => ShowWindow();

            LoadList();
            LoadDefaults();
        }

        public void Dispose()
        {
            Enumerator.UnregisterEndpointNotificationCallback(this);
            Enumerator.Dispose();
        }

        private void LoadList()
        {
            var list = ListAllDevices().ToList();

            var ids = list.Select(a => a.Id);
            var removeIds = Items.Select(a => a.Id).Except(ids).ToList();

            foreach (var id in removeIds)
            {
                var item = Items.SingleOrDefault(a => a.Id == id);
                if (item != null)
                {
                    Items.Remove(item);
                }
            }

            foreach (var item in list)
            {
                var original = Items.SingleOrDefault(a => a.Id == item.Id);
                if (original == null)
                {
                    Items.Add(item);
                }
                else
                {
                    var index = Items.IndexOf(original);
                    if (index != -1)
                    {
                        Items[index] = item;
                    }
                }
            }
        }

        private void LoadDefaults()
        {
            DefaultRenderDeviceId = Enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).ID;
            DefaultCaptureDeviceId = Enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Multimedia).ID;
            DefaultRenderCommunicationsDeviceId = Enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Communications).ID;
            DefaultCaptureCommunicationsDeviceId = Enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Communications).ID;
        }

        private void ShowWindow()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();

            LoadList();
        }

        private void ExitApp()
        {
            _isExit = true;
            _notifyIcon.Dispose();
            System.Windows.Application.Current.Shutdown();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_isExit)
            {
                e.Cancel = true;
                Hide();
                _notifyIcon.ShowBalloonTip(500, "Tray App", "앱이 트레이에 남아있습니다.", ToolTipIcon.Info);
            }
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                Hide();
                _notifyIcon.ShowBalloonTip(1000, "Tray App", "앱이 트레이로 최소화되었습니다.", ToolTipIcon.Info);
            }
        }

        public float GetMasterVolume()
        {
            return DefaultRenderDevice.AudioEndpointVolume.MasterVolumeLevelScalar;
        }

        public void SetMasterVolume(float value)
        {
            DefaultRenderDevice.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(value, 0f, 1f);
        }

        public bool GetMasterMute()
        {
            return DefaultRenderDevice.AudioEndpointVolume.Mute;
        }

        public void SetMasterMute(bool value)
        {
            DefaultRenderDevice.AudioEndpointVolume.Mute = value;
        }

        public IEnumerable<Item> ListAllDevices()
        {
            foreach (var dev in Enumerator.EnumerateAudioEndPoints(DataFlow.All, DeviceState.Active))
            {
                var item = new Item()
                {
                    Parent = this,
                    Id = dev.ID,
                    Name = dev.FriendlyName,
                    Flow = dev.DataFlow,
                    State = dev.State,
                };

                item.Initialize();

                yield return item;
            }
        }

        public void OnDeviceStateChanged(string id, DeviceState newState)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(new Action(() =>
            {
                LoadList();
                LoadDefaults();
            }));
        }

        public void OnDeviceAdded(string id)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(new Action(() =>
            {
                LoadList();
                LoadDefaults();
            }));
        }

        public void OnDeviceRemoved(string id)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(new Action(() =>
            {
                LoadList();
                LoadDefaults();
            }));
        }

        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string id)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(new Action(() =>
            {
                LoadList();
                LoadDefaults();

                foreach (var item in Items)
                {
                    item.OnPropertyChanged(nameof(Item.IsDefault));
                    item.OnPropertyChanged(nameof(Item.IsDefaultAll));
                    item.OnPropertyChanged(nameof(Item.IsDefaultCommunications));
                }
            }));
        }

        public void OnPropertyValueChanged(string id, PropertyKey key)
        {
        }
    }
}