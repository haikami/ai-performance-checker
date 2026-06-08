using System;
using System.Collections.Generic;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace AiTools.Editor.Helpers
{
    /// <summary>
    /// Manages ProfilerRecorder instances for a set of markers.
    /// Must be created before the frames you want to capture (rolling window).
    /// Dispose when done — recorders are native resources.
    /// </summary>
    public class ProfilerDataCollector : IDisposable
    {
        public static readonly string[] DefaultMarkers =
        {
            "Main Thread",
            "BehaviourUpdate",
            "Camera.Render",
            "GC.Alloc",
        };

        private readonly struct RecorderEntry
        {
            public readonly string Name;
            public readonly ProfilerRecorder Recorder;
            public RecorderEntry(string name, int capacity)
            {
                Name = name;
                Recorder = new ProfilerRecorder(name, capacity, ProfilerRecorderOptions.SumAllSamplesInFrame);
                Recorder.Start();
            }
        }

        private readonly RecorderEntry[] _entries;
        private bool _disposed;

        public bool IsRunning => !_disposed;

        public ProfilerDataCollector(string[] markers = null, int frameCapacity = 300)
        {
            var names = markers ?? DefaultMarkers;
            _entries = new RecorderEntry[names.Length];
            for (int i = 0; i < names.Length; i++)
                _entries[i] = new RecorderEntry(names[i], frameCapacity);
        }

        /// <summary>
        /// Serializes the last captured frames into a readable table for the LLM prompt.
        /// </summary>
        public string BuildFrameTable(int maxFrames = 300)
        {
            if (_disposed)
                return "[ProfilerDataCollector already disposed]";

            // Snapshot all recorder data first
            var recorderSamples = new Dictionary<string, List<ProfilerRecorderSample>>();

            int frameCount = int.MaxValue;

            foreach (var entry in _entries)
            {
                int available = Math.Min(entry.Recorder.Count, entry.Recorder.Capacity);

                if (available <= 0)
                    continue;

                var samples = new List<ProfilerRecorderSample>(available);
                entry.Recorder.CopyTo(samples);
                var copied = samples.Count;
                if (copied <= 0)
                    continue;

                recorderSamples[entry.Name] = samples;

                frameCount = Math.Min(frameCount, copied);
            }

            if (recorderSamples.Count == 0 || frameCount <= 0)
                return "[No profiler frames captured. Make sure the game ran while recording was armed.]";

            frameCount = Math.Min(frameCount, maxFrames);

            var sb = new StringBuilder();

            // Header
            sb.Append("Frame");
            foreach (var entry in _entries)
                sb.Append($" | {entry.Name}");
            sb.AppendLine();

            // Separator
            sb.Append("-----");
            foreach (var _ in _entries)
                sb.Append("-+-----------------");
            sb.AppendLine();

            // Show the most recent frameCount samples
            for (int f = 0; f < frameCount; f++)
            {
                sb.Append($"{f + 1,5}");

                foreach (var entry in _entries)
                {
                    if (!recorderSamples.TryGetValue(entry.Name, out var samples))
                    {
                        sb.Append($" | {"N/A",17}");
                        continue;
                    }

                    int startIndex = samples.Count - frameCount;
                    long value = samples[startIndex + f].Value;

                    string formatted = FormatSample(entry.Name, value);
                    sb.Append($" | {formatted,17}");
                }

                sb.AppendLine();
            }

            // Summary
            sb.AppendLine();
            sb.AppendLine($"=== SUMMARY (last {frameCount} frames) ===");

            foreach (var entry in _entries)
            {
                if (!recorderSamples.TryGetValue(entry.Name, out var samples))
                    continue;

                int startIndex = samples.Count - frameCount;

                long sum = 0;
                long min = long.MaxValue;
                long max = long.MinValue;

                for (int f = 0; f < frameCount; f++)
                {
                    long v = samples[startIndex + f].Value;

                    sum += v;
                    if (v < min) min = v;
                    if (v > max) max = v;
                }

                double avg = (double)sum / frameCount;

                sb.AppendLine($"{entry.Name}:");
                sb.AppendLine(
                    $"  avg={FormatSample(entry.Name, (long)avg)}  " +
                    $"min={FormatSample(entry.Name, min)}  " +
                    $"max={FormatSample(entry.Name, max)}");
            }

            return sb.ToString();
        }

        private static string FormatSample(string markerName, long nanoseconds)
        {
            // GC.Alloc is in bytes, time markers are in nanoseconds
            if (markerName.Contains("Alloc", StringComparison.OrdinalIgnoreCase))
            {
                if (nanoseconds == 0) return "0 B";
                if (nanoseconds < 1024) return $"{nanoseconds} B";
                return $"{nanoseconds / 1024.0:F1} KB";
            }

            double ms = nanoseconds / 1_000_000.0;
            return $"{ms:F2} ms";
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var entry in _entries)
            {
                entry.Recorder.Stop();
                entry.Recorder.Dispose();
            }
        }
    }
}
