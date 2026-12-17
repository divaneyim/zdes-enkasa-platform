using System;
using FluentAssertions;
using Xunit;
using ZDES.Core.Dogrulama;

namespace ZDES.Tests
{
    public class DogrulamaTests
    {
        [Theory]
        [InlineData("999900000000000")]
        [InlineData("999800000000000")]
        [InlineData("453201501234567")]
        [InlineData("541275123412345")]
        public void Luhn_KontrolHanesiHesapla_GecerliUretmeli(string onBesHane)
        {
            char kontrol = LuhnAlgoritmasi.KontrolHanesiHesapla(onBesHane);
            string kartNo = onBesHane + kontrol;

            LuhnAlgoritmasi.Gecerli(kartNo).Should().BeTrue();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("123")]
        [InlineData("9999000000000009")] // Kontrol hanesi yanlış
        [InlineData("abcdefghijklmnop")]
        public void Luhn_GecersizKartlarda_FalseDonmeli(string? kartNo)
        {
            LuhnAlgoritmasi.Gecerli(kartNo).Should().BeFalse();
        }

        [Theory]
        [InlineData("10000000146")] // Algoritmik geçerli
        [InlineData("24046499918")] // Algoritmik geçerli
        public void TcKimlik_GecerliNumaralarda_TrueDonmeli(string tc)
        {
            TcKimlikDogrulayici.Gecerli(tc).Should().BeTrue();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("01234567890")] // 0 ile başlayamaz
        [InlineData("1234567890")]  // 10 hane
        [InlineData("123456789012")] // 12 hane
        [InlineData("10000000147")] // Kontrol hanesi bozuk
        public void TcKimlik_GecersizNumaralarda_FalseDonmeli(string? tc)
        {
            TcKimlikDogrulayici.Gecerli(tc).Should().BeFalse();
        }

        [Theory]
        [InlineData("584920")]
        [InlineData("192837")]
        [InlineData("948201")]
        [InlineData("731948")]
        public void Pin_GecerliAltiHaneliPinlerde_TrueDonmeli(string pin)
        {
            PinDogrulayici.Gecerli(pin, out string hata).Should().BeTrue();
            hata.Should().BeEmpty();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("12345")]        // 5 hane
        [InlineData("1234567")]      // 7 hane
        [InlineData("123456")]       // Ardışık artan
        [InlineData("234567")]       // Ardışık artan
        [InlineData("654321")]       // Ardışık azalan
        [InlineData("987654")]       // Ardışık azalan
        [InlineData("111111")]       // Tekrar eden rakam
        [InlineData("000000")]       // Tekrar eden rakam
        [InlineData("Zdes1!")]       // Harf ve özel karakter
        [InlineData("abcdef")]       // Harfler
        public void Pin_GecersizPinlerde_FalseDonmeli(string? pin)
        {
            PinDogrulayici.Gecerli(pin, out string hata).Should().BeFalse();
            hata.Should().NotBeEmpty();
        }
    }
}
