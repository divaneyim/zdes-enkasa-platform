using System;
using FluentAssertions;
using Xunit;
using ZDES.Core.Guvenlik;

namespace ZDES.Tests
{
    public class GuvenlikTests
    {
        [Fact]
        public void ParolaYardimcisi_Hashle_UcParcaliFormatDonmeli()
        {
            string parola = "ZdesGuvenli123!";
            string hash = ParolaYardimcisi.Hashle(parola);

            hash.Should().NotBeNullOrWhiteSpace();
            string[] parcalar = hash.Split(':');
            parcalar.Length.Should().Be(3);
            parcalar[0].Should().Be("100000", "OWASP standardı 100.000 iterasyon kullanılmalıdır.");

            byte[] salt = Convert.FromBase64String(parcalar[1]);
            salt.Length.Should().Be(16, "128-bit salt olmalıdır.");

            byte[] hashBytes = Convert.FromBase64String(parcalar[2]);
            hashBytes.Length.Should().Be(32, "256-bit hash olmalıdır.");
        }

        [Fact]
        public void ParolaYardimcisi_AyniParolaya_FarkliSaltUretmeli()
        {
            string parola = "GizliSifre*123";
            string hash1 = ParolaYardimcisi.Hashle(parola);
            string hash2 = ParolaYardimcisi.Hashle(parola);

            hash1.Should().NotBe(hash2);
            ParolaYardimcisi.Dogrula(parola, hash1).Should().BeTrue();
            ParolaYardimcisi.Dogrula(parola, hash2).Should().BeTrue();
        }

        [Fact]
        public void ParolaYardimcisi_YanlisParola_FalseDonmeli()
        {
            string parola = "DogruSifre*123";
            string hash = ParolaYardimcisi.Hashle(parola);

            ParolaYardimcisi.Dogrula("YanlisSifre", hash).Should().BeFalse();
        }

        [Theory]
        [InlineData(null, "hash")]
        [InlineData("parola", null)]
        [InlineData("", "hash")]
        [InlineData("parola", "")]
        [InlineData("parola", "gecersiz:format")]
        public void ParolaYardimcisi_GecersizGirdilerde_FalseDonmeli(string? p, string? h)
        {
            ParolaYardimcisi.Dogrula(p, h).Should().BeFalse();
        }
    }
}
