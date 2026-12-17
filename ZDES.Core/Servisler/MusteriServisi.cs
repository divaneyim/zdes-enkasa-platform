using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using ZDES.Core.Guvenlik;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;
using ZDES.Core.Veri;

namespace ZDES.Core.Servisler
{
    public interface IMusteriServisi
    {
        GirisSonucu GirisYap(string tcNo, string parola);
        Musteri? MusteriGetir(long musteriId);
        decimal ParaCek(long musteriId, decimal tutar);
        decimal ParaYatir(long musteriId, decimal tutar);
        decimal HavaleYap(long gonderenMusteriId, string aliciHesapNo, decimal tutar, string? aciklama);
        decimal KrediKartiBorcuOde(long musteriId, decimal tutar);
        List<IslemKaydi> HesapHareketleriGetir(long musteriId, int limit = 20);
        (KrediKarti? krediKarti, BankaKarti? bankaKarti) KartlariGetir(long musteriId);
    }

    public class MusteriServisi : IMusteriServisi
    {
        private const string GenelGirisHatasi = "T.C. Kimlik Numarası veya parola hatalı.";
        private readonly IDefterServisi _defterServisi;

        public MusteriServisi(IDefterServisi? defterServisi = null)
        {
            _defterServisi = defterServisi ?? new DefterServisi();
        }

        public GirisSonucu GirisYap(string tcNo, string parola)
        {
            if (string.IsNullOrWhiteSpace(tcNo) || string.IsNullOrWhiteSpace(parola))
                return GirisSonucu.Hata("T.C. Kimlik Numarası ve parola boş olamaz.");

            string temizTc = tcNo.Trim();
            string temizParola = parola.Trim();

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();

                long id = 0;
                string adSoyad = string.Empty;
                string hashliParola = string.Empty;
                int durum = 0;
                string hesapNo = string.Empty;
                decimal bakiye = 0m;
                int yanlisDeneme = 0;
                bool kayitVar;

                const string sql = @"
                    SELECT Id, adSoyad, parola, durum, hesapNo, bakiye, yanlisDeneme
                    FROM musteriler
                    WHERE tcNo = @tc;";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@tc", temizTc);
                    using (var dr = cmd.ExecuteReader())
                    {
                        kayitVar = dr.Read();
                        if (kayitVar)
                        {
                            id = Convert.ToInt64(dr["Id"]);
                            adSoyad = dr["adSoyad"].ToString()!;
                            hashliParola = dr["parola"].ToString()!;
                            durum = Convert.ToInt32(dr["durum"]);
                            hesapNo = dr["hesapNo"].ToString()!;
                            bakiye = Convert.ToDecimal(dr["bakiye"]);
                            yanlisDeneme = Convert.ToInt32(dr["yanlisDeneme"]);
                        }
                    }
                }

                // Timing side-channel + CWE-204 kullanıcı varlığı gizleme koruması
                if (!kayitVar)
                {
                    ParolaYardimcisi.SahteHashDogrula(temizParola);
                    return GirisSonucu.Hata(GenelGirisHatasi);
                }

                if (durum != 1)
                {
                    ParolaYardimcisi.SahteHashDogrula(temizParola);
                    return GirisSonucu.Hata("Hesabınız güvenlik nedeniyle bloke durumdadır. Lütfen şubenizle iletişime geçiniz.", bloke: true);
                }

                if (ParolaYardimcisi.Dogrula(temizParola, hashliParola, out bool rehashGerekli))
                {
                    if (yanlisDeneme > 0)
                    {
                        using (var sifirlaCmd = new SqlCommand("UPDATE musteriler SET yanlisDeneme = 0 WHERE Id = @id;", conn))
                        {
                            sifirlaCmd.Parameters.AddWithValue("@id", id);
                            sifirlaCmd.ExecuteNonQuery();
                        }
                    }

                    if (rehashGerekli)
                    {
                        string yeniHash = ParolaYardimcisi.Hashle(temizParola);
                        using (var rehashCmd = new SqlCommand("UPDATE musteriler SET parola = @yeni WHERE Id = @id AND parola = @eski;", conn))
                        {
                            rehashCmd.Parameters.AddWithValue("@yeni", yeniHash);
                            rehashCmd.Parameters.AddWithValue("@id", id);
                            rehashCmd.Parameters.AddWithValue("@eski", hashliParola);
                            rehashCmd.ExecuteNonQuery();
                        }
                    }

                    return GirisSonucu.MusteriBasari(id, adSoyad, hesapNo, bakiye);
                }

