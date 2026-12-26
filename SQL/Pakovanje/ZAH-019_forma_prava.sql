-- ZAH-019: forma "Piktogrami etiketa" (modul Nabavka) u sistemu prava i prava za grupu administrator.
-- Pustiti prvo na Jela_Test. Skripta se sme pokretati vise puta.
SET NOCOUNT ON;

DECLARE @NazivGrupe nvarchar(100) = NULL;  -- ako ima vise "admin" grupa, upisati tacan naziv, npr. N'Administrator'
DECLARE @IdGrupe int, @IdForme int, @Broj int;

SELECT @Broj = COUNT(*), @IdGrupe = MIN(IdGrupe)
FROM dbo.Grupe
WHERE (@NazivGrupe IS NULL AND Naziv LIKE '%admin%') OR RTRIM(Naziv) = @NazivGrupe;

IF @Broj <> 1
BEGIN
    SELECT IdGrupe, Naziv FROM dbo.Grupe ORDER BY Naziv;
    RAISERROR(N'Grupa administrator nije jednoznacna (nadjeno: %d). Upisati naziv u @NazivGrupe i pokrenuti ponovo.', 16, 1, @Broj);
    RETURN;
END

IF NOT EXISTS (SELECT 1 FROM dbo.Forme WHERE RTRIM(Code) = 'frmPiktogrami')
    EXEC dbo.InsertForme @Naziv = N'MainNabavka-frmPiktogrami (Piktogrami etiketa)', @Code = N'frmPiktogrami';

SELECT @IdForme = IdForme FROM dbo.Forme WHERE RTRIM(Code) = 'frmPiktogrami';

IF NOT EXISTS (SELECT 1 FROM dbo.GrupaForma WHERE IdGrupe = @IdGrupe AND IdForme = @IdForme)
    EXEC dbo.InsertGrupaForma @IdGrupe = @IdGrupe, @IdForme = @IdForme, @Upis = 1, @Izmena = 1, @Brisanje = 1;

-- Provera
SELECT g.Naziv AS Grupa, f.Naziv AS Forma, f.Code, gf.Upis, gf.Izmena, gf.Brisanje
FROM dbo.GrupaForma gf
JOIN dbo.Grupe g ON g.IdGrupe = gf.IdGrupe
JOIN dbo.Forme f ON f.IdForme = gf.IdForme
WHERE gf.IdGrupe = @IdGrupe AND RTRIM(f.Code) IN ('frmPiktogrami', 'MainNabavka');
-- Ako se u rezultatu ne vidi MainNabavka, grupa ne moze da otvori modul (Administracija -> Dodeli pravo).
