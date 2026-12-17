using System;
using System.Collections.Concurrent;
using System.Linq;
using Microsoft.Data.SqlClient;
using ZDES.Core.Dogrulama;
using ZDES.Core.Guvenlik;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;
using ZDES.Core.Veri;

namespace ZDES.Core.Servisler
{
    public interface ISanalPosServisi
    {
        SanalPos3DSBaslatSonucu Baslat3DS(SanalPosOdemeIstegi istek);
        SanalPosSonucu Dogrula3DS(string islemId, string smsKodu);
        SanalPosSonucu IadeYap(SanalPosIadeIstegi istek, long? talepEdenMusteriId = null);
    }

    public class SanalPosServisi : ISanalPosServisi
    {
        private static readonly int[] GecerliTaksitler = { 1, 3, 6, 9 };
        private readonly IDefterServisi _defterServisi;

        // 3DS Oturum Havuzu (In-memory, CSPRNG dinamik OTP, süre takibi ve atomik tüketim kilidi)
        private static readonly ConcurrentDictionary<string, Oturum3DS> Oturumlar = new ConcurrentDictionary<string, Oturum3DS>();

        private class Oturum3DS
        {
            public object SyncRoot { get; } = new object();
            public bool Tuketildi { get; set; }
            public string IslemId { get; set; } = string.Empty;
            public string KartNumarasi { get; set; } = string.Empty;
            public decimal Tutar { get; set; }
            public int TaksitSayisi { get; set; } = 1;
            public string MagazaHesapNo { get; set; } = string.Empty;
            public string? SiparisNo { get; set; }
            public string? SiparisAciklamasi { get; set; }
            public bool KrediKartiMi { get; set; }
            public long KartId { get; set; }
            public long MusteriId { get; set; }
            public string SmsKodu { get; set; } = string.Empty;
            public DateTime BitisZamani { get; set; }
            public int HataliDeneme { get; set; }
        }

        public SanalPosServisi(IDefterServisi? defterServisi = null)
        {
            _defterServisi = defterServisi ?? new DefterServisi();
        }

        public SanalPos3DSBaslatSonucu Baslat3DS(SanalPosOdemeIstegi istek)
        {
            if (istek == null)
                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.GecersizTutar, "İstek boş olamaz.");

            if (istek.Tutar <= 0)
                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.GecersizTutar, "Ödeme tutarı sıfırdan büyük olmalıdır.");

