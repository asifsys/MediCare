using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Common.Time
{
    /// <summary>
    /// Production IClock that returns the real UTC time. UTC is used everywhere to avoid time-zone and
    /// daylight-saving bugs when patients and doctors are in different zones.
    /// </summary>
    public class SystemClock : IClock
    {
        public DateTime UtcNow
        {
            get
            {
                return DateTime.UtcNow;
            }
        }

    }
}
