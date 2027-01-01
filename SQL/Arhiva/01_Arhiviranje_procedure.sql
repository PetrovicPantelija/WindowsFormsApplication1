/*  ZAH-020 - Godisnje arhiviranje isporuka
    Pokrenuti u bazi na kojoj radi program (PRVO na Jela_test, uz backup).
    Program poziva 12 procedura + brisanje zaglavlja, sve u JEDNOJ transakciji:
      1-3.   PrebaciIzRKShiping, _ArhivaTekuce, _ArhivaPocetna   - zaglavlja u arhivu
      4-12.  ...ItemPak, ...ItemRec, ...ItemPro (po 3)           - stavke u arhivu pa brisanje
      13.    BrisiArhiviraneIsporuke                             - brisanje zaglavlja (na kraju)
    Bez sufiksa = zavrsene, _ArhivaTekuce = RkShipping, _ArhivaPocetna = RkShippingPocetna.
    Procedure ...Zavrseno i ...Pocetna (dnevni rad programa) se NE menjaju.
*/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

IF OBJECT_ID(N'dbo.ArhivaPregled', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.ArhivaPregled AS RETURN');
GO
ALTER PROCEDURE dbo.ArhivaPregled
    @Najveci int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT
        (SELECT COUNT(*) FROM dbo.RkShippingZavrseno WHERE [ShippingID] < @Najveci) AS Zavrsene,
        (SELECT COUNT(*) FROM dbo.RkShipping WHERE [ShippingID] < @Najveci) AS UObradi,
        (SELECT COUNT(*) FROM dbo.RkShippingPocetna WHERE [ShippingID] < @Najveci) AS Pocetne,
        (SELECT COUNT(*) FROM dbo.RkShippingItemPakZavrseno WHERE [ShipingIDz] < @Najveci)
      + (SELECT COUNT(*) FROM dbo.RkShippingItemPak WHERE [ShipingIDz] < @Najveci)
      + (SELECT COUNT(*) FROM dbo.RkShippingItemPakPocetna WHERE [ShipingIDz] < @Najveci) AS Paketi,
        (SELECT COUNT(*) FROM dbo.RkShippingItemRecZavrseno WHERE [ShipingIDz] < @Najveci)
      + (SELECT COUNT(*) FROM dbo.RkShippingItemRec WHERE [ShipingIDz] < @Najveci)
      + (SELECT COUNT(*) FROM dbo.RkShippingItemRecPocetna WHERE [ShipingIDz] < @Najveci) AS Reklamacije,
        (SELECT COUNT(*) FROM dbo.RkShippingItemProZavrseno WHERE [ShipingIDz] < @Najveci)
      + (SELECT COUNT(*) FROM dbo.RkShippingItemPro WHERE [ShipingIDz] < @Najveci)
      + (SELECT COUNT(*) FROM dbo.RkShippingItemProPocetna WHERE [ShipingIDz] < @Najveci) AS ProStavke;
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRKShiping', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRKShiping AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRKShiping
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    -- ako su ovi brojevi vec u arhivi, nista se ne dira
    IF EXISTS (SELECT 1 FROM dbo.RkShippingZavrseno t
               INNER JOIN dbo.RkShippingArhiv a ON a.ShippingID = t.ShippingID + @Pomak
               WHERE t.ShippingID < @Najveci)
    OR EXISTS (SELECT 1 FROM dbo.RkShipping t
               INNER JOIN dbo.RkShippingArhiv a ON a.ShippingID = t.ShippingID + @Pomak
               WHERE t.ShippingID < @Najveci)
    OR EXISTS (SELECT 1 FROM dbo.RkShippingPocetna t
               INNER JOIN dbo.RkShippingArhiv a ON a.ShippingID = t.ShippingID + @Pomak
               WHERE t.ShippingID < @Najveci)
    BEGIN
        RAISERROR(N'Neki od ovih brojeva vec postoje u arhivi za izabranu godinu.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.RkShippingArhiv
       ([ShippingID], [ShippingNo], [DatumUtovara], [DatumIstovara],
        [BrojUtovara], [BrojIstovara], [BrojPalete], [KupacIDz],
        [SalonIDz], [PackageCount], [Stanje], [Printed],
        [ExportLargo], [VremePreuzimanja], [PrikljucnoVozilo], [VoziloIdz],
        [Vozilo], [PrikljucnoVoziloReg], [Vozac])
    SELECT t.[ShippingID] + @Pomak,
        t.[ShippingNo], t.[DatumUtovara], t.[DatumIstovara], t.[BrojUtovara],
        t.[BrojIstovara], t.[BrojPalete], t.[KupacIDz], t.[SalonIDz],
        t.[PackageCount], t.[Stanje], t.[Printed], t.[ExportLargo],
        t.[VremePreuzimanja], t.[PrikljucnoVozilo], t.[VoziloIdz], t.[Vozilo],
        t.[PrikljucnoVoziloReg], t.[Vozac]
    FROM dbo.RkShippingZavrseno t
    WHERE t.ShippingID < @Najveci
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingArhiv a WHERE a.ShippingID = t.ShippingID + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRKShiping_ArhivaTekuce', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRKShiping_ArhivaTekuce AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRKShiping_ArhivaTekuce
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingArhiv
       ([ShippingID], [ShippingNo], [DatumUtovara], [DatumIstovara],
        [BrojUtovara], [BrojIstovara], [BrojPalete], [KupacIDz],
        [SalonIDz], [PackageCount], [Stanje], [Printed],
        [ExportLargo], [VremePreuzimanja], [PrikljucnoVozilo], [VoziloIdz],
        [Vozilo], [PrikljucnoVoziloReg], [Vozac])
    SELECT t.[ShippingID] + @Pomak,
        t.[ShippingNo], t.[DatumUtovara], t.[DatumIstovara], t.[BrojUtovara],
        t.[BrojIstovara], t.[BrojPalete], t.[KupacIDz], t.[SalonIDz],
        t.[PackageCount], t.[Stanje], t.[Printed], t.[ExportLargo],
        t.[VremePreuzimanja], t.[PrikljucnoVozilo], t.[VoziloIdz], t.[Vozilo],
        t.[PrikljucnoVoziloReg], t.[Vozac]
    FROM dbo.RkShipping t
    WHERE t.ShippingID < @Najveci
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingArhiv a WHERE a.ShippingID = t.ShippingID + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRKShiping_ArhivaPocetna', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRKShiping_ArhivaPocetna AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRKShiping_ArhivaPocetna
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingArhiv
       ([ShippingID], [ShippingNo], [DatumUtovara], [DatumIstovara],
        [BrojUtovara], [BrojIstovara], [BrojPalete], [KupacIDz],
        [SalonIDz], [PackageCount], [Stanje], [Printed],
        [ExportLargo], [VremePreuzimanja], [PrikljucnoVozilo], [VoziloIdz],
        [Vozilo], [PrikljucnoVoziloReg], [Vozac])
    SELECT t.[ShippingID] + @Pomak,
        t.[ShippingNo], t.[DatumUtovara], t.[DatumIstovara], t.[BrojUtovara],
        t.[BrojIstovara], t.[BrojPalete], t.[KupacIDz], t.[SalonIDz],
        t.[PackageCount], t.[Stanje], t.[Printed], t.[ExportLargo],
        t.[VremePreuzimanja], t.[PrikljucnoVozilo], t.[VoziloIdz], t.[Vozilo],
        t.[PrikljucnoVoziloReg], t.[Vozac]
    FROM dbo.RkShippingPocetna t
    WHERE t.ShippingID < @Najveci
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingArhiv a WHERE a.ShippingID = t.ShippingID + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRKShipingItemPak', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRKShipingItemPak AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRKShipingItemPak
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingItemPakArhiv
       ([ShippingItemPakID], [ShipingIDz], [ProizvodIDz], [ProizvodGTIN],
        [ProizvodGTINName], [PaketName], [Porudzbina], [Napomena],
        [Kolicina], [LargoProID], [LargoPakID], [Pakerista],
        [Kontrolisao], [PaketType], [PrintAgain], [StornoIsporuke],
        [StornoIsporukeLargo], [IsporucenoKupcu], [Pakuje], [Kontrolise],
        [VremePakovanja], [VremeKontrole], [Paleta], [Tezina],
        [LargoNaziv], [LargoDimenzija], [KolicinaOrg], [rb],
        [razlog])
    SELECT
        t.[ShippingItemPakID], t.[ShipingIDz] + @Pomak, t.[ProizvodIDz], t.[ProizvodGTIN],
        t.[ProizvodGTINName], t.[PaketName], t.[Porudzbina], t.[Napomena],
        t.[Kolicina], t.[LargoProID], t.[LargoPakID], t.[Pakerista],
        t.[Kontrolisao], t.[PaketType], t.[PrintAgain], t.[StornoIsporuke],
        t.[StornoIsporukeLargo], t.[IsporucenoKupcu], t.[Pakuje], t.[Kontrolise],
        t.[VremePakovanja], t.[VremeKontrole], t.[Paleta], t.[Tezina],
        t.[LargoNaziv], t.[LargoDimenzija], t.[KolicinaOrg], t.[rb],
        t.[razlog]
    FROM dbo.RkShippingItemPakZavrseno t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak)
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingItemPakArhiv a
                      WHERE a.ShipingIDz = t.ShipingIDz + @Pomak AND a.ShippingItemPakID = t.ShippingItemPakID);

    -- brisu se samo stavke cije je zaglavlje u arhivi
    DELETE t FROM dbo.RkShippingItemPakZavrseno t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRKShipingItemPak_ArhivaTekuce', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRKShipingItemPak_ArhivaTekuce AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRKShipingItemPak_ArhivaTekuce
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingItemPakArhiv
       ([ShippingItemPakID], [ShipingIDz], [ProizvodIDz], [ProizvodGTIN],
        [ProizvodGTINName], [PaketName], [Porudzbina], [Napomena],
        [Kolicina], [LargoProID], [LargoPakID], [Pakerista],
        [Kontrolisao], [PaketType], [PrintAgain], [StornoIsporuke],
        [StornoIsporukeLargo], [IsporucenoKupcu], [Pakuje], [Kontrolise],
        [VremePakovanja], [VremeKontrole], [Paleta], [Tezina],
        [LargoNaziv], [LargoDimenzija], [KolicinaOrg], [rb],
        [razlog])
    SELECT
        t.[ShippingItemPakID], t.[ShipingIDz] + @Pomak, t.[ProizvodIDz], t.[ProizvodGTIN],
        t.[ProizvodGTINName], t.[PaketName], t.[Porudzbina], t.[Napomena],
        t.[Kolicina], t.[LargoProID], t.[LargoPakID], t.[Pakerista],
        t.[Kontrolisao], t.[PaketType], t.[PrintAgain], t.[StornoIsporuke],
        t.[StornoIsporukeLargo], t.[IsporucenoKupcu], t.[Pakuje], t.[Kontrolise],
        t.[VremePakovanja], t.[VremeKontrole], t.[Paleta], t.[Tezina],
        t.[LargoNaziv], t.[LargoDimenzija], t.[KolicinaOrg], t.[rb],
        t.[razlog]
    FROM dbo.RkShippingItemPak t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak)
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingItemPakArhiv a
                      WHERE a.ShipingIDz = t.ShipingIDz + @Pomak AND a.ShippingItemPakID = t.ShippingItemPakID);

    -- brisu se samo stavke cije je zaglavlje u arhivi
    DELETE t FROM dbo.RkShippingItemPak t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRKShipingItemPak_ArhivaPocetna', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRKShipingItemPak_ArhivaPocetna AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRKShipingItemPak_ArhivaPocetna
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingItemPakArhiv
       ([ShippingItemPakID], [ShipingIDz], [ProizvodIDz], [ProizvodGTIN],
        [ProizvodGTINName], [PaketName], [Porudzbina], [Napomena],
        [Kolicina], [LargoProID], [LargoPakID], [Pakerista],
        [Kontrolisao], [PaketType], [PrintAgain], [StornoIsporuke],
        [StornoIsporukeLargo], [IsporucenoKupcu], [Pakuje], [Kontrolise],
        [VremePakovanja], [VremeKontrole], [Paleta], [Tezina],
        [LargoNaziv], [LargoDimenzija], [KolicinaOrg], [rb],
        [razlog])
    SELECT
        t.[ShippingItemPakID], t.[ShipingIDz] + @Pomak, t.[ProizvodIDz], t.[ProizvodGTIN],
        t.[ProizvodGTINName], t.[PaketName], t.[Porudzbina], t.[Napomena],
        t.[Kolicina], t.[LargoProID], t.[LargoPakID], t.[Pakerista],
        t.[Kontrolisao], t.[PaketType], t.[PrintAgain], t.[StornoIsporuke],
        t.[StornoIsporukeLargo], t.[IsporucenoKupcu], t.[Pakuje], t.[Kontrolise],
        t.[VremePakovanja], t.[VremeKontrole], t.[Paleta], t.[Tezina],
        t.[LargoNaziv], t.[LargoDimenzija], t.[KolicinaOrg], t.[rb],
        t.[razlog]
    FROM dbo.RkShippingItemPakPocetna t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak)
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingItemPakArhiv a
                      WHERE a.ShipingIDz = t.ShipingIDz + @Pomak AND a.ShippingItemPakID = t.ShippingItemPakID);

    -- brisu se samo stavke cije je zaglavlje u arhivi
    DELETE t FROM dbo.RkShippingItemPakPocetna t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRKShipingItemRec', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRKShipingItemRec AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRKShipingItemRec
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingItemRecArhiv
       ([ShippingItemRecID], [ShipingIDz], [SifraElementa], [SifraReklamacije],
        [NazivReklamacije], [Kolicina], [Zapisnik], [Opis],
        [IsporucenoKupcu], [Tezina], [Paleta], [Razlog],
        [KolicinaOrg], [Paletirano], [KontrolisaoVideo], [KontrolisaoCekirao],
        [Rb], [VremePakovanja], [VremeKontrole], [Paletar],
        [Kontrolor], [LargoDimenzija])
    SELECT
        t.[ShippingItemRecID], t.[ShipingIDz] + @Pomak, t.[SifraElementa], t.[SifraReklamacije],
        t.[NazivReklamacije], t.[Kolicina], t.[Zapisnik], t.[Opis],
        t.[IsporucenoKupcu], t.[Tezina], t.[Paleta], t.[Razlog],
        t.[KolicinaOrg], t.[Paletirano], t.[KontrolisaoVideo], t.[KontrolisaoCekirao],
        t.[Rb], t.[VremePakovanja], t.[VremeKontrole], t.[Paletar],
        t.[Kontrolor], t.[LargoDimenzija]
    FROM dbo.RkShippingItemRecZavrseno t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak)
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingItemRecArhiv a
                      WHERE a.ShipingIDz = t.ShipingIDz + @Pomak AND a.ShippingItemRecID = t.ShippingItemRecID);

    -- brisu se samo stavke cije je zaglavlje u arhivi
    DELETE t FROM dbo.RkShippingItemRecZavrseno t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRKShipingItemRec_ArhivaTekuce', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRKShipingItemRec_ArhivaTekuce AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRKShipingItemRec_ArhivaTekuce
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingItemRecArhiv
       ([ShippingItemRecID], [ShipingIDz], [SifraElementa], [SifraReklamacije],
        [NazivReklamacije], [Kolicina], [Zapisnik], [Opis],
        [IsporucenoKupcu], [Tezina], [Paleta], [Razlog],
        [KolicinaOrg], [Paletirano], [KontrolisaoVideo], [KontrolisaoCekirao],
        [Rb], [VremePakovanja], [VremeKontrole], [Paletar],
        [Kontrolor], [LargoDimenzija])
    SELECT
        t.[ShippingItemRecID], t.[ShipingIDz] + @Pomak, t.[SifraElementa], t.[SifraReklamacije],
        t.[NazivReklamacije], t.[Kolicina], t.[Zapisnik], t.[Opis],
        t.[IsporucenoKupcu], t.[Tezina], t.[Paleta], t.[Razlog],
        t.[KolicinaOrg], t.[Paletirano], t.[KontrolisaoVideo], t.[KontrolisaoCekirao],
        t.[Rb], t.[VremePakovanja], t.[VremeKontrole], t.[Paletar],
        t.[Kontrolor], t.[LargoDimenzija]
    FROM dbo.RkShippingItemRec t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak)
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingItemRecArhiv a
                      WHERE a.ShipingIDz = t.ShipingIDz + @Pomak AND a.ShippingItemRecID = t.ShippingItemRecID);

    -- brisu se samo stavke cije je zaglavlje u arhivi
    DELETE t FROM dbo.RkShippingItemRec t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRKShipingItemRec_ArhivaPocetna', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRKShipingItemRec_ArhivaPocetna AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRKShipingItemRec_ArhivaPocetna
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingItemRecArhiv
       ([ShippingItemRecID], [ShipingIDz], [SifraElementa], [SifraReklamacije],
        [NazivReklamacije], [Kolicina], [Zapisnik], [Opis],
        [IsporucenoKupcu], [Tezina], [Paleta], [Razlog],
        [KolicinaOrg], [Paletirano], [KontrolisaoVideo], [KontrolisaoCekirao],
        [Rb], [VremePakovanja], [VremeKontrole], [Paletar],
        [Kontrolor], [LargoDimenzija])
    SELECT
        t.[ShippingItemRecID], t.[ShipingIDz] + @Pomak, t.[SifraElementa], t.[SifraReklamacije],
        t.[NazivReklamacije], t.[Kolicina], t.[Zapisnik], t.[Opis],
        t.[IsporucenoKupcu], t.[Tezina], t.[Paleta], t.[Razlog],
        t.[KolicinaOrg], t.[Paletirano], t.[KontrolisaoVideo], t.[KontrolisaoCekirao],
        t.[Rb], t.[VremePakovanja], t.[VremeKontrole], t.[Paletar],
        t.[Kontrolor], t.[LargoDimenzija]
    FROM dbo.RkShippingItemRecPocetna t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak)
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingItemRecArhiv a
                      WHERE a.ShipingIDz = t.ShipingIDz + @Pomak AND a.ShippingItemRecID = t.ShippingItemRecID);

    -- brisu se samo stavke cije je zaglavlje u arhivi
    DELETE t FROM dbo.RkShippingItemRecPocetna t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRkShippingItemPro', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRkShippingItemPro AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRkShippingItemPro
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingItemProArhiv
       ([ShippingItemProID], [ShipingIDz], [ProizvodIDz], [BojaKorpusIDz],
        [BojaFrontIDz], [BarCode], [Kolicina])
    SELECT
        t.[ShippingItemProID], t.[ShipingIDz] + @Pomak, t.[ProizvodIDz], t.[BojaKorpusIDz],
        t.[BojaFrontIDz], t.[BarCode], t.[Kolicina]
    FROM dbo.RkShippingItemProZavrseno t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak)
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingItemProArhiv a
                      WHERE a.ShipingIDz = t.ShipingIDz + @Pomak AND a.ShippingItemProID = t.ShippingItemProID);

    -- brisu se samo stavke cije je zaglavlje u arhivi
    DELETE t FROM dbo.RkShippingItemProZavrseno t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRkShippingItemPro_ArhivaTekuce', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRkShippingItemPro_ArhivaTekuce AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRkShippingItemPro_ArhivaTekuce
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingItemProArhiv
       ([ShippingItemProID], [ShipingIDz], [ProizvodIDz], [BojaKorpusIDz],
        [BojaFrontIDz], [BarCode], [Kolicina])
    SELECT
        t.[ShippingItemProID], t.[ShipingIDz] + @Pomak, t.[ProizvodIDz], t.[BojaKorpusIDz],
        t.[BojaFrontIDz], t.[BarCode], t.[Kolicina]
    FROM dbo.RkShippingItemPro t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak)
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingItemProArhiv a
                      WHERE a.ShipingIDz = t.ShipingIDz + @Pomak AND a.ShippingItemProID = t.ShippingItemProID);

    -- brisu se samo stavke cije je zaglavlje u arhivi
    DELETE t FROM dbo.RkShippingItemPro t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.PrebaciIzRkShippingItemPro_ArhivaPocetna', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.PrebaciIzRkShippingItemPro_ArhivaPocetna AS RETURN');
