using System;
using System.Diagnostics;

namespace TestForge.Retry
{
    internal class SystemClock : IClock
    {
        public long GetTimestamp()
        {
            return Stopwatch.GetTimestamp();
        }

        public TimeSpan GetElapsedTime(long startTimestamp)
        {
            return Stopwatch.GetElapsedTime(startTimestamp);
        }
    }
}
