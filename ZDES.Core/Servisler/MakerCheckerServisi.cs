using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;
using ZDES.Core.Veri;

namespace ZDES.Core.Servisler
{
    public interface IMakerCheckerServisi
    {
        int TalepOlustur(string talepTuru, string referansId, string detay, long makerPersonelId);
        List<OnayTalebi> BekleyenTalepleriGetir();
        bool Onayla(int talepId, long checkerPersonelId);
        bool Reddet(int talepId, long checkerPersonelId, string redNedeni);
    }

    public class MakerCheckerServisi : IMakerCheckerServisi
    {
        public int TalepOlustur(string talepTuru, string referansId, string detay, long makerPersonelId)
        {
            if (string.IsNullOrWhiteSpace(talepTuru))
                throw new ArgumentException("Talep türü boş olamaz.", nameof(talepTuru));
            if (string.IsNullOrWhiteSpace(referansId))
                throw new ArgumentException("Referans ID boş olamaz.", nameof(referansId));

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                const string sql = @"
                    INSERT INTO onay_talepleri (talepTuru, referansId, talepDetayi, makerPersonelId, durum, olusturmaTarihi)
                    OUTPUT INSERTED.id
                    VALUES (@tur, @refId, @detay, @makerId, 'BEKLEMEDE', GETDATE());";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@tur", talepTuru.Trim());
                    cmd.Parameters.AddWithValue("@refId", referansId.Trim());
                    cmd.Parameters.AddWithValue("@detay", detay ?? string.Empty);
                    cmd.Parameters.AddWithValue("@makerId", makerPersonelId);

                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        public List<OnayTalebi> BekleyenTalepleriGetir()
        {
            var liste = new List<OnayTalebi>();
            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                const string sql = @"
                    SELECT t.id, t.talepTuru, t.referansId, t.talepDetayi, t.makerPersonelId,
                           p.adSoyad AS makerAd, t.durum, t.olusturmaTarihi
                    FROM onay_talepleri t
                    INNER JOIN personeller p ON t.makerPersonelId = p.Id
                    WHERE t.durum = 'BEKLEMEDE'
                    ORDER BY t.olusturmaTarihi DESC;";

                using (var cmd = new SqlCommand(sql, conn))
                using (var dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        liste.Add(new OnayTalebi
                        {
                            Id = Convert.ToInt32(dr["id"]),
                            TalepTuru = dr["talepTuru"].ToString()!,
                            ReferansId = dr["referansId"].ToString()!,
                            TalepDetayi = dr["talepDetayi"] != DBNull.Value ? dr["talepDetayi"].ToString() : null,
                            MakerPersonelId = Convert.ToInt64(dr["makerPersonelId"]),
                            MakerPersonelAd = dr["makerAd"].ToString(),
                            Durum = dr["durum"].ToString()!,
                            OlusturmaTarihi = Convert.ToDateTime(dr["olusturmaTarihi"])
                        });
                    }
                }
            }
            return liste;
        }

        public bool Onayla(int talepId, long checkerPersonelId)
        {
            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                using (var tr = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Onaylayanın rolünü denetle: Yalnızca aktif SUBE_MUDURU onaylayabilir
                        string checkerRol;
                        using (var rolCmd = new SqlCommand("SELECT rol FROM personeller WHERE Id = @cid AND durum = 1;", conn, tr))
                        {
                            rolCmd.Parameters.AddWithValue("@cid", checkerPersonelId);
                            object? rObj = rolCmd.ExecuteScalar();
                            if (rObj == null) throw new BankaIslemException("Onaylayan personel bulunamadı veya pasif.");
                            checkerRol = rObj.ToString()!;
                        }

                        if (checkerRol != "SUBE_MUDURU")
                        {
                            throw new YetkisizOnayException(
                                0,
                                checkerPersonelId,
                                "Yetkisiz Onay: Dört Göz Onay Havuzu'ndaki işlemleri yalnızca Şube Müdürü yetkisine sahip personel onaylayabilir!");
                        }

                        // 2. Talebi satır kilidiyle (UPDLOCK, ROWLOCK) oku — eşzamanlı çift onay koruması
                        long makerId;
                        string talepTuru;
                        string referansId;
                        string durum;

                        const string secSql = @"
                            SELECT makerPersonelId, talepTuru, referansId, durum
                            FROM onay_talepleri WITH (UPDLOCK, ROWLOCK)
                            WHERE id = @id;";
                        using (var cmd = new SqlCommand(secSql, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@id", talepId);
                            using (var dr = cmd.ExecuteReader())
                            {
                                if (!dr.Read())
                                    throw new BankaIslemException("Onay talebi bulunamadı.");

                                makerId = Convert.ToInt64(dr["makerPersonelId"]);
                                talepTuru = dr["talepTuru"].ToString()!;
                                referansId = dr["referansId"].ToString()!;
                                durum = dr["durum"].ToString()!;
                            }
                        }

                        if (durum != "BEKLEMEDE")
                            throw new BankaIslemException($"Talep zaten '{durum}' durumunda.");

                        // 3. Dört Göz İlkesi: Kendi talebini onaylayamaz
                        if (makerId == checkerPersonelId)
                        {
                            throw new YetkisizOnayException(
                                makerId,
                                checkerPersonelId,
                                "Dört Göz İlkesi İhlali: Talebi oluşturan personel ile onaylayan personel aynı kişi olamaz!");
                        }

                        // 4. İşleme göre onay aksiyonunu atomik olarak icra et
                        if (talepTuru == "BLOKAJ_KALDIRMA")
                        {
                            long musteriId = Convert.ToInt64(referansId);
                            const string updMusteri = "UPDATE musteriler SET durum = 1, yanlisDeneme = 0 WHERE Id = @mid;";
                            using (var cmd = new SqlCommand(updMusteri, conn, tr))
                            {
                                cmd.Parameters.AddWithValue("@mid", musteriId);
                                if (cmd.ExecuteNonQuery() != 1)
                                    throw new BankaIslemException("Blokajı kaldırılacak müşteri bulunamadı.");
                            }
                        }
                        else if (talepTuru == "MUSTERI_SIL")
                        {
                            long musteriId = Convert.ToInt64(referansId);

                            // 4a. Müşteri satırını kilitle ve bakiyenin sıfır olduğunu doğrula
                            decimal bakiye;
                            int mDurum;
                            using (var bCmd = new SqlCommand(
                                "SELECT bakiye, durum FROM musteriler WITH (UPDLOCK, ROWLOCK) WHERE Id = @mid;", conn, tr))
                            {
                                bCmd.Parameters.AddWithValue("@mid", musteriId);
                                using (var dr = bCmd.ExecuteReader())
                                {
                                    if (!dr.Read())
                                        throw new BankaIslemException("Kapatılacak müşteri hesabı bulunamadı.");
                                    bakiye = Convert.ToDecimal(dr["bakiye"]);
                                    mDurum = Convert.ToInt32(dr["durum"]);
                                }
                            }

                            if (mDurum == 0)
                                throw new BankaIslemException("Müşteri hesabı zaten pasif/kapalı durumdadır.");

                            if (bakiye != 0m)
                                throw new BankaIslemException($"Bakiyesi sıfır olmayan hesap kapatılamaz (Mevcut bakiye: {bakiye:N2} TL).");

                            // 4b. Ödenmemiş kredi kartı borcu kontrolü (satır kilidi ile)
                            decimal toplamBorc;
                            using (var borcCmd = new SqlCommand(
                                "SELECT ISNULL(SUM(borc), 0) FROM krediKartlari WITH (UPDLOCK, ROWLOCK) WHERE musteriId = @mid AND durum = 1;", conn, tr))
                            {
                                borcCmd.Parameters.AddWithValue("@mid", musteriId);
                                toplamBorc = Convert.ToDecimal(borcCmd.ExecuteScalar());
                            }

                            if (toplamBorc > 0m)
                                throw new BankaIslemException($"Ödenmemiş kredi kartı borcu bulunan hesap kapatılamaz (Güncel borç: {toplamBorc:N2} TL).");

                            // 4c. Aktif kredi ve banka kartlarını zincirleme pasife çek
                            using (var kkPasif = new SqlCommand(
                                "UPDATE krediKartlari SET durum = 0 WHERE musteriId = @mid AND durum = 1;", conn, tr))
                            {
                                kkPasif.Parameters.AddWithValue("@mid", musteriId);
                                kkPasif.ExecuteNonQuery();
                            }

                            using (var bkPasif = new SqlCommand(
                                "UPDATE bankaKartlari SET durum = 0 WHERE musteriId = @mid AND durum = 1;", conn, tr))
                            {
                                bkPasif.Parameters.AddWithValue("@mid", musteriId);
                                bkPasif.ExecuteNonQuery();
                            }

                            // 4d. Soft-delete: bakiye=0 garantisiyle pasife çek
                            using (var delMusteri = new SqlCommand(
                                "UPDATE musteriler SET durum = 0 WHERE Id = @mid AND bakiye = 0;", conn, tr))
                            {
                                delMusteri.Parameters.AddWithValue("@mid", musteriId);
                                if (delMusteri.ExecuteNonQuery() != 1)
                                    throw new BankaIslemException("Hesap kapatma sırasında bakiye değişti; işlem iptal edildi.");
                            }
                        }

                        const string updTalep = @"
                            UPDATE onay_talepleri
                            SET checkerPersonelId = @checkerId, durum = 'ONAYLANDI', onayTarihi = GETDATE()
                            WHERE id = @id AND durum = 'BEKLEMEDE';";
                        using (var cmd = new SqlCommand(updTalep, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@checkerId", checkerPersonelId);
                            cmd.Parameters.AddWithValue("@id", talepId);
                            if (cmd.ExecuteNonQuery() != 1)
                                throw new BankaIslemException("Talep eşzamanlı olarak başka bir yetkili tarafından işlendi.");
                        }

                        tr.Commit();
                        return true;
                    }
                    catch
                    {
                        try { tr.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        public bool Reddet(int talepId, long checkerPersonelId, string redNedeni)
        {
            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                using (var tr = conn.BeginTransaction())
                {
                    try
                    {
                        using (var rolCmd = new SqlCommand("SELECT rol FROM personeller WHERE Id = @cid AND durum = 1;", conn, tr))
                        {
                            rolCmd.Parameters.AddWithValue("@cid", checkerPersonelId);
                            object? rObj = rolCmd.ExecuteScalar();
                            if (rObj == null || rObj.ToString() != "SUBE_MUDURU")
                            {
                                throw new YetkisizOnayException(0, checkerPersonelId, "Talepleri yalnızca Şube Müdürü reddedebilir.");
                            }
                        }

                        const string sql = @"
                            UPDATE onay_talepleri
                            SET checkerPersonelId = @checkerId, durum = 'REDDEDILDI', onayTarihi = GETDATE(), redNedeni = @neden
                            WHERE id = @id AND durum = 'BEKLEMEDE' AND makerPersonelId <> @checkerId;";

                        int etkilenen;
                        using (var cmd = new SqlCommand(sql, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@checkerId", checkerPersonelId);
                            cmd.Parameters.AddWithValue("@neden", redNedeni ?? string.Empty);
                            cmd.Parameters.AddWithValue("@id", talepId);
                            etkilenen = cmd.ExecuteNonQuery();
                        }

                        tr.Commit();
                        return etkilenen > 0;
                    }
                    catch
                    {
                        try { tr.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }
    }
}