GO
ALTER PROCEDURE dbo.PrebaciIzRkShippingItemPro_ArhivaPocetna
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Godina IS NULL OR @Godina < 20 OR @Godina > 99
    BEGIN
        RAISERROR(N'Godina mora biti dvocifren broj (npr. 26).', 16, 1);
        RETURN;
    END
    IF @Najveci IS NULL OR @Najveci < 1 OR @Najveci > 100000
    BEGIN
        RAISERROR(N'Najveci broj mora biti izmedju 1 i 100000.', 16, 1);
        RETURN;
    END

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    INSERT INTO dbo.RkShippingItemProArhiv
       ([ShippingItemProID], [ShipingIDz], [ProizvodIDz], [BojaKorpusIDz],
        [BojaFrontIDz], [BarCode], [Kolicina])
    SELECT
        t.[ShippingItemProID], t.[ShipingIDz] + @Pomak, t.[ProizvodIDz], t.[BojaKorpusIDz],
        t.[BojaFrontIDz], t.[BarCode], t.[Kolicina]
    FROM dbo.RkShippingItemProPocetna t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak)
      AND NOT EXISTS (SELECT 1 FROM dbo.RkShippingItemProArhiv a
                      WHERE a.ShipingIDz = t.ShipingIDz + @Pomak AND a.ShippingItemProID = t.ShippingItemProID);

    -- brisu se samo stavke cije je zaglavlje u arhivi
    DELETE t FROM dbo.RkShippingItemProPocetna t
    WHERE t.ShipingIDz < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv h WHERE h.ShippingID = t.ShipingIDz + @Pomak);
