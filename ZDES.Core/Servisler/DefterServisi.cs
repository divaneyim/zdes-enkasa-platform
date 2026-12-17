using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;

namespace ZDES.Core.Servisler
{
    public interface IDefterServisi
    {
        MuhasebeFisi MuhasebeFisiOlustur(
            SqlConnection conn,
            SqlTransaction tr,
            string referansTuru,
            string? referansId,
            IEnumerable<(string hesapKodu, decimal borc, decimal alacak, string? aciklama)> bacaklar);
    }

    public class DefterServisi : IDefterServisi
    {
        public MuhasebeFisi MuhasebeFisiOlustur(
            SqlConnection conn,
            SqlTransaction tr,
            string referansTuru,
            string? referansId,
            IEnumerable<(string hesapKodu, decimal borc, decimal alacak, string? aciklama)> bacaklar)
        {
            if (bacaklar == null)
                throw new ArgumentNullException(nameof(bacaklar));

            var liste = bacaklar.ToList();
            if (liste.Count < 2)
                throw new ArgumentException("Bir muhasebe fisi en az iki satirdan olusmalidir (cift tarafli kayit ilkesi).", nameof(bacaklar));

            decimal toplamBorc = 0;
            decimal toplamAlacak = 0;

            foreach (var b in liste)
            {
                if (b.borc < 0 || b.alacak < 0)
                    throw new ArgumentException("Borc veya alacak tutari negatif olamaz.");

                if (b.borc > 0 && b.alacak > 0)
                    throw new ArgumentException("Tek bir muhasebe satirinda ayni anda hem borc hem alacak bulunamaz.");

                if (b.borc == 0 && b.alacak == 0)
                    throw new ArgumentException("Muhasebe satirinda tutar sifir olamaz.");

                toplamBorc += b.borc;
                toplamAlacak += b.alacak;
            }

            // BDDK ve çift taraflı defter denklem kontrolü: Borç == Alacak
            if (toplamBorc != toplamAlacak)
            {
                throw new LedgerImbalanceException(toplamBorc, toplamAlacak);
            }

            string fisNo = $"FIS-{DateTime.Now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant()}";

            int fisId;
            const string fisSql = @"
                INSERT INTO muhasebe_fisleri (fisNo, referansTuru, referansId, toplamBorc, toplamAlacak, olusturmaTarihi)
                OUTPUT INSERTED.id
                VALUES (@fisNo, @refTur, @refId, @topBorc, @topAlacak, GETDATE());";

            using (var cmd = new SqlCommand(fisSql, conn, tr))
            {
                cmd.Parameters.AddWithValue("@fisNo", fisNo);
                cmd.Parameters.AddWithValue("@refTur", referansTuru);
                cmd.Parameters.AddWithValue("@refId", (object?)referansId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@topBorc", toplamBorc);
                cmd.Parameters.AddWithValue("@topAlacak", toplamAlacak);

                fisId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            const string satirSql = @"
                INSERT INTO muhasebe_satirlari (fisId, hesapKodu, borc, alacak, aciklama)
                VALUES (@fisId, @kod, @borc, @alacak, @aciklama);";

            var uretilenSatirlar = new List<MuhasebeSatiri>();

            foreach (var b in liste)
            {
                using (var cmd = new SqlCommand(satirSql, conn, tr))
                {
                    cmd.Parameters.AddWithValue("@fisId", fisId);
                    cmd.Parameters.AddWithValue("@kod", b.hesapKodu);
                    cmd.Parameters.AddWithValue("@borc", b.borc);
                    cmd.Parameters.AddWithValue("@alacak", b.alacak);
                    cmd.Parameters.AddWithValue("@aciklama", (object?)b.aciklama ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }

                uretilenSatirlar.Add(new MuhasebeSatiri
                {
                    FisId = fisId,
                    HesapKodu = b.hesapKodu,
                    Borc = b.borc,
                    Alacak = b.alacak,
                    Aciklama = b.aciklama
                });
            }

            return new MuhasebeFisi
            {
                Id = fisId,
                FisNo = fisNo,
                ReferansTuru = referansTuru,
                ReferansId = referansId,
                ToplamBorc = toplamBorc,
                ToplamAlacak = toplamAlacak,
                OlusturmaTarihi = DateTime.Now,
                Satirlar = uretilenSatirlar
            };
        }
    }
}
