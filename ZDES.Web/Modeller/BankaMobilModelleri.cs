using System;
using System.Collections.Generic;

namespace ZDES.Web.Modeller
{
    // ==============================================================================
    // MOBİL BANKACILIK MÜŞTERİ DTO VE VERİ SÖZLEŞMELERİ
    // ==============================================================================

    public record BankaGirisIstegi(string? TcNo, string? Parola);

    public record BankaGirisYaniti(
        bool Basarili,
        string? Token,
        BankaMusteriDto? Musteri,
        string? Mesaj,
        bool Bloke = false,
        long MusteriId = 0,
        string? AdSoyad = null,
        string? HesapNo = null,
        decimal Bakiye = 0
    );

    public record BankaMusteriDto(
        long Id,
        string AdSoyad,
        string TcNo,
        string HesapNo,
        decimal Bakiye,
        string Iban
    );

    public record BankaKrediKartiDto(
        long Id,
        string KartNumarasi,
        decimal Limit,
        decimal Borc,
        decimal KullanilabilirLimit,
        string SonKullanma,
        bool InternetYetkisi,
        decimal AsgariTutar = 0m,
        decimal AsgariOdeme = 0m
    );

    public record BankaBankaKartiDto(
        long Id,
        string KartNumarasi,
        string BagliHesapNo,
        string SonKullanma,
        bool InternetYetkisi
    );

    public record BankaKartlarDto(
        BankaKrediKartiDto? KrediKarti,
        BankaBankaKartiDto? BankaKarti
    );

    public record BankaIslemDto(
        long Id,
        string IslemTuru,
        decimal Tutar,
        DateTime Tarih,
        string Aciklama,
        string IslemYonu = "CIKIS",
        string Yon = "CIKIS"
    );

    public record BankaVarliklarYaniti(
        BankaMusteriDto Musteri,
        BankaKartlarDto Kartlar,
        IEnumerable<BankaIslemDto> SonIslemler
    );

    public record BankaFastTransferIstegi
    {
        public long? GonderenMusteriId { get; init; }
        public string AliciHesapNo { get; init; } = "";
        public decimal Tutar { get; init; }
        public string? Aciklama { get; init; }
        public long? MusteriId { get; init; }

        private readonly long? _kaynakMusteriId;
        public long? KaynakMusteriId
        {
            get => _kaynakMusteriId ?? GonderenMusteriId ?? MusteriId;
            init => _kaynakMusteriId = value;
        }

        public long GonderenId => KaynakMusteriId ?? 0L;

        public BankaFastTransferIstegi(
            long? KaynakMusteriId = null,
            string AliciHesapNo = "",
            decimal Tutar = 0,
            string? Aciklama = null,
            long? GonderenMusteriId = null,
            long? MusteriId = null
        )
        {
            this._kaynakMusteriId = KaynakMusteriId;
            this.AliciHesapNo = AliciHesapNo;
            this.Tutar = Tutar;
            this.Aciklama = Aciklama;
            this.GonderenMusteriId = GonderenMusteriId;
            this.MusteriId = MusteriId;
        }
    }

    public record BankaFastTransferYaniti(
        bool Basarili,
        string? DekontNo,
        decimal YeniBakiye,
        string Mesaj
    );

    public record BankaKartBorcuOdeIstegi(
        long MusteriId,
        decimal Tutar
    );

    public record BankaKartBorcuOdeYaniti(
        bool Basarili,
        decimal YeniBakiye,
        decimal KalanBorc,
        string? DekontNo,
        string Mesaj,
        decimal YeniBorc = 0m
    );

    public record BankaHavaleIstegi(
        long MusteriId,
        string AliciHesapNo,
        decimal Tutar,
        string? Aciklama
    );

    public record BankaBorcOdeIstegi(
        long MusteriId,
        decimal Tutar
    );

    // ==============================================================================
    // IN-MEMORY DEMO BANKA VE PERSONEL STATE DEPOSU
    // ==============================================================================

    public class DemoBankaState
    {
        // Varsayılan Müşteri: Can Demir
        public long Id { get; set; } = 1L;
        public string TcNo { get; set; } = "11111111110";
        public string AdSoyad { get; set; } = "Can Demir";
        public string HesapNo { get; set; } = "100001";
        public decimal Bakiye { get; set; } = 45000.00m;
        public string Iban { get; set; } = "TR33 0001 0000 0000 0010 0001";
        public string KrediKartNo { get; set; } = "9999000000000004";
        public decimal KrediLimiti { get; set; } = 50000.00m;
        public decimal KrediBorcu { get; set; } = 0.00m;
        public string BankaKartNo { get; set; } = "9998000000000005";
        public List<BankaIslemDto> SonIslemler { get; set; } = new();

        // Personel Listesi (Kemal Arı & Zeynep Kaya)
        public List<DemoPersonelState> Personeller { get; set; } = new();

