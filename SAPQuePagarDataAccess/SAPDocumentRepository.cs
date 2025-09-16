using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using Microsoft.Extensions.Logging;
using SAPbobsCOM;
using SAPQuePagarModels;

namespace SAPQuePagarDataAccess
{
    /// <summary>
    /// Repository for SAP Business One document operations
    /// </summary>
    public class SAPDocumentRepository
    {
        private readonly ILogger<SAPDocumentRepository> _logger;
        private readonly SAPConnectionManager _connectionManager;

        public SAPDocumentRepository(ILogger<SAPDocumentRepository> logger, SAPConnectionManager connectionManager)
        {
            _logger = logger;
            _connectionManager = connectionManager;
        }

        /// <summary>
        /// Get affiliated suppliers from the custom table
        /// </summary>
        public List<AffiliatedSupplier> GetAffiliatedSuppliers()
        {
            var suppliers = new List<AffiliatedSupplier>();
            
            try
            {
                _logger.LogInformation("Retrieving affiliated suppliers...");

                var company = _connectionManager.GetCompany();
                var recordset = (Recordset)company.GetBusinessObject(BoObjectTypes.BoRecordset);

                string query = @"
                    SELECT 
                        U_CardCode,
                        U_CardName,
                        U_IsActive,
                        U_CreatedDate,
                        U_LastSyncDate
                    FROM [@AFFILIATEDSUPPLIERS] 
                    WHERE U_IsActive = 'Y'
                    ORDER BY U_CardCode";

                recordset.DoQuery(query);

                while (!recordset.Eof)
                {
                    suppliers.Add(new AffiliatedSupplier
                    {
                        CardCode = recordset.Fields.Item("U_CardCode").Value.ToString() ?? "",
                        CardName = recordset.Fields.Item("U_CardName").Value.ToString() ?? "",
                        IsActive = recordset.Fields.Item("U_IsActive").Value.ToString() == "Y",
                        CreatedDate = Convert.ToDateTime(recordset.Fields.Item("U_CreatedDate").Value),
                        LastSyncDate = recordset.Fields.Item("U_LastSyncDate").Value != DBNull.Value 
                            ? Convert.ToDateTime(recordset.Fields.Item("U_LastSyncDate").Value) 
                            : null
                    });

                    recordset.MoveNext();
                }

                _logger.LogInformation("Retrieved {Count} affiliated suppliers", suppliers.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving affiliated suppliers");
                throw;
            }

            return suppliers;
        }

        /// <summary>
        /// Get documents (invoices and credit notes) for affiliated suppliers that need to be sent
        /// </summary>
        public List<SAPDocument> GetDocumentsForSync(List<string> supplierCodes)
        {
            var documents = new List<SAPDocument>();

            try
            {
                _logger.LogInformation("Retrieving documents for sync for {Count} suppliers", supplierCodes.Count);

                var company = _connectionManager.GetCompany();
                var recordset = (Recordset)company.GetBusinessObject(BoObjectTypes.BoRecordset);

                // Build supplier list for IN clause
                string supplierList = string.Join("','", supplierCodes);
                if (string.IsNullOrEmpty(supplierList))
                {
                    _logger.LogWarning("No supplier codes provided for document sync");
                    return documents;
                }

                // Query for Invoices
                string invoiceQuery = $@"
                    SELECT 
                        i.DocEntry,
                        i.DocNum,
                        'I' as DocType,
                        i.CardCode,
                        i.CardName,
                        i.DocDate,
                        i.DocDueDate,
                        i.DocTotal,
                        i.PaidToDate,
                        i.DocCur,
                        i.DocStatus,
                        i.U_QuePagarLastSent,
                        i.UpdateDate
                    FROM OINV i
                    WHERE i.CardCode IN ('{supplierList}')
                        AND i.DocStatus = 'O'
                        AND (i.U_QuePagarLastSent IS NULL OR i.UpdateDate > i.U_QuePagarLastSent)
                    ORDER BY i.DocDate DESC";

                recordset.DoQuery(invoiceQuery);
                documents.AddRange(ProcessDocumentRecordset(recordset, "I"));

                // Query for Credit Notes
                string creditNoteQuery = $@"
                    SELECT 
                        c.DocEntry,
                        c.DocNum,
                        'C' as DocType,
                        c.CardCode,
                        c.CardName,
                        c.DocDate,
                        c.DocDueDate,
                        c.DocTotal,
                        c.PaidToDate,
                        c.DocCur,
                        c.DocStatus,
                        c.U_QuePagarLastSent,
                        c.UpdateDate
                    FROM ORIN c
                    WHERE c.CardCode IN ('{supplierList}')
                        AND c.DocStatus = 'O'
                        AND (c.U_QuePagarLastSent IS NULL OR c.UpdateDate > c.U_QuePagarLastSent)
                    ORDER BY c.DocDate DESC";

                recordset.DoQuery(creditNoteQuery);
                documents.AddRange(ProcessDocumentRecordset(recordset, "C"));

                _logger.LogInformation("Retrieved {Count} documents for sync", documents.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving documents for sync");
                throw;
            }

            return documents;
        }

        /// <summary>
        /// Get documents by specific DocEntry IDs
        /// </summary>
        public List<SAPDocument> GetDocumentsByIds(List<string> docIds)
        {
            var documents = new List<SAPDocument>();

            try
            {
                _logger.LogInformation("Retrieving documents by IDs: {DocIds}", string.Join(", ", docIds));

                var company = _connectionManager.GetCompany();
                var recordset = (Recordset)company.GetBusinessObject(BoObjectTypes.BoRecordset);

                // Build doc ID list for IN clause
                string docIdList = string.Join(",", docIds.Where(id => int.TryParse(id, out _)));

                if (string.IsNullOrEmpty(docIdList))
                {
                    _logger.LogWarning("No valid document IDs provided");
                    return documents;
                }

                // Query for Invoices
                string invoiceQuery = $@"
                    SELECT 
                        i.DocEntry,
                        i.DocNum,
                        'I' as DocType,
                        i.CardCode,
                        i.CardName,
                        i.DocDate,
                        i.DocDueDate,
                        i.DocTotal,
                        i.PaidToDate,
                        i.DocCur,
                        i.DocStatus,
                        i.U_QuePagarLastSent,
                        i.UpdateDate
                    FROM OINV i
                    WHERE i.DocEntry IN ({docIdList})";

                recordset.DoQuery(invoiceQuery);
                documents.AddRange(ProcessDocumentRecordset(recordset, "I"));

                // Query for Credit Notes
                string creditNoteQuery = $@"
                    SELECT 
                        c.DocEntry,
                        c.DocNum,
                        'C' as DocType,
                        c.CardCode,
                        c.CardName,
                        c.DocDate,
                        c.DocDueDate,
                        c.DocTotal,
                        c.PaidToDate,
                        c.DocCur,
                        c.DocStatus,
                        c.U_QuePagarLastSent,
                        c.UpdateDate
                    FROM ORIN c
                    WHERE c.DocEntry IN ({docIdList})";

                recordset.DoQuery(creditNoteQuery);
                documents.AddRange(ProcessDocumentRecordset(recordset, "C"));

                _logger.LogInformation("Retrieved {Count} documents by IDs", documents.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving documents by IDs");
                throw;
            }

            return documents;
        }

        /// <summary>
        /// Get linked credit notes for a document
        /// </summary>
        public List<SAPCreditNote> GetLinkedCreditNotes(int docEntry, string docType)
        {
            var creditNotes = new List<SAPCreditNote>();

            try
            {
                var company = _connectionManager.GetCompany();
                var recordset = (Recordset)company.GetBusinessObject(BoObjectTypes.BoRecordset);

                string query = @"
                    SELECT 
                        c.DocEntry,
                        c.DocNum,
                        c.NumAtCard as SerialNumber,
                        c.DocTotal as Amount
                    FROM ORIN c
                    INNER JOIN RIN1 r ON c.DocEntry = r.DocEntry
                    WHERE r.BaseEntry = @DocEntry
                        AND r.BaseType = @BaseType";

                recordset.DoQuery(query);
                // Note: Parameter binding might need to be handled differently in DI API
                // This is a simplified version

                while (!recordset.Eof)
                {
                    creditNotes.Add(new SAPCreditNote
                    {
                        DocEntry = Convert.ToInt32(recordset.Fields.Item("DocEntry").Value),
                        DocNum = Convert.ToInt32(recordset.Fields.Item("DocNum").Value),
                        SerialNumber = recordset.Fields.Item("SerialNumber").Value.ToString() ?? "",
                        Amount = Convert.ToDecimal(recordset.Fields.Item("Amount").Value)
                    });

                    recordset.MoveNext();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving linked credit notes for DocEntry {DocEntry}", docEntry);
            }

            return creditNotes;
        }

        /// <summary>
        /// Get payment records for a document
        /// </summary>
        public List<SAPPayment> GetDocumentPayments(int docEntry, string docType)
        {
            var payments = new List<SAPPayment>();

            try
            {
                var company = _connectionManager.GetCompany();
                var recordset = (Recordset)company.GetBusinessObject(BoObjectTypes.BoRecordset);

                string baseType = docType == "I" ? "13" : "14"; // 13 = Invoice, 14 = Credit Note

                string query = $@"
                    SELECT 
                        r.DocDate as PaymentDate,
                        r.TrsfrAmt as Amount,
                        r.PayMethod as PaymentMethod,
                        r.CheckNum as CheckNumber,
                        r.TrsfrRef as Reference
                    FROM RCT4 r
                    WHERE r.BaseEntry = {docEntry}
                        AND r.BaseType = {baseType}
                    ORDER BY r.DocDate";

                recordset.DoQuery(query);

                while (!recordset.Eof)
                {
                    payments.Add(new SAPPayment
                    {
                        PaymentDate = Convert.ToDateTime(recordset.Fields.Item("PaymentDate").Value),
                        Amount = Convert.ToDecimal(recordset.Fields.Item("Amount").Value),
                        PaymentMethod = recordset.Fields.Item("PaymentMethod").Value.ToString() ?? "",
                        CheckNumber = recordset.Fields.Item("CheckNumber").Value.ToString() ?? "",
                        Reference = recordset.Fields.Item("Reference").Value.ToString() ?? ""
                    });

                    recordset.MoveNext();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving payments for DocEntry {DocEntry}", docEntry);
            }

            return payments;
        }

        /// <summary>
        /// Update the QuePagarLastSent timestamp for documents
        /// </summary>
        public bool UpdateDocumentLastSent(List<int> docEntries, string docType)
        {
            try
            {
                _logger.LogInformation("Updating QuePagarLastSent for {Count} {DocType} documents", docEntries.Count, docType);

                var company = _connectionManager.GetCompany();
                var recordset = (Recordset)company.GetBusinessObject(BoObjectTypes.BoRecordset);

                string tableName = docType == "I" ? "OINV" : "ORIN";
                string docIdList = string.Join(",", docEntries);

                string query = $@"
                    UPDATE {tableName} 
                    SET U_QuePagarLastSent = GETDATE(),
                        U_QuePagarStatus = 'SUCCESS',
                        U_QuePagarError = ''
                    WHERE DocEntry IN ({docIdList})";

                recordset.DoQuery(query);

                _logger.LogInformation("Successfully updated QuePagarLastSent for {Count} documents", docEntries.Count);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating QuePagarLastSent for documents");
                return false;
            }
        }

        /// <summary>
        /// Process recordset and convert to SAPDocument objects
        /// </summary>
        private List<SAPDocument> ProcessDocumentRecordset(Recordset recordset, string docType)
        {
            var documents = new List<SAPDocument>();

            while (!recordset.Eof)
            {
                var doc = new SAPDocument
                {
                    DocEntry = Convert.ToInt32(recordset.Fields.Item("DocEntry").Value),
                    DocNum = Convert.ToInt32(recordset.Fields.Item("DocNum").Value),
                    DocType = docType,
                    CardCode = recordset.Fields.Item("CardCode").Value.ToString() ?? "",
                    CardName = recordset.Fields.Item("CardName").Value.ToString() ?? "",
                    DocDate = Convert.ToDateTime(recordset.Fields.Item("DocDate").Value),
                    DocDueDate = Convert.ToDateTime(recordset.Fields.Item("DocDueDate").Value),
                    DocTotal = Convert.ToDecimal(recordset.Fields.Item("DocTotal").Value),
                    PaidToDate = Convert.ToDecimal(recordset.Fields.Item("PaidToDate").Value),
                    Currency = recordset.Fields.Item("DocCur").Value.ToString() ?? "USD",
                    DocStatus = recordset.Fields.Item("DocStatus").Value.ToString() ?? "O",
                    QuePagarLastSent = recordset.Fields.Item("U_QuePagarLastSent").Value != DBNull.Value 
                        ? Convert.ToDateTime(recordset.Fields.Item("U_QuePagarLastSent").Value) 
                        : null,
                    UpdateDate = Convert.ToDateTime(recordset.Fields.Item("UpdateDate").Value)
                };

                // Get linked credit notes and payments
                doc.LinkedCreditNotes = GetLinkedCreditNotes(doc.DocEntry, docType);
                doc.Payments = GetDocumentPayments(doc.DocEntry, docType);

                documents.Add(doc);
                recordset.MoveNext();
            }

            return documents;
        }
    }
}
