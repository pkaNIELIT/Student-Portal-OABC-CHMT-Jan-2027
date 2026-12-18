IF OBJECT_ID('dbo.usp_ExamVenueViaExcelUpload_InsertFromXml', 'P') IS NOT NULL
	DROP PROCEDURE dbo.usp_ExamVenueViaExcelUpload_InsertFromXml;
GO

CREATE PROCEDURE dbo.usp_ExamVenueViaExcelUpload_InsertFromXml
	@RowsXml XML,
	@CreatedBy INT = NULL,
	@InsertedCount INT OUTPUT
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;
	SET @InsertedCount = 0;

	IF @RowsXml IS NULL OR @RowsXml.exist('/Rows/Row[1]') = 0
	BEGIN
		RAISERROR('Upload payload is empty.', 16, 1);
		RETURN;
	END

	-- Stage 1: raw text values
	DECLARE @Raw TABLE
	(
		RowNo INT IDENTITY(1,1),
		ES_Name NVARCHAR(MAX) NULL,
		ES_Phone NVARCHAR(MAX) NULL,
		ES_Mail NVARCHAR(MAX) NULL,
		Venue_Name NVARCHAR(MAX) NULL,
		District_Name NVARCHAR(MAX) NULL,
		Exam_Month NVARCHAR(50) NULL,
		Exam_Year NVARCHAR(50) NULL,
		Final_Capacity NVARCHAR(50) NULL,
		Tent_Capacity NVARCHAR(50) NULL,
		State_Id NVARCHAR(50) NULL,
		Is_Finalized NVARCHAR(50) NULL,
		City NVARCHAR(MAX) NULL,
		District_Id NVARCHAR(50) NULL,
		Exam_Centre_Type_Id NVARCHAR(50) NULL,
		Exam_Centre_ID NVARCHAR(50) NULL,
		Venue_Add1 NVARCHAR(MAX) NULL,
		Venue_Add2 NVARCHAR(MAX) NULL,
		Venue_Add3 NVARCHAR(MAX) NULL,
		RC_Allowed_Level NVARCHAR(MAX) NULL
	);

	INSERT INTO @Raw
	(
		ES_Name, ES_Phone, ES_Mail, Venue_Name, District_Name, Exam_Month, Exam_Year,
		Final_Capacity, Tent_Capacity, State_Id, Is_Finalized, City, District_Id,
		Exam_Centre_Type_Id, Exam_Centre_ID, Venue_Add1, Venue_Add2, Venue_Add3, RC_Allowed_Level
	)
	SELECT
		NULLIF(LTRIM(RTRIM(X.R.value('(ES_Name/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(ES_Phone/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(ES_Mail/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Venue_Name/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(District_Name/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Exam_Month/text())[1]', 'NVARCHAR(50)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Exam_Year/text())[1]', 'NVARCHAR(50)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Final_Capacity/text())[1]', 'NVARCHAR(50)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Tent_Capacity/text())[1]', 'NVARCHAR(50)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(State_Id/text())[1]', 'NVARCHAR(50)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Is_Finalized/text())[1]', 'NVARCHAR(50)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(City/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(District_Id/text())[1]', 'NVARCHAR(50)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Exam_Centre_Type_Id/text())[1]', 'NVARCHAR(50)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Exam_Centre_ID/text())[1]', 'NVARCHAR(50)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Venue_Add1/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Venue_Add2/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Venue_Add3/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(RC_Allowed_Level/text())[1]', 'NVARCHAR(MAX)'))), '')
	FROM @RowsXml.nodes('/Rows/Row') X(R);

	IF NOT EXISTS (SELECT 1 FROM @Raw)
	BEGIN
		RAISERROR('No data rows were provided in payload.', 16, 1);
		RETURN;
	END

	-- Stage 2: safe integer conversion (digits only, max 9 chars so it always fits INT)
	DECLARE @Parsed TABLE
	(
		RowNo INT,
		ES_Name NVARCHAR(MAX) NULL,
		ES_Phone NVARCHAR(MAX) NULL,
		ES_Mail NVARCHAR(MAX) NULL,
		Venue_Name NVARCHAR(MAX) NULL,
		District_Name NVARCHAR(MAX) NULL,
		Exam_Month INT NULL,
		Exam_Year INT NULL,
		Final_Capacity INT NULL,
		Tent_Capacity INT NULL,
		State_Id INT NULL,
		Is_Finalized INT NULL,
		City NVARCHAR(MAX) NULL,
		District_Id INT NULL,
		Exam_Centre_Type_Id INT NULL,
		Exam_Centre_ID INT NULL,
		Venue_Add1 NVARCHAR(MAX) NULL,
		Venue_Add2 NVARCHAR(MAX) NULL,
		Venue_Add3 NVARCHAR(MAX) NULL,
		RC_Allowed_Level NVARCHAR(MAX) NULL
	);

	INSERT INTO @Parsed
	SELECT
		RowNo, ES_Name, ES_Phone, ES_Mail, Venue_Name, District_Name,
		CASE WHEN Exam_Month NOT LIKE '%[^0-9]%' AND LEN(Exam_Month) <= 9 THEN CONVERT(INT, Exam_Month) END,
		CASE WHEN Exam_Year NOT LIKE '%[^0-9]%' AND LEN(Exam_Year) <= 9 THEN CONVERT(INT, Exam_Year) END,
		CASE WHEN Final_Capacity NOT LIKE '%[^0-9]%' AND LEN(Final_Capacity) <= 9 THEN CONVERT(INT, Final_Capacity) END,
		CASE WHEN Tent_Capacity NOT LIKE '%[^0-9]%' AND LEN(Tent_Capacity) <= 9 THEN CONVERT(INT, Tent_Capacity) END,
		CASE WHEN State_Id NOT LIKE '%[^0-9]%' AND LEN(State_Id) <= 9 THEN CONVERT(INT, State_Id) END,
		CASE WHEN Is_Finalized NOT LIKE '%[^0-9]%' AND LEN(Is_Finalized) <= 9 THEN CONVERT(INT, Is_Finalized) END,
		City,
		CASE WHEN District_Id NOT LIKE '%[^0-9]%' AND LEN(District_Id) <= 9 THEN CONVERT(INT, District_Id) END,
		CASE WHEN Exam_Centre_Type_Id NOT LIKE '%[^0-9]%' AND LEN(Exam_Centre_Type_Id) <= 9 THEN CONVERT(INT, Exam_Centre_Type_Id) END,
		CASE WHEN Exam_Centre_ID NOT LIKE '%[^0-9]%' AND LEN(Exam_Centre_ID) <= 9 THEN CONVERT(INT, Exam_Centre_ID) END,
		Venue_Add1, Venue_Add2, Venue_Add3, RC_Allowed_Level
	FROM @Raw;

	-- Validation (also rejects non-numeric text that converted to NULL in required/numeric fields)
	IF EXISTS
	(
		SELECT 1
		FROM @Parsed P
		JOIN @Raw R ON R.RowNo = P.RowNo
		WHERE P.Venue_Name IS NULL
		   OR P.City IS NULL
		   OR P.Exam_Centre_ID IS NULL
		   OR ISNULL(P.Exam_Month, -1) NOT IN (1, 7)
		   OR ISNULL(P.Exam_Year, -1) NOT BETWEEN 2000 AND 2100
		   OR ISNULL(P.Is_Finalized, -1) NOT BETWEEN 0 AND 2
		   OR (R.Final_Capacity IS NOT NULL AND P.Final_Capacity IS NULL)
		   OR (R.Tent_Capacity IS NOT NULL AND P.Tent_Capacity IS NULL)
		   OR (R.State_Id IS NOT NULL AND P.State_Id IS NULL)
		   OR (R.District_Id IS NOT NULL AND P.District_Id IS NULL)
		   OR (R.Exam_Centre_Type_Id IS NOT NULL AND P.Exam_Centre_Type_Id IS NULL)
	)
	BEGIN
		RAISERROR('One or more rows contain invalid or missing values.', 16, 1);
		RETURN;
	END

	IF EXISTS
	(
		SELECT 1
		FROM @Parsed
		GROUP BY Venue_Name, Exam_Centre_ID, Exam_Month, Exam_Year
		HAVING COUNT(*) > 1
	)
	BEGIN
		RAISERROR('Duplicate venue rows are not allowed for the same exam centre and cycle.', 16, 1);
		RETURN;
	END

	BEGIN TRANSACTION;

	DECLARE @StartVenueId INT;
	SELECT @StartVenueId = ISNULL(MAX(Venue_ID), 0)
	FROM dbo.Exam_Venues WITH (UPDLOCK, HOLDLOCK);

	INSERT INTO dbo.Exam_Venues
	(
		Venue_ID, RC_IsActive, Created_By, ES_Name, ES_Phone, ES_Mail, Venue_Name,
		District_Name, Exam_Month, Exam_Year, Final_Capacity, Tent_Capacity, State_Id,
		Is_Finalized, City, District_Id, Exam_Centre_Type_Id, Exam_Centre_ID,
		Venue_Add1, Venue_Add2, Venue_Add3, RC_Allowed_Level
	)
	SELECT
		@StartVenueId + P.RowNo, 1, @CreatedBy, P.ES_Name, P.ES_Phone, P.ES_Mail, P.Venue_Name,
		P.District_Name, P.Exam_Month, P.Exam_Year, P.Final_Capacity, P.Tent_Capacity, P.State_Id,
		P.Is_Finalized, P.City, P.District_Id, P.Exam_Centre_Type_Id, P.Exam_Centre_ID,
		P.Venue_Add1, P.Venue_Add2, P.Venue_Add3, P.RC_Allowed_Level
	FROM @Parsed P;

	SET @InsertedCount = @@ROWCOUNT;

	COMMIT TRANSACTION;
END
GO