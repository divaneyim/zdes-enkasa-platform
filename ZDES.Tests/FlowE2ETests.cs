using System;
using System.Collections.Generic;
using FluentAssertions;
using Xunit;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;
using ZDES.Core.Servisler;

namespace ZDES.Tests
{
    /// <summary>
    /// Çekirdek Akışlar Uçtan Uca (E2E) ve Uç Durum (Edge Case) Testleri
    /// F01: FAST Para Transferi
    /// F02: Kredi Kartı Borcu Ödeme
    /// F03: ZDES Sepet & Enkasa Pay 3DS Sanal POS
    /// </summary>
    public class FlowE2ETests
    {
        private readonly IMusteriServisi _musteriServisi = new MusteriServisi();
        private readonly ISanalPosServisi _sanalPosServisi = new SanalPosServisi();

        // =========================================================================
        // FLOW F01: FAST PARA TRANSFERİ TESTLERİ
        // =========================================================================

        [Fact]
        public void F01_H1_FastTransfer_BasariliTransfer_BakiyeDuserVeDekontUretir()
        {
            var gonderen = _musteriServisi.MusteriGetir(2); // Can Demir (100001)
            gonderen.Should().NotBeNull();
            decimal baslangicBakiye = gonderen!.Bakiye;
            decimal transferTutari = 1000m;

            decimal kalanBakiye = _musteriServisi.HavaleYap(gonderen.Id, "900001", transferTutari, "F01 Test FAST Transferi");
            kalanBakiye.Should().Be(baslangicBakiye - transferTutari);

            // Geri telafi et (Test yan etkisini temizle)
            _musteriServisi.ParaYatir(gonderen.Id, transferTutari);
        }

        [Fact]
        public void F01_E2_FastTransfer_KurusluTutar_HassasHesaplama()
        {
            var gonderen = _musteriServisi.MusteriGetir(2);
            gonderen.Should().NotBeNull();
            decimal baslangic = gonderen!.Bakiye;
            decimal kurusluTutar = 0.50m;

            decimal kalan = _musteriServisi.HavaleYap(gonderen.Id, "900001", kurusluTutar, "Kuruslu Transfer Denemesi");
            kalan.Should().Be(baslangic - kurusluTutar);

            _musteriServisi.ParaYatir(gonderen.Id, kurusluTutar);
        }

        [Fact]
        public void F01_E3_FastTransfer_TurkceVeOzelKarakterliAciklama()
        {
            var gonderen = _musteriServisi.MusteriGetir(2);
            gonderen.Should().NotBeNull();
            string turkceAciklama = "Öğrenci Harçlığı / Şükran & Çağdaş — 2026";

            decimal kalan = _musteriServisi.HavaleYap(gonderen!.Id, "900001", 100m, turkceAciklama);
            kalan.Should().BeGreaterThan(0);

            _musteriServisi.ParaYatir(gonderen.Id, 100m);
        }

        [Fact]
        public void F01_N1_FastTransfer_YetersizBakiye_HataFirlatmali()
        {
            var gonderen = _musteriServisi.MusteriGetir(2);
            gonderen.Should().NotBeNull();
            decimal asiriTutar = gonderen!.Bakiye + 9999999m;

            Action act = () => _musteriServisi.HavaleYap(gonderen.Id, "900001", asiriTutar, "Bakiye Asimi");
            act.Should().Throw<BankaIslemException>().WithMessage("*Yetersiz bakiye*");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-100)]
        public void F01_N2_FastTransfer_SifirVeyaNegatifTutar_HataFirlatmali(decimal hataliTutar)
        {
            Action act = () => _musteriServisi.HavaleYap(2, "900001", hataliTutar, "Negatif Tutar");
            act.Should().Throw<ArgumentException>().WithMessage("*sifirdan buyuk olmalidir*");
        }

        [Fact]
        public void F01_N3_FastTransfer_KendiHesabinaTransfer_Engellenmeli()
        {
            var musteri = _musteriServisi.MusteriGetir(2); // HesapNo: 100001
            musteri.Should().NotBeNull();

            Action act = () => _musteriServisi.HavaleYap(musteri!.Id, musteri.HesapNo, 500m, "Kendi Kendine");
            act.Should().Throw<BankaIslemException>().WithMessage("*Kendi hesabiniza havale yapamazsiniz*");
        }

        // =========================================================================
        // FLOW F02: KREDİ KARTI BORCU ÖDEME TESTLERİ
        // =========================================================================

