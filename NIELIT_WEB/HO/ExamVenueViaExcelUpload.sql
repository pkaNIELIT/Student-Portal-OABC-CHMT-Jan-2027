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
		THROW 50001, 'Upload payload is empty.', 1;

	DECLARE @Parsed TABLE
	(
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
		TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(X.R.value('(Exam_Month/text())[1]', 'NVARCHAR(50)'))), '')),
		TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(X.R.value('(Exam_Year/text())[1]', 'NVARCHAR(50)'))), '')),
		TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(X.R.value('(Final_Capacity/text())[1]', 'NVARCHAR(50)'))), '')),
		TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(X.R.value('(Tent_Capacity/text())[1]', 'NVARCHAR(50)'))), '')),
		TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(X.R.value('(State_Id/text())[1]', 'NVARCHAR(50)'))), '')),
		TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(X.R.value('(Is_Finalized/text())[1]', 'NVARCHAR(50)'))), '')),
		NULLIF(LTRIM(RTRIM(X.R.value('(City/text())[1]', 'NVARCHAR(MAX)'))), ''),
		TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(X.R.value('(District_Id/text())[1]', 'NVARCHAR(50)'))), '')),
		TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(X.R.value('(Exam_Centre_Type_Id/text())[1]', 'NVARCHAR(50)'))), '')),
		TRY_CONVERT(INT, NULLIF(LTRIM(RTRIM(X.R.value('(Exam_Centre_ID/text())[1]', 'NVARCHAR(50)'))), '')),
		NULLIF(LTRIM(RTRIM(X.R.value('(Venue_Add1/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Venue_Add2/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(Venue_Add3/text())[1]', 'NVARCHAR(MAX)'))), ''),
		NULLIF(LTRIM(RTRIM(X.R.value('(RC_Allowed_Level/text())[1]', 'NVARCHAR(MAX)'))), '')
	FROM @RowsXml.nodes('/Rows/Row') X(R);

	IF NOT EXISTS (SELECT 1 FROM @Parsed)
		THROW 50002, 'No data rows were provided in payload.', 1;

	IF EXISTS
	(
		SELECT 1
		FROM @Parsed
		WHERE Venue_Name IS NULL
		   OR City IS NULL
		   OR Exam_Centre_ID IS NULL
		   OR Exam_Month NOT IN (1, 7)
		   OR Exam_Year NOT BETWEEN 2000 AND 2100
		   OR Is_Finalized NOT BETWEEN 0 AND 2
		   OR ISNULL(Final_Capacity, 0) < 0
		   OR ISNULL(Tent_Capacity, 0) < 0
	)
		THROW 50003, 'One or more rows contain invalid or missing values.', 1;

	IF EXISTS
	(
		SELECT 1
		FROM @Parsed
		GROUP BY Venue_Name, Exam_Centre_ID, Exam_Month, Exam_Year
		HAVING COUNT(*) > 1
	)
		THROW 50004, 'Duplicate venue rows are not allowed for the same exam centre and cycle.', 1;

	BEGIN TRANSACTION;

	DECLARE @StartVenueId INT;
	SELECT @StartVenueId = ISNULL(MAX(Venue_ID), 0)
	FROM dbo.Exam_Venues WITH (UPDLOCK, HOLDLOCK);

	;WITH NumberedRows AS
	(
		SELECT
			ROW_NUMBER() OVER (ORDER BY (SELECT 1)) AS RowNo,
			P.*
		FROM @Parsed P
	)
	INSERT INTO dbo.Exam_Venues
	(
		Venue_ID,
		RC_IsActive,
		Created_By,
		ES_Name,
		ES_Phone,
		ES_Mail,
		Venue_Name,
		District_Name,
		Exam_Month,
		Exam_Year,
		Final_Capacity,
		Tent_Capacity,
		State_Id,
		Is_Finalized,
		City,
		District_Id,
		Exam_Centre_Type_Id,
		Exam_Centre_ID,
		Venue_Add1,
		Venue_Add2,
		Venue_Add3,
		RC_Allowed_Level
	)
	SELECT
		@StartVenueId + RowNo,
		1,
		@CreatedBy,
		ES_Name,
		ES_Phone,
		ES_Mail,
		Venue_Name,
		District_Name,
		Exam_Month,
		Exam_Year,
		Final_Capacity,
		Tent_Capacity,
		State_Id,
		Is_Finalized,
		City,
		District_Id,
		Exam_Centre_Type_Id,
		Exam_Centre_ID,
		Venue_Add1,
		Venue_Add2,
		Venue_Add3,
		RC_Allowed_Level
	FROM NumberedRows;

	SET @InsertedCount = @@ROWCOUNT;

	COMMIT TRANSACTION;
END
GO
