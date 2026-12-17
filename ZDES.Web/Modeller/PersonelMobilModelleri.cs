using System;

namespace ZDES.Web.Modeller
{
    // ==============================================================================
    // PERSONEL (ŞUBE & GİŞE YETKİLİSİ) MOBİL DTO SÖZLEŞMELERİ
    // ==============================================================================

    /// <summary>
    /// Personel Giriş İstek Modeli (POST /api/personel/giris)
    /// Hem kimlikNo hem de sicilVeyaTc kabul eder.
    /// </summary>
    public class PersonelGirisIstegi
    {
        public string? KimlikNo { get; set; }
        public string? SicilVeyaTc { get; set; }
        public string? Pin { get; set; }
        public string? SubeKodu { get; set; } = "0100";

        public string TemizKimlik => (!string.IsNullOrWhiteSpace(KimlikNo) ? KimlikNo : SicilVeyaTc ?? "").Trim();
    }

    public record PersonelGirisYaniti(
        bool Basarili,
        string? Token,
        PersonelDto? Personel,
        string? Mesaj,
        bool Bloke = false
    );

    public record PersonelDto(
        long Id,
        string SicilNo,
        string TcNo,
        string AdSoyad,
        string Unvan,
        string Rol,
        string SubeKodu,
        string SubeAdi = "0100 - Kadıköy Şubesi"
    );

    public record PersonelMusteriDto(
        long Id,
        string TcNo,
        string AdSoyad,
        string HesapNo,
        decimal Bakiye,
        int Durum,
        string? Telefon = null,
        string? Adres = null,
        string? Iban = null,
        int KrediKartiAdet = 0,
        int BankaKartiAdet = 0,
        BankaKrediKartiDto? KrediKarti = null,
        BankaBankaKartiDto? BankaKarti = null
    );

    public class PersonelMusteriEkleIstegi
    {
        public string TcNo { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public string? Adres { get; set; }
        public string? Pin { get; set; }
        public string? Sifre { get; set; }
        public decimal IlkBakiye { get; set; } = 0.00m;

        public string TemizPin => (!string.IsNullOrWhiteSpace(Pin) ? Pin : Sifre ?? "").Trim();
    }

    public record PersonelMusteriEkleYaniti(
        bool Basarili,
        long? MusteriId,
        string? HesapNo,
        string? Iban,
        string Mesaj,
        PersonelMusteriDto? Musteri = null
    );

    public class PersonelKartBasIstegi
    {
        public long MusteriId { get; set; }
        public string KartTuru { get; set; } = "KREDI"; // 'KREDI' veya 'BANKA'
        public decimal? Limit { get; set; } = 25000.00m;
    }

    /// <summary>
    /// Personel Kart Basma Yanıt Modeli — gerçek tek seferlik CVV ve son kullanma tarihi döner.
    /// </summary>
    public record PersonelKartBasYaniti(
        bool Basarili,
        string? KartNumarasi,
        string? KartTuru,
        decimal? Limit,
        string Mesaj,
        string? Cvv = null,
        string? SonKullanma = null
    );

    public class OnayTalebiOlusturIstegi
    {
        public string TalepTuru { get; set; } = string.Empty; // BLOKAJ_KALDIRMA, MUSTERI_SIL
        public string ReferansId { get; set; } = string.Empty;
        public string? Detay { get; set; }
    }

    public class OnayTalebiReddetIstegi
    {
        public string? RedNedeni { get; set; }
    }
}
