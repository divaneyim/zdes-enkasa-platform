using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;
using ZDES.Core.Hatalar;
using ZDES.Core.Servisler;

namespace ZDES.Tests
{
    public class DefterServisiTests
    {
        [Fact]
        public void MuhasebeFisiOlustur_BacakSayisiIkiAltinda_ArgumentExceptionFirlatmali()
        {
            var defter = new DefterServisi();
            var tekBacak = new List<(string, decimal, decimal, string?)>
            {
                ("100", 100m, 0m, "Tek taraf")
            };

            Action act = () => defter.MuhasebeFisiOlustur(null!, null!, "TEST", "1", tekBacak);
            act.Should().Throw<ArgumentException>()
               .WithMessage("*en az iki satirdan olusmalidir*");
        }

        [Fact]
        public void MuhasebeFisiOlustur_DengesizBorcAlacak_LedgerImbalanceExceptionFirlatmali()
        {
            var defter = new DefterServisi();
            var dengesizBacaklar = new List<(string, decimal, decimal, string?)>
            {
                ("100", 1000m, 0m, "Kasa Artışı"),
                ("300", 0m, 800m, "Eksik Alacak Kaydı") // 200 TL eksik!
            };

            Action act = () => defter.MuhasebeFisiOlustur(null!, null!, "PARA_YATIRMA", "1", dengesizBacaklar);
            var ex = act.Should().Throw<LedgerImbalanceException>().Which;

            ex.ToplamBorc.Should().Be(1000m);
            ex.ToplamAlacak.Should().Be(800m);
            ex.Fark.Should().Be(200m);
        }

        [Fact]
        public void MuhasebeFisiOlustur_AyniSatirdaHemBorcHemAlacak_ArgumentExceptionFirlatmali()
        {
            var defter = new DefterServisi();
            var hataliBacaklar = new List<(string, decimal, decimal, string?)>
            {
                ("100", 500m, 500m, "Hem borç hem alacak"),
                ("300", 0m, 500m, "Normal")
            };

            Action act = () => defter.MuhasebeFisiOlustur(null!, null!, "TEST", "1", hataliBacaklar);
            act.Should().Throw<ArgumentException>()
               .WithMessage("*ayni anda hem borc hem alacak bulunamaz*");
        }
    }
}
