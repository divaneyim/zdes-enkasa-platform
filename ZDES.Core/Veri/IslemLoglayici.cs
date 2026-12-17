using System;
using Microsoft.Data.SqlClient;

namespace ZDES.Core.Veri
{
    public static class IslemLoglayici
    {
        public static long Kaydet(SqlConnection conn, SqlTransaction tr, long musteriId, string islemTuru, decimal tutar, string? karsiHesapNo, decimal sonBakiye)
        {
            const string sql = @"
                INSERT INTO islemler (musteriId, islemTuru, tutar, karsiHesapNo, sonBakiye, islemTarihi)
                OUTPUT INSERTED.Id
                VALUES (@mid, @tur, @tutar, @karsi, @sonBakiye, GETDATE());";

            using (var cmd = new SqlCommand(sql, conn, tr))
            {
                cmd.Parameters.AddWithValue("@mid", musteriId);
                cmd.Parameters.AddWithValue("@tur", islemTuru);
                cmd.Parameters.AddWithValue("@tutar", tutar);
                cmd.Parameters.AddWithValue("@karsi", (object?)karsiHesapNo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@sonBakiye", sonBakiye);

                object? res = cmd.ExecuteScalar();
                return Convert.ToInt64(res);
            }
        }
    }
}
