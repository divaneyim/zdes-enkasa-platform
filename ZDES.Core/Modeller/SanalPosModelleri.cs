using System;
using System.Collections.Generic;

namespace ZDES.Core.Modeller
{
    public enum SanalPosHataKodu
    {
        Yok = 0,
        GecersizKartNumarasi = 1,
        KartBulunamadi = 2,
        KartPasifVeyaBloke = 3,
        MusteriHesapPasifVeyaBloke = 4,
        KendiHesabinaOdeme = 5,
        SonKullanmaTarihiHatali = 6,
        SuresiDolmusKart = 7,
        HataliCvv = 8,
        YetersizBakiye = 9,
        YetersizLimit = 10,
        MagazaBulunamadi = 11,
        GecersizTutar = 12,
        HataliSmsKodu = 13,
        SuresiDolmusOtp = 14,
        CokSayidaHataliGiris = 15,
        OturumBulunamadi = 16,
        IslemBulunamadi = 17,
        MukerrerIade = 18,
        IadeTutariAsildi = 19,
        TutarUyusmazligi = 20,
        YetkisizIslem = 21,
        GecersizTaksit = 22,
        BilinmeyenHata = 99
    }

    public class SanalPosOdemeIstegi
    {
        public string KartNumarasi { get; set; } = string.Empty;
        public string KartSahibi { get; set; } = string.Empty;
        public int SonKullanmaAy { get; set; }
        public int SonKullanmaYil { get; set; }
        public string? Cvv { get; set; }
        public decimal Tutar { get; set; }
        public int TaksitSayisi { get; set; } = 1;
        public List<SepetKalemi>? Kalemler { get; set; }
        public string MagazaHesapNo { get; set; } = string.Empty;
        public string? SiparisNo { get; set; }
        public string? SiparisAciklamasi { get; set; }
    }

    public class SanalPos3DSIstegi
    {
        public string IslemId { get; set; } = string.Empty;
        public string SmsKodu { get; set; } = string.Empty;
    }

    public class SanalPos3DSBaslatSonucu
    {
        public bool Basarili { get; set; }
        public string? IslemId { get; set; }
        public string? MaskeliTelefon { get; set; }
        public string? DemoOtpKodu { get; set; }
        public string? OtpKoduSimulasyon
        {
            get => DemoOtpKodu;
            set => DemoOtpKodu = value;
        }
        public string? SimulasyonSmsKodu
        {
            get => DemoOtpKodu;
            set => DemoOtpKodu = value;
        }
        public decimal? HesaplananTutar { get; set; }
        public int TaksitSayisi { get; set; } = 1;
        public int KalanSureSaniye { get; set; } = 180;
        public SanalPosHataKodu HataKodu { get; set; }
        public string? HataMesaji { get; set; }

        public static SanalPos3DSBaslatSonucu Basari(string islemId, string maskeliTel, string? otpKodu = null, decimal? tutar = null, int taksitSayisi = 1)
            => new SanalPos3DSBaslatSonucu
            {
                Basarili = true,
                IslemId = islemId,
                MaskeliTelefon = maskeliTel,
                DemoOtpKodu = otpKodu,
                HesaplananTutar = tutar,
                TaksitSayisi = taksitSayisi,
                KalanSureSaniye = 180
            };

        public static SanalPos3DSBaslatSonucu Hata(SanalPosHataKodu kod, string mesaj)
            => new SanalPos3DSBaslatSonucu { Basarili = false, HataKodu = kod, HataMesaji = mesaj };
    }

    public class SanalPosSonucu
    {
        public bool Basarili { get; set; }
        public string? DekontNo { get; set; }
        public string? SiparisNo { get; set; }
        public decimal Tutar { get; set; }
        public int TaksitSayisi { get; set; } = 1;
        public string? IadeToken { get; set; }
        public DateTime IslemZamani { get; set; } = DateTime.Now;
        public SanalPosHataKodu HataKodu { get; set; }
        public string? HataMesaji { get; set; }

        public static SanalPosSonucu Basari(string dekontNo, string? siparisNo, decimal tutar, int taksitSayisi = 1)
            => new SanalPosSonucu { Basarili = true, DekontNo = dekontNo, SiparisNo = siparisNo, Tutar = tutar, TaksitSayisi = taksitSayisi };

        public static SanalPosSonucu Hata(SanalPosHataKodu kod, string mesaj)
            => new SanalPosSonucu { Basarili = false, HataKodu = kod, HataMesaji = mesaj };
    }

    public class SanalPosIadeIstegi
    {
        public string OrijinalDekontNo { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public string MagazaHesapNo { get; set; } = string.Empty;
        public string? IadeNedeni { get; set; }
        public string? IadeToken { get; set; }
    }
}
