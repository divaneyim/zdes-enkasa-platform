using System;

namespace ZDES.Core.Dogrulama
{
    /// <summary>
    /// Luhn Algoritmasi (Mod 10): Kredi karti ve banka karti numaralarini algoritmik olarak dogrular.
    /// </summary>
    public static class LuhnAlgoritmasi
    {
        public static bool Gecerli(string? kartNumarasi)
        {
            if (string.IsNullOrWhiteSpace(kartNumarasi))
                return false;

            string temiz = kartNumarasi!.Replace(" ", "").Replace("-", "");
            if (temiz.Length < 13 || temiz.Length > 19)
                return false;

            int toplam = 0;
            bool ciftBasamak = false;

            for (int i = temiz.Length - 1; i >= 0; i--)
            {
                char c = temiz[i];
                if (!char.IsDigit(c))
                    return false;

                int basamak = c - '0';

                if (ciftBasamak)
                {
                    basamak *= 2;
                    if (basamak > 9)
                        basamak -= 9;
                }

                toplam += basamak;
                ciftBasamak = !ciftBasamak;
            }

            return (toplam % 10 == 0);
        }

        public static char KontrolHanesiHesapla(string? onBesHane)
        {
            if (string.IsNullOrWhiteSpace(onBesHane) || onBesHane!.Length != 15)
                throw new ArgumentException("15 haneli numara gereklidir.", nameof(onBesHane));

            int toplam = 0;
            bool ciftBasamak = true; // 16. hanenin (kontrol) cift olmasi icin 15. hane cift katsayi (2) ile carpilir

            for (int i = onBesHane.Length - 1; i >= 0; i--)
            {
                char c = onBesHane[i];
                if (!char.IsDigit(c))
                    throw new ArgumentException("Yalnizca rakam icerebilir.", nameof(onBesHane));

                int basamak = c - '0';
                if (ciftBasamak)
                {
                    basamak *= 2;
                    if (basamak > 9)
                        basamak -= 9;
                }
                toplam += basamak;
                ciftBasamak = !ciftBasamak;
            }

            int kalan = toplam % 10;
            int kontrol = (10 - kalan) % 10;
            return (char)('0' + kontrol);
        }
    }
}
