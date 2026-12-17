using System;
using ZDES.Core.Guvenlik;

namespace ZDES.Core.Modeller
{
    public class Musteri
    {
        public long Id { get; set; }
        public string TcNo { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string? Adres { get; set; }
        public string? Telefon { get; set; }
        public decimal Bakiye { get; set; }
        public int Durum { get; set; } // 1: Aktif, 0: Bloke / Kapalı
        public string HesapNo { get; set; } = string.Empty;
        public int YanlisDeneme { get; set; }
    }

    public class Personel
    {
        public long Id { get; set; }
        public string SicilNo { get; set; } = string.Empty;
        public string TcNo { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public string? Adres { get; set; }
        public string Unvan { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty; // GISE_PERSONELI, SUBE_MUDURU
        public string SubeKodu { get; set; } = "0100";
        public int Durum { get; set; }
        public int YanlisDeneme { get; set; }
    }

    public class KrediKarti
    {
        public long Id { get; set; }
        public long MusteriId { get; set; }
        public string KartNumarasi { get; set; } = string.Empty;
        public string KartNumarasiMaskeli => KartMaskeleme.Maskele(KartNumarasi);
        public int SonKullanmaAy { get; set; }
        public int SonKullanmaYil { get; set; }
        public decimal KartLimiti { get; set; }
        public decimal Borc { get; set; }
        public DateTime? SonOdemeTarihi { get; set; }
        public int Durum { get; set; }
    }

    public class BankaKarti
    {
        public long Id { get; set; }
        public long MusteriId { get; set; }
        public string KartNumarasi { get; set; } = string.Empty;
        public string KartNumarasiMaskeli => KartMaskeleme.Maskele(KartNumarasi);
        public int SonKullanmaAy { get; set; }
        public int SonKullanmaYil { get; set; }
        public int Durum { get; set; }
    }

    /// <summary>
    /// Kart basımında tek seferlik döndürülen sonuç modeli.
    /// Plaintext CVV yalnızca bu yanıtta gösterilir, veritabanında yalnızca PBKDF2-SHA256 hash saklanır.
    /// </summary>
    public class KartBasimSonucu
    {
        public bool Basarili { get; set; }
        public long KartId { get; set; }
        public string KartNumarasi { get; set; } = string.Empty;
        public string KartNumarasiMaskeli => KartMaskeleme.Maskele(KartNumarasi);
        public string Cvv { get; set; } = string.Empty;
        public int SonKullanmaAy { get; set; }
        public int SonKullanmaYil { get; set; }
        public string SonKullanma => $"{SonKullanmaAy:D2}/{SonKullanmaYil % 100:D2}";
        public string SonKullanmaMetni => SonKullanma;
        public string KartTuru { get; set; } = "KREDI";
        public decimal? Limit { get; set; }
        public string? HataMesaji { get; set; }
    }

    public class IslemKaydi
    {
        public long Id { get; set; }
        public long MusteriId { get; set; }
        public string IslemTuru { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public string? KarsiHesapNo { get; set; }
        public decimal SonBakiye { get; set; }
        public DateTime IslemTarihi { get; set; }
    }

    public class GirisSonucu
    {
        public bool Basarili { get; set; }
        public string? HataMesaji { get; set; }
        public bool BlokeOldu { get; set; }
        public long KullaniciId { get; set; }
        public string? AdSoyad { get; set; }
        public string? HesapNo { get; set; }
        public decimal Bakiye { get; set; }
        public string? SicilNo { get; set; }
        public string? TcNo { get; set; }
        public string? Unvan { get; set; }
        public string? Rol { get; set; } // GISE_PERSONELI, SUBE_MUDURU
        public string? SubeKodu { get; set; }

        public static GirisSonucu MusteriBasari(long id, string adSoyad, string hesapNo, decimal bakiye)
            => new GirisSonucu { Basarili = true, KullaniciId = id, AdSoyad = adSoyad, HesapNo = hesapNo, Bakiye = bakiye };

        public static GirisSonucu PersonelBasari(long id, string sicilNo, string adSoyad, string unvan, string rol, string subeKodu, string? tcNo = null)
            => new GirisSonucu { Basarili = true, KullaniciId = id, SicilNo = sicilNo, TcNo = tcNo, AdSoyad = adSoyad, Unvan = unvan, Rol = rol, SubeKodu = subeKodu };

        // Geriye dönük uyumluluk
        public static GirisSonucu Basari(long id, string adSoyad, string hesapNo, decimal bakiye)
            => MusteriBasari(id, adSoyad, hesapNo, bakiye);

        public static GirisSonucu Hata(string mesaj, bool bloke = false)
            => new GirisSonucu { Basarili = false, HataMesaji = mesaj, BlokeOldu = bloke };
    }
}