                // Atomik hatalı deneme artırımı (race condition korumalı)
                const string artirSql = @"
                    UPDATE musteriler
                    SET yanlisDeneme = yanlisDeneme + 1,
                        durum = CASE WHEN yanlisDeneme + 1 >= 3 THEN 0 ELSE durum END
                    OUTPUT INSERTED.yanlisDeneme, INSERTED.durum
                    WHERE Id = @id;";

                int yeniDurum = 1;
                using (var artirCmd = new SqlCommand(artirSql, conn))
                {
                    artirCmd.Parameters.AddWithValue("@id", id);
                    using (var dr = artirCmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            yeniDurum = Convert.ToInt32(dr["durum"]);
                        }
                    }
                }

                if (yeniDurum == 0)
                    return GirisSonucu.Hata("3 kez hatalı parola girdiniz. Hesabınız güvenlik amacıyla bloke edildi.", bloke: true);

                // Kalan deneme sayısı sızdırılmaz (CWE-204 koruması)
                return GirisSonucu.Hata(GenelGirisHatasi);
            }
        }

        public Musteri? MusteriGetir(long musteriId)
        {
            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                const string sql = "SELECT Id, tcNo, adSoyad, adres, telefon, bakiye, durum, hesapNo, yanlisDeneme FROM musteriler WHERE Id = @id;";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", musteriId);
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

        public decimal ParaCek(long musteriId, decimal tutar)
        {
            if (tutar <= 0)
                throw new ArgumentException("Cekilecek tutar sifirdan buyuk olmalidir.", nameof(tutar));

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                using (var tr = conn.BeginTransaction())
                {
                    try
                    {
                        const string updSql = @"
                            UPDATE musteriler
                            SET bakiye = bakiye - @tutar
                            OUTPUT INSERTED.bakiye
                            WHERE Id = @id AND durum = 1 AND bakiye >= @tutar;";

                        object? yeniBakiyeObj;
                        using (var cmd = new SqlCommand(updSql, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@tutar", tutar);
                            cmd.Parameters.AddWithValue("@id", musteriId);
                            yeniBakiyeObj = cmd.ExecuteScalar();
                        }

                        if (yeniBakiyeObj == null)
                            throw new BankaIslemException("Yetersiz bakiye veya hesap aktif degil.");

                        decimal yeniBakiye = Convert.ToDecimal(yeniBakiyeObj);

                        long islemId = IslemLoglayici.Kaydet(conn, tr, musteriId, "PARA_CEKME", tutar, null, yeniBakiye);

                        // Çift Taraflı Defter: Borç 300 (Mevduat Azalır), Alacak 100 (Kasa Azalır)
                        _defterServisi.MuhasebeFisiOlustur(conn, tr, "PARA_CEKME", islemId.ToString(), new (string, decimal, decimal, string?)[]
                        {
                            ("300", tutar, 0m, $"Musteri ATM para cekme: {musteriId}"),
                            ("100", 0m, tutar, "ATM Fiziksel Kasa cikisi")
                        });

                        tr.Commit();
                        return yeniBakiye;
                    }
                    catch
                    {
                        try { tr.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public decimal ParaYatir(long musteriId, decimal tutar)
        {
            if (tutar <= 0)
                throw new ArgumentException("Yatirilacak tutar sifirdan buyuk olmalidir.", nameof(tutar));

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                using (var tr = conn.BeginTransaction())
                {
                    try
                    {
                        const string updSql = @"
                            UPDATE musteriler
                            SET bakiye = bakiye + @tutar
                            OUTPUT INSERTED.bakiye
                            WHERE Id = @id AND durum = 1;";

                        object? yeniBakiyeObj;
                        using (var cmd = new SqlCommand(updSql, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@tutar", tutar);
                            cmd.Parameters.AddWithValue("@id", musteriId);
                            yeniBakiyeObj = cmd.ExecuteScalar();
                        }

                        if (yeniBakiyeObj == null)
                            throw new BankaIslemException("Hesap bulunamadi veya aktif degil.");

                        decimal yeniBakiye = Convert.ToDecimal(yeniBakiyeObj);

                        long islemId = IslemLoglayici.Kaydet(conn, tr, musteriId, "PARA_YATIRMA", tutar, null, yeniBakiye);

                        // Çift Taraflı Defter: Borç 100 (Kasa Artar), Alacak 300 (Müşteri Mevduatı Artar)
                        _defterServisi.MuhasebeFisiOlustur(conn, tr, "PARA_YATIRMA", islemId.ToString(), new (string, decimal, decimal, string?)[]
                        {
                            ("100", tutar, 0m, "ATM Fiziksel Kasa girisi"),
                            ("300", 0m, tutar, $"Musteri ATM para yatirma: {musteriId}")
                        });

                        tr.Commit();
                        return yeniBakiye;
                    }
                    catch
                    {
                        try { tr.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public decimal HavaleYap(long gonderenMusteriId, string aliciHesapNo, decimal tutar, string? aciklama)
        {
            if (tutar <= 0)
                throw new ArgumentException("Transfer tutari sifirdan buyuk olmalidir.", nameof(tutar));

            if (string.IsNullOrWhiteSpace(aliciHesapNo))
                throw new ArgumentException("Alici hesap numarasi bos olamaz.", nameof(aliciHesapNo));

            string temizAlici = aliciHesapNo.Trim();

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                using (var tr = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Alıcı hesabını bul
                        long aliciMusteriId;
                        int aliciDurum;
                        using (var getA = new SqlCommand("SELECT Id, durum FROM musteriler WHERE hesapNo = @h;", conn, tr))
                        {
                            getA.Parameters.AddWithValue("@h", temizAlici);
                            using (var dr = getA.ExecuteReader())
                            {
                                if (!dr.Read()) throw new BankaIslemException("Alici hesap bulunamadi veya aktif degil.");
                                aliciMusteriId = Convert.ToInt64(dr["Id"]);
                                aliciDurum = Convert.ToInt32(dr["durum"]);
                            }
                        }

                        if (aliciMusteriId == gonderenMusteriId)
                            throw new BankaIslemException("Kendi hesabiniza havale yapamazsiniz.");

                        if (aliciDurum != 1)
                            throw new BankaIslemException("Alici hesap bulunamadi veya aktif degil.");

                        // 2. Deadlock önleme: iki müşteri satırını deterministik sırada (küçük Id -> büyük Id) kilitle
                        long kucukId = Math.Min(gonderenMusteriId, aliciMusteriId);
                        long buyukId = Math.Max(gonderenMusteriId, aliciMusteriId);
                        string? gonderenHesapNo = null;
                        int gonderenDurum = 0;

                        const string lockSql = @"
                            SELECT Id, hesapNo, durum
                            FROM musteriler WITH (UPDLOCK, ROWLOCK)
                            WHERE Id IN (@id1, @id2)
                            ORDER BY Id;";

                        using (var lockCmd = new SqlCommand(lockSql, conn, tr))
                        {
                            lockCmd.Parameters.AddWithValue("@id1", kucukId);
                            lockCmd.Parameters.AddWithValue("@id2", buyukId);
                            using (var dr = lockCmd.ExecuteReader())
                            {
                                while (dr.Read())
                                {
                                    long rowId = Convert.ToInt64(dr["Id"]);
                                    if (rowId == gonderenMusteriId)
                                    {
                                        gonderenHesapNo = dr["hesapNo"].ToString();
                                        gonderenDurum = Convert.ToInt32(dr["durum"]);
                                    }
                                }
                            }
                        }

                        if (string.IsNullOrEmpty(gonderenHesapNo) || gonderenDurum != 1)
                            throw new BankaIslemException("Gonderen hesap bulunamadi veya bloke.");

                        if (gonderenHesapNo == temizAlici)
                            throw new BankaIslemException("Kendi hesabiniza havale yapamazsiniz.");

                        // 3. Gönderen bakiye düşür (atomik durum + bakiye kontrolü)
                        const string gonderenUpd = @"
                            UPDATE musteriler
                            SET bakiye = bakiye - @tutar
                            OUTPUT INSERTED.bakiye
                            WHERE Id = @id AND durum = 1 AND bakiye >= @tutar;";

                        object? gBakiyeObj;
                        using (var cmd = new SqlCommand(gonderenUpd, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@tutar", tutar);
                            cmd.Parameters.AddWithValue("@id", gonderenMusteriId);
                            gBakiyeObj = cmd.ExecuteScalar();
                        }

                        if (gBakiyeObj == null)
                            throw new BankaIslemException("Yetersiz bakiye.");

                        decimal gSonBakiye = Convert.ToDecimal(gBakiyeObj);

                        // 4. Alıcı bakiye artır (atomik durum=1 güvencesi)
                        const string aliciUpd = @"
                            UPDATE musteriler
                            SET bakiye = bakiye + @tutar
                            OUTPUT INSERTED.bakiye
                            WHERE Id = @aid AND durum = 1;";

                        object? aBakiyeObj;
                        using (var cmd = new SqlCommand(aliciUpd, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@tutar", tutar);
                            cmd.Parameters.AddWithValue("@aid", aliciMusteriId);
                            aBakiyeObj = cmd.ExecuteScalar();
                        }

                        if (aBakiyeObj == null)
                            throw new BankaIslemException("Alici hesap bulunamadi veya aktif degil.");

                        decimal aSonBakiye = Convert.ToDecimal(aBakiyeObj);

                        // 5. Çift taraflı denetim logları
                        long gIslemId = IslemLoglayici.Kaydet(conn, tr, gonderenMusteriId, "HAVALE_GONDEREN", tutar, temizAlici, gSonBakiye);
                        IslemLoglayici.Kaydet(conn, tr, aliciMusteriId, "HAVALE_ALICI", tutar, gonderenHesapNo, aSonBakiye);

                        // 6. Çift Taraflı Defter: Borç 300 (Gönderen Yükümlülüğü Azalır), Alacak 300 (Alıcı Yükümlülüğü Artar)
                        _defterServisi.MuhasebeFisiOlustur(conn, tr, "HAVALE", gIslemId.ToString(), new (string, decimal, decimal, string?)[]
                        {
                            ("300", tutar, 0m, $"Havale Cikisi: {gonderenHesapNo} -> {temizAlici} ({aciklama})"),
                            ("300", 0m, tutar, $"Havale Girisi: {gonderenHesapNo} -> {temizAlici}")
                        });

                        tr.Commit();
                        return gSonBakiye;
                    }
                    catch
                    {
                        try { tr.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public decimal KrediKartiBorcuOde(long musteriId, decimal tutar)
        {
            if (tutar <= 0)
                throw new ArgumentException("Odenecek tutar sifirdan buyuk olmalidir.", nameof(tutar));

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                using (var tr = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Kredi kartı satırını kilitle (UPDLOCK, ROWLOCK) — eşzamanlı negatif borç koruması
                        long kartId;
                        decimal mevcutBorc;
                        using (var cmd = new SqlCommand(
                            "SELECT Id, borc FROM krediKartlari WITH (UPDLOCK, ROWLOCK) WHERE musteriId = @mid AND durum = 1;", conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@mid", musteriId);
                            using (var dr = cmd.ExecuteReader())
                            {
                                if (!dr.Read()) throw new BankaIslemException("Aktif kredi karti bulunamadi.");
                                kartId = Convert.ToInt64(dr["Id"]);
                                mevcutBorc = Convert.ToDecimal(dr["borc"]);
                            }
                        }

                        if (mevcutBorc <= 0)
                            throw new BankaIslemException("Kredi karti borcunuz bulunmamaktadir.");

                        decimal odenecekTutar = Math.Min(tutar, mevcutBorc);

                        // 2. Vadesiz hesaptan düş
                        const string mUpd = @"
                            UPDATE musteriler
                            SET bakiye = bakiye - @tutar
                            OUTPUT INSERTED.bakiye
                            WHERE Id = @mid AND durum = 1 AND bakiye >= @tutar;";

                        object? sonBakiyeObj;
                        using (var cmd = new SqlCommand(mUpd, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@tutar", odenecekTutar);
                            cmd.Parameters.AddWithValue("@mid", musteriId);
                            sonBakiyeObj = cmd.ExecuteScalar();
                        }

                        if (sonBakiyeObj == null)
                            throw new BankaIslemException("Vadesiz hesap bakiyeniz yetersiz veya hesap aktif degil.");

                        decimal sonBakiye = Convert.ToDecimal(sonBakiyeObj);

                        // 3. Kredi kartı borcunu atomik borc >= @tutar garantisiyle düş
                        using (var kCmd = new SqlCommand(
                            "UPDATE krediKartlari SET borc = borc - @tutar WHERE Id = @kid AND durum = 1 AND borc >= @tutar;", conn, tr))
                        {
                            kCmd.Parameters.AddWithValue("@tutar", odenecekTutar);
                            kCmd.Parameters.AddWithValue("@kid", kartId);
                            if (kCmd.ExecuteNonQuery() != 1)
                                throw new BankaIslemException("Kredi kartı borcu eşzamanlı olarak değişti; işlem iptal edildi.");
                        }

                        long islemId = IslemLoglayici.Kaydet(conn, tr, musteriId, "KK_ODEME", odenecekTutar, null, sonBakiye);

                        // 4. Çift Taraflı Defter: Borç 300 (Vadesiz Azalır), Alacak 102 (Banka Kredi Alacağı Kapanır)
                        _defterServisi.MuhasebeFisiOlustur(conn, tr, "KK_ODEME", islemId.ToString(), new (string, decimal, decimal, string?)[]
                        {
                            ("300", odenecekTutar, 0m, $"Vadesiz hesaptan kart borcu odeme: {kartId}"),
                            ("102", 0m, odenecekTutar, "Banka Kredi Karti Alacak Tahsili")
                        });

                        tr.Commit();
                        return sonBakiye;
                    }
                    catch
                    {
                        try { tr.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public List<IslemKaydi> HesapHareketleriGetir(long musteriId, int limit = 20)
        {
            int guvenliLimit = Math.Max(1, Math.Min(limit, 200));
            var liste = new List<IslemKaydi>();
            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                const string sql = @"
                    SELECT TOP (@limit) Id, musteriId, islemTuru, tutar, karsiHesapNo, sonBakiye, islemTarihi
                    FROM islemler
                    WHERE musteriId = @mid
                    ORDER BY islemTarihi DESC, Id DESC;";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@limit", guvenliLimit);
                    cmd.Parameters.AddWithValue("@mid", musteriId);
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            liste.Add(new IslemKaydi
                            {
                                Id = Convert.ToInt64(dr["Id"]),
                                MusteriId = Convert.ToInt64(dr["musteriId"]),
                                IslemTuru = dr["islemTuru"].ToString()!,
                                Tutar = Convert.ToDecimal(dr["tutar"]),
                                KarsiHesapNo = dr["karsiHesapNo"] != DBNull.Value ? dr["karsiHesapNo"].ToString() : null,
                                SonBakiye = Convert.ToDecimal(dr["sonBakiye"]),
                                IslemTarihi = Convert.ToDateTime(dr["islemTarihi"])
                            });
                        }
                    }
                }
            }
            return liste;
        }

        public (KrediKarti? krediKarti, BankaKarti? bankaKarti) KartlariGetir(long musteriId)
        {
            KrediKarti? kk = null;
            BankaKarti? bk = null;

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();

                using (var cmd = new SqlCommand("SELECT Id, musteriId, kartNumarasi, sonKullanmaAy, sonKullanmaYil, kartLimiti, borc, sonOdemeTarihi, durum FROM krediKartlari WHERE musteriId = @mid AND durum = 1;", conn))
                {
                    cmd.Parameters.AddWithValue("@mid", musteriId);
                    using (var dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            kk = new KrediKarti
                            {
                                Id = Convert.ToInt64(dr["Id"]),
                                MusteriId = Convert.ToInt64(dr["musteriId"]),
                                KartNumarasi = dr["kartNumarasi"].ToString()!,
                                SonKullanmaAy = Convert.ToInt32(dr["sonKullanmaAy"]),
                                SonKullanmaYil = Convert.ToInt32(dr["sonKullanmaYil"]),
                                KartLimiti = Convert.ToDecimal(dr["kartLimiti"]),
                                Borc = Convert.ToDecimal(dr["borc"]),
                                SonOdemeTarihi = dr["sonOdemeTarihi"] != DBNull.Value ? Convert.ToDateTime(dr["sonOdemeTarihi"]) : (DateTime?)null,
                                Durum = Convert.ToInt32(dr["durum"])
                            };
                        }
                    }
                }

                using (var cmd = new SqlCommand("SELECT Id, musteriId, kartNumarasi, sonKullanmaAy, sonKullanmaYil, durum FROM bankaKartlari WHERE musteriId = @mid AND durum = 1;", conn))
                {
                    cmd.Parameters.AddWithValue("@mid", musteriId);
                    using (var dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            bk = new BankaKarti
                            {
                                Id = Convert.ToInt64(dr["Id"]),
                                MusteriId = Convert.ToInt64(dr["musteriId"]),
                                KartNumarasi = dr["kartNumarasi"].ToString()!,
                                SonKullanmaAy = Convert.ToInt32(dr["sonKullanmaAy"]),
                                SonKullanmaYil = Convert.ToInt32(dr["sonKullanmaYil"]),
                                Durum = Convert.ToInt32(dr["durum"])
                            };
                        }
                    }
                }
            }

            return (kk, bk);
        }
    }
}
