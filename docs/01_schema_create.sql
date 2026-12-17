-- ============================================================================
-- ENKASA & ZDES - IDEMPOTENT VERİTABANI ŞEMA BETİĞİ (01)
-- Hedef: Microsoft SQL Server 2019+ / SQL Server Express (.\SQLEXPRESS)
-- Not: Var olan tabloları DROP ETMEZ; temiz kurulumda ve mevcut zdes_bank
--      veritabanı üzerinde güvenle tekrar çalıştırılabilir.
-- ============================================================================

IF DB_ID('zdes_bank') IS NULL
BEGIN
    CREATE DATABASE zdes_bank;
    PRINT 'zdes_bank veritabani olusturuldu.';
END
GO

USE zdes_bank;
GO

-- 1. musteriler (Enkasa Bireysel Müşterileri ve ZDES Tüzel Hesabı)
IF OBJECT_ID('dbo.musteriler', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.musteriler (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        tcNo NVARCHAR(11) NOT NULL UNIQUE,
        adSoyad NVARCHAR(100) NOT NULL,
        adres NVARCHAR(250) NULL,
        telefon NVARCHAR(20) NULL,
        parola NVARCHAR(250) NOT NULL, -- iterasyon:salt:hash (PBKDF2-SHA256)
        bakiye DECIMAL(18,2) NOT NULL DEFAULT 0.00,
        durum INT NOT NULL DEFAULT 1,   -- 1: Aktif, 0: Bloke / Pasif
        hesapNo NVARCHAR(20) NOT NULL UNIQUE,
        yanlisDeneme INT NOT NULL DEFAULT 0,
        CONSTRAINT CK_musteri_tc_uzunluk CHECK (LEN(tcNo) = 11)
    );
    PRINT 'musteriler tablosu olusturuldu.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_musteriler_hesapNo' AND object_id = OBJECT_ID('dbo.musteriler'))
    CREATE INDEX IX_musteriler_hesapNo ON dbo.musteriler(hesapNo);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_musteriler_tcNo' AND object_id = OBJECT_ID('dbo.musteriler'))
    CREATE INDEX IX_musteriler_tcNo ON dbo.musteriler(tcNo);
GO

-- 2. personeller (Banka Şube ve Gişe Çalışanları - RBAC Rol Destekli)
IF OBJECT_ID('dbo.personeller', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.personeller (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        sicilNo VARCHAR(10) NOT NULL UNIQUE,
        tcNo NVARCHAR(11) NOT NULL UNIQUE,
        adSoyad NVARCHAR(100) NOT NULL,
        telefon NVARCHAR(20) NULL,
        parola NVARCHAR(250) NOT NULL, -- iterasyon:salt:hash (PBKDF2-SHA256)
        adres NVARCHAR(250) NULL,
        unvan NVARCHAR(50) NOT NULL,
        rol VARCHAR(30) NOT NULL,       -- GISE_PERSONELI, SUBE_MUDURU
        subeKodu VARCHAR(10) NOT NULL DEFAULT '0100',
        yanlisDeneme INT NOT NULL DEFAULT 0,
        durum INT NOT NULL DEFAULT 1,
        CONSTRAINT CK_personel_tc_uzunluk CHECK (LEN(tcNo) = 11)
    );
    PRINT 'personeller tablosu olusturuldu.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_personeller_tcNo' AND object_id = OBJECT_ID('dbo.personeller'))
    CREATE INDEX IX_personeller_tcNo ON dbo.personeller(tcNo);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_personeller_sicilNo' AND object_id = OBJECT_ID('dbo.personeller'))
    CREATE INDEX IX_personeller_sicilNo ON dbo.personeller(sicilNo);
GO

