using MixerCore.DataModel;
using MixerCore.DataModel.Audio;
using MixerCore.Extensions;
using MixerCore.UI.Helpers;
using System.Windows.Input;

namespace MixerCore.UI.ViewModels
{
    public class AudioSessionViewModel : BindableBase
    {
        private readonly IStreamWithVolumeControl _stream;
        private bool _isAbsMuted;

        public AudioSessionViewModel(IStreamWithVolumeControl stream)
        {
            _stream = stream;
            _stream.PropertyChanged += Stream_PropertyChanged;

            _isAbsMuted = false;

            ToggleMute = new RelayCommand(() => IsMuted = !IsMuted);
        }

        ~AudioSessionViewModel()
        {
            _stream.PropertyChanged -= Stream_PropertyChanged;
        }

        private void Stream_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            RaisePropertyChanged(e.PropertyName);
        }

        public string Id => _stream.Id;
        public virtual string DisplayName => Id;
        protected virtual bool IsDevice => false;
        public ICommand ToggleMute { get; } 
        public bool IsMuted
        {
            get => _stream.IsMuted;
            set
            {
                if (_stream.IsMuted != value)
                {
                    App.UndoService.RecordMuteChange(Id, DisplayName, IsDevice, _stream.IsMuted, value);
                    _stream.IsMuted = value;
                }
            }
        }

        public bool IsAbsMuted
        {
            get => _isAbsMuted;
            set => _isAbsMuted = value;
        }

        public int Volume
        {
            get => _stream.Volume.ToVolumeInt();
            set
            {
                var oldVol = _stream.Volume.ToVolumeInt();
                if (oldVol != value)
                {
                    App.UndoService.RecordVolumeChange(Id, DisplayName, IsDevice, oldVol, value);
                    _stream.Volume = value / 100f;
                }
            }
        }

        /// <summary>
        /// Writes the volume without recording an undo step. For automatic enforcement
        /// (persistent app rules), which can fire repeatedly and is not a user action.
        /// </summary>
        internal void SetVolumeWithoutUndo(int volumePercent)
        {
            if (_stream.Volume.ToVolumeInt() != volumePercent)
            {
                if (_stream is IAutomaticVolumeWrite automatic)
                {
                    automatic.SetVolumeAutomatically(volumePercent / 100f);
                }
                else
                {
                    _stream.Volume = volumePercent / 100f;
                }
            }
        }

        internal void SetMuteWithoutUndo(bool isMuted)
        {
            if (_stream.IsMuted != isMuted)
            {
                if (_stream is IAutomaticVolumeWrite automatic)
                {
                    automatic.SetMuteAutomatically(isMuted);
                }
                else
                {
                    _stream.IsMuted = isMuted;
                }
            }
        }

        internal bool ConsumeAutomaticVolumeChange()
        {
            return _stream is IAutomaticVolumeWrite automatic && automatic.ConsumeAutomaticVolumeChange();
        }
        public virtual float PeakValue1 => _left;
        public virtual float PeakValue2 => _right;
        private float _left, _right;

        public virtual void UpdatePeakValueForeground()
        {
            // Publish a stable UI snapshot, including the transition back to silence.
            var left = _stream.PeakValue1;
            var right = _stream.PeakValue2;
            bool changedLeft = left != _left;
            bool changedRight = right != _right;
            _left = left;
            _right = right;
            if (changedLeft) RaisePropertyChanged(nameof(PeakValue1));
            if (changedRight) RaisePropertyChanged(nameof(PeakValue2));
        }
    }
}