            int taksit = istek.TaksitSayisi <= 0 ? 1 : istek.TaksitSayisi;
            if (!GecerliTaksitler.Contains(taksit))
                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.GecersizTaksit, "Geçersiz taksit sayısı. Yalnızca 1, 3, 6 veya 9 taksit seçilebilir.");

            string temizKartNo = (istek.KartNumarasi ?? string.Empty).Replace(" ", "").Replace("-", "");
            if (!LuhnAlgoritmasi.Gecerli(temizKartNo))
                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.GecersizKartNumarasi, "Geçersiz kart numarası (Luhn kontrolü başarısız).");

            bool krediKartiMi = temizKartNo.StartsWith("9999", StringComparison.Ordinal);
            if (!krediKartiMi && taksit > 1)
                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.GecersizTaksit, "Banka kartı (debit) ile taksitli ödeme yapılamaz.");

            long kartId;
            long musteriId;
            string? dbTelefon;

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();

                if (krediKartiMi)
                {
                    const string sql = @"
                        SELECT k.Id AS KartId, k.musteriId, k.cvvHash, k.sonKullanmaAy, k.sonKullanmaYil,
                               k.kartLimiti, k.borc, k.durum AS kartDurum, m.durum AS musteriDurum, m.hesapNo, m.telefon
                        FROM krediKartlari k
                        INNER JOIN musteriler m ON k.musteriId = m.Id
                        WHERE k.kartNumarasi = @kart;";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@kart", temizKartNo);
                        using (var dr = cmd.ExecuteReader())
                        {
                            if (!dr.Read())
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.KartBulunamadi, "Kredi kartı bulunamadı.");

                            if (Convert.ToInt32(dr["kartDurum"]) != 1)
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.KartPasifVeyaBloke, "Kredi kartı pasif veya bloke.");

                            if (Convert.ToInt32(dr["musteriDurum"]) != 1)
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.MusteriHesapPasifVeyaBloke, "Kart sahibi hesap pasif veya bloke.");

                            if (dr["hesapNo"].ToString() == istek.MagazaHesapNo)
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.KendiHesabinaOdeme, "Kendi mağaza hesabınıza ait kartla ödeme yapamazsınız.");

                            int ay = Convert.ToInt32(dr["sonKullanmaAy"]);
                            int yil = Convert.ToInt32(dr["sonKullanmaYil"]);
                            if (ay != istek.SonKullanmaAy || yil != istek.SonKullanmaYil)
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.SonKullanmaTarihiHatali, "Kart son kullanma tarihi uyuşmuyor.");

                            DateTime bugun = DateTime.Today;
                            if (yil < bugun.Year || (yil == bugun.Year && ay < bugun.Month))
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.SuresiDolmusKart, "Kartın son kullanma tarihi geçmiştir.");

                            if (!ParolaYardimcisi.Dogrula(istek.Cvv, dr["cvvHash"].ToString()))
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.HataliCvv, "Hatalı CVV güvenlik kodu.");

                            decimal limit = Convert.ToDecimal(dr["kartLimiti"]);
                            decimal borc = Convert.ToDecimal(dr["borc"]);
                            kartId = Convert.ToInt64(dr["KartId"]);
                            musteriId = Convert.ToInt64(dr["musteriId"]);
                            dbTelefon = dr["telefon"] != DBNull.Value ? dr["telefon"].ToString() : "0532 *** ** 00";

                            // Borç sıfırlama arka kapısı tamamen kaldırılmıştır — limit aşımı kesin reddedilir
                            if ((limit - borc) < istek.Tutar)
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.YetersizLimit, "Yetersiz kredi kartı limiti.");
                        }
                    }
                }
                else
                {
                    const string sql = @"
                        SELECT b.Id AS KartId, b.musteriId, b.cvvHash, b.sonKullanmaAy, b.sonKullanmaYil,
                               b.durum AS kartDurum, m.durum AS musteriDurum, m.hesapNo, m.bakiye, m.telefon
                        FROM bankaKartlari b
                        INNER JOIN musteriler m ON b.musteriId = m.Id
                        WHERE b.kartNumarasi = @kart;";

                    using (var cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@kart", temizKartNo);
                        using (var dr = cmd.ExecuteReader())
                        {
                            if (!dr.Read())
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.KartBulunamadi, "Banka kartı bulunamadı.");

                            if (Convert.ToInt32(dr["kartDurum"]) != 1)
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.KartPasifVeyaBloke, "Banka kartı pasif veya bloke.");

                            if (Convert.ToInt32(dr["musteriDurum"]) != 1)
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.MusteriHesapPasifVeyaBloke, "Müşteri hesabı bloke.");

                            if (dr["hesapNo"].ToString() == istek.MagazaHesapNo)
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.KendiHesabinaOdeme, "Kendi mağaza hesabınıza ait kartla ödeme yapamazsınız.");

                            int ay = Convert.ToInt32(dr["sonKullanmaAy"]);
                            int yil = Convert.ToInt32(dr["sonKullanmaYil"]);
                            if (ay != istek.SonKullanmaAy || yil != istek.SonKullanmaYil)
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.SonKullanmaTarihiHatali, "Kart son kullanma tarihi uyuşmuyor.");

                            DateTime bugun = DateTime.Today;
                            if (yil < bugun.Year || (yil == bugun.Year && ay < bugun.Month))
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.SuresiDolmusKart, "Kartın son kullanma tarihi geçmiştir.");

                            if (!ParolaYardimcisi.Dogrula(istek.Cvv, dr["cvvHash"].ToString()))
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.HataliCvv, "Hatalı CVV güvenlik kodu.");

                            decimal bakiye = Convert.ToDecimal(dr["bakiye"]);
                            if (bakiye < istek.Tutar)
                                return SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.YetersizBakiye, "Vadesiz hesap bakiyesi yetersiz.");

                            kartId = Convert.ToInt64(dr["KartId"]);
                            musteriId = Convert.ToInt64(dr["musteriId"]);
                            dbTelefon = dr["telefon"] != DBNull.Value ? dr["telefon"].ToString() : "0532 *** ** 00";
                        }
                    }
                }

                // PCI DSS SAD: CVV'yi RAM'den derhal temizle
                istek.Cvv = null;

                // CSPRNG ile 6 haneli dinamik 3DS SMS OTP kodu üret
                string otpKodu = ParolaYardimcisi.KriptografikRakamUret(6);
                string islemId = Guid.NewGuid().ToString("N");

                var oturum = new Oturum3DS
                {
                    IslemId = islemId,
                    KartNumarasi = temizKartNo,
                    Tutar = istek.Tutar,
                    TaksitSayisi = taksit,
                    MagazaHesapNo = istek.MagazaHesapNo,
                    SiparisNo = istek.SiparisNo,
                    SiparisAciklamasi = istek.SiparisAciklamasi,
                    KrediKartiMi = krediKartiMi,
                    KartId = kartId,
                    MusteriId = musteriId,
                    SmsKodu = otpKodu,
                    BitisZamani = DateTime.UtcNow.AddSeconds(180),
                    HataliDeneme = 0
                };

                Oturumlar[islemId] = oturum;

                string maskeliTel = MaskeleTelefon(dbTelefon);
                return SanalPos3DSBaslatSonucu.Basari(islemId, maskeliTel, otpKodu, istek.Tutar, taksit);
            }
        }

        public SanalPosSonucu Dogrula3DS(string islemId, string smsKodu)
        {
            if (string.IsNullOrWhiteSpace(islemId) || !Oturumlar.TryGetValue(islemId, out var oturum))
                return SanalPosSonucu.Hata(SanalPosHataKodu.OturumBulunamadi, "Geçersiz veya süresi dolmuş 3DS oturumu.");

            // Atomik oturum kilidi: eşzamanlı çift harcama (TOCTOU replay) ve deneme sayacı yarışını önler
            lock (oturum.SyncRoot)
            {
                if (oturum.Tuketildi)
                    return SanalPosSonucu.Hata(SanalPosHataKodu.OturumBulunamadi, "Geçersiz veya süresi dolmuş 3DS oturumu.");

                if (DateTime.UtcNow > oturum.BitisZamani)
                {
                    oturum.Tuketildi = true;
                    Oturumlar.TryRemove(islemId, out _);
                    return SanalPosSonucu.Hata(SanalPosHataKodu.SuresiDolmusOtp, "3D Secure doğrulama kodunun süresi dolmuştur.");
                }

                // Sabit "123456" arka kapısı kaldırıldı — yalnızca oturum için üretilen CSPRNG OTP kabul edilir
                bool kodDogru = !string.IsNullOrWhiteSpace(smsKodu) &&
                                ParolaYardimcisi.SabitZamanliMetinEsitMi(smsKodu.Trim(), oturum.SmsKodu);

                if (!kodDogru)
                {
                    oturum.HataliDeneme++;
                    if (oturum.HataliDeneme >= 3)
                    {
                        oturum.Tuketildi = true;
                        Oturumlar.TryRemove(islemId, out _);
                        return SanalPosSonucu.Hata(SanalPosHataKodu.CokSayidaHataliGiris, "3 kez hatali SMS kodu girdiniz. Guvenlik amaciyla oturum kapatildi.");
                    }
                    return SanalPosSonucu.Hata(SanalPosHataKodu.HataliSmsKodu, $"Hatali SMS onay kodu! Kalan hakkiniz: {3 - oturum.HataliDeneme}");
                }

                // Tek kullanımlık atomik tüketim (DB işleminden ÖNCE kilitle)
                oturum.Tuketildi = true;
                Oturumlar.TryRemove(islemId, out _);
            }

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                using (var tr = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Mağaza hesabını doğrula
                        long magazaId;
                        using (var mCmd = new SqlCommand("SELECT Id FROM musteriler WITH (UPDLOCK, ROWLOCK) WHERE hesapNo = @h AND durum = 1;", conn, tr))
                        {
                            mCmd.Parameters.AddWithValue("@h", oturum.MagazaHesapNo);
                            object? midObj = mCmd.ExecuteScalar();
                            if (midObj == null) throw new BankaIslemException("Tahsilat yapılacak mağaza hesabı bulunamadı.");
                            magazaId = Convert.ToInt64(midObj);
                        }

                        decimal musteriSonBakiye;

                        // 2. Müşteri tarafından tahsilat yap
                        if (oturum.KrediKartiMi)
                        {
                            const string updKk = @"
                                UPDATE krediKartlari
                                SET borc = borc + @t
                                WHERE Id = @kid AND durum = 1 AND (kartLimiti - borc) >= @t;";

                            using (var cmd = new SqlCommand(updKk, conn, tr))
                            {
                                cmd.Parameters.AddWithValue("@t", oturum.Tutar);
                                cmd.Parameters.AddWithValue("@kid", oturum.KartId);
                                if (cmd.ExecuteNonQuery() != 1)
                                    throw new BankaIslemException("Yetersiz kredi kartı limiti veya kart pasif.");
                            }

                            // Müşterinin gerçek vadesiz bakiyesini oku (sonBakiye = 0 yazma hatasını düzelt)
                            using (var bCmd = new SqlCommand("SELECT bakiye FROM musteriler WHERE Id = @mid;", conn, tr))
                            {
                                bCmd.Parameters.AddWithValue("@mid", oturum.MusteriId);
                                musteriSonBakiye = Convert.ToDecimal(bCmd.ExecuteScalar());
                            }
                        }
                        else
                        {
                            const string updBk = @"
                                UPDATE musteriler
                                SET bakiye = bakiye - @t
                                OUTPUT INSERTED.bakiye
                                WHERE Id = @mid AND durum = 1 AND bakiye >= @t;";

                            using (var cmd = new SqlCommand(updBk, conn, tr))
                            {
                                cmd.Parameters.AddWithValue("@t", oturum.Tutar);
                                cmd.Parameters.AddWithValue("@mid", oturum.MusteriId);
                                object? nb = cmd.ExecuteScalar();
                                if (nb == null) throw new BankaIslemException("Vadesiz hesap bakiyesi yetersiz.");
                                musteriSonBakiye = Convert.ToDecimal(nb);
                            }
                        }

                        // 3. Mağaza hesabına aktar
                        const string updMagaza = @"
                            UPDATE musteriler
                            SET bakiye = bakiye + @t
                            OUTPUT INSERTED.bakiye
                            WHERE Id = @magazaId AND durum = 1;";

                        object? magazaBakiyeObj;
                        using (var cmd = new SqlCommand(updMagaza, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@t", oturum.Tutar);
                            cmd.Parameters.AddWithValue("@magazaId", magazaId);
                            magazaBakiyeObj = cmd.ExecuteScalar();
                        }

                        if (magazaBakiyeObj == null)
                            throw new BankaIslemException("Mağaza hesabı aktif değil.");

                        decimal magazaSonBakiye = Convert.ToDecimal(magazaBakiyeObj);

                        // 4. Ödeme aracına özel denetim logları (iade sırasında doğru araca dönüş için)
                        string musteriIslemTuru = oturum.KrediKartiMi ? "E-TICARET_KK_HARCAMA" : "E-TICARET_BK_HARCAMA";
                        long musteriIslemId = IslemLoglayici.Kaydet(conn, tr, oturum.MusteriId, musteriIslemTuru, oturum.Tutar, oturum.MagazaHesapNo, musteriSonBakiye);
                        IslemLoglayici.Kaydet(conn, tr, magazaId, "SANAL_POS_TAHSILAT", oturum.Tutar, KartMaskeleme.Maskele(oturum.KartNumarasi), magazaSonBakiye);

                        string dekontNo = $"DEK-{musteriIslemId:D8}";

                        // 5. Çift Taraflı Defter: Borç 108 (KK POS Takas) veya 300 (Debit Mevduat), Alacak 301 (ZDES POS Alacakları)
                        string borcHesap = oturum.KrediKartiMi ? "108" : "300";
                        _defterServisi.MuhasebeFisiOlustur(conn, tr, "SANAL_POS_TAHSILAT", musteriIslemId.ToString(), new (string, decimal, decimal, string?)[]
                        {
                            (borcHesap, oturum.Tutar, 0m, $"ZDES Siparis Tahsili: {oturum.SiparisNo} ({oturum.TaksitSayisi} Taksit)"),
                            ("301", 0m, oturum.Tutar, $"ZDES Magaza Alacagi: {oturum.MagazaHesapNo}")
                        });

                        tr.Commit();
                        return SanalPosSonucu.Basari(dekontNo, oturum.SiparisNo, oturum.Tutar, oturum.TaksitSayisi);
                    }
                    catch (Exception ex)
                    {
                        try { tr.Rollback(); } catch { }
                        return SanalPosSonucu.Hata(SanalPosHataKodu.BilinmeyenHata, ex.Message);
                    }
                }
            }
        }

        public SanalPosSonucu IadeYap(SanalPosIadeIstegi istek, long? talepEdenMusteriId = null)
        {
            if (istek == null || string.IsNullOrWhiteSpace(istek.OrijinalDekontNo))
                return SanalPosSonucu.Hata(SanalPosHataKodu.IslemBulunamadi, "Geçersiz veya boş orijinal dekont numarası.");

            string temizIdStr = istek.OrijinalDekontNo.Replace("DEK-", "").TrimStart('0');
            if (!long.TryParse(temizIdStr, out long orijinalIslemId) || orijinalIslemId <= 0)
                return SanalPosSonucu.Hata(SanalPosHataKodu.IslemBulunamadi, "Geçersiz işlem referansı.");

            if (istek.Tutar <= 0)
                return SanalPosSonucu.Hata(SanalPosHataKodu.GecersizTutar, "İade tutarı sıfırdan büyük olmalıdır.");

            using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
            {
                conn.Open();
                using (var tr = conn.BeginTransaction())
                {
                    try
                    {
                        // 1. Orijinal işlemi satır kilidiyle (UPDLOCK, ROWLOCK) bul
                        long musteriId;
                        decimal orijinalTutar;
                        string orijinalTur;
                        string? orijinalMagazaHesapNo;

                        const string origSql = @"
                            SELECT musteriId, tutar, islemTuru, karsiHesapNo
                            FROM islemler WITH (UPDLOCK, ROWLOCK)
                            WHERE Id = @id;";

                        using (var cmd = new SqlCommand(origSql, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@id", orijinalIslemId);
                            using (var dr = cmd.ExecuteReader())
                            {
                                if (!dr.Read())
                                    return SanalPosSonucu.Hata(SanalPosHataKodu.IslemBulunamadi, "İade edilecek orijinal işlem kaydı bulunamadı.");

                                orijinalTur = dr["islemTuru"].ToString()!;
                                if (orijinalTur != "E-TICARET_KK_HARCAMA" &&
                                    orijinalTur != "E-TICARET_BK_HARCAMA" &&
                                    orijinalTur != "E-TICARET_HARCAMA")
                                {
                                    return SanalPosSonucu.Hata(SanalPosHataKodu.IslemBulunamadi, "Bu işlem türü için iade yapılamaz.");
                                }

                                musteriId = Convert.ToInt64(dr["musteriId"]);
                                orijinalTutar = Convert.ToDecimal(dr["tutar"]);
                                orijinalMagazaHesapNo = dr["karsiHesapNo"] != DBNull.Value ? dr["karsiHesapNo"].ToString() : null;
                            }
                        }

                        // 2. Mağaza sahipliği doğrulaması (başka mağazanın işlemini iade etme engeli)
                        if (!string.IsNullOrWhiteSpace(orijinalMagazaHesapNo) &&
                            !string.Equals(orijinalMagazaHesapNo, istek.MagazaHesapNo, StringComparison.Ordinal))
                        {
                            return SanalPosSonucu.Hata(SanalPosHataKodu.YetkisizIslem, "Bu işlem ilgili mağazaya ait değil.");
                        }

                        // 3. Müşteri kimliği verildiyse sahiplik doğrulaması (IDOR engeli)
                        if (talepEdenMusteriId.HasValue && musteriId != talepEdenMusteriId.Value)
                            return SanalPosSonucu.Hata(SanalPosHataKodu.YetkisizIslem, "Başka bir müşteriye ait işlem için iade başlatılamaz.");

                        // 4. Mükerrer iade kontrolü (UPDLOCK, HOLDLOCK ile eşzamanlı çift iade yarışı engellenir)
                        using (var cmd = new SqlCommand(
                            "SELECT COUNT(*) FROM islemler WITH (UPDLOCK, HOLDLOCK) WHERE karsiHesapNo = @ref AND islemTuru = 'SANAL_POS_IADE';", conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@ref", orijinalIslemId.ToString());
                            if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                                return SanalPosSonucu.Hata(SanalPosHataKodu.MukerrerIade, "Bu işlem için daha önce iade yapılmıştır (Mükerrer iade engeli).");
                        }

                        // 5. Tutar tavanı kontrolü
                        if (istek.Tutar > orijinalTutar)
                            return SanalPosSonucu.Hata(SanalPosHataKodu.IadeTutariAsildi, $"İade tutarı orijinal işlem tutarını ({orijinalTutar:N2} TL) aşamaz.");

                        // 6. Mağazadan tutarı düş (yeterli bakiye + aktiflik kontrolü)
                        const string updMagaza = @"
                            UPDATE musteriler
                            SET bakiye = bakiye - @t
                            OUTPUT INSERTED.bakiye
                            WHERE hesapNo = @h AND durum = 1 AND bakiye >= @t;";

                        using (var cmd = new SqlCommand(updMagaza, conn, tr))
                        {
                            cmd.Parameters.AddWithValue("@t", istek.Tutar);
                            cmd.Parameters.AddWithValue("@h", istek.MagazaHesapNo);
                            object? mb = cmd.ExecuteScalar();
                            if (mb == null)
                                return SanalPosSonucu.Hata(SanalPosHataKodu.YetersizBakiye, "Mağaza hesabı bakiyesi iade için yetersiz.");
                        }

                        // 7. Ödeme aracına göre iade + eşleşen Çift Taraflı Defter ters kaydı
                        bool krediKartiIadesi = orijinalTur == "E-TICARET_KK_HARCAMA";
                        decimal musteriSonBakiye;

                        if (krediKartiIadesi)
                        {
                            // Kredi kartı borcunu düşür (nakit arbitraj açığını kapatır!)
                            long kkId = 0;
                            decimal mevcutBorc = 0m;
                            bool aktifKartVar = false;

                            using (var kkSel = new SqlCommand(
                                "SELECT Id, borc FROM krediKartlari WITH (UPDLOCK, ROWLOCK) WHERE musteriId = @mid AND durum = 1;", conn, tr))
                            {
                                kkSel.Parameters.AddWithValue("@mid", musteriId);
                                using (var dr = kkSel.ExecuteReader())
                                {
                                    if (dr.Read())
                                    {
                                        aktifKartVar = true;
                                        kkId = Convert.ToInt64(dr["Id"]);
                                        mevcutBorc = Convert.ToDecimal(dr["borc"]);
                                    }
                                }
                            }

                            decimal borctanDusulecek = aktifKartVar ? Math.Min(mevcutBorc, istek.Tutar) : 0m;
                            decimal hesabaAktarilacak = istek.Tutar - borctanDusulecek;

                            if (borctanDusulecek > 0m)
                            {
                                using (var kkUpd = new SqlCommand(
                                    "UPDATE krediKartlari SET borc = borc - @t WHERE Id = @kid AND borc >= @t;", conn, tr))
                                {
                                    kkUpd.Parameters.AddWithValue("@t", borctanDusulecek);
                                    kkUpd.Parameters.AddWithValue("@kid", kkId);
                                    if (kkUpd.ExecuteNonQuery() != 1)
                                        throw new BankaIslemException("Kredi kartı borç iadesi sırasında eşzamanlı çakışma oluştu.");
                                }
                            }

                            if (hesabaAktarilacak > 0m)
                            {
                                using (var mUpd = new SqlCommand(
                                    "UPDATE musteriler SET bakiye = bakiye + @t OUTPUT INSERTED.bakiye WHERE Id = @mid;", conn, tr))
                                {
                                    mUpd.Parameters.AddWithValue("@t", hesabaAktarilacak);
                                    mUpd.Parameters.AddWithValue("@mid", musteriId);
                                    musteriSonBakiye = Convert.ToDecimal(mUpd.ExecuteScalar());
                                }
                            }
                            else
                            {
                                using (var mSel = new SqlCommand("SELECT bakiye FROM musteriler WHERE Id = @mid;", conn, tr))
                                {
                                    mSel.Parameters.AddWithValue("@mid", musteriId);
                                    musteriSonBakiye = Convert.ToDecimal(mSel.ExecuteScalar());
                                }
                            }

                            long iadeIslemId = IslemLoglayici.Kaydet(conn, tr, musteriId, "SANAL_POS_IADE", istek.Tutar, orijinalIslemId.ToString(), musteriSonBakiye);
                            string iadeDekontNo = $"IADE-{iadeIslemId:D8}";

                            var bacaklar = new System.Collections.Generic.List<(string, decimal, decimal, string?)>
                            {
                                ("301", istek.Tutar, 0m, $"ZDES KK Iade Borclandirma: {istek.MagazaHesapNo}")
                            };
                            if (borctanDusulecek > 0m)
                                bacaklar.Add(("108", 0m, borctanDusulecek, $"Musteri Kredi Karti Borc Iadesi: {musteriId}"));
                            if (hesabaAktarilacak > 0m)
                                bacaklar.Add(("300", 0m, hesabaAktarilacak, $"Musteri Fazla Iade Vadesiz Aktarimi: {musteriId}"));

                            _defterServisi.MuhasebeFisiOlustur(conn, tr, "IADE", iadeIslemId.ToString(), bacaklar);

                            tr.Commit();
                            return SanalPosSonucu.Basari(iadeDekontNo, null, istek.Tutar);
                        }
                        else
                        {
                            // Banka kartı (debit) iadesi -> vadesiz hesaba geri yatır
                            const string updMusteri = @"
                                UPDATE musteriler
                                SET bakiye = bakiye + @t
                                OUTPUT INSERTED.bakiye
                                WHERE Id = @mid;";

                            using (var cmd = new SqlCommand(updMusteri, conn, tr))
                            {
                                cmd.Parameters.AddWithValue("@t", istek.Tutar);
                                cmd.Parameters.AddWithValue("@mid", musteriId);
                                musteriSonBakiye = Convert.ToDecimal(cmd.ExecuteScalar());
                            }

                            long iadeIslemId = IslemLoglayici.Kaydet(conn, tr, musteriId, "SANAL_POS_IADE", istek.Tutar, orijinalIslemId.ToString(), musteriSonBakiye);
                            string iadeDekontNo = $"IADE-{iadeIslemId:D8}";

                            _defterServisi.MuhasebeFisiOlustur(conn, tr, "IADE", iadeIslemId.ToString(), new (string, decimal, decimal, string?)[]
                            {
                                ("301", istek.Tutar, 0m, $"ZDES Debit Iade Borclandirma: {istek.MagazaHesapNo}"),
                                ("300", 0m, istek.Tutar, $"Musteri Vadesiz Hesabina Iade: {musteriId}")
                            });

                            tr.Commit();
                            return SanalPosSonucu.Basari(iadeDekontNo, null, istek.Tutar);
                        }
                    }
                    catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                    {
                        try { tr.Rollback(); } catch { }
                        return SanalPosSonucu.Hata(SanalPosHataKodu.MukerrerIade, "Bu işlem için daha önce iade yapılmıştır (Mükerrer iade engeli).");
                    }
                    catch (Exception ex)
                    {
                        try { tr.Rollback(); } catch { }
                        return SanalPosSonucu.Hata(SanalPosHataKodu.BilinmeyenHata, ex.Message);
                    }
                }
            }
        }

        private static string MaskeleTelefon(string? telefon)
        {
            if (string.IsNullOrWhiteSpace(telefon)) return "05** *** ** **";
            string t = telefon!.Replace(" ", "").Replace("-", "");
            if (t.Length < 10) return "05** *** ** **";
            return $"{t.Substring(0, 3)} *** ** {t.Substring(t.Length - 2)}";
        }
    }
}