-- 3. islemler (Hesap Hareketleri & Denetim İzi)
IF OBJECT_ID('dbo.islemler', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.islemler (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        musteriId BIGINT NOT NULL REFERENCES dbo.musteriler(Id),
        islemTuru NVARCHAR(50) NOT NULL,
        tutar DECIMAL(18,2) NOT NULL,
        karsiHesapNo NVARCHAR(50) NULL,
        islemTarihi DATETIME NOT NULL DEFAULT GETDATE(),
        sonBakiye DECIMAL(18,2) NOT NULL
    );
    PRINT 'islemler tablosu olusturuldu.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_islemler_musteriId' AND object_id = OBJECT_ID('dbo.islemler'))
    CREATE INDEX IX_islemler_musteriId ON dbo.islemler(musteriId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_islemler_TekilIade' AND object_id = OBJECT_ID('dbo.islemler'))
    CREATE UNIQUE INDEX UX_islemler_TekilIade ON dbo.islemler(karsiHesapNo) WHERE islemTuru = 'SANAL_POS_IADE' AND karsiHesapNo IS NOT NULL;
GO

-- 4. krediKartlari (Enkasa Kart Combo - Kredi Kartı)
IF OBJECT_ID('dbo.krediKartlari', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.krediKartlari (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        musteriId BIGINT NOT NULL REFERENCES dbo.musteriler(Id),
        kartNumarasi NVARCHAR(16) NOT NULL UNIQUE,
        sonKullanmaAy INT NOT NULL,
        sonKullanmaYil INT NOT NULL,
        cvvHash NVARCHAR(250) NOT NULL,
        kartLimiti DECIMAL(18,2) NOT NULL DEFAULT 0.00,
        borc DECIMAL(18,2) NOT NULL DEFAULT 0.00,
        sonOdemeTarihi DATETIME NULL,
        durum INT NOT NULL DEFAULT 1,
        olusturmaTarihi DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT CK_kk_kartNo_uzunluk CHECK (LEN(kartNumarasi) = 16),
        CONSTRAINT CK_kk_ay CHECK (sonKullanmaAy BETWEEN 1 AND 12)
    );
    PRINT 'krediKartlari tablosu olusturuldu.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_krediKartlari_kartNumarasi' AND object_id = OBJECT_ID('dbo.krediKartlari'))
    CREATE INDEX IX_krediKartlari_kartNumarasi ON dbo.krediKartlari(kartNumarasi);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_krediKartlari_AktifMusteri' AND object_id = OBJECT_ID('dbo.krediKartlari'))
    CREATE UNIQUE INDEX UX_krediKartlari_AktifMusteri ON dbo.krediKartlari(musteriId) WHERE durum = 1;
GO

-- 5. bankaKartlari (Vadesiz Hesaba Bağlı Enkasa Kart Debit)
IF OBJECT_ID('dbo.bankaKartlari', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.bankaKartlari (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        musteriId BIGINT NOT NULL REFERENCES dbo.musteriler(Id),
        kartNumarasi NVARCHAR(16) NOT NULL UNIQUE,
        sonKullanmaAy INT NOT NULL,
        sonKullanmaYil INT NOT NULL,
        cvvHash NVARCHAR(250) NOT NULL,
        durum INT NOT NULL DEFAULT 1,
        olusturmaTarihi DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT CK_bk_kartNo_uzunluk CHECK (LEN(kartNumarasi) = 16),
        CONSTRAINT CK_bk_ay CHECK (sonKullanmaAy BETWEEN 1 AND 12)
    );
    PRINT 'bankaKartlari tablosu olusturuldu.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_bankaKartlari_kartNumarasi' AND object_id = OBJECT_ID('dbo.bankaKartlari'))
    CREATE INDEX IX_bankaKartlari_kartNumarasi ON dbo.bankaKartlari(kartNumarasi);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_bankaKartlari_AktifMusteri' AND object_id = OBJECT_ID('dbo.bankaKartlari'))
    CREATE UNIQUE INDEX UX_bankaKartlari_AktifMusteri ON dbo.bankaKartlari(musteriId) WHERE durum = 1;
GO

-- 6. muhasebe_hesap_plani (Tekdüzen Hesap Planı)
IF OBJECT_ID('dbo.muhasebe_hesap_plani', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.muhasebe_hesap_plani (
        hesapKodu VARCHAR(20) PRIMARY KEY,
        hesapAdi NVARCHAR(100) NOT NULL,
        hesapTuru VARCHAR(20) NOT NULL,
        paraBirimi VARCHAR(3) NOT NULL DEFAULT 'TRY'
    );
    PRINT 'muhasebe_hesap_plani tablosu olusturuldu.';
END
GO

-- 7. muhasebe_fisleri (Atomik Borç = Alacak Fişleri)
IF OBJECT_ID('dbo.muhasebe_fisleri', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.muhasebe_fisleri (
        id INT IDENTITY(1,1) PRIMARY KEY,
        fisNo VARCHAR(64) UNIQUE NOT NULL,
        referansTuru VARCHAR(30) NOT NULL,
        referansId VARCHAR(64) NULL,
        toplamBorc DECIMAL(18,2) NOT NULL,
        toplamAlacak DECIMAL(18,2) NOT NULL,
        olusturmaTarihi DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT CK_muhasebe_fisleri_denge CHECK (toplamBorc = toplamAlacak)
    );
    PRINT 'muhasebe_fisleri tablosu olusturuldu.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_muhasebe_fisleri_fisNo' AND object_id = OBJECT_ID('dbo.muhasebe_fisleri'))
    CREATE INDEX IX_muhasebe_fisleri_fisNo ON dbo.muhasebe_fisleri(fisNo);
GO

-- 8. muhasebe_satirlari (Fişe bağlı çift taraflı kayıtlar)
IF OBJECT_ID('dbo.muhasebe_satirlari', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.muhasebe_satirlari (
        id INT IDENTITY(1,1) PRIMARY KEY,
        fisId INT NOT NULL FOREIGN KEY REFERENCES dbo.muhasebe_fisleri(id),
        hesapKodu VARCHAR(20) NOT NULL FOREIGN KEY REFERENCES dbo.muhasebe_hesap_plani(hesapKodu),
        borc DECIMAL(18,2) NOT NULL DEFAULT 0,
        alacak DECIMAL(18,2) NOT NULL DEFAULT 0,
        aciklama NVARCHAR(250) NULL,
        CONSTRAINT CK_satir_pozitif CHECK (borc >= 0 AND alacak >= 0 AND (borc > 0 OR alacak > 0)),
        CONSTRAINT CK_satir_tek_taraf CHECK ((borc > 0 AND alacak = 0) OR (alacak > 0 AND borc = 0))
    );
    PRINT 'muhasebe_satirlari tablosu olusturuldu.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_muhasebe_satirlari_fisId' AND object_id = OBJECT_ID('dbo.muhasebe_satirlari'))
    CREATE INDEX IX_muhasebe_satirlari_fisId ON dbo.muhasebe_satirlari(fisId);
GO

-- 9. onay_talepleri (Dört Göz İlkesi / Maker-Checker Havuzu)
IF OBJECT_ID('dbo.onay_talepleri', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.onay_talepleri (
        id INT IDENTITY(1,1) PRIMARY KEY,
        talepTuru VARCHAR(50) NOT NULL,
        referansId VARCHAR(50) NOT NULL,
        talepDetayi NVARCHAR(MAX) NULL,
        makerPersonelId BIGINT NOT NULL REFERENCES dbo.personeller(Id),
        checkerPersonelId BIGINT NULL REFERENCES dbo.personeller(Id),
        durum VARCHAR(20) NOT NULL DEFAULT 'BEKLEMEDE',
        olusturmaTarihi DATETIME NOT NULL DEFAULT GETDATE(),
        onayTarihi DATETIME NULL,
        redNedeni NVARCHAR(250) NULL,
        CONSTRAINT CK_maker_checker_farkli CHECK (checkerPersonelId IS NULL OR makerPersonelId <> checkerPersonelId)
    );
    PRINT 'onay_talepleri tablosu olusturuldu.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_onay_talepleri_durum' AND object_id = OBJECT_ID('dbo.onay_talepleri'))
    CREATE INDEX IX_onay_talepleri_durum ON dbo.onay_talepleri(durum);
GO

PRINT 'Enkasa & ZDES (zdes_bank) sema dogrulamasi tamamlandi.';
GO
