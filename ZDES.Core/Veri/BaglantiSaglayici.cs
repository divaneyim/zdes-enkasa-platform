using System;
using System.Configuration;

namespace ZDES.Core.Veri
{
    public static class BaglantiSaglayici
    {
        public static string BaglantiDizgesi
        {
            get
            {
                string? env = Environment.GetEnvironmentVariable("ENKASA_DB_CONNECTION")
                           ?? Environment.GetEnvironmentVariable("CONNECTION_STRING");
                if (!string.IsNullOrWhiteSpace(env))
                    return env!;

                string? cfg = ConfigurationManager.ConnectionStrings["zdes_bank"]?.ConnectionString
                           ?? ConfigurationManager.ConnectionStrings["bankamatik"]?.ConnectionString;
                return !string.IsNullOrWhiteSpace(cfg) 
                    ? cfg! 
                    : "Server=.\\SQLEXPRESS;Database=zdes_bank;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=30;Max Pool Size=100;";
            }
        }
    }
}
