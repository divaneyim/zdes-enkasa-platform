using System;
using System.Security.Cryptography;
using System.Text;

namespace ZDES.Core.Guvenlik
{
    /// <summary>
    /// PBKDF2 (HMAC-SHA256) Kriptografik Parola ve CVV Hashleme Servisi.
    /// OWASP tavsiyelerine uygun 100.000 iterasyon, 128-bit CSPRNG salt ve sabit zamanlı
    /// karşılaştırma kullanır; eski PBKDF2-HMAC-SHA1 kayıtlarıyla geriye dönük uyumludur.
    /// Format: "iterasyon:salt:hash"
    /// </summary>
    public static class ParolaYardimcisi
    {
        private const int IterasyonSayisi = 100000;
        private const int SaltBoyutu = 16; // 128 bit
        private const int HashBoyutu = 32; // 256 bit

        // Timing side-channel koruması: kullanıcı bulunamadığında veya bloke olduğunda
        // gerçek PBKDF2 doğrulamasıyla eşdeğer CPU süresi tüketir.
        private static readonly string SahteHash = Hashle("enkasa-sahte-zamanlama-korumasi-9f3a");

        public static string Hashle(string? parola)
        {
            if (string.IsNullOrEmpty(parola))
                throw new ArgumentException("Parola bos veya null olamaz.", nameof(parola));

            byte[] salt = new byte[SaltBoyutu];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            byte[] hash = Turet(parola!, salt, IterasyonSayisi, HashBoyutu, HashAlgorithmName.SHA256);
            return $"{IterasyonSayisi}:{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        }

        public static bool Dogrula(string? parola, string? hashliVeri)
        {
            return Dogrula(parola, hashliVeri, out _);
        }

        /// <summary>
        /// Girilen parolayı PBKDF2-HMAC-SHA256 ile doğrular; eski PBKDF2-HMAC-SHA1 kayıtları için
        /// geriye dönük uyumluluk sağlar ve gerektiğinde şeffaf rehash sinyali üretir.
        /// </summary>
        public static bool Dogrula(string? parola, string? hashliVeri, out bool rehashGerekli)
        {
            rehashGerekli = false;

            if (string.IsNullOrEmpty(parola) || string.IsNullOrEmpty(hashliVeri))
                return false;

            string[] parcalar = hashliVeri!.Split(':');
            if (parcalar.Length != 3)
                return false;

            if (!int.TryParse(parcalar[0], out int iterasyon) || iterasyon <= 0)
                return false;

            byte[] salt;
            byte[] beklenenHash;
            try
            {
                salt = Convert.FromBase64String(parcalar[1]);
                beklenenHash = Convert.FromBase64String(parcalar[2]);
            }
            catch
            {
                return false;
            }

            if (salt.Length == 0 || beklenenHash.Length == 0)
                return false;

            try
            {
                // 1) Birincil doğrulama: PBKDF2-HMAC-SHA256
                byte[] sha256Hash = Turet(parola!, salt, iterasyon, beklenenHash.Length, HashAlgorithmName.SHA256);
                if (SabitZamanliKarsilastir(beklenenHash, sha256Hash))
                {
                    rehashGerekli = iterasyon < IterasyonSayisi;
                    return true;
                }

                // 2) Geriye dönük uyumluluk: Eski .NET Framework PBKDF2-HMAC-SHA1 kayıtları
                byte[] sha1Hash = Turet(parola!, salt, iterasyon, beklenenHash.Length, HashAlgorithmName.SHA1);
                if (SabitZamanliKarsilastir(beklenenHash, sha1Hash))
                {
                    rehashGerekli = true; // Başarılı girişte otomatik SHA-256'ya yükselt
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Kullanıcı kaydı bulunamadığında veya pasifken sabit CPU süresi tüketmek için çağrılır.
        /// </summary>
        public static void SahteHashDogrula(string? parola)
        {
            Dogrula(string.IsNullOrEmpty(parola) ? "000000" : parola, SahteHash);
        }

        /// <summary>
        /// Kriptografik olarak güvenli (CSPRNG) ve modulo-sapmasız N haneli sayısal dize üretir.
        /// </summary>
        public static string KriptografikRakamUret(int haneSayisi)
        {
            if (haneSayisi <= 0)
                throw new ArgumentOutOfRangeException(nameof(haneSayisi));

            var sb = new StringBuilder(haneSayisi);
            byte[] buf = new byte[1];
            using (var rng = RandomNumberGenerator.Create())
            {
                for (int i = 0; i < haneSayisi; i++)
                {
                    // 250 = 25 * 10 -> 0..249 aralığında tam düzgün (uniform) dağılım
                    byte b;
                    do
                    {
                        rng.GetBytes(buf);
                        b = buf[0];
                    } while (b >= 250);

                    sb.Append((char)('0' + (b % 10)));
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Kriptografik olarak güvenli sabit zamanlı metin karşılaştırması (OTP/token doğrulaması için).
        /// </summary>
        public static bool SabitZamanliMetinEsitMi(string? a, string? b)
        {
            if (a == null || b == null) return false;
            byte[] ba = Encoding.UTF8.GetBytes(a);
            byte[] bb = Encoding.UTF8.GetBytes(b);
            return SabitZamanliKarsilastir(ba, bb);
        }

        private static byte[] Turet(string parola, byte[] salt, int iterasyon, int boyut, HashAlgorithmName algoritma)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(parola, salt, iterasyon, algoritma))
            {
                return pbkdf2.GetBytes(boyut);
            }
        }

        private static bool SabitZamanliKarsilastir(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;

            int fark = 0;
            for (int i = 0; i < a.Length; i++)
            {
                fark |= (a[i] ^ b[i]);
            }
            return fark == 0;
        }
    }

    /// <summary>
    /// PCI DSS uyumlu kart numarası maskeleme yardımcısı ("9999 **** **** 1234").
    /// </summary>
    public static class KartMaskeleme
    {
        public static string Maskele(string? kartNumarasi)
        {
            if (string.IsNullOrWhiteSpace(kartNumarasi))
                return "**** **** **** ****";

            string temiz = kartNumarasi!.Replace(" ", "").Replace("-", "");
            if (temiz.Length < 8)
                return "**** **** **** ****";

            string ilkDort = temiz.Substring(0, 4);
            string sonDort = temiz.Substring(temiz.Length - 4);
            return $"{ilkDort} **** **** {sonDort}";
        }
    }
}
