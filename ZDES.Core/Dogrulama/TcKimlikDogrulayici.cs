using System;

namespace ZDES.Core.Dogrulama
{
    /// <summary>
    /// T.C. Kimlik Numarasi Algoritmik Dogrulayici (Mod 10 / Mod 11 Standarti).
    /// </summary>
    public static class TcKimlikDogrulayici
    {
        public static bool Gecerli(string? tcNo)
        {
            if (string.IsNullOrWhiteSpace(tcNo))
                return false;

            string temiz = tcNo!.Trim();
            if (temiz.Length != 11)
                return false;

            if (temiz[0] == '0')
                return false;

            int[] h = new int[11];
            for (int i = 0; i < 11; i++)
            {
                if (!char.IsDigit(temiz[i]))
                    return false;
                h[i] = temiz[i] - '0';
            }

            // 1, 3, 5, 7, 9. haneler toplami
            int tekler = h[0] + h[2] + h[4] + h[6] + h[8];
            // 2, 4, 6, 8. haneler toplami
            int ciftler = h[1] + h[3] + h[5] + h[7];

            // 10. hane = ((tekler * 7) - ciftler) % 10
            int h10Hesaplanan = ((tekler * 7) - ciftler) % 10;
            if (h10Hesaplanan < 0)
                h10Hesaplanan += 10;

            if (h10Hesaplanan != h[9])
                return false;

            // 11. hane = (h0 + ... + h9) % 10
            int ilkOnToplam = 0;
            for (int i = 0; i < 10; i++)
                ilkOnToplam += h[i];

            int h11Hesaplanan = ilkOnToplam % 10;
            return (h11Hesaplanan == h[10]);
        }
    }
}
