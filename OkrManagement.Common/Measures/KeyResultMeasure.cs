namespace OkrManagement.Common.Measures
{
    /// <summary>
    /// Turns a measured value into progress and back. The target may lie below
    /// the start: bringing a figure down is as good a key result as raising one.
    /// </summary>
    public static class KeyResultMeasure
    {
        /// <summary>The scale the columns hold.</summary>
        public const int Decimals = 4;

        /// <summary>
        /// How far <paramref name="current"/> has come from
        /// <paramref name="start"/> to <paramref name="target"/>, as a whole
        /// percentage. 100 means the target was reached, so 99.6 reads as 99.
        /// </summary>
        public static int ProgressOf(decimal start, decimal target, decimal current)
        {
            if (start == target)
            {
                return current == target ? 100 : 0;
            }

            var share = (current - start) / (target - start);

            return share switch
            {
                <= 0 => 0,
                >= 1 => 100,
                _ => Math.Min(99, (int)Math.Round(share * 100, MidpointRounding.AwayFromZero))
            };
        }

        /// <summary>The value that stands for <paramref name="progress"/> percent.</summary>
        public static decimal ValueAt(decimal start, decimal target, int progress, int decimals = Decimals) =>
            Math.Round(start + ((target - start) * progress / 100m), decimals, MidpointRounding.AwayFromZero);
    }
}