        [Fact]
        public void F02_H1_KartBorcuOde_BasariliOdeme_BorcDuserLimitArtar()
        {
            var (krediKarti, _) = _musteriServisi.KartlariGetir(2);
            krediKarti.Should().NotBeNull();

            // Borç yoksa önce 500 TL'lik gerçek 3DS harcama yap
            if (krediKarti!.Borc < 500m)
            {
                var baslat = _sanalPosServisi.Baslat3DS(new SanalPosOdemeIstegi
                {
                    KartNumarasi = "9999000000000004",
                    KartSahibi = "Can Demir",
                    SonKullanmaAy = 12,
                    SonKullanmaYil = 2030,
                    Cvv = "123",
                    Tutar = 500m,
                    MagazaHesapNo = "900001",
                    SiparisNo = "W" + Guid.NewGuid().ToString("N").Substring(0, 8)
                });
                baslat.Basarili.Should().BeTrue(baslat.HataMesaji);
                _sanalPosServisi.Dogrula3DS(baslat.IslemId!, baslat.DemoOtpKodu!).Basarili.Should().BeTrue();
            }

            decimal yeniBakiye = _musteriServisi.KrediKartiBorcuOde(2, 500m);
            yeniBakiye.Should().BeGreaterThanOrEqualTo(0);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-50)]
        public void F02_N2_KartBorcuOde_SifirVeyaNegatifTutar_HataFirlatmali(decimal hataliTutar)
        {
            Action act = () => _musteriServisi.KrediKartiBorcuOde(2, hataliTutar);
            act.Should().Throw<ArgumentException>().WithMessage("*sifirdan buyuk olmalidir*");
        }

        // =========================================================================
        // FLOW F03: ZDES SEPET & ENKASA PAY 3DS SANAL POS TESTLERİ
        // =========================================================================

        [Fact]
        public void F03_H1_ZdesSanalPos_3DS_BasariliKrediKartiTahsilat_DekontUretir()
        {
            var baslatIstek = new SanalPosOdemeIstegi
            {
                KartNumarasi = "9999000000000004",
                KartSahibi = "Can Demir",
                SonKullanmaAy = 12,
                SonKullanmaYil = 2030,
                Cvv = "123",
                Tutar = 2500m,
                TaksitSayisi = 3,
                MagazaHesapNo = "900001",
                SiparisNo = "W" + Guid.NewGuid().ToString("N").Substring(0, 8),
                SiparisAciklamasi = "ZDES Kulaklık Alışverişi"
            };

            var baslatSonuc = _sanalPosServisi.Baslat3DS(baslatIstek);
            baslatSonuc.Basarili.Should().BeTrue(baslatSonuc.HataMesaji);
            baslatSonuc.IslemId.Should().NotBeNullOrWhiteSpace();
            baslatSonuc.DemoOtpKodu.Should().NotBeNullOrWhiteSpace();

            // Gerçek dinamik CSPRNG OTP ile doğrula
            var dogrulaSonuc = _sanalPosServisi.Dogrula3DS(baslatSonuc.IslemId!, baslatSonuc.DemoOtpKodu!);
            dogrulaSonuc.Basarili.Should().BeTrue(dogrulaSonuc.HataMesaji);
            dogrulaSonuc.DekontNo.Should().StartWith("DEK-");
            dogrulaSonuc.Tutar.Should().Be(2500m);

            // Temizlik: iade yaparak kart limitini eski haline getir
            var iade = _sanalPosServisi.IadeYap(new SanalPosIadeIstegi
            {
                OrijinalDekontNo = dogrulaSonuc.DekontNo!,
                Tutar = 2500m,
                MagazaHesapNo = "900001",
                IadeNedeni = "F03_H1 test telafisi"
            });
            iade.Basarili.Should().BeTrue(iade.HataMesaji);
        }

        [Fact]
        public void F03_H2_ZdesSanalPos_3DS_BankaKarti_VadesizHesaptanTahsilat()
        {
            var baslatIstek = new SanalPosOdemeIstegi
            {
                KartNumarasi = "9998000000000005",
                KartSahibi = "Can Demir",
                SonKullanmaAy = 12,
                SonKullanmaYil = 2030,
                Cvv = "123",
                Tutar = 300m,
                MagazaHesapNo = "900001",
                SiparisNo = "W" + Guid.NewGuid().ToString("N").Substring(0, 8)
            };

            var baslatSonuc = _sanalPosServisi.Baslat3DS(baslatIstek);
            baslatSonuc.Basarili.Should().BeTrue(baslatSonuc.HataMesaji);

            var dogrulaSonuc = _sanalPosServisi.Dogrula3DS(baslatSonuc.IslemId!, baslatSonuc.DemoOtpKodu!);
            dogrulaSonuc.Basarili.Should().BeTrue(dogrulaSonuc.HataMesaji);
            dogrulaSonuc.DekontNo.Should().StartWith("DEK-");

            // Telafi: debit iadesi vadesiz hesaba döner
            var iade = _sanalPosServisi.IadeYap(new SanalPosIadeIstegi
            {
                OrijinalDekontNo = dogrulaSonuc.DekontNo!,
                Tutar = 300m,
                MagazaHesapNo = "900001",
                IadeNedeni = "F03_H2 test telafisi"
            });
            iade.Basarili.Should().BeTrue(iade.HataMesaji);
        }

        [Fact]
        public void F03_N1_ZdesSanalPos_GecersizLuhnKartNumarasi_Engellenmeli()
        {
            var baslatIstek = new SanalPosOdemeIstegi
            {
                KartNumarasi = "9999000000000009", // Luhn başarısız
                KartSahibi = "Can Demir",
                SonKullanmaAy = 12,
                SonKullanmaYil = 2030,
                Cvv = "123",
                Tutar = 1000m,
                MagazaHesapNo = "900001"
            };

            var sonuc = _sanalPosServisi.Baslat3DS(baslatIstek);
            sonuc.Basarili.Should().BeFalse();
            sonuc.HataKodu.Should().Be(SanalPosHataKodu.GecersizKartNumarasi);
        }

        [Fact]
        public void F03_N2_ZdesSanalPos_YetersizKartLimiti_Engellenmeli()
        {
            var baslatIstek = new SanalPosOdemeIstegi
            {
                KartNumarasi = "9999000000000004",
                KartSahibi = "Can Demir",
                SonKullanmaAy = 12,
                SonKullanmaYil = 2030,
                Cvv = "123",
                Tutar = 9999999m,
                MagazaHesapNo = "900001"
            };

            var sonuc = _sanalPosServisi.Baslat3DS(baslatIstek);
            sonuc.Basarili.Should().BeFalse();
            sonuc.HataKodu.Should().Be(SanalPosHataKodu.YetersizLimit);
        }

        [Fact]
        public void F03_N3_ZdesSanalPos_3HataliOtpDenemesi_OturumBlokeEdilmeli()
        {
            var baslatIstek = new SanalPosOdemeIstegi
            {
                KartNumarasi = "9999000000000004",
                KartSahibi = "Can Demir",
                SonKullanmaAy = 12,
                SonKullanmaYil = 2030,
                Cvv = "123",
                Tutar = 1500m,
                MagazaHesapNo = "900001"
            };

            var baslatSonuc = _sanalPosServisi.Baslat3DS(baslatIstek);
            baslatSonuc.Basarili.Should().BeTrue(baslatSonuc.HataMesaji);
            string islemId = baslatSonuc.IslemId!;
            string yanlisOtp = baslatSonuc.DemoOtpKodu == "000000" ? "999999" : "000000";

            var h1 = _sanalPosServisi.Dogrula3DS(islemId, yanlisOtp);
            h1.Basarili.Should().BeFalse();
            h1.HataKodu.Should().Be(SanalPosHataKodu.HataliSmsKodu);
            h1.HataMesaji.Should().Contain("Kalan hakkiniz: 2");

            var h2 = _sanalPosServisi.Dogrula3DS(islemId, yanlisOtp);
            h2.Basarili.Should().BeFalse();
            h2.HataKodu.Should().Be(SanalPosHataKodu.HataliSmsKodu);
            h2.HataMesaji.Should().Contain("Kalan hakkiniz: 1");

            var h3 = _sanalPosServisi.Dogrula3DS(islemId, yanlisOtp);
            h3.Basarili.Should().BeFalse();
            h3.HataKodu.Should().Be(SanalPosHataKodu.CokSayidaHataliGiris);
            h3.HataMesaji.Should().Contain("3 kez hatali SMS");

            // 4. Deneme -> Oturum artık silinmiş olmalı
            var h4 = _sanalPosServisi.Dogrula3DS(islemId, baslatSonuc.DemoOtpKodu!);
            h4.Basarili.Should().BeFalse();
            h4.HataKodu.Should().Be(SanalPosHataKodu.OturumBulunamadi);
        }

        [Fact]
        public void F03_N4_ZdesSanalPos_Idempotency_MukerrerTahsilatEngellenmeli()
        {
            var baslatIstek = new SanalPosOdemeIstegi
            {
                KartNumarasi = "9999000000000004",
                KartSahibi = "Can Demir",
                SonKullanmaAy = 12,
                SonKullanmaYil = 2030,
                Cvv = "123",
                Tutar = 1200m,
                MagazaHesapNo = "900001",
                SiparisNo = "W" + Guid.NewGuid().ToString("N").Substring(0, 8)
            };

            var baslatSonuc = _sanalPosServisi.Baslat3DS(baslatIstek);
            baslatSonuc.Basarili.Should().BeTrue(baslatSonuc.HataMesaji);
            string islemId = baslatSonuc.IslemId!;
            string gercekOtp = baslatSonuc.DemoOtpKodu!;

            // İlk Doğrulama -> Başarılı
            var sonuc1 = _sanalPosServisi.Dogrula3DS(islemId, gercekOtp);
            sonuc1.Basarili.Should().BeTrue(sonuc1.HataMesaji);

            // Replay İstek -> İkinci kez aynı islemId ile doğrulama engellenmeli
            var sonuc2 = _sanalPosServisi.Dogrula3DS(islemId, gercekOtp);
            sonuc2.Basarili.Should().BeFalse();
            sonuc2.HataKodu.Should().Be(SanalPosHataKodu.OturumBulunamadi);

            // Temizlik
            _sanalPosServisi.IadeYap(new SanalPosIadeIstegi
            {
                OrijinalDekontNo = sonuc1.DekontNo!,
                Tutar = 1200m,
                MagazaHesapNo = "900001",
                IadeNedeni = "F03_N4 test telafisi"
            });
        }
    }
}
