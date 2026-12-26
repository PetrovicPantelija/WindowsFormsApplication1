-- ZAH-019: piktogrami za reciklazu na etiketama (korisnicki unos po sifri MP)
-- Pustiti prvo na Jela_test. Skripta se moze pustati vise puta: postojece redove NE menja.
-- Kolone: 1 = slicica se stampa, 0 = ne stampa.
--   Karton = 20 PAP, Papir = 22 PAP, KesaOkovaVelika = 4 LDPE, KesaOkovaMala = 5 PP, StiroporFilc = 06 PS

IF OBJECT_ID('dbo.JelaMpPiktogrami', 'U') IS NULL
CREATE TABLE dbo.JelaMpPiktogrami
(
    MpSifra          int NOT NULL CONSTRAINT PK_JelaMpPiktogrami PRIMARY KEY,
    Karton           bit NOT NULL DEFAULT (0),
    Papir            bit NOT NULL DEFAULT (0),
    KesaOkovaVelika  bit NOT NULL DEFAULT (0),
    KesaOkovaMala    bit NOT NULL DEFAULT (0),
    StiroporFilc     bit NOT NULL DEFAULT (0),
    Korisnik         nvarchar(50) NULL,
    DatumIzmene      datetime NOT NULL DEFAULT (GETDATE())
);
GO

-- Pocetni uvoz iz Pakovanje.xls (60 sifara iz kolone D)
IF OBJECT_ID('tempdb..#u') IS NOT NULL DROP TABLE #u;
CREATE TABLE #u (MpSifra int PRIMARY KEY, Karton bit, Papir bit, Velika bit, Mala bit, Stiropor bit);

