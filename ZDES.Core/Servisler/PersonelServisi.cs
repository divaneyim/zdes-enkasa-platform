using System;
using Microsoft.Data.SqlClient;
using ZDES.Core.Dogrulama;
using ZDES.Core.Guvenlik;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;
using ZDES.Core.Veri;

namespace ZDES.Core.Servisler
{
    public interface IPersonelServisi
    {
        GirisSonucu GirisYap(string kimlikNo, string pin);
        long MusteriKaydet(string tcNo, string adSoyad, string? telefon, string? adres, string pin);
        Musteri? MusteriAra(string tcNo);
        KartBasimSonucu KrediKartiBas(long musteriId, decimal limit);
        KartBasimSonucu BankaKartiBas(long musteriId);
        int BlokeKaldirTalepEt(long musteriId, long makerPersonelId, string neden);
        int MusteriSilTalepEt(long musteriId, long makerPersonelId, string neden);
    }

    public class PersonelServisi : IPersonelServisi
    {
        private const string GenelPersonelGirisHatasi = "Sicil No veya şifre hatalı.";
        private const decimal VarsayilanMaksimumKartLimiti = 500000.00m;
        private readonly IMakerCheckerServisi _makerCheckerServisi;

        public PersonelServisi(IMakerCheckerServisi? makerCheckerServisi = null)
        {
            _makerCheckerServisi = makerCheckerServisi ?? new MakerCheckerServisi();
        }

        public GirisSonucu GirisYap(string kimlikNo, string pin)
        {
            if (string.IsNullOrWhiteSpace(kimlikNo) || string.IsNullOrWhiteSpace(pin))
                return GirisSonucu.Hata("Kimlik / Sicil no ve şifre boş olamaz.");

            kimlikNo = kimlikNo.Trim();
            pin = pin.Trim();

            bool gecerliSicil = kimlikNo.Length >= 4 && kimlikNo.Length <= 6 && int.TryParse(kimlikNo, out _);
            bool gecerliTcFormat = kimlikNo.Length == 11 && long.TryParse(kimlikNo, out _);

            if (!gecerliSicil && !gecerliTcFormat)
                return GirisSonucu.Hata("Personel Sicil Numarası 4-6 haneli sayısal bir değer olmalıdır (Örn: 1001, 1002).");

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();

                long id = 0;
                string sicilNo = string.Empty;
                string tcNo = string.Empty;
                string adSoyad = string.Empty;
                string hashliParola = string.Empty;
                string unvan = string.Empty;
                string rol = string.Empty;
                string subeKodu = string.Empty;
                int durum = 0;
                int yanlisDeneme = 0;
                bool kayitVar;

                // Yalnızca gerçek personeller tablosunda sicilNo veya tcNo eşleşmesi (arka kapı / sihirli alias YOK)
                const string sql = @"
                    SELECT Id, sicilNo, tcNo, adSoyad, parola, unvan, rol, subeKodu, durum, yanlisDeneme
                    FROM personeller
                    WHERE sicilNo = @k OR tcNo = @k;";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@k", kimlikNo);
                    using (var dr = cmd.ExecuteReader())
                    {
                        kayitVar = dr.Read();
                        if (kayitVar)
                        {
                            id = Convert.ToInt64(dr["Id"]);
                            sicilNo = dr["sicilNo"].ToString()!;
                            tcNo = dr["tcNo"].ToString()!;
                            adSoyad = dr["adSoyad"].ToString()!;
                            hashliParola = dr["parola"].ToString()!;
                            unvan = dr["unvan"].ToString()!;
                            rol = dr["rol"].ToString()!;
                            subeKodu = dr["subeKodu"].ToString()!;
                            durum = Convert.ToInt32(dr["durum"]);
                            yanlisDeneme = Convert.ToInt32(dr["yanlisDeneme"]);
                        }
                    }
                }

                if (!kayitVar)
                {
                    ParolaYardimcisi.SahteHashDogrula(pin);
                    if (gecerliTcFormat)
                        return GirisSonucu.Hata("Bu terminal yalnızca yetkili banka personeli (Sicil No) girişine açıktır. Bireysel müşteri girişi için Enkasa ATM / Mobil uygulamasını kullanınız.");

                    return GirisSonucu.Hata(GenelPersonelGirisHatasi);
                }

