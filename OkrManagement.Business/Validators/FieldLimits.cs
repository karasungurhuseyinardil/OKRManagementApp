namespace OkrManagement.Business.Validators
{
    /// <summary>
    /// The column lengths, so creating and editing refuse the same values and
    /// neither lets through what the database cannot hold.
    /// </summary>
    public static class FieldLimits
    {
        public const int Title = 300;
        public const int PersonName = 100;
        public const int Email = 256;
        public const int CheckInNote = 1000;
        public const int Unit = 20;

        /// <summary>Digits in all and after the point, for measured values.</summary>
        public const int ValuePrecision = 16;
        public const int ValueScale = 4;
        public const int PasswordMin = 8;
    }
}
