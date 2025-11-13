using NAudio.CoreAudioApi;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SoundManager
{
    public class Item : INotifyPropertyChanged
    {
        public required MainWindow Parent { get; set; }
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required DataFlow Flow { get; set; }
        public required DeviceState State { get; set; }

        public void Initialize()
        {
            _volume = Parent?.Enumerator.GetDevice(Id)?.AudioEndpointVolume.MasterVolumeLevelScalar ?? 0f;
        }

        public bool IsActivated
        {
            get => State == DeviceState.Active;
            set
            {
                var device = Parent.Enumerator.GetDevice(Id);
                OnPropertyChanged();
            }
        }

        public bool IsDefaultAll
        {
            get => IsDefault && IsDefaultCommunications;
            set
            {
                if (!value)
                {
                    return;
                }

                Parent.Config.SetDefaultRenderDevice(Id);
                Parent.Config.SetDefaultRenderCommunicationsDevice(Id);
                OnPropertyChanged();
            }
        }

        public bool IsDefault
        {
            get => Id == Parent.DefaultRenderDeviceId || Id == Parent.DefaultCaptureDeviceId;
            set
            {
                if (!value)
                {
                    return;
                }

                Parent.Config.SetDefaultRenderDevice(Id);
                OnPropertyChanged();
            }
        }

        public bool IsDefaultCommunications
        {
            get => Id == Parent.DefaultRenderCommunicationsDeviceId || Id == Parent.DefaultCaptureCommunicationsDeviceId;
            set
            {
                if (!value)
                {
                    return;
                }

                Parent.Config.SetDefaultRenderCommunicationsDevice(Id);
                OnPropertyChanged();
            }
        }

        private float _volume = 0f;
        public float Volume
        {
            get => _volume;
            set
            {
                var device = Parent.Enumerator.GetDevice(Id);
                device.AudioEndpointVolume.MasterVolumeLevelScalar = value;
                _volume = device.AudioEndpointVolume.MasterVolumeLevelScalar;
                OnPropertyChanged();
                OnPropertyChanged(nameof(VolumeText));
            }
        }

        public string VolumeText => $"{(int)(Volume * 100)}";

        public event PropertyChangedEventHandler? PropertyChanged;

        public void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
