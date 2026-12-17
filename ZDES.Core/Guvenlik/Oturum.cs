namespace ZDES.Core.Guvenlik
{
    public static class Oturum
    {
        public static long? AktifMusteriId { get; set; }
        public static string? AktifMusteriAdSoyad { get; set; }
        public static string? AktifMusteriHesapNo { get; set; }

        public static long? AktifPersonelId { get; set; }
        public static string? AktifPersonelAdSoyad { get; set; }

        public static void Temizle()
        {
            AktifMusteriId = null;
            AktifMusteriAdSoyad = null;
            AktifMusteriHesapNo = null;
            AktifPersonelId = null;
            AktifPersonelAdSoyad = null;
        }
    }
}
