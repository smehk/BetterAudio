using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static MixerCore.DataModel.VolumeProfileService;

namespace MixerCore.DataModel
{
    /// <summary>
    /// Localized one-line descriptions of what a QuickAudio preset holds and of
    /// what applying it changed. Shared by the confirmation toast, the web settings
    /// list and the classic settings window.
    /// </summary>
    public static class QuickAudioSummary
    {
        private const string Separator = " · ";

        /// <summary>"Speakers + Desk mic · 2 devices · 3 apps"</summary>
        public static string DescribeProfile(VolumeProfile profile)
        {
            if (profile == null) return string.Empty;
            var parts = new List<string>();

            var defaults = profile.DefaultDevices == null
                ? new List<string>()
                : AllRoles.Select(role => profile.DefaultDevices.Get(role)?.DisplayName)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            if (defaults.Count > 0)
            {
                parts.Add(defaults.Count <= 2 ? string.Join(" + ", defaults) : $"{defaults[0]} + {defaults[1]} +{defaults.Count - 2}");
            }

            var devices = profile.IncludeDeviceVolumes ? profile.VolumeDevices.Count() : 0;
            if (devices > 0) parts.Add(CountDevices(devices));

            var apps = profile.IncludeAppVolumes ? CountDistinctApps(profile.AllApps) : 0;
            if (apps > 0) parts.Add(CountApps(apps));

            return parts.Count == 0 ? R("QuickAudioSummaryEmpty") : string.Join(Separator, parts);
        }

        /// <summary>"Output → Speakers · Mic → Desk mic · 2 devices · 3 apps" (+ a "Not found" line).</summary>
        public static string DescribeResult(ApplyProfileResult result)
        {
            if (result == null) return string.Empty;
            var parts = new List<string>();

            var applied = result.DefaultsApplied ?? new List<AppliedDefault>();
            string MainId(DefaultDeviceRole role) => applied.FirstOrDefault(a => a.Role == role)?.DeviceId;
            foreach (var item in applied)
            {
                // A communications slot that matches its main slot adds nothing to read.
                if (item.Role == DefaultDeviceRole.PlaybackCommunications && string.Equals(item.DeviceId, MainId(DefaultDeviceRole.Playback), StringComparison.OrdinalIgnoreCase)) continue;
                if (item.Role == DefaultDeviceRole.RecordingCommunications && string.Equals(item.DeviceId, MainId(DefaultDeviceRole.Recording), StringComparison.OrdinalIgnoreCase)) continue;
                parts.Add(string.Format(CultureInfo.CurrentCulture, R(RoleFormatKey(item.Role)), item.DisplayName));
            }

            if (result.DevicesApplied > 0) parts.Add(CountDevices(result.DevicesApplied));
            if (result.AppsApplied > 0) parts.Add(CountApps(result.AppsApplied));

            var text = parts.Count == 0 ? R("QuickAudioSummaryNothing") : string.Join(Separator, parts);
            if (result.DevicesMissing != null && result.DevicesMissing.Count > 0)
            {
                text += "\n" + string.Format(CultureInfo.CurrentCulture, R("QuickAudioSummaryMissingFormat"), string.Join(", ", result.DevicesMissing));
            }
            return text;
        }

        public static string RoleLabel(DefaultDeviceRole role)
        {
            switch (role)
            {
                case DefaultDeviceRole.Playback: return R("QuickAudioRolePlayback");
                case DefaultDeviceRole.PlaybackCommunications: return R("QuickAudioRolePlaybackComms");
                case DefaultDeviceRole.Recording: return R("QuickAudioRoleRecording");
                default: return R("QuickAudioRoleRecordingComms");
            }
        }

        public static int CountDistinctApps(IEnumerable<AppVolumeEntry> apps) =>
            apps.Select(a => string.IsNullOrWhiteSpace(a.ExeName) ? a.AppId : a.ExeName)
                .Where(key => !string.IsNullOrWhiteSpace(key))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();

        public static string CountDevices(int count) =>
            count == 1 ? R("QuickAudioSummaryDeviceOne") : string.Format(CultureInfo.CurrentCulture, R("QuickAudioSummaryDevicesFormat"), count);

        public static string CountApps(int count) =>
            count == 1 ? R("QuickAudioSummaryAppOne") : string.Format(CultureInfo.CurrentCulture, R("QuickAudioSummaryAppsFormat"), count);

        private static string RoleFormatKey(DefaultDeviceRole role)
        {
            switch (role)
            {
                case DefaultDeviceRole.Playback: return "QuickAudioSummaryPlaybackFormat";
                case DefaultDeviceRole.PlaybackCommunications: return "QuickAudioSummaryPlaybackCommsFormat";
                case DefaultDeviceRole.Recording: return "QuickAudioSummaryRecordingFormat";
                default: return "QuickAudioSummaryRecordingCommsFormat";
            }
        }

        private static string R(string key) =>
            MixerCore.Properties.Resources.ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
    }
}