                if (durum != 1)
                {
                    ParolaYardimcisi.SahteHashDogrula(pin);
                    return GirisSonucu.Hata("Personel hesabı pasif / askıya alınmış durumdadır.", bloke: true);
                }

                // Salt PBKDF2 hash doğrulaması — hardcoded arka kapı PIN'leri tamamen kaldırılmıştır
                if (ParolaYardimcisi.Dogrula(pin, hashliParola, out bool rehashGerekli))
                {
                    if (yanlisDeneme > 0)
                    {
                        using (var sifirla = new SqlCommand("UPDATE personeller SET yanlisDeneme = 0 WHERE Id = @id;", conn))
                        {
                            sifirla.Parameters.AddWithValue("@id", id);
                            sifirla.ExecuteNonQuery();
                        }
                    }

                    if (rehashGerekli)
                    {
                        string yeniHash = ParolaYardimcisi.Hashle(pin);
                        using (var rehashCmd = new SqlCommand("UPDATE personeller SET parola = @yeni WHERE Id = @id AND parola = @eski;", conn))
                        {
                            rehashCmd.Parameters.AddWithValue("@yeni", yeniHash);
                            rehashCmd.Parameters.AddWithValue("@id", id);
                            rehashCmd.Parameters.AddWithValue("@eski", hashliParola);
                            rehashCmd.ExecuteNonQuery();
                        }
                    }

                    return GirisSonucu.PersonelBasari(id, sicilNo, adSoyad, unvan, rol, subeKodu, tcNo);
                }

                // Atomik hatalı deneme artırımı
                const string artirSql = @"
                    UPDATE personeller
                    SET yanlisDeneme = yanlisDeneme + 1,
                        durum = CASE WHEN yanlisDeneme + 1 >= 3 THEN 0 ELSE durum END
                    OUTPUT INSERTED.durum
                    WHERE Id = @id;";

                int yeniDurum = 1;
                using (var artir = new SqlCommand(artirSql, conn))
                {
                    artir.Parameters.AddWithValue("@id", id);
                    object? dObj = artir.ExecuteScalar();
                    if (dObj != null) yeniDurum = Convert.ToInt32(dObj);
                }

                if (yeniDurum == 0)
                    return GirisSonucu.Hata("3 kez hatalı şifre girdiniz. Personel oturumunuz güvenlik nedeniyle kilitlendi.", bloke: true);

