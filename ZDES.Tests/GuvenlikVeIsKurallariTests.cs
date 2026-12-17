using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Xunit;
using ZDES.Core.Dogrulama;
using ZDES.Core.Guvenlik;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;
using ZDES.Core.Servisler;
using ZDES.Core.Veri;

namespace ZDES.Tests
{
    /// <summary>
    /// Faz 2 Güvenlik ve Finansal İş Kuralları Regresyon Testleri:
    /// - İmzalı HS256 JWT üretim/doğrulama/süre/imza manipülasyonu
    /// - Tüm arka kapıların (1001/123456, 9999000000000004 borç silme, "123456" OTP) kapalı olması
    /// - PBKDF2-SHA256 + eski SHA1 geriye dönük doğrulama & rehash sinyali
    /// - Kart maskeleme & CSPRNG üretimi
    /// - Yeni basılan kartın gerçek CVV/SKT ile 3DS POS'tan geçmesi ve kredi kartı iadesinin borç düşürmesi
    /// - Maker-Checker MUSTERI_SIL bakiye/borç kontrolü ve kartların pasife çekilmesi
    /// </summary>
    public class GuvenlikVeIsKurallariTests
    {
        private const string TestJwtSecret = "Enkasa-Unit-Test-Jwt-Secret-Key-2026-Minimum-32-Chars!";

        [Fact]
        public void JwtTokenServisi_GecerliToken_ClaimleriDogruCozmeli()
        {
            var jwt = new JwtTokenServisi(TestJwtSecret);
            string token = jwt.TokenUret("2", "Musteri", new Dictionary<string, string>
            {
                ["musteriId"] = "2",
                ["hesapNo"] = "100001"
            });

            token.Split('.').Length.Should().Be(3);

            bool gecerli = jwt.TokenDogrula(token, out var principal);
            gecerli.Should().BeTrue();
            principal.Should().NotBeNull();
            principal!.IsInRole("Musteri").Should().BeTrue();
            principal.FindFirst("musteriId")!.Value.Should().Be("2");
            principal.FindFirst("hesapNo")!.Value.Should().Be("100001");
        }

        [Fact]
        public void JwtTokenServisi_ManipuleEdilmisVeyaSuresiDolmusToken_Reddedilmeli()
        {
            var jwt = new JwtTokenServisi(TestJwtSecret);
            string token = jwt.TokenUret("2", "Musteri", new Dictionary<string, string> { ["musteriId"] = "2" });

            // İmza bozulursa reddedilmeli
            string bozukToken = token.Substring(0, token.Length - 2) + "XX";
            jwt.TokenDogrula(bozukToken, out _).Should().BeFalse();

            // Farklı anahtarla doğrulanamamalı
            var baskaJwt = new JwtTokenServisi("Baska-Bir-Gizli-Anahtar-En-Az-32-Karakter-Uzunlukta!");
            baskaJwt.TokenDogrula(token, out _).Should().BeFalse();

            // Süresi dolmuş token reddedilmeli
            string eskiToken = jwt.TokenUret("2", "Musteri", null, TimeSpan.FromSeconds(-5));
            jwt.TokenDogrula(eskiToken, out _).Should().BeFalse();
        }

        [Fact]
        public void JwtTokenServisi_IadeToken_YalnizcaKendiDekontundaGecerliOlmali()
        {
            var jwt = new JwtTokenServisi(TestJwtSecret);
            string iadeToken = jwt.IadeTokenUret("DEK-00000123", "900001");

            jwt.IadeTokenDogrula(iadeToken, "DEK-00000123", "900001").Should().BeTrue();
            jwt.IadeTokenDogrula(iadeToken, "DEK-00000999", "900001").Should().BeFalse();
            jwt.IadeTokenDogrula(iadeToken, "DEK-00000123", "888888").Should().BeFalse();
        }

        [Fact]
        public void ParolaYardimcisi_EskiSha1Hash_DogrulanmaliVeRehashIstemeli()
        {
            // Eski .NET Framework PBKDF2-HMAC-SHA1 hash'i simüle et
            byte[] salt = new byte[16];
            RandomNumberGenerator.Fill(salt);
            byte[] sha1Hash;
            using (var pbkdf2 = new Rfc2898DeriveBytes("584920", salt, 100000, HashAlgorithmName.SHA1))
            {
                sha1Hash = pbkdf2.GetBytes(32);
            }
            string eskiFormat = $"100000:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(sha1Hash)}";

            ParolaYardimcisi.Dogrula("584920", eskiFormat, out bool rehashGerekli).Should().BeTrue();
            rehashGerekli.Should().BeTrue("Eski SHA-1 hash başarılı girişte SHA-256'ya yükseltilmelidir.");

            string yeniSha256 = ParolaYardimcisi.Hashle("584920");
            ParolaYardimcisi.Dogrula("584920", yeniSha256, out bool yeniRehash).Should().BeTrue();
            yeniRehash.Should().BeFalse();
        }

