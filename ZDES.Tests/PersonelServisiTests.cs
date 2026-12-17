using System;
using System.Linq;
using FluentAssertions;
using Xunit;
using ZDES.Core.Dogrulama;
using ZDES.Core.Servisler;
using ZDES.Web.Modeller;

namespace ZDES.Tests
{
    public class PersonelServisiTests
    {
        [Theory]
        [InlineData(null, "192837")]
        [InlineData("", "192837")]
        [InlineData("1001", null)]
        [InlineData("1001", "")]
        public void GirisYap_BosGirdilerde_HataDonmeli(string? kimlik, string? pin)
        {
            var servis = new PersonelServisi();
            var sonuc = servis.GirisYap(kimlik!, pin!);

            sonuc.Basarili.Should().BeFalse();
            sonuc.HataMesaji.Should().Contain("boş olamaz");
        }

        [Fact]
        public void MusteriKaydet_GecersizTcNo_ArgumentExceptionFirlatmali()
        {
            var servis = new PersonelServisi();
            Action act = () => servis.MusteriKaydet("12345678901", "Ahmet Yılmaz", null, null, "584920");

            act.Should().Throw<ArgumentException>()
               .WithMessage("*Geçersiz T.C. Kimlik Numarası*");
        }

        [Fact]
        public void MusteriKaydet_BosAdSoyad_ArgumentExceptionFirlatmali()
        {
            var servis = new PersonelServisi();
            Action act = () => servis.MusteriKaydet("10000000146", "", null, null, "584920");

            act.Should().Throw<ArgumentException>()
               .WithMessage("*Ad soyad boş olamaz*");
        }

        [Theory]
        [InlineData("123456")] // Ardışık artan
        [InlineData("654321")] // Ardışık azalan
        [InlineData("111111")] // Tekrar eden
        [InlineData("12345")]  // 5 hane
        public void MusteriKaydet_GecersizPin_ArgumentExceptionFirlatmali(string hataliPin)
        {
            var servis = new PersonelServisi();
            Action act = () => servis.MusteriKaydet("10000000146", "Ahmet Yılmaz", null, null, hataliPin);

            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void DemoBankaState_Personeller_KemalVeZeynepTanimliOlmali()
        {
            var state = new DemoBankaState();

            // 1. Kemal Arı: Gişe Yetkilisi (Sicil 1001, PIN 192837)
            var kemal = state.Personeller.FirstOrDefault(p => p.SicilNo == "1001");
            kemal.Should().NotBeNull();
            kemal!.AdSoyad.Should().Be("Kemal Arı");
            kemal.Unvan.Should().Be("Gişe Yetkilisi");
            kemal.Rol.Should().Be("GISE_PERSONELI");
            kemal.SubeKodu.Should().Be("0100");
            kemal.Pin.Should().Be("192837");

            // 2. Zeynep Kaya: Şube Müdürü (Sicil 1002, PIN 948201)
            var zeynep = state.Personeller.FirstOrDefault(p => p.SicilNo == "1002");
            zeynep.Should().NotBeNull();
            zeynep!.AdSoyad.Should().Be("Zeynep Kaya");
            zeynep.Unvan.Should().Be("Şube Müdürü");
            zeynep.Rol.Should().Be("SUBE_MUDURU");
            zeynep.SubeKodu.Should().Be("0100");
            zeynep.Pin.Should().Be("948201");
        }

        [Fact]
        public void DemoBankaState_MusterilerHavuzu_CanDemirVeDigerleriTanimliOlmali()
        {
            var state = new DemoBankaState();

            state.DemoMusteriler.Should().NotBeEmpty();
            state.DemoMusteriler.Should().Contain(m => m.Id == 1L && m.AdSoyad == "Can Demir");
            state.DemoMusteriler.Should().Contain(m => m.TcNo == "24046499918");
            state.DemoMusteriler.Should().Contain(m => m.TcNo == "10000000146");
        }

        [Fact]
        public void LuhnAlgoritmasi_KrediKartiUretimi_EnkasaKartCombo9999PrefixUyumluOlmali()
        {
            var rng = new Random(42);
            string onBes = "9999" + rng.Next(100000000, 999999999).ToString() + rng.Next(10, 99).ToString();
            char kontrol = LuhnAlgoritmasi.KontrolHanesiHesapla(onBes);
            string kartNo = onBes + kontrol;

            kartNo.Length.Should().Be(16);
            kartNo.Should().StartWith("9999");
            LuhnAlgoritmasi.Gecerli(kartNo).Should().BeTrue("Yeni basılan kredi kartı Luhn mod-10 algoritmasından başarıyla geçmelidir.");
        }

        [Fact]
        public void LuhnAlgoritmasi_BankaKartiUretimi_EnkasaKartDebit9998PrefixUyumluOlmali()
        {
            var rng = new Random(42);
            string onBes = "9998" + rng.Next(100000000, 999999999).ToString() + rng.Next(10, 99).ToString();
            char kontrol = LuhnAlgoritmasi.KontrolHanesiHesapla(onBes);
            string kartNo = onBes + kontrol;

            kartNo.Length.Should().Be(16);
            kartNo.Should().StartWith("9998");
            LuhnAlgoritmasi.Gecerli(kartNo).Should().BeTrue("Yeni basılan debit kartı Luhn mod-10 algoritmasından başarıyla geçmelidir.");
        }

        [Fact]
        public void GirisYap_11HaneliMusteriTcknGirilirse_YetkiliTerminalUyarisiDonmeli()
        {
            var servis = new PersonelServisi();
            var sonuc = servis.GirisYap("12345678901", "192837");

            sonuc.Basarili.Should().BeFalse();
            sonuc.HataMesaji.Should().Contain("Bu terminal yalnızca yetkili banka personeli");
        }

        [Theory]
        [InlineData("12")]
        [InlineData("123")]
        [InlineData("1234567")]
        public void GirisYap_GecersizSicilUzunlugu_HataDonmeli(string gecersizSicil)
        {
            var servis = new PersonelServisi();
            var sonuc = servis.GirisYap(gecersizSicil, "192837");

            sonuc.Basarili.Should().BeFalse();
            sonuc.HataMesaji.Should().Contain("4-6 haneli");
        }
    }
}