                return GirisSonucu.Hata(GenelPersonelGirisHatasi);
            }
        }

        public long MusteriKaydet(string tcNo, string adSoyad, string? telefon, string? adres, string pin)
        {
            if (!TcKimlikDogrulayici.Gecerli(tcNo))
                throw new ArgumentException("Geçersiz T.C. Kimlik Numarası!");

            if (string.IsNullOrWhiteSpace(adSoyad))
                throw new ArgumentException("Müşteri ad soyad boş olamaz.");

            if (!PinDogrulayici.Gecerli(pin, out string pinHata))
                throw new ArgumentException(pinHata);

            string hesapNo = ParolaYardimcisi.KriptografikRakamUret(6);
            string hashliPin = ParolaYardimcisi.Hashle(pin.Trim());

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                const string sql = @"
                    INSERT INTO musteriler (tcNo, adSoyad, telefon, adres, parola, bakiye, durum, hesapNo, yanlisDeneme)
                    OUTPUT INSERTED.Id
                    VALUES (@tc, @ad, @tel, @adres, @parola, 0.00, 1, @hesapNo, 0);";

                try
                {
                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@tc", tcNo.Trim());
                        cmd.Parameters.AddWithValue("@ad", adSoyad.Trim());
                        cmd.Parameters.AddWithValue("@tel", (object?)telefon ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@adres", (object?)adres ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@parola", hashliPin);
                        cmd.Parameters.AddWithValue("@hesapNo", hesapNo);

                        return Convert.ToInt64(cmd.ExecuteScalar());
                    }
                }
                catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                {
                    throw new BankaIslemException("Bu T.C. Kimlik Numarası veya hesap numarası ile kayıtlı bir müşteri zaten bulunmaktadır.", ex);
                }
            }
        }

        public Musteri? MusteriAra(string tcNo)
        {
            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                const string sql = "SELECT Id, tcNo, adSoyad, adres, telefon, bakiye, durum, hesapNo, yanlisDeneme FROM musteriler WHERE tcNo = @tc;";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@tc", tcNo.Trim());
                    using (var dr = cmd.ExecuteReader())
                    {
                        if (!dr.Read()) return null;
                        return new Musteri
                        {
                            Id = Convert.ToInt64(dr["Id"]),
                            TcNo = dr["tcNo"].ToString()!,
                            AdSoyad = dr["adSoyad"].ToString()!,
                            Adres = dr["adres"] != DBNull.Value ? dr["adres"].ToString() : null,
                            Telefon = dr["telefon"] != DBNull.Value ? dr["telefon"].ToString() : null,
                            Bakiye = Convert.ToDecimal(dr["bakiye"]),
                            Durum = Convert.ToInt32(dr["durum"]),
                            HesapNo = dr["hesapNo"].ToString()!,
                            YanlisDeneme = Convert.ToInt32(dr["yanlisDeneme"])
                        };
                    }
                }
            }
        }

        public KartBasimSonucu KrediKartiBas(long musteriId, decimal limit)
        {
            if (limit <= 0 || limit > VarsayilanMaksimumKartLimiti)
                throw new ArgumentException($"Kredi kartı limiti 0 ile {VarsayilanMaksimumKartLimiti:N0} TL arasında olmalıdır.", nameof(limit));

            string kartNo = KriptografikKartNoUret("9999");
            string cvv = ParolaYardimcisi.KriptografikRakamUret(3);
            string cvvHash = ParolaYardimcisi.Hashle(cvv);

            DateTime bugun = DateTime.Today;
            int sktAy = bugun.Month;
            int sktYil = bugun.Year + 4;

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                using (var tr = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Müşterinin aktif olduğunu doğrula
                        using (var mCmd = new SqlCommand("SELECT durum FROM musteriler WITH (UPDLOCK, ROWLOCK) WHERE Id = @mid;", conn, tr))
                        {
                            mCmd.Parameters.AddWithValue("@mid", musteriId);
                            object? dObj = mCmd.ExecuteScalar();
                            if (dObj == null)
                                throw new BankaIslemException("Kart basılacak müşteri bulunamadı.");
                            if (Convert.ToInt32(dObj) != 1)
                                throw new BankaIslemException("Pasif veya bloke durumdaki müşteriye kredi kartı basılamaz.");
                        }

                        // 2. Tek aktif kart kontrolü (eşzamanlı çift basım engeli)
                        using (var kCmd = new SqlCommand("SELECT COUNT(*) FROM krediKartlari WITH (UPDLOCK, HOLDLOCK) WHERE musteriId = @mid AND durum = 1;", conn, tr))
                        {
                            kCmd.Parameters.AddWithValue("@mid", musteriId);
                            if (Convert.ToInt32(kCmd.ExecuteScalar()) > 0)
                                throw new BankaIslemException("Müşterinin zaten aktif bir kredi kartı bulunmaktadır.");
                        }

                        const string sql = @"
                            INSERT INTO krediKartlari (musteriId, kartNumarasi, sonKullanmaAy, sonKullanmaYil, cvvHash, kartLimiti, borc, sonOdemeTarihi, durum)
                            OUTPUT INSERTED.Id
                            VALUES (@mid, @kartNo, @ay, @yil, @cvv, @limit, 0.00, DATEADD(month, 1, GETDATE()), 1);";

                        long kartId;
                        using (var cmd = new SqlCommand(sql, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@mid", musteriId);
                            cmd.Parameters.AddWithValue("@kartNo", kartNo);
                            cmd.Parameters.AddWithValue("@ay", sktAy);
                            cmd.Parameters.AddWithValue("@yil", sktYil);
                            cmd.Parameters.AddWithValue("@cvv", cvvHash);
                            cmd.Parameters.AddWithValue("@limit", limit);
                            kartId = Convert.ToInt64(cmd.ExecuteScalar());
                        }

                        tr.Commit();

                        return new KartBasimSonucu
                        {
                            Basarili = true,
                            KartId = kartId,
                            KartNumarasi = kartNo,
                            Cvv = cvv,
                            SonKullanmaAy = sktAy,
                            SonKullanmaYil = sktYil,
                            KartTuru = "KREDI",
                            Limit = limit
                        };
                    }
                    catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                    {
                        try { tr.Rollback(); } catch { }
                        throw new BankaIslemException("Müşterinin zaten aktif bir kredi kartı bulunuyor veya kart numarası çakıştı.", ex);
                    }
                    catch
                    {
                        try { tr.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public KartBasimSonucu BankaKartiBas(long musteriId)
        {
            string kartNo = KriptografikKartNoUret("9998");
            string cvv = ParolaYardimcisi.KriptografikRakamUret(3);
            string cvvHash = ParolaYardimcisi.Hashle(cvv);

            DateTime bugun = DateTime.Today;
            int sktAy = bugun.Month;
            int sktYil = bugun.Year + 4;

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                using (var tr = conn.BeginTransaction())
                {
                    try
                    {
                        using (var mCmd = new SqlCommand("SELECT durum FROM musteriler WITH (UPDLOCK, ROWLOCK) WHERE Id = @mid;", conn, tr))
                        {
                            mCmd.Parameters.AddWithValue("@mid", musteriId);
                            object? dObj = mCmd.ExecuteScalar();
                            if (dObj == null)
                                throw new BankaIslemException("Kart basılacak müşteri bulunamadı.");
                            if (Convert.ToInt32(dObj) != 1)
                                throw new BankaIslemException("Pasif veya bloke durumdaki müşteriye banka kartı basılamaz.");
                        }

                        using (var kCmd = new SqlCommand("SELECT COUNT(*) FROM bankaKartlari WITH (UPDLOCK, HOLDLOCK) WHERE musteriId = @mid AND durum = 1;", conn, tr))
                        {
                            kCmd.Parameters.AddWithValue("@mid", musteriId);
                            if (Convert.ToInt32(kCmd.ExecuteScalar()) > 0)
                                throw new BankaIslemException("Müşterinin zaten aktif bir banka kartı bulunmaktadır.");
                        }

                        const string sql = @"
                            INSERT INTO bankaKartlari (musteriId, kartNumarasi, sonKullanmaAy, sonKullanmaYil, cvvHash, durum)
                            OUTPUT INSERTED.Id
                            VALUES (@mid, @kartNo, @ay, @yil, @cvv, 1);";

                        long kartId;
                        using (var cmd = new SqlCommand(sql, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@mid", musteriId);
                            cmd.Parameters.AddWithValue("@kartNo", kartNo);
                            cmd.Parameters.AddWithValue("@ay", sktAy);
                            cmd.Parameters.AddWithValue("@yil", sktYil);
                            cmd.Parameters.AddWithValue("@cvv", cvvHash);
                            kartId = Convert.ToInt64(cmd.ExecuteScalar());
                        }

                        tr.Commit();

                        return new KartBasimSonucu
                        {
                            Basarili = true,
                            KartId = kartId,
                            KartNumarasi = kartNo,
                            Cvv = cvv,
                            SonKullanmaAy = sktAy,
                            SonKullanmaYil = sktYil,
                            KartTuru = "BANKA",
                            Limit = null
                        };
                    }
                    catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                    {
                        try { tr.Rollback(); } catch { }
                        throw new BankaIslemException("Müşterinin zaten aktif bir banka kartı bulunuyor veya kart numarası çakıştı.", ex);
                    }
                    catch
                    {
                        try { tr.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public int BlokeKaldirTalepEt(long musteriId, long makerPersonelId, string neden)
        {
            return _makerCheckerServisi.TalepOlustur("BLOKAJ_KALDIRMA", musteriId.ToString(), neden, makerPersonelId);
        }

        public int MusteriSilTalepEt(long musteriId, long makerPersonelId, string neden)
        {
            return _makerCheckerServisi.TalepOlustur("MUSTERI_SIL", musteriId.ToString(), neden, makerPersonelId);
        }

        private static string KriptografikKartNoUret(string binOnEk)
        {
            string onBesHane = binOnEk + ParolaYardimcisi.KriptografikRakamUret(11);
            char kontrol = LuhnAlgoritmasi.KontrolHanesiHesapla(onBesHane);
            return onBesHane + kontrol;
        }
    }
}
