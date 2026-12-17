using FluentAssertions;
using Xunit;
using ZDES.Core.Modeller;
using ZDES.Core.Servisler;

namespace ZDES.Tests
{
    public class SanalPosTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        public void Baslat3DS_SifirVeyaNegatifTutar_GecersizTutarHatasiDonmeli(decimal hataliTutar)
        {
            var pos = new SanalPosServisi();
            var istek = new SanalPosOdemeIstegi
            {
                KartNumarasi = "9999000000000004",
                Tutar = hataliTutar,
                MagazaHesapNo = "900001"
            };

            var sonuc = pos.Baslat3DS(istek);
            sonuc.Basarili.Should().BeFalse();
            sonuc.HataKodu.Should().Be(SanalPosHataKodu.GecersizTutar);
        }

        [Fact]
        public void Baslat3DS_GecersizLuhnKartNumarasi_GecersizKartNumarasiDonmeli()
        {
            var pos = new SanalPosServisi();
            var istek = new SanalPosOdemeIstegi
            {
                KartNumarasi = "9999000000000009", // Luhn geçersiz
                Tutar = 100m,
                MagazaHesapNo = "900001"
            };

            var sonuc = pos.Baslat3DS(istek);
            sonuc.Basarili.Should().BeFalse();
            sonuc.HataKodu.Should().Be(SanalPosHataKodu.GecersizKartNumarasi);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("gecersiz-id")]
        [InlineData("0")]
        public void IadeYap_GecersizDekontNo_IslemBulunamadiDonmeli(string? hataliDekont)
        {
            var pos = new SanalPosServisi();
            var istek = new SanalPosIadeIstegi
            {
                OrijinalDekontNo = hataliDekont!,
                Tutar = 500m,
                MagazaHesapNo = "900001"
            };

            var sonuc = pos.IadeYap(istek);
            sonuc.Basarili.Should().BeFalse();
            sonuc.HataKodu.Should().Be(SanalPosHataKodu.IslemBulunamadi);
        }

        [Fact]
        public void IadeYap_NegatifTutar_GecersizTutarDonmeli()
        {
            var pos = new SanalPosServisi();
            var istek = new SanalPosIadeIstegi
            {
                OrijinalDekontNo = "DEK-00000012",
                Tutar = -100m,
                MagazaHesapNo = "900001"
            };

            var sonuc = pos.IadeYap(istek);
            sonuc.Basarili.Should().BeFalse();
            sonuc.HataKodu.Should().Be(SanalPosHataKodu.GecersizTutar);
        }

        [Fact]
        public void Dogrula3DS_OlmayanOturumId_OturumBulunamadiDonmeli()
        {
            var pos = new SanalPosServisi();
            var sonuc = pos.Dogrula3DS("olmayan-oturum-id", "123456");

            sonuc.Basarili.Should().BeFalse();
            sonuc.HataKodu.Should().Be(SanalPosHataKodu.OturumBulunamadi);
        }
    }
}