INSERT INTO #u (MpSifra, Karton, Papir, Velika, Mala, Stiropor) VALUES
    (20380, 1,1,0,0,0)  /* AZUR/DANA-CLK-OO/MI-2/2 */,
    (20498, 1,1,1,0,0)  /* AZUR-CLK-TN/MI-15-1/2 */,
    (20485, 1,1,1,1,0)  /* AZUR-CPL21-TN/MI-1/2 */,
    (20486, 1,1,0,0,0)  /* AZUR-CPL21-TN/MI-15-2/2 */,
    (20562, 1,1,0,1,0)  /* AZUR-F-BE/MI-1/1 */,
    (20509, 1,1,1,1,0)  /* AZUR-K1-TN/MI-15-1/2 */,
    (30923, 1,1,0,0,0)  /* AZUR-K1-TN/T.BEŽ-15-2/2 */,
    (20501, 1,1,1,0,0)  /* AZUR-OG-TN/MI-1/1 */,
    (20464, 1,1,1,1,0)  /* AZUR-V2-TN/MI-1/2 */,
    (20465, 1,1,0,0,0)  /* AZUR-V2-TN/MI-15-2/2 */,
    (25585, 1,1,1,0,1)  /* EG-CLK-II/MI-76-1/1 */,
    (34787, 1,1,1,0,1)  /* EG-CLK-II/MI-98-1/1 */,
    (25483, 1,0,1,1,1)  /* EG-CPL21-BO/MI-1/3 */,
    (25484, 1,0,0,0,1)  /* EG-CPL21-76-2/3 */,
    (25485, 1,1,0,0,1)  /* EG-CPL21-76-3/3 */,
    (34785, 1,0,0,0,1)  /* EG-CPL21-98-2/3 */,
    (34786, 1,1,0,0,1)  /* EG-CPL21-98-3/3 */,
    (27128, 1,0,1,0,1)  /* EG-F-BO/MI-1/1 */,
    (25504, 1,0,1,1,1)  /* EG-K1-BO/MI-1/4 */,
    (25505, 1,0,0,0,1)  /* EG-K1-76-2/4 */,
    (25506, 1,1,0,0,1)  /* EG-K1-76-3/4 */,
    (30922, 1,0,0,0,1)  /* EG-K1-BO/BEŽ-76-4/4 */,
    (34788, 1,0,0,0,1)  /* EG-K1-98-2/4 */,
    (34789, 1,1,0,0,1)  /* EG-K1-98-3/4 */,
    (41470, 1,0,0,0,1)  /* EG-K1-BO/BEŽ-98-4/4 */,
    (25554, 1,0,1,1,1)  /* EG-K21S-BO/RA-1/3 */,
    (25555, 1,0,0,0,1)  /* EG-K21S-76-2/3 */,
    (25556, 1,1,0,0,1)  /* EG-K21S-76-3/3 */,
    (42041, 1,0,0,0,1)  /* EG-K21S-98-2/3 */,
    (42046, 1,1,0,0,1)  /* EG-K21S-98-3/3 */,
    (25313, 1,0,1,1,1)  /* EG-K32-BO/RA-1/3 */,
    (25314, 1,0,0,0,1)  /* EG-K32-76-2/3 */,
    (25315, 1,1,0,0,1)  /* EG-K32-76-3/3 */,
    (42065, 1,0,0,0,1)  /* EG-K32-98-2/3 */,
    (42068, 1,1,0,0,1)  /* EG-K32-98-3/3 */,
    (25537, 1,1,1,0,1)  /* EG-KLS-76/RA-76-1/1 */,
    (42079, 1,1,1,0,1)  /* EG-KLS-98/RA-98-1/1 */,
    (25423, 1,1,1,0,1)  /* EG-OG125-BO/RA-1/2 */,
    (25424, 1,0,0,0,1)  /* EG-OG125-76-2/2 */,
    (42098, 1,0,0,0,1)  /* EG-OG125-98-2/2 */,
    (25522, 1,1,1,0,1)  /* EG-OG76-BO/MI-1/2 */,
    (25523, 1,0,0,0,1)  /* EG-OG76-76-2/2 */,
    (34790, 1,0,0,0,1)  /* EG-OG76-98-2/2 */,
    (25374, 1,0,1,1,1)  /* EG-TV-BO/RA-1/3 */,
    (25375, 1,0,0,0,1)  /* EG-TV-76-2/3 */,
    (25376, 1,1,0,0,1)  /* EG-TV-76-3/3 */,
    (42102, 1,0,0,0,1)  /* EG-TV-98-2/3 */,
    (42115, 1,1,0,0,1)  /* EG-TV-98-3/3 */,
    (25401, 1,0,1,1,1)  /* EG-V11S-BO/RA-1/3 */,
    (25402, 1,0,0,0,1)  /* EG-V11S-76-2/3 */,
    (25403, 1,1,0,0,1)  /* EG-V11S-76-3/3 */,
    (42118, 1,0,0,0,1)  /* EG-V11S-98-2/3 */,
    (42119, 1,1,0,0,1)  /* EG-V11S-98-3/3 */,
    (25455, 1,0,1,1,1)  /* EG-V2-BO/MI-1/3 */,
    (25456, 1,1,0,0,1)  /* EG-V2-76-3/3 */,
    (25460, 1,0,0,0,1)  /* EG-V2-76-2/3 */,
    (34783, 1,0,0,0,1)  /* EG-V2-98-2/3 */,
    (34784, 1,1,0,0,1)  /* EG-V2-98-3/3 */,
    (25443, 1,1,1,0,1)  /* EG-VP-II/RA-76-1/1 */,
    (42245, 1,1,1,0,1)  /* EG-VP-II/RA-98-1/1 */;

INSERT INTO dbo.JelaMpPiktogrami (MpSifra, Karton, Papir, KesaOkovaVelika, KesaOkovaMala, StiroporFilc, Korisnik)
SELECT u.MpSifra, u.Karton, u.Papir, u.Velika, u.Mala, u.Stiropor, N'uvoz Excel'
FROM #u u
WHERE EXISTS (SELECT 1 FROM dbo.MaticniPodatki m WHERE m.MpSifra = u.MpSifra)
  AND NOT EXISTS (SELECT 1 FROM dbo.JelaMpPiktogrami p WHERE p.MpSifra = u.MpSifra);

-- Provera 1: sifre iz Excela kojih nema u maticnim podacima (treba da bude prazno)
SELECT u.MpSifra AS NemaUMaticnim
FROM #u u
WHERE NOT EXISTS (SELECT 1 FROM dbo.MaticniPodatki m WHERE m.MpSifra = u.MpSifra);

-- Provera 2: sta je u tabeli
SELECT p.MpSifra, m.MpStaraSif, m.MpNaziv, p.Karton, p.Papir, p.KesaOkovaVelika, p.KesaOkovaMala, p.StiroporFilc
FROM dbo.JelaMpPiktogrami p
JOIN dbo.MaticniPodatki m ON m.MpSifra = p.MpSifra
ORDER BY m.MpStaraSif;

DROP TABLE #u;
GO
