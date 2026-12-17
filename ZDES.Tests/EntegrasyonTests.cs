using System;
using System.Linq;
using FluentAssertions;
using Xunit;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;
using ZDES.Core.Servisler;

namespace ZDES.Tests
{
    public class EntegrasyonTests
    {
        private readonly IMusteriServisi _musteriServisi = new MusteriServisi();
        private readonly IPersonelServisi _personelServisi = new PersonelServisi();
        private readonly IMakerCheckerServisi _makerChecker = new MakerCheckerServisi();
        private readonly ISanalPosServisi _sanalPos = new SanalPosServisi();

        [Fact]
        public void Musteri_GirisYap_DogruBilgilerle_BasariliDonmeli()
        {
            var sonuc = _musteriServisi.GirisYap("12345678901", "584920");
            sonuc.Basarili.Should().BeTrue();
            sonuc.AdSoyad.Should().Be("Can Demir");
            sonuc.HesapNo.Should().Be("100001");
            sonuc.Bakiye.Should().BeGreaterThan(0);
        }

        [Fact]
        public void Personel_GirisYap_TcVeSicilNoIle_RbacRolleriyleBasariliDonmeli()
        {
            // 1. Gişe Yetkilisi (TC ile giriş)
            var gise = _personelServisi.GirisYap("11111111110", "192837");
            gise.Basarili.Should().BeTrue();
            gise.AdSoyad.Should().Contain("Kemal Arı");
            gise.Rol.Should().Be("GISE_PERSONELI");
            gise.SicilNo.Should().Be("1001");

            // 2. Gişe Yetkilisi (Sicil No ile giriş)
            var giseSicil = _personelServisi.GirisYap("1001", "192837");
            giseSicil.Basarili.Should().BeTrue();

            // 3. Şube Müdürü (TC ile giriş)
            var mudur = _personelServisi.GirisYap("22222222220", "948201");
            mudur.Basarili.Should().BeTrue();
            mudur.AdSoyad.Should().Contain("Zeynep Kaya");
            mudur.Rol.Should().Be("SUBE_MUDURU");
            mudur.SicilNo.Should().Be("1002");

            // 4. Şube Müdürü (Sicil No ile giriş)
            var mudurSicil = _personelServisi.GirisYap("1002", "948201");
            mudurSicil.Basarili.Should().BeTrue();
        }

        [Fact]
        public void ParaCek_Ve_ParaYatir_CiftTarafliDefterle_BasariylaCalismali()
        {
            var musteri = _musteriServisi.MusteriGetir(2); // Can Demir
            musteri.Should().NotBeNull();
            decimal baslangicBakiye = musteri!.Bakiye;

            // 1. Para Çek (1.000 TL)
            decimal sonBakiye = _musteriServisi.ParaCek(musteri.Id, 1000m);
            sonBakiye.Should().Be(baslangicBakiye - 1000m);

            // 2. Para Yatır (1.000 TL)
            decimal telafiBakiye = _musteriServisi.ParaYatir(musteri.Id, 1000m);
            telafiBakiye.Should().Be(baslangicBakiye);

            // 3. İşlem hareketlerini kontrol et
            var hareketler = _musteriServisi.HesapHareketleriGetir(musteri.Id, 5);
            hareketler.Should().NotBeEmpty();
            hareketler.Any(h => h.IslemTuru == "PARA_CEKME" && h.Tutar == 1000m).Should().BeTrue();
            hareketler.Any(h => h.IslemTuru == "PARA_YATIRMA" && h.Tutar == 1000m).Should().BeTrue();
        }

        [Fact]
        public void MakerChecker_GiseOnaylayamaz_MudurOnaylar_MakerKendiTalebiniOnaylayamaz()
        {
            long makerGiseId = 1;   // Kemal Arı (Gişe)
            long checkerMudurId = 2; // Zeynep Kaya (Müdür)

            // 1. Talep oluştur (Blokaj Kaldırma talebi)
            int talepId = _makerChecker.TalepOlustur("BLOKAJ_KALDIRMA", "2", "Test blokaj kaldırma", makerGiseId);
            talepId.Should().BeGreaterThan(0);

            // 2. Gişe personeli onaylamayı dener -> RBAC yetkisiz onay hatası fırlatmalı!
            Action giseOnaylama = () => _makerChecker.Onayla(talepId, makerGiseId);
            giseOnaylama.Should().Throw<YetkisizOnayException>()
                        .WithMessage("*Yalnızca Şube Müdürü*");

            // 3. Şube Müdürü onaylar -> Başarılı olmalı
            bool onaySonucu = _makerChecker.Onayla(talepId, checkerMudurId);
            onaySonucu.Should().BeTrue();

            // 4. Şube Müdürü kendisi talep açarsa ve kendisi onaylamaya çalışırsa -> Dört Göz İhlali!
            int mudurTalepId = _makerChecker.TalepOlustur("MUSTERI_SIL", "2", "Müdür silme talebi", checkerMudurId);
            Action mudurKendiOnaylama = () => _makerChecker.Onayla(mudurTalepId, checkerMudurId);
            mudurKendiOnaylama.Should().Throw<YetkisizOnayException>()
                              .WithMessage("*Dört Göz İlkesi İhlali*");
        }

        [Fact]
        public void SanalPos_Magaza_OdemeVeIadeAkisi_BasariylaTamamlanmali()
        {
            // 1. 3DS Başlat
            var istek = new SanalPosOdemeIstegi
            {
                KartNumarasi = "9999000000000004", // Can Demir Kredi Kartı
                KartSahibi = "Can Demir",
                SonKullanmaAy = 12,
                SonKullanmaYil = 2030,
                Cvv = "123",
                Tutar = 2500m,
                MagazaHesapNo = "900001",
                SiparisNo = "W904819201",
                SiparisAciklamasi = "ZDES Kulaklık Alışverişi"
            };

            var baslatSonuc = _sanalPos.Baslat3DS(istek);
            baslatSonuc.Basarili.Should().BeTrue(baslatSonuc.HataMesaji);
            baslatSonuc.IslemId.Should().NotBeNullOrEmpty();
            baslatSonuc.MaskeliTelefon.Should().NotBeNullOrEmpty();

            // 2. 3DS Doğrula (Simülasyondaki OTP kodu ile)
            var dogrulaSonuc = _sanalPos.Dogrula3DS(baslatSonuc.IslemId!, baslatSonuc.OtpKoduSimulasyon!);
            dogrulaSonuc.Basarili.Should().BeTrue();
            dogrulaSonuc.DekontNo.Should().NotBeNullOrEmpty();

            // 3. Kontrollü İade Yap
            var iadeSonuc = _sanalPos.IadeYap(new SanalPosIadeIstegi
            {
                OrijinalDekontNo = dogrulaSonuc.DekontNo!,
                Tutar = 2500m,
                MagazaHesapNo = "900001",
                IadeNedeni = "Müşteri iade talebi"
            });
            iadeSonuc.Basarili.Should().BeTrue();
        }
    }
}
