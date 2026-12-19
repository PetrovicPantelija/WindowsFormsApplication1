-- ZAH-014: zastita od duplih upisa u KompletiraniPlanovi
-- Provereno 2026-12-19: nema duplikata (IDPlana, RN). Pustiti na bazi aplikacije, redom.

-- 1) Jedinstvenost para (plan, RN)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_KompletiraniPlanovi_Plan_RN' AND object_id = OBJECT_ID('KompletiraniPlanovi'))
    ALTER TABLE KompletiraniPlanovi
    ADD CONSTRAINT UQ_KompletiraniPlanovi_Plan_RN UNIQUE (IDPlana, RN);
GO

-- 2) Procedura: ako par vec postoji, tiho preskoci (nema greske 2627 za korisnika)
ALTER PROCEDURE [dbo].[InsertKompletiraniPlanovi]
@IDPlana int,
@RN int,
@IDStavke int,
@Konacan int
AS BEGIN
SET NOCOUNT ON
IF NOT EXISTS (SELECT 1 FROM KompletiraniPlanovi WHERE IDPlana = @IDPlana AND RN = @RN)
    INSERT INTO KompletiraniPlanovi(IDPlana, RN, IDStavke, Konacan)
    VALUES(@IDPlana, @RN, @IDStavke, @Konacan)
END
GO
