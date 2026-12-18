IF OBJECT_ID('dbo.usp_ExamVenueViaExcelUpload_InsertFromXml', 'P') IS NOT NULL
	DROP PROCEDURE dbo.usp_ExamVenueViaExcelUpload_InsertFromXml;
GO

/*
	Payload format:
	<Rows>
	  <Row ExcelRow="2"> <ES_Name>..</ES_Name> ... </Row>
	  ...
	</Rows>
	ExcelRow attribute is optional. If missing, row number = position in payload + 1
	(data starts at row 2 of Sheet1).

	@SkipInvalidRows = 1 (default): valid rows are saved, invalid rows are reported.
	@SkipInvalidRows = 0           : if any row is invalid, nothing is saved.

	Always returns ONE result set (may be empty): RowNumber, ColumnName, Message
*/
CREATE PROCEDURE dbo.usp_ExamVenueViaExcelUpload_InsertFromXml
	@RowsXml XML,
	@CreatedBy INT = NULL,
	@InsertedCount INT OUTPUT,
	@SkipInvalidRows BIT = 1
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
		ExcelRowAttr INT NULL,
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
		ExcelRowAttr, ES_Name, ES_Phone, ES_Mail, Venue_Name, District_Name, Exam_Month, Exam_Year,
		Final_Capacity, Tent_Capacity, State_Id, Is_Finalized, City, District_Id,
		Exam_Centre_Type_Id, Exam_Centre_ID, Venue_Add1, Venue_Add2, Venue_Add3, RC_Allowed_Level
	)
	SELECT
		X.R.value('@ExcelRow', 'INT'),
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
		ExcelRow INT,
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
		RowNo, ISNULL(ExcelRowAttr, RowNo + 1),
		ES_Name, ES_Phone, ES_Mail, Venue_Name, District_Name,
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

	-- Stage 3: validation, one error per row + column
	DECLARE @Errors TABLE
	(
		RowNo INT NOT NULL,
		ExcelRow INT NOT NULL,
		ColumnName NVARCHAR(100) NOT NULL,
		ErrorMessage NVARCHAR(500) NOT NULL
	);

	-- 3a. Required text columns
	INSERT INTO @Errors (RowNo, ExcelRow, ColumnName, ErrorMessage)
	SELECT P.RowNo, P.ExcelRow, N'Venue_Name', N'Venue_Name is required.'
	FROM @Parsed P WHERE P.Venue_Name IS NULL;

	INSERT INTO @Errors (RowNo, ExcelRow, ColumnName, ErrorMessage)
	SELECT P.RowNo, P.ExcelRow, N'City', N'City is required.'
	FROM @Parsed P WHERE P.City IS NULL;

	-- 3b. Numeric columns: missing (if required) or not a whole number
	INSERT INTO @Errors (RowNo, ExcelRow, ColumnName, ErrorMessage)
	SELECT
		P.RowNo, P.ExcelRow, V.ColumnName,
		CASE WHEN V.RawVal IS NULL
			 THEN V.ColumnName + N' is required.'
			 ELSE V.ColumnName + N' must be a whole number (digits only, up to 9 digits).'
		END
	FROM @Parsed P
	JOIN @Raw R ON R.RowNo = P.RowNo
	CROSS APPLY (VALUES
		(N'Exam_Centre_ID',      R.Exam_Centre_ID,      P.Exam_Centre_ID,      1),
		(N'Exam_Month',          R.Exam_Month,          P.Exam_Month,          1),
		(N'Exam_Year',           R.Exam_Year,           P.Exam_Year,           1),
		(N'Is_Finalized',        R.Is_Finalized,        P.Is_Finalized,        1),
		(N'Final_Capacity',      R.Final_Capacity,      P.Final_Capacity,      0),
		(N'Tent_Capacity',       R.Tent_Capacity,       P.Tent_Capacity,       0),
		(N'State_Id',            R.State_Id,            P.State_Id,            0),
		(N'District_Id',         R.District_Id,         P.District_Id,         0),
		(N'Exam_Centre_Type_Id', R.Exam_Centre_Type_Id, P.Exam_Centre_Type_Id, 0)
	) V(ColumnName, RawVal, ParsedVal, IsRequired)
	WHERE (V.RawVal IS NULL AND V.IsRequired = 1)
	   OR (V.RawVal IS NOT NULL AND V.ParsedVal IS NULL);

	-- 3c. Range checks (only for values that parsed correctly)
	INSERT INTO @Errors (RowNo, ExcelRow, ColumnName, ErrorMessage)
	SELECT P.RowNo, P.ExcelRow, N'Exam_Month', N'Exam_Month must be 1 (January) or 7 (July).'
	FROM @Parsed P WHERE P.Exam_Month IS NOT NULL AND P.Exam_Month NOT IN (1, 7);

	INSERT INTO @Errors (RowNo, ExcelRow, ColumnName, ErrorMessage)
	SELECT P.RowNo, P.ExcelRow, N'Exam_Year', N'Exam_Year must be between 2000 and 2100.'
	FROM @Parsed P WHERE P.Exam_Year IS NOT NULL AND P.Exam_Year NOT BETWEEN 2000 AND 2100;

	INSERT INTO @Errors (RowNo, ExcelRow, ColumnName, ErrorMessage)
	SELECT P.RowNo, P.ExcelRow, N'Is_Finalized', N'Is_Finalized must be 0, 1 or 2.'
	FROM @Parsed P WHERE P.Is_Finalized IS NOT NULL AND P.Is_Finalized NOT BETWEEN 0 AND 2;

	-- 3c-2. ES_Phone is numeric(18,0) in Exam_Venues: digits only, max 18 digits
	INSERT INTO @Errors (RowNo, ExcelRow, ColumnName, ErrorMessage)
	SELECT P.RowNo, P.ExcelRow, N'ES_Phone', N'ES_Phone must contain digits only (maximum 18 digits).'
	FROM @Parsed P
	WHERE P.ES_Phone IS NOT NULL AND (P.ES_Phone LIKE '%[^0-9]%' OR LEN(P.ES_Phone) > 18);

	-- 3c-3. Text length limits (same as the Exam_Venues column sizes)
	INSERT INTO @Errors (RowNo, ExcelRow, ColumnName, ErrorMessage)
	SELECT
		P.RowNo, P.ExcelRow, V.ColumnName,
		V.ColumnName + N' is too long (maximum ' + CONVERT(NVARCHAR(10), V.MaxLen) + N' characters).'
	FROM @Parsed P
	CROSS APPLY (VALUES
		(N'ES_Name',          P.ES_Name,          500),
		(N'ES_Mail',          P.ES_Mail,          200),
		(N'Venue_Name',       P.Venue_Name,       200),
		(N'District_Name',    P.District_Name,    200),
		(N'City',             P.City,             200),
		(N'Venue_Add1',       P.Venue_Add1,       500),
		(N'Venue_Add2',       P.Venue_Add2,       500),
		(N'Venue_Add3',       P.Venue_Add3,       500),
		(N'RC_Allowed_Level', P.RC_Allowed_Level, 20)
	) V(ColumnName, Val, MaxLen)
	WHERE LEN(V.Val) > V.MaxLen;

	-- 3d. Duplicates inside the file (2nd and later occurrences are flagged)
	;WITH D AS
	(
		SELECT
			P.RowNo, P.ExcelRow,
			FirstExcelRow = MIN(P.ExcelRow) OVER
				(PARTITION BY P.Venue_Name, P.Exam_Centre_ID, P.Exam_Month, P.Exam_Year),
			Rn = ROW_NUMBER() OVER
				(PARTITION BY P.Venue_Name, P.Exam_Centre_ID, P.Exam_Month, P.Exam_Year ORDER BY P.RowNo)
		FROM @Parsed P
		WHERE P.Venue_Name IS NOT NULL AND P.Exam_Centre_ID IS NOT NULL
		  AND P.Exam_Month IS NOT NULL AND P.Exam_Year IS NOT NULL
	)
	INSERT INTO @Errors (RowNo, ExcelRow, ColumnName, ErrorMessage)
	SELECT
		D.RowNo, D.ExcelRow, N'Venue_Name',
		N'Duplicate of Excel row ' + CONVERT(NVARCHAR(20), D.FirstExcelRow)
		+ N' (same Venue_Name, Exam_Centre_ID, Exam_Month and Exam_Year).'
	FROM D
	WHERE D.Rn > 1;

	-- Stage 4: save
	IF NOT (EXISTS (SELECT 1 FROM @Errors) AND @SkipInvalidRows = 0)
	   AND EXISTS (SELECT 1 FROM @Parsed P WHERE NOT EXISTS (SELECT 1 FROM @Errors E WHERE E.RowNo = P.RowNo))
	BEGIN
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
			@StartVenueId + ROW_NUMBER() OVER (ORDER BY P.RowNo), 1, @CreatedBy, P.ES_Name, CASE WHEN P.ES_Phone IS NOT NULL AND P.ES_Phone NOT LIKE '%[^0-9]%' AND LEN(P.ES_Phone) <= 18 THEN CONVERT(NUMERIC(18, 0), P.ES_Phone) END, P.ES_Mail, P.Venue_Name,
			P.District_Name, P.Exam_Month, P.Exam_Year, P.Final_Capacity, P.Tent_Capacity, P.State_Id,
			P.Is_Finalized, P.City, P.District_Id, P.Exam_Centre_Type_Id, P.Exam_Centre_ID,
			P.Venue_Add1, P.Venue_Add2, P.Venue_Add3, P.RC_Allowed_Level
		FROM @Parsed P
		WHERE NOT EXISTS (SELECT 1 FROM @Errors E WHERE E.RowNo = P.RowNo);

		SET @InsertedCount = @@ROWCOUNT;

		COMMIT TRANSACTION;
	END

	-- Result set for the page: rows to mark, with row number and column name
	SELECT
		E.ExcelRow    AS RowNumber,
		E.ColumnName  AS ColumnName,
		E.ErrorMessage AS [Message]
	FROM @Errors E
	ORDER BY E.ExcelRow, E.ColumnName;
END
GO
