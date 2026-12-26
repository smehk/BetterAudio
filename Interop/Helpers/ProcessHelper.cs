using System;
using System.Diagnostics;

namespace MixerCore.Interop.Helpers
{
    public class ProcessHelper
    {
        public  static void StartNoThrow(string fileName)
        {
            if (Uri.TryCreate(fileName, UriKind.Absolute, out var uri) && (!uri.IsFile || uri.IsUnc)) return;
            try
            {
                Trace.WriteLine($"ProcessHelper StartNoThrow {fileName}");
                using (Process.Start(fileName))
                {
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"ProcessHelper StartNoThrow Failed: {ex}");
            }
        }

    }
}
