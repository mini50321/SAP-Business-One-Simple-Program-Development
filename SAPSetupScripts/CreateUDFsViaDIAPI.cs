using System;
using System.Collections.Generic;
using SAPbobsCOM;
using SAPbouiCOM;

namespace SAPSetupScripts
{
    /// <summary>
    /// Script to create User Defined Fields via SAP B1 DI API
    /// This should be run as a SAP B1 Add-on or through the DI API
    /// </summary>
    public class UDFCreationScript
    {
        private Company _company;
        private UserTableMD _userTableMD;
        private UserFieldsMD _userFieldsMD;

        public UDFCreationScript(Company company)
        {
            _company = company;
        }

        /// <summary>
        /// Create all required User Defined Fields
        /// </summary>
        public void CreateAllUDFs()
        {
            try
            {
                Console.WriteLine("Starting UDF creation process...");

                // Create UDFs for Business Partner (OCRD)
                CreateBusinessPartnerUDFs();

                // Create UDFs for Invoice (OINV)
                CreateInvoiceUDFs();

                // Create UDFs for Credit Note (ORIN)
                CreateCreditNoteUDFs();

                Console.WriteLine("All UDFs created successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating UDFs: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Create UDFs for Business Partner table (OCRD)
        /// </summary>
        private void CreateBusinessPartnerUDFs()
        {
            Console.WriteLine("Creating Business Partner UDFs...");

            // U_IsAffiliated - Alphanumeric field
            CreateUserField("OCRD", "U_IsAffiliated", "Is Affiliated Supplier", 
                BoFieldTypes.db_Alpha, 1, "N", "Indicates if this business partner is an affiliated supplier");

            // U_QuePagarLastSync - Date field
            CreateUserField("OCRD", "U_QuePagarLastSync", "QuePagar Last Sync", 
                BoFieldTypes.db_Date, 0, "", "Last date when this supplier's data was synchronized");
        }

        /// <summary>
        /// Create UDFs for Invoice table (OINV)
        /// </summary>
        private void CreateInvoiceUDFs()
        {
            Console.WriteLine("Creating Invoice UDFs...");

            // U_QuePagarLastSent - Date field
            CreateUserField("OINV", "U_QuePagarLastSent", "QuePagar Last Sent", 
                BoFieldTypes.db_Date, 0, "", "Last date when this invoice was sent to QuePagar");

            // U_QuePagarStatus - Alphanumeric field
            CreateUserField("OINV", "U_QuePagarStatus", "QuePagar Status", 
                BoFieldTypes.db_Alpha, 20, "PENDING", "Current status in QuePagar integration");

            // U_QuePagarError - Alphanumeric field
            CreateUserField("OINV", "U_QuePagarError", "QuePagar Error", 
                BoFieldTypes.db_Alpha, 255, "", "Last error message from QuePagar integration");

            // U_QuePagarDocId - Alphanumeric field
            CreateUserField("OINV", "U_QuePagarDocId", "QuePagar Document ID", 
                BoFieldTypes.db_Alpha, 50, "", "QuePagar document ID for this invoice");
        }

        /// <summary>
        /// Create UDFs for Credit Note table (ORIN)
        /// </summary>
        private void CreateCreditNoteUDFs()
        {
            Console.WriteLine("Creating Credit Note UDFs...");

            // U_QuePagarLastSent - Date field
            CreateUserField("ORIN", "U_QuePagarLastSent", "QuePagar Last Sent", 
                BoFieldTypes.db_Date, 0, "", "Last date when this credit note was sent to QuePagar");

            // U_QuePagarStatus - Alphanumeric field
            CreateUserField("ORIN", "U_QuePagarStatus", "QuePagar Status", 
                BoFieldTypes.db_Alpha, 20, "PENDING", "Current status in QuePagar integration");

            // U_QuePagarError - Alphanumeric field
            CreateUserField("ORIN", "U_QuePagarError", "QuePagar Error", 
                BoFieldTypes.db_Alpha, 255, "", "Last error message from QuePagar integration");

            // U_QuePagarDocId - Alphanumeric field
            CreateUserField("ORIN", "U_QuePagarDocId", "QuePagar Document ID", 
                BoFieldTypes.db_Alpha, 50, "", "QuePagar document ID for this credit note");
        }

        /// <summary>
        /// Create a single User Defined Field
        /// </summary>
        private void CreateUserField(string tableName, string fieldName, string description, 
            BoFieldTypes fieldType, int size, string defaultValue, string helpText)
        {
            try
            {
                _userFieldsMD = (UserFieldsMD)_company.GetBusinessObject(BoObjectTypes.oUserFields);

                // Check if field already exists
                if (FieldExists(tableName, fieldName))
                {
                    Console.WriteLine($"Field {fieldName} already exists in table {tableName}");
                    return;
                }

                // Set field properties
                _userFieldsMD.TableName = tableName;
                _userFieldsMD.Name = fieldName;
                _userFieldsMD.Description = description;
                _userFieldsMD.Type = fieldType;
                _userFieldsMD.Size = size;
                _userFieldsMD.DefaultValue = defaultValue;
                _userFieldsMD.ValidValues = GetValidValues(fieldName);

                // Add the field
                int result = _userFieldsMD.Add();
                if (result == 0)
                {
                    Console.WriteLine($"Successfully created field {fieldName} in table {tableName}");
                }
                else
                {
                    string error = _company.GetLastErrorDescription();
                    Console.WriteLine($"Error creating field {fieldName}: {error}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception creating field {fieldName}: {ex.Message}");
            }
            finally
            {
                if (_userFieldsMD != null)
                {
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(_userFieldsMD);
                    _userFieldsMD = null;
                }
            }
        }

        /// <summary>
        /// Check if a field already exists
        /// </summary>
        private bool FieldExists(string tableName, string fieldName)
        {
            try
            {
                Recordset rs = (Recordset)_company.GetBusinessObject(BoObjectTypes.BoRecordset);
                string query = $"SELECT COUNT(*) FROM CUFD WHERE TableID = '{tableName}' AND FieldID = '{fieldName}'";
                rs.DoQuery(query);
                
                int count = Convert.ToInt32(rs.Fields.Item(0).Value);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(rs);
                
                return count > 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Get valid values for specific fields
        /// </summary>
        private string GetValidValues(string fieldName)
        {
            switch (fieldName)
            {
                case "U_IsAffiliated":
                    return "Y;N";
                case "U_QuePagarStatus":
                    return "PENDING;SENT;FAILED;SUCCESS";
                default:
                    return "";
            }
        }
    }
}