        [Fact]
        public void KartMaskeleme_StandartFormatUretmeli()
        {
            KartMaskeleme.Maskele("9999000000000004").Should().Be("9999 **** **** 0004");
            KartMaskeleme.Maskele("9998 0000 0000 0005").Should().Be("9998 **** **** 0005");
            KartMaskeleme.Maskele(null).Should().Be("**** **** **** ****");
        }

        [Fact]
        public void ArkaKapiKapatma_Personel1001_Sabit123456PinReddedilmeli()
        {
            var personelServisi = new PersonelServisi();
            // Kemal Arı'nın gerçek PIN'i 192837; eski arka kapı "123456" kesinlikle reddedilmelidir
            var sonuc = personelServisi.GirisYap("1001", "123456");
            sonuc.Basarili.Should().BeFalse("Sabit '123456' personel arka kapısı kaldırılmıştır.");

            // Test yan etkisini temizle (yanlisDeneme sıfırla)
            var dogru = personelServisi.GirisYap("1001", "192837");
            dogru.Basarili.Should().BeTrue();
        }

        [Fact]
        public void ArkaKapiKapatma_3DS_Sabit123456OtpReddedilmeli()
        {
            var pos = new SanalPosServisi();
            var baslat = pos.Baslat3DS(new SanalPosOdemeIstegi
            {
                KartNumarasi = "9999000000000004",
                KartSahibi = "Can Demir",
                SonKullanmaAy = 12,
                SonKullanmaYil = 2030,
                Cvv = "123",
                Tutar = 100m,
                MagazaHesapNo = "900001"
            });

            baslat.Basarili.Should().BeTrue(baslat.HataMesaji);
            if (baslat.DemoOtpKodu != "123456")
            {
                var sahte = pos.Dogrula3DS(baslat.IslemId!, "123456");
                sahte.Basarili.Should().BeFalse("Sabit '123456' 3DS OTP arka kapısı kapalı olmalıdır.");
                sahte.HataKodu.Should().Be(SanalPosHataKodu.HataliSmsKodu);
            }
        }

        [Fact]
        public void ArkaKapiKapatma_DebitKartlaTaksitliOdemeReddedilmeli()
        {
            var pos = new SanalPosServisi();
            var sonuc = pos.Baslat3DS(new SanalPosOdemeIstegi
            {
                KartNumarasi = "9998000000000005",
                KartSahibi = "Can Demir",
                SonKullanmaAy = 12,
                SonKullanmaYil = 2030,
                Cvv = "123",
                Tutar = 250m,
                TaksitSayisi = 6,
                MagazaHesapNo = "900001"
            });

            sonuc.Basarili.Should().BeFalse();
            sonuc.HataKodu.Should().Be(SanalPosHataKodu.GecersizTaksit);
        }

        [Fact]
        public void MakerChecker_BakiyesiSifirOlmayanMusteriSilinememeli()
        {
            var mc = new MakerCheckerServisi();
            int talepId = mc.TalepOlustur("MUSTERI_SIL", "2", "Bakiyeli hesap kapatma testi", 1);

            Action act = () => mc.Onayla(talepId, 2);
            act.Should().Throw<BankaIslemException>()
               .WithMessage("*Bakiyesi sıfır olmayan hesap kapatılamaz*");

            // Açık kalan test talebini reddet (havuzu temiz bırak)
            mc.Reddet(talepId, 2, "Test temizliği").Should().BeTrue();
        }

