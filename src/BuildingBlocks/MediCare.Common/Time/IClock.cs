using System;
using System.Collections.Generic;
using System.Text;

namespace MediCare.Common.Time
{
    /// <summary>
    /// Abstraction for 'what time is it now'. Domain and handler code asks the clock instead of calling
    /// DateTime.UtcNow directly, so tests can supply a fixed time and make time-based rules (cancellation
    /// window, token expiry, availability) deterministic.
    /// </summary>
    public interface IClock
    {
        DateTime UtcNow { get; }

    }
}
