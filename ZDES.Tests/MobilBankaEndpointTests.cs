using System;
using System.Linq;
using FluentAssertions;
using Xunit;
using ZDES.Web.Modeller;

namespace ZDES.Tests
{
    public class MobilBankaEndpointTests
    {
        [Fact]
        public void BankaGirisYaniti_BasariliModel_DogruAlanlariIcmeli()
        {
            var musteri = new BankaMusteriDto(
                Id: 1L,
                AdSoyad: "Can Demir",
                TcNo: "12345678901",
                HesapNo: "100001",
                Bakiye: 65000.00m,
                Iban: "TR33 0001 0000 0000 0010 0001"
            );

            var yanit = new BankaGirisYaniti(
                Basarili: true,
                Token: "test-token-123",
                Musteri: musteri,
                Mesaj: "Giriş başarılı.",
                MusteriId: 1L,
                AdSoyad: "Can Demir",
                HesapNo: "100001",
                Bakiye: 65000.00m
            );

            yanit.Basarili.Should().BeTrue();
            yanit.Token.Should().Be("test-token-123");
            yanit.Musteri.Should().NotBeNull();
            yanit.Musteri!.AdSoyad.Should().Be("Can Demir");
            yanit.Musteri.TcNo.Should().Be("12345678901");
            yanit.Musteri.HesapNo.Should().Be("100001");
            yanit.Musteri.Bakiye.Should().Be(65000.00m);
            yanit.Musteri.Iban.Should().StartWith("TR33");

            // Web geriye dönük uyumluluk alanları
            yanit.MusteriId.Should().Be(1L);
            yanit.AdSoyad.Should().Be("Can Demir");
            yanit.HesapNo.Should().Be("100001");
            yanit.Bakiye.Should().Be(65000.00m);
        }

        [Fact]
        public void BankaVarliklarYaniti_KartlarVeIslemler_DogruSekildePaketlenmeli()
        {
            var musteri = new BankaMusteriDto(1L, "Can Demir", "12345678901", "100001", 65000m, "TR3300010000000000100001");
            var kk = new BankaKrediKartiDto(
                Id: 1L,
                KartNumarasi: "9999000000000004",
                Limit: 80000m,
                Borc: 4250m,
                KullanilabilirLimit: 75750m,
                SonKullanma: "12/30",
                InternetYetkisi: true,
                AsgariOdeme: 850m
            );
            var bk = new BankaBankaKartiDto(
                Id: 2L,
                KartNumarasi: "9998000000000005",
                BagliHesapNo: "100001",
                SonKullanma: "12/30",
                InternetYetkisi: true
            );

            var islemler = new[]
            {
                new BankaIslemDto(1L, "FAST_HAVALE", -500m, DateTime.Now, "Ahmet Yılmaz FAST", "CIKIS"),
                new BankaIslemDto(2L, "MAAS_YATIRMA", 65000m, DateTime.Now.AddDays(-1), "Maaş", "GIRIS")
            };

            var varliklar = new BankaVarliklarYaniti(musteri, new BankaKartlarDto(kk, bk), islemler);

            varliklar.Musteri.Id.Should().Be(1L);
            varliklar.Kartlar.KrediKarti.Should().NotBeNull();
            varliklar.Kartlar.KrediKarti!.Limit.Should().Be(80000m);
            varliklar.Kartlar.KrediKarti.Borc.Should().Be(4250m);
            varliklar.Kartlar.KrediKarti.KullanilabilirLimit.Should().Be(75750m);
            varliklar.Kartlar.BankaKarti.Should().NotBeNull();
            varliklar.Kartlar.BankaKarti!.BagliHesapNo.Should().Be("100001");
            varliklar.SonIslemler.Should().HaveCount(2);
            varliklar.SonIslemler.First().Yon.Should().Be("CIKIS");
        }

        [Fact]
        public void FastTransferIstegi_KaynakMusteriId_GonderenMusteriIdDenCozumlenmeli()
        {
            var istek1 = new BankaFastTransferIstegi(
                GonderenMusteriId: 42L,
                AliciHesapNo: "200002",
                Tutar: 750m,
                Aciklama: "Borç iadesi"
            );
            istek1.KaynakMusteriId.Should().Be(42L);

            // Geriye dönük uyumluluk (MusteriId)
            var istek2 = new BankaFastTransferIstegi(
                GonderenMusteriId: null,
                AliciHesapNo: "200002",
                Tutar: 750m,
                Aciklama: "Borç iadesi",
                MusteriId: 99L
            );
            istek2.KaynakMusteriId.Should().Be(99L);
        }

        [Fact]
        public void KartBorcuOdeYaniti_KalanBorcVeYeniBakiye_DogruDondurulmeli()
        {
            var yanit = new BankaKartBorcuOdeYaniti(
                Basarili: true,
                YeniBakiye: 64000m,
                KalanBorc: 3250m,
                DekontNo: "KK-ODE-20261028",
                Mesaj: "1.000,00 TL borç ödemesi başarıyla gerçekleştirildi.",
                YeniBorc: 3250m
            );

            yanit.Basarili.Should().BeTrue();
            yanit.YeniBakiye.Should().Be(64000m);
            yanit.KalanBorc.Should().Be(3250m);
            yanit.DekontNo.Should().StartWith("KK-ODE");
            yanit.YeniBorc.Should().Be(3250m);
        }
    }
}
