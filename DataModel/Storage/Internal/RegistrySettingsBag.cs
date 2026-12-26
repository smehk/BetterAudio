using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace MixerCore.DataModel.Storage.Internal
{
    class RegistrySettingsBag : ISettingsBag
    {
        private static readonly string s_MixerCoreKey = @"Software\BetterAudio";

        public string Namespace => "";

        public event EventHandler<string> SettingChanged;

        public bool HasKey(string key)
        {
            using (var regKey = Registry.CurrentUser.CreateSubKey(s_MixerCoreKey, true))
            {
                return regKey.GetValue(key) != null;
            }
        }

        // One application-wide bag. Observe external writes without a polling timer.
        private readonly object _gate = new();
        private readonly Dictionary<(string, Type), object> _values = new();
        private readonly AutoResetEvent _changed = new(false);
        private RegistryKey _watch;
        private bool _unavailable;

        [DllImport("advapi32.dll")]
        private static extern int RegNotifyChangeKeyValue(SafeRegistryHandle key, bool subtree,
            uint flags, SafeWaitHandle signal, bool asyncMode);

        private bool CanUseCache()
        {
            if (_unavailable) return false;
            if (_watch != null && !_changed.WaitOne(0)) return true;
            _values.Clear();
            _watch?.Dispose();
            _watch = Registry.CurrentUser.CreateSubKey(s_MixerCoreKey, true);
            // LAST_SET | THREAD_AGNOSTIC. Re-arm before the next read.
            if (RegNotifyChangeKeyValue(_watch.Handle, false, 0x10000004, _changed.SafeWaitHandle, true) == 0)
                return true;
            _unavailable = true;
            _watch.Dispose();
            return false;
        }

        public T Get<T>(string key, T defaultValue)
        {
            // Never share mutable rule objects, profiles or user-provided collections.
            if (!typeof(T).IsPrimitive && !typeof(T).IsEnum)
                return ReadUncached(key, defaultValue);
            lock (_gate)
            {
                if (!CanUseCache()) return ReadUncached(key, defaultValue);
                var id = (key, typeof(T));
                if (!_values.TryGetValue(id, out var value))
                {
                    var data = _watch.GetValue(key) as string;
                    value = string.IsNullOrWhiteSpace(data) ? null : (object)Serializer.FromString<T>(data);
                    if (_values.Count >= 256) _values.Clear();
                    _values[id] = value;
                }
                return value == null ? defaultValue : (T)value;
            }
        }

        private static T ReadUncached<T>(string key, T defaultValue)
        {
            if (defaultValue is string)
            {
                return ReadSetting<T>(key, defaultValue);
            }

            var data = ReadSetting<string>(key, null);
            if (string.IsNullOrWhiteSpace(data))
            {
                return defaultValue;
            }

            return Serializer.FromString<T>(data);
        }

        public void Set<T>(string key, T value)
        {
            var data = value is string text ? text : Serializer.ToString(key, value);
            lock (_gate)
            {
                WriteSetting(key, data);
                _values.Clear();
            }
            SettingChanged?.Invoke(this, key);
        }

        static T ReadSetting<T>(string key, T defaultValue)
        {
            using (var regKey = Registry.CurrentUser.CreateSubKey(s_MixerCoreKey, true))
            {
                T ret = defaultValue;
                try
                {
                    var raw = regKey.GetValue(key);
                    ret = raw == null ? defaultValue : (T)raw;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.WriteLine($"RegistrySettingsBag: Failed to read '{key}': {ex.Message}");
                    ret = defaultValue;
                }
                return ret;
            }
        }

        static void WriteSetting<T>(string key, T value)
        {
            using (var regKey = Registry.CurrentUser.CreateSubKey(s_MixerCoreKey, true))
            {
                regKey.SetValue(key, value);
            }
        }
    }
}

