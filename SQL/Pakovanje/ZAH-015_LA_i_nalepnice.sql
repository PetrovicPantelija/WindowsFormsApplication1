-- ZAH-015: kompletirani RN -> status LA + evidencija promena
-- Pustiti prvo na Jela_Test. Redosled: A (samo citanje), pa B.

------------------------------------------------------------------
-- A) PROVERA PRE (samo SELECT) - posalji mi rezultate
------------------------------------------------------------------
-- A1: koji statusi postoje na PDN nalozima
SELECT DNpSifStat, COUNT(*) AS broj
FROM DelNalogProizvodni
WHERE DNpSifVrDok = 'PDN'
GROUP BY DNpSifStat
ORDER BY broj DESC;

-- A2: statusi RN-ova koji su sada u kompletima (po planu)
SELECT k.IDPlana, d.DNpSifStat, COUNT(*) AS stavki, COUNT(DISTINCT k.RN) AS rn_ova
FROM KompletiraniPlanovi k
JOIN DelNalogProizvodni d ON d.DNpStevilka = k.RN AND d.DNpSifVrDok = 'PDN'
GROUP BY k.IDPlana, d.DNpSifStat
ORDER BY k.IDPlana DESC, d.DNpSifStat;

-- A3: koliko redova ima jedan RN u DelNalogProizvodni (zaglavlje + pozicije?)
SELECT TOP 20 DNpStevilka, COUNT(*) AS redova, MIN(DNpSifStat) AS min_status, MAX(DNpSifStat) AS max_status
FROM DelNalogProizvodni
WHERE DNpSifVrDok = 'PDN'
GROUP BY DNpStevilka
ORDER BY redova DESC;

-- A4: tipovi kolona koje koristim
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'DelNalogProizvodni'
  AND COLUMN_NAME IN ('DNpStevilka', 'DNpStZapisa', 'DNpSifStat', 'DNpSifVrDok');
GO

------------------------------------------------------------------
-- B) OBJEKTI
------------------------------------------------------------------
-- B1: evidencija promena (da se status moze vratiti)
IF OBJECT_ID('dbo.KompletiranoLA_Log', 'U') IS NULL
CREATE TABLE dbo.KompletiranoLA_Log
(
    ID          int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    IDPlana     int NOT NULL,
    RN          int NOT NULL,
    DNpStZapisa bigint NOT NULL,
    StariStatus varchar(10) NULL,
    Korisnik    nvarchar(50) NULL,
    Datum       datetime NOT NULL DEFAULT (GETDATE())
);
GO

-- B2: procedura. Menja samo redove u statusu PL ili OD (kao izbor RN-ova u planu); ZA, ST i LA se ne diraju.
IF OBJECT_ID('dbo.UpisiRNuLA', 'P') IS NOT NULL DROP PROCEDURE dbo.UpisiRNuLA;
GO
CREATE PROCEDURE dbo.UpisiRNuLA
    @IDPlana int,
    @Korisnik nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @n int;

    BEGIN TRY
        BEGIN TRAN;

        UPDATE d
        SET d.DNpSifStat = 'LA'
        OUTPUT @IDPlana, deleted.DNpStevilka, deleted.DNpStZapisa, deleted.DNpSifStat, @Korisnik
            INTO dbo.KompletiranoLA_Log (IDPlana, RN, DNpStZapisa, StariStatus, Korisnik)
        FROM dbo.DelNalogProizvodni d
        WHERE d.DNpSifVrDok = 'PDN'
          AND d.DNpSifStat IN ('PL', 'OD')
          AND d.DNpStevilka IN (SELECT RN FROM dbo.KompletiraniPlanovi WHERE IDPlana = @IDPlana);

        SET @n = @@ROWCOUNT;
        COMMIT TRAN;
        SELECT @n AS Promenjeno;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        DECLARE @poruka nvarchar(2000) = ERROR_MESSAGE();
        RAISERROR(@poruka, 16, 1);
    END CATCH
END
GO

------------------------------------------------------------------
-- C) POVRATAK (samo ako treba): vraca stari status za plan, samo redove koje je ova procedura promenila
------------------------------------------------------------------
-- DECLARE @plan int = 0;  -- upisati ID plana
-- UPDATE d SET d.DNpSifStat = l.StariStatus
-- FROM DelNalogProizvodni d
-- JOIN KompletiranoLA_Log l ON l.DNpStZapisa = d.DNpStZapisa
-- WHERE l.IDPlana = @plan AND d.DNpSifStat = 'LA';
