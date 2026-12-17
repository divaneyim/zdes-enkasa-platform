using Xunit;

// Veritabanı durumunu değiştiren testlerin birbirini ezmesini önlemek için paralel yürütmeyi kapatıyoruz
[assembly: CollectionBehavior(DisableTestParallelization = true)]
