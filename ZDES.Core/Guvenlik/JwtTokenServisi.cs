#if NET8_0_OR_GREATER
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ZDES.Core.Guvenlik
{
    /// <summary>
    /// RFC 7519 uyumlu, bağımsız HMAC-SHA256 (HS256) JWT üretim ve doğrulama servisi.
    /// İmzalar sabit zamanlı karşılaştırma ile doğrulanır; süre (exp), yayıncı (iss) ve hedef (aud) denetlenir.
    /// </summary>
    public sealed class JwtTokenServisi
    {
        private readonly byte[] _gizliAnahtar;
        private readonly string _issuer;
        private readonly string _audience;
        private readonly int _varsayilanDakika;

        public JwtTokenServisi(string gizliAnahtar, string issuer = "Enkasa", string audience = "EnkasaClients", int varsayilanDakika = 120)
        {
            if (string.IsNullOrWhiteSpace(gizliAnahtar) || gizliAnahtar.Length < 32)
                throw new ArgumentException("JWT gizli anahtarı en az 32 karakter olmalıdır.", nameof(gizliAnahtar));

            _gizliAnahtar = Encoding.UTF8.GetBytes(gizliAnahtar);
            _issuer = issuer;
            _audience = audience;
            _varsayilanDakika = varsayilanDakika > 0 ? varsayilanDakika : 120;
        }

        public string TokenUret(string subject, string role, IDictionary<string, string>? ekstraClaimler = null, TimeSpan? gecerlilik = null)
        {
            long simdi = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long bitis = DateTimeOffset.UtcNow.Add(gecerlilik ?? TimeSpan.FromMinutes(_varsayilanDakika)).ToUnixTimeSeconds();

            var header = new Dictionary<string, object>
            {
                ["alg"] = "HS256",
                ["typ"] = "JWT"
            };

            var payload = new Dictionary<string, object>
            {
                ["sub"] = subject,
                ["role"] = role,
                ["iss"] = _issuer,
                ["aud"] = _audience,
                ["iat"] = simdi,
                ["exp"] = bitis,
                ["jti"] = Guid.NewGuid().ToString("N")
            };

            if (ekstraClaimler != null)
            {
                foreach (var kv in ekstraClaimler)
                {
                    payload[kv.Key] = kv.Value;
                }
            }

            string headerB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(header)));
            string payloadB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload)));
            string imzalanacak = $"{headerB64}.{payloadB64}";

            byte[] imza = HmacSha256(imzalanacak);
            string imzaB64 = Base64UrlEncode(imza);

            return $"{imzalanacak}.{imzaB64}";
        }

        public bool TokenDogrula(string? token, out ClaimsPrincipal? principal)
        {
            principal = null;
            if (string.IsNullOrWhiteSpace(token))
                return false;

            string[] parcalar = token.Trim().Split('.');
            if (parcalar.Length != 3)
                return false;

            string imzalanacak = $"{parcalar[0]}.{parcalar[1]}";
            byte[] beklenenImza = HmacSha256(imzalanacak);
            byte[] gelenImza;
            try
            {
                gelenImza = Base64UrlDecode(parcalar[2]);
            }
            catch
            {
                return false;
            }

            if (!CryptographicOperations.FixedTimeEquals(beklenenImza, gelenImza))
                return false;

            try
            {
                using var headerDoc = JsonDocument.Parse(Base64UrlDecode(parcalar[0]));
                if (!headerDoc.RootElement.TryGetProperty("alg", out var algEl) || algEl.GetString() != "HS256")
                    return false;

                using var payloadDoc = JsonDocument.Parse(Base64UrlDecode(parcalar[1]));
                var root = payloadDoc.RootElement;

                if (!root.TryGetProperty("iss", out var issEl) || issEl.GetString() != _issuer)
                    return false;

                if (!root.TryGetProperty("aud", out var audEl) || audEl.GetString() != _audience)
                    return false;

                if (!root.TryGetProperty("exp", out var expEl) || !expEl.TryGetInt64(out long exp))
                    return false;

                if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= exp)
                    return false;

                var claims = new List<Claim>();
                foreach (var prop in root.EnumerateObject())
                {
                    string val = prop.Value.ValueKind == JsonValueKind.String
                        ? prop.Value.GetString() ?? string.Empty
                        : prop.Value.GetRawText();

                    if (prop.Name == "role")
                    {
                        claims.Add(new Claim(ClaimTypes.Role, val));
                        claims.Add(new Claim("role", val));
                    }
                    else if (prop.Name == "sub")
                    {
                        claims.Add(new Claim(ClaimTypes.NameIdentifier, val));
                        claims.Add(new Claim("sub", val));
                    }
                    else
                    {
                        claims.Add(new Claim(prop.Name, val));
                    }
                }

                var identity = new ClaimsIdentity(claims, "EnkasaJwt");
                principal = new ClaimsPrincipal(identity);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public string IadeTokenUret(string dekontNo, string magazaHesapNo)
        {
            return TokenUret(
                subject: dekontNo,
                role: "POS_IADE",
                ekstraClaimler: new Dictionary<string, string>
                {
                    ["dekontNo"] = dekontNo,
                    ["magazaHesapNo"] = magazaHesapNo
                },
                gecerlilik: TimeSpan.FromMinutes(30));
        }

        public bool IadeTokenDogrula(string? token, string beklenenDekontNo, string beklenenMagazaHesapNo)
        {
            if (!TokenDogrula(token, out var principal) || principal == null)
                return false;

            if (!principal.IsInRole("POS_IADE"))
                return false;

            string? dekont = principal.FindFirst("dekontNo")?.Value;
            string? magaza = principal.FindFirst("magazaHesapNo")?.Value;

            return ParolaYardimcisi.SabitZamanliMetinEsitMi(dekont, beklenenDekontNo) &&
                   ParolaYardimcisi.SabitZamanliMetinEsitMi(magaza, beklenenMagazaHesapNo);
        }

        private byte[] HmacSha256(string metin)
        {
            using var hmac = new HMACSHA256(_gizliAnahtar);
            return hmac.ComputeHash(Encoding.UTF8.GetBytes(metin));
        }

        private static string Base64UrlEncode(byte[] veri)
            => Convert.ToBase64String(veri).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] Base64UrlDecode(string b64Url)
        {
            string s = b64Url.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4)
            {
                case 2: s += "=="; break;
                case 3: s += "="; break;
                case 0: break;
                default: throw new FormatException("Geçersiz Base64Url uzunluğu.");
            }
            return Convert.FromBase64String(s);
        }
    }
}
#endif
