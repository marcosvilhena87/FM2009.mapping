using System;

namespace FM09
{
    public enum GameCurrency { Euro = 0, Dollar = 1, Pound = 2 }

    // FMRTE 2009 compatibility, independent of the system clock and locale.
    public static class PlayerConversions
    {
        public static DateTime DecodeDate(short dayIndex, short year)
        {
            // Common.dataCalculation extracts only month and day. ReadDateTime
            // reconstructs the result with the original year, even after rollover.
            DateTime shifted;
            try { shifted = new DateTime(year, 1, 1).AddDays(dayIndex); }
            catch (ArgumentOutOfRangeException) { return new DateTime(1900, 1, 1); }
            return new DateTime(year, shifted.Month, shifted.Day);
        }

        internal static DateTime DecodeDate(short[] raw)
        {
            return DecodeDate(raw[0], raw[1]);
        }

        public static short[] EncodeDate(DateTime date)
        {
            return new short[] { (short)(date.DayOfYear - 1), (short)date.Year };
        }

        public static int PlayerAge(DateTime born, DateTime inGame)
        {
            long elapsed = inGame.Ticks - born.Ticks;
            return elapsed > 0 ? new DateTime(elapsed).Year - 1 : 0;
        }

        public static int PlayerStaffAge(DateTime born, DateTime inGame)
        {
            return (inGame - born).Days / 365;
        }

        // Exact binary64 constants loaded by Common..cctor (06000C27).
        static double Rate(GameCurrency currency)
        {
            switch (currency)
            {
                case GameCurrency.Euro: return 1.100000020441951;
                case GameCurrency.Dollar: return 1.9047;
                default: return 1.0;
            }
        }

        static int Rounded(double amount)
        {
            // Prevent platform-specific results of conv.i4 outside Int32.
            return checked((int)Math.Round(amount, MidpointRounding.ToEven));
        }

        public static int ToDisplayCurrency(int pounds, GameCurrency currency)
        {
            return Rounded(pounds * Rate(currency));
        }

        public static int ToGameCurrency(int amount, GameCurrency currency)
        {
            return Rounded(amount / Rate(currency));
        }
    }
}
