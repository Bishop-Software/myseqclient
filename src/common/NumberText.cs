using System;
using System.Globalization;

namespace myseq
{
    public static class NumberText
    {
        /// <summary>
        /// Rounds a number to text exactly like .NET Framework did. Later versions of .NET write -5.0625 as -5.062 instead of
        /// -5.063. Saved spawn timers are found by the text of their position, so it must not change.
        /// </summary>
        public static string Fixed(float value, int decimals, IFormatProvider culture = null)
        {
            culture = culture ?? CultureInfo.CurrentCulture;
            string format = "f" + decimals;
            if (value == 0 || !(Math.Abs(value) < 1e9f))
                return (value == 0 ? 0f : value).ToString(format, culture); // not "-0"

            // It kept seven digits, and then rounded those. Halves went away from zero.
            decimal exact = (decimal)(double)value;
            int wholeDigits = (int)Math.Floor(Math.Log10(Math.Abs((double)value))) + 1;
            if (wholeDigits <= 7)
                exact = Math.Round(exact, Math.Min(7 - wholeDigits, 28), MidpointRounding.AwayFromZero);
            exact = Math.Round(exact, decimals, MidpointRounding.AwayFromZero);
            return (exact == 0 ? 0m : exact).ToString(format, culture);
        }
    }
}
