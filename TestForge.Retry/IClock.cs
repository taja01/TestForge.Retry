using System;

namespace TestForge.Retry
{
    internal interface IClock
    {
        long GetTimestamp();

        TimeSpan GetElapsedTime(long startTimestamp);
    }
}