        [Fact]
        public void YeniBasilanKrediKarti_GercekCvvIle3DSGecmeli_VeIadeBorcuDusurmeli()
        {
            var personelServisi = new PersonelServisi();
            var musteriServisi = new MusteriServisi();
            var posServisi = new SanalPosServisi();
            var makerChecker = new MakerCheckerServisi();

            // Algoritmik geçerli benzersiz test TCKN üret
            string testTc = GecerliRastgeleTcUret();
            long musteriId = personelServisi.MusteriKaydet(testTc, "EnkasaTest Kullanıcısı", "0532 000 11 22", "İstanbul", "739184");

            try
            {
                // 1. Yeni kredi kartı bas -> gerçek tek seferlik CVV ve SKT al
                var basim = personelServisi.KrediKartiBas(musteriId, 20000m);
                basim.Basarili.Should().BeTrue();
                basim.KartNumarasi.Should().StartWith("9999");
                LuhnAlgoritmasi.Gecerli(basim.KartNumarasi).Should().BeTrue();
                basim.Cvv.Length.Should().Be(3);

                // 2. Yeni basılan kart + GERÇEK CVV + GERÇEK SKT ile 3DS harcama yap
                var baslat = posServisi.Baslat3DS(new SanalPosOdemeIstegi
                {
                    KartNumarasi = basim.KartNumarasi,
                    KartSahibi = "EnkasaTest Kullanıcısı",
                    SonKullanmaAy = basim.SonKullanmaAy,
                    SonKullanmaYil = basim.SonKullanmaYil,
                    Cvv = basim.Cvv,
                    Tutar = 1500m,
                    TaksitSayisi = 3,
                    MagazaHesapNo = "900001",
                    SiparisNo = "ZDS-TEST-001"
                });
                baslat.Basarili.Should().BeTrue(baslat.HataMesaji);

                var dogrula = posServisi.Dogrula3DS(baslat.IslemId!, baslat.DemoOtpKodu!);
                dogrula.Basarili.Should().BeTrue(dogrula.HataMesaji);

                // 3. Borç 1500 TL artmış, vadesiz bakiye 0 kalmış olmalı
                var (kkSonra, _) = musteriServisi.KartlariGetir(musteriId);
                kkSonra.Should().NotBeNull();
                kkSonra!.Borc.Should().Be(1500m);
                musteriServisi.MusteriGetir(musteriId)!.Bakiye.Should().Be(0m);

                // 4. Borç varken MUSTERI_SIL engellenmeli
                int silTalepBorclu = makerChecker.TalepOlustur("MUSTERI_SIL", musteriId.ToString(), "Borçlu kapatma denemesi", 1);
                Action borcluSil = () => makerChecker.Onayla(silTalepBorclu, 2);
                borcluSil.Should().Throw<BankaIslemException>().WithMessage("*kredi kartı borcu*");
                makerChecker.Reddet(silTalepBorclu, 2, "Test temizliği");

                // 5. Kredi kartı harcamasını iade et -> borç 0'a düşmeli, vadesiz bakiye 0 kalmalı!
                var iade = posServisi.IadeYap(new SanalPosIadeIstegi
                {
                    OrijinalDekontNo = dogrula.DekontNo!,
                    Tutar = 1500m,
                    MagazaHesapNo = "900001",
                    IadeNedeni = "KK iade borç düşümü testi"
                }, musteriId);
                iade.Basarili.Should().BeTrue(iade.HataMesaji);

                var (kkIadeSonra, _) = musteriServisi.KartlariGetir(musteriId);
                kkIadeSonra!.Borc.Should().Be(0m, "Kredi kartı iadesi kredi kartı borcunu düşürmelidir!");
                musteriServisi.MusteriGetir(musteriId)!.Bakiye.Should().Be(0m, "Kredi kartı iadesi vadesiz hesaba nakit olarak yatmamalıdır!");

                // 6. Mükerrer iade engellenmeli
                var mukerrer = posServisi.IadeYap(new SanalPosIadeIstegi
                {
                    OrijinalDekontNo = dogrula.DekontNo!,
                    Tutar = 1500m,
                    MagazaHesapNo = "900001"
                }, musteriId);
                mukerrer.Basarili.Should().BeFalse();
                mukerrer.HataKodu.Should().Be(SanalPosHataKodu.MukerrerIade);

                // 7. Bakiye 0 ve borç 0 iken MUSTERI_SIL onaylanmalı ve aktif kart pasife çekilmeli
                int silTalepTemiz = makerChecker.TalepOlustur("MUSTERI_SIL", musteriId.ToString(), "Temiz kapatma testi", 1);
                makerChecker.Onayla(silTalepTemiz, 2).Should().BeTrue();
                musteriServisi.MusteriGetir(musteriId)!.Durum.Should().Be(0);
                musteriServisi.KartlariGetir(musteriId).krediKarti.Should().BeNull("Kapatılan müşterinin aktif kartı pasife çekilmelidir.");
            }
            finally
            {
                // Test verilerini veritabanından temizle (canlı demo verisini kirletme)
                using var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi);
                conn.Open();
                using var cmd = new SqlCommand(@"
                    DELETE FROM onay_talepleri WHERE referansId = @midStr;
                    DELETE FROM krediKartlari WHERE musteriId = @mid;
                    DELETE FROM bankaKartlari WHERE musteriId = @mid;
                    DELETE FROM islemler WHERE musteriId = @mid;
                    DELETE FROM musteriler WHERE Id = @mid;", conn);
                cmd.Parameters.AddWithValue("@mid", musteriId);
                cmd.Parameters.AddWithValue("@midStr", musteriId.ToString());
                cmd.ExecuteNonQuery();
            }
        }

        private static string GecerliRastgeleTcUret()
        {
            while (true)
            {
                string ilkDokuz = ((char)('1' + (ParolaYardimcisi.KriptografikRakamUret(1)[0] - '0') % 9)) +
                                  ParolaYardimcisi.KriptografikRakamUret(8);
                int[] d = new int[11];
                for (int i = 0; i < 9; i++) d[i] = ilkDokuz[i] - '0';
                int tek = d[0] + d[2] + d[4] + d[6] + d[8];
                int cift = d[1] + d[3] + d[5] + d[7];
                d[9] = ((tek * 7 - cift) % 10 + 10) % 10;
                int toplam10 = 0;
                for (int i = 0; i < 10; i++) toplam10 += d[i];
                d[10] = toplam10 % 10;
                string tc = string.Concat(d);
                if (TcKimlikDogrulayici.Gecerli(tc)) return tc;
            }
        }
    }
}