END
GO

IF OBJECT_ID(N'dbo.BrisiArhiviraneIsporuke', N'P') IS NULL
    EXEC(N'CREATE PROCEDURE dbo.BrisiArhiviraneIsporuke AS RETURN');
GO
ALTER PROCEDURE dbo.BrisiArhiviraneIsporuke
    @Najveci int,   -- arhiviraju se ID brojevi MANJI od ovog
    @Godina  int    -- godina koja se zatvara, npr. 26
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Pomak int;
    SET @Pomak = @Godina * 100000;   -- 26 -> 2600000

    -- zaglavlja se ne brisu dok postoje njihove stavke
    IF EXISTS (SELECT 1 FROM dbo.RkShippingItemPakZavrseno t INNER JOIN dbo.RkShippingArhiv h
               ON h.ShippingID = t.ShipingIDz + @Pomak WHERE t.ShipingIDz < @Najveci)
    OR EXISTS (SELECT 1 FROM dbo.RkShippingItemPak t INNER JOIN dbo.RkShippingArhiv h
               ON h.ShippingID = t.ShipingIDz + @Pomak WHERE t.ShipingIDz < @Najveci)
    OR EXISTS (SELECT 1 FROM dbo.RkShippingItemPakPocetna t INNER JOIN dbo.RkShippingArhiv h
               ON h.ShippingID = t.ShipingIDz + @Pomak WHERE t.ShipingIDz < @Najveci)
    OR EXISTS (SELECT 1 FROM dbo.RkShippingItemRecZavrseno t INNER JOIN dbo.RkShippingArhiv h
               ON h.ShippingID = t.ShipingIDz + @Pomak WHERE t.ShipingIDz < @Najveci)
    OR EXISTS (SELECT 1 FROM dbo.RkShippingItemRec t INNER JOIN dbo.RkShippingArhiv h
               ON h.ShippingID = t.ShipingIDz + @Pomak WHERE t.ShipingIDz < @Najveci)
    OR EXISTS (SELECT 1 FROM dbo.RkShippingItemRecPocetna t INNER JOIN dbo.RkShippingArhiv h
               ON h.ShippingID = t.ShipingIDz + @Pomak WHERE t.ShipingIDz < @Najveci)
    OR EXISTS (SELECT 1 FROM dbo.RkShippingItemProZavrseno t INNER JOIN dbo.RkShippingArhiv h
               ON h.ShippingID = t.ShipingIDz + @Pomak WHERE t.ShipingIDz < @Najveci)
    OR EXISTS (SELECT 1 FROM dbo.RkShippingItemPro t INNER JOIN dbo.RkShippingArhiv h
               ON h.ShippingID = t.ShipingIDz + @Pomak WHERE t.ShipingIDz < @Najveci)
    OR EXISTS (SELECT 1 FROM dbo.RkShippingItemProPocetna t INNER JOIN dbo.RkShippingArhiv h
               ON h.ShippingID = t.ShipingIDz + @Pomak WHERE t.ShipingIDz < @Najveci)
    BEGIN
        RAISERROR(N'Stavke nisu obrisane, zaglavlja se ne brisu.', 16, 1);
        RETURN;
    END

    DELETE t FROM dbo.RkShippingZavrseno t
    WHERE t.ShippingID < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv a WHERE a.ShippingID = t.ShippingID + @Pomak);
    DELETE t FROM dbo.RkShipping t
    WHERE t.ShippingID < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv a WHERE a.ShippingID = t.ShippingID + @Pomak);
    DELETE t FROM dbo.RkShippingPocetna t
    WHERE t.ShippingID < @Najveci
      AND EXISTS (SELECT 1 FROM dbo.RkShippingArhiv a WHERE a.ShippingID = t.ShippingID + @Pomak);
END
GO

