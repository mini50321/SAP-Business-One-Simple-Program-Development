-- =============================================
-- SAP Business One - QuePagar Integration Setup
-- Create User Defined Fields (UDFs)
-- =============================================

-- Note: These UDFs need to be created through SAP B1 UI or DI API
-- This script provides the SQL equivalent for reference

-- UDF for Business Partner (OCRD) - Is Affiliated Supplier
-- Table: OCRD
-- Field: U_IsAffiliated
-- Type: Alphanumeric
-- Size: 1
-- Default Value: 'N'
-- Valid Values: Y/N
-- Description: Indicates if this business partner is an affiliated supplier for QuePagar integration

-- UDF for Business Partner (OCRD) - Last Sync Date
-- Table: OCRD
-- Field: U_QuePagarLastSync
-- Type: Date
-- Description: Last date when this supplier's data was synchronized with QuePagar

-- UDF for Invoice (OINV) - QuePagar Last Sent
-- Table: OINV
-- Field: U_QuePagarLastSent
-- Type: Date
-- Description: Last date when this invoice was sent to QuePagar

-- UDF for Credit Note (ORIN) - QuePagar Last Sent
-- Table: ORIN
-- Field: U_QuePagarLastSent
-- Type: Date
-- Description: Last date when this credit note was sent to QuePagar

-- UDF for Invoice (OINV) - QuePagar Status
-- Table: OINV
-- Field: U_QuePagarStatus
-- Type: Alphanumeric
-- Size: 20
-- Valid Values: PENDING, SENT, FAILED, SUCCESS
-- Description: Current status of this invoice in QuePagar integration

-- UDF for Credit Note (ORIN) - QuePagar Status
-- Table: ORIN
-- Field: U_QuePagarStatus
-- Type: Alphanumeric
-- Size: 20
-- Valid Values: PENDING, SENT, FAILED, SUCCESS
-- Description: Current status of this credit note in QuePagar integration

-- UDF for Invoice (OINV) - QuePagar Error Message
-- Table: OINV
-- Field: U_QuePagarError
-- Type: Alphanumeric
-- Size: 255
-- Description: Last error message from QuePagar integration for this invoice

-- UDF for Credit Note (ORIN) - QuePagar Error Message
-- Table: ORIN
-- Field: U_QuePagarError
-- Type: Alphanumeric
-- Size: 255
-- Description: Last error message from QuePagar integration for this credit note

-- UDF for Invoice (OINV) - QuePagar Document ID
-- Table: OINV
-- Field: U_QuePagarDocId
-- Type: Alphanumeric
-- Size: 50
-- Description: QuePagar document ID for this invoice

-- UDF for Credit Note (ORIN) - QuePagar Document ID
-- Table: ORIN
-- Field: U_QuePagarDocId
-- Type: Alphanumeric
-- Size: 50
-- Description: QuePagar document ID for this credit note

PRINT 'User Defined Fields configuration completed.';
PRINT 'Note: These UDFs must be created through SAP B1 UI or DI API.';
PRINT 'Refer to the DI API implementation for programmatic UDF creation.';