        // Müşteri Havuzu (Personel sorguları ve kart basımı için)
        public List<DemoMusteriState> DemoMusteriler { get; set; } = new();

        public DemoBankaState()
        {
            // 1. Kemal Arı: Gişe Yetkilisi (Sicil: 1001, PIN: 192837, Şube: 0100)
            Personeller.Add(new DemoPersonelState(
                Id: 101L,
                SicilNo: "1001",
                TcNo: "90000000018",
                AdSoyad: "Kemal Arı",
                Unvan: "Gişe Yetkilisi",
                Rol: "GISE_PERSONELI",
                SubeKodu: "0100",
                Pin: "192837"
            ));

            // 2. Zeynep Kaya: Şube Müdürü (Sicil: 1002, PIN: 948201, Şube: 0100)
            Personeller.Add(new DemoPersonelState(
                Id: 102L,
                SicilNo: "1002",
                TcNo: "22222222220",
                AdSoyad: "Zeynep Kaya",
                Unvan: "Şube Müdürü",
                Rol: "SUBE_MUDURU",
                SubeKodu: "0100",
                Pin: "948201"
            ));

            // Demo Müşteri Havuzu
            DemoMusteriler.Add(new DemoMusteriState
            {
                Id = 1L,
                TcNo = "11111111110",
                AdSoyad = "Can Demir",
                HesapNo = "100001",
                Iban = "TR33 0001 0000 0000 0010 0001",
                Bakiye = 45000.00m,
                Durum = 1,
                Telefon = "0532 999 88 77",
                Adres = "Moda Caddesi No:42, Kadıköy / İstanbul",
                KrediKartiAdet = 1,
                BankaKartiAdet = 1,
                KrediKartNo = "9999000000000004",
                KrediLimiti = 50000.00m,
                KrediBorcu = 0.00m,
                BankaKartNo = "9998000000000005"
            });

            DemoMusteriler.Add(new DemoMusteriState
            {
                Id = 2L,
                TcNo = "24046499918",
                AdSoyad = "Ayşe Yılmaz",
                HesapNo = "23456789",
                Iban = "TR33 0001 0000 0000 0023 4567 89",
                Bakiye = 8450.00m,
                Durum = 1,
                Telefon = "0542 333 44 55",
                Adres = "Beşiktaş / İstanbul",
                KrediKartiAdet = 1,
                BankaKartiAdet = 1,
                KrediKartNo = "9999010088221001",
                KrediLimiti = 30000.00m,
                KrediBorcu = 1200.00m,
                BankaKartNo = "9998010077111001"
            });

            DemoMusteriler.Add(new DemoMusteriState
            {
                Id = 3L,
                TcNo = "10000000146",
                AdSoyad = "Mehmet Öz",
                HesapNo = "34567890",
                Iban = "TR33 0001 0000 0000 0034 5678 90",
                Bakiye = 125000.00m,
                Durum = 1,
                Telefon = "0505 777 88 99",
                Adres = "Çankaya / Ankara",
                KrediKartiAdet = 0,
                BankaKartiAdet = 1,
                BankaKartNo = "9998010077111002"
            });

            // Başlangıç işlem geçmişi
            SonIslemler.Add(new BankaIslemDto(
                1,
                "GELEN_HAVALE",
                5400.00m,
                DateTime.Now.AddDays(-1),
                "Enkasa Teknoloji A.Ş. Maaş Ödemesi",
                "GIRIS"
            ));
            SonIslemler.Add(new BankaIslemDto(
                2,
                "SANAL_POS_HARCAMA",
                -1850.00m,
                DateTime.Now.AddDays(-2),
                "ZDES Online Alışveriş",
                "CIKIS"
            ));
            SonIslemler.Add(new BankaIslemDto(
                3,
                "FAST_HAVALE",
                -500.00m,
                DateTime.Now.AddDays(-3),
                "Kira Katkı Payı (TR33 0001 ...)",
                "CIKIS"
            ));
        }
    }

    public record DemoPersonelState(
        long Id,
        string SicilNo,
        string TcNo,
        string AdSoyad,
        string Unvan,
        string Rol,
        string SubeKodu,
        string Pin
    );

    public class DemoMusteriState
    {
        public long Id { get; set; }
        public string TcNo { get; set; } = string.Empty;
        public string AdSoyad { get; set; } = string.Empty;
        public string HesapNo { get; set; } = string.Empty;
        public string Iban { get; set; } = string.Empty;
        public decimal Bakiye { get; set; }
        public int Durum { get; set; } = 1;
        public string? Telefon { get; set; }
        public string? Adres { get; set; }
        public int KrediKartiAdet { get; set; }
        public int BankaKartiAdet { get; set; }
        public string? KrediKartNo { get; set; }
        public decimal KrediLimiti { get; set; }
        public decimal KrediBorcu { get; set; }
        public string? BankaKartNo { get; set; }
    }
}
