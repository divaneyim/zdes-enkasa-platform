using System;
using System.Text.RegularExpressions;

namespace ZDES.Core.Dogrulama
{
    /// <summary>
    /// BDDK ve Bankacılık Güvenlik Standartlarına Uygun 6 Haneli Nümerik PIN Doğrulayıcı.
    /// Kural 1: Tam olarak 6 haneli nümerik olmalıdır (0-9).
    /// Kural 2: Ardışık artan veya azalan olamaz (Örn: 123456, 654321, 234567).
    /// Kural 3: Tümü aynı rakamlardan oluşamaz (Örn: 111111, 000000, 999999).
    /// </summary>
    public static class PinDogrulayici
    {
        private static readonly Regex PinFormati = new Regex(@"^\d{6}$", RegexOptions.Compiled);

        public static bool Gecerli(string? pin, out string hataMesaji)
        {
            hataMesaji = string.Empty;

            if (string.IsNullOrWhiteSpace(pin))
            {
                hataMesaji = "Şifre (PIN) boş olamaz.";
                return false;
            }

            string temizPin = pin!.Trim();

            if (!PinFormati.IsMatch(temizPin))
            {
                hataMesaji = "Banka şifresi tam olarak 6 haneli rakamdan oluşmalıdır.";
                return false;
            }

            // Tümü aynı rakam mı? (111111, 222222...)
            bool hepsiAyni = true;
            for (int i = 1; i < temizPin.Length; i++)
            {
                if (temizPin[i] != temizPin[0])
                {
                    hepsiAyni = false;
                    break;
                }
            }
            if (hepsiAyni)
            {
                hataMesaji = "Şifreniz tekrar eden aynı rakamlardan oluşamaz (Örn: 111111).";
                return false;
            }

            // Ardışık artan mı? (123456, 345678...)
            bool ardisikArtan = true;
            for (int i = 1; i < temizPin.Length; i++)
            {
                if ((temizPin[i] - '0') != (temizPin[i - 1] - '0') + 1)
                {
                    ardisikArtan = false;
                    break;
                }
            }
            if (ardisikArtan)
            {
                hataMesaji = "Şifreniz ardışık artan rakamlardan oluşamaz (Örn: 123456).";
                return false;
            }

            // Ardışık azalan mı? (654321, 876543...)
            bool ardisikAzalan = true;
            for (int i = 1; i < temizPin.Length; i++)
            {
                if ((temizPin[i] - '0') != (temizPin[i - 1] - '0') - 1)
                {
                    ardisikAzalan = false;
                    break;
                }
            }
            if (ardisikAzalan)
            {
                hataMesaji = "Şifreniz ardışık azalan rakamlardan oluşamaz (Örn: 654321).";
                return false;
            }

            return true;
        }

        public static bool Gecerli(string? pin)
        {
            return Gecerli(pin, out _);
        }
    }
}
