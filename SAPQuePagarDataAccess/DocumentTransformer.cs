using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using SAPQuePagarModels;

namespace SAPQuePagarDataAccess
{
    /// <summary>
    /// Transforms SAP Business One documents to QuePagar format
    /// </summary>
    public class DocumentTransformer
    {
        private readonly ILogger<DocumentTransformer> _logger;

        public DocumentTransformer(ILogger<DocumentTransformer> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Transform SAP documents to QuePagar documents
        /// </summary>
        public List<QuePagarDocument> TransformDocuments(List<SAPDocument> sapDocuments)
        {
            var quePagarDocuments = new List<QuePagarDocument>();

            try
            {
                _logger.LogInformation("Transforming {Count} SAP documents to QuePagar format", sapDocuments.Count);

                foreach (var sapDoc in sapDocuments)
                {
                    var quePagarDoc = TransformSingleDocument(sapDoc);
                    if (quePagarDoc != null)
                    {
                        quePagarDocuments.Add(quePagarDoc);
                    }
                }

                _logger.LogInformation("Successfully transformed {Count} documents", quePagarDocuments.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error transforming documents");
                throw;
            }

            return quePagarDocuments;
        }

        /// <summary>
        /// Transform a single SAP document to QuePagar format
        /// </summary>
        public QuePagarDocument? TransformSingleDocument(SAPDocument sapDoc)
        {
            try
            {
                _logger.LogDebug("Transforming document {DocEntry} ({DocType})", sapDoc.DocEntry, sapDoc.DocType);

                var quePagarDoc = new QuePagarDocument
                {
                    DocumentType = sapDoc.DocType == "I" ? "Invoice" : "CreditNote",
                    DocumentNumber = sapDoc.DocNum.ToString(),
                    SupplierCode = sapDoc.CardCode,
                    SupplierName = sapDoc.CardName,
                    DocumentDate = sapDoc.DocDate,
                    DueDate = sapDoc.DocDueDate,
                    NetOutcome = CalculateNetOutcome(sapDoc),
                    AmountPaid = sapDoc.PaidToDate,
                    Currency = sapDoc.Currency,
                    CreditNotesSerials = GetCreditNoteSerials(sapDoc.LinkedCreditNotes),
                    Compensations = TransformPayments(sapDoc.Payments),
                    SapDocEntry = sapDoc.DocEntry,
                    SapDocNum = sapDoc.DocNum
                };

                _logger.LogDebug("Successfully transformed document {DocEntry}", sapDoc.DocEntry);
                return quePagarDoc;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error transforming document {DocEntry}", sapDoc.DocEntry);
                return null;
            }
        }

        /// <summary>
        /// Calculate net outcome (total amount minus paid amount)
        /// </summary>
        private decimal CalculateNetOutcome(SAPDocument sapDoc)
        {
            // For invoices: NetOutcome = DocTotal - PaidToDate
            // For credit notes: NetOutcome = DocTotal (credit notes are typically not "paid")
            if (sapDoc.DocType == "I")
            {
                return sapDoc.DocTotal - sapDoc.PaidToDate;
            }
            else
            {
                return sapDoc.DocTotal;
            }
        }

        /// <summary>
        /// Get credit note serial numbers
        /// </summary>
        private List<string> GetCreditNoteSerials(List<SAPCreditNote> creditNotes)
        {
            return creditNotes
                .Where(cn => !string.IsNullOrEmpty(cn.SerialNumber))
                .Select(cn => cn.SerialNumber)
                .ToList();
        }

        /// <summary>
        /// Transform SAP payments to QuePagar compensations
        /// </summary>
        private List<Compensation> TransformPayments(List<SAPPayment> payments)
        {
            var compensations = new List<Compensation>();

            foreach (var payment in payments)
            {
                compensations.Add(new Compensation
                {
                    PaymentDate = payment.PaymentDate,
                    Amount = payment.Amount,
                    PaymentMethod = GetPaymentMethodDescription(payment.PaymentMethod),
                    Reference = GetPaymentReference(payment)
                });
            }

            return compensations;
        }

        /// <summary>
        /// Get payment method description
        /// </summary>
        private string GetPaymentMethodDescription(string paymentMethod)
        {
            // Map SAP payment method codes to descriptions
            return paymentMethod switch
            {
                "C" => "Cash",
                "T" => "Transfer",
                "K" => "Check",
                "D" => "Direct Debit",
                "P" => "Credit Card",
                "B" => "Bank Transfer",
                _ => paymentMethod
            };
        }

        /// <summary>
        /// Get payment reference (check number or transfer reference)
        /// </summary>
        private string GetPaymentReference(SAPPayment payment)
        {
            if (!string.IsNullOrEmpty(payment.CheckNumber))
            {
                return $"Check: {payment.CheckNumber}";
            }
            else if (!string.IsNullOrEmpty(payment.Reference))
            {
                return payment.Reference;
            }
            else
            {
                return $"Payment {payment.PaymentDate:yyyy-MM-dd}";
            }
        }

        /// <summary>
        /// Validate document before transformation
        /// </summary>
        public bool ValidateDocument(SAPDocument sapDoc)
        {
            try
            {
                // Check required fields
                if (string.IsNullOrEmpty(sapDoc.CardCode))
                {
                    _logger.LogWarning("Document {DocEntry} has empty CardCode", sapDoc.DocEntry);
                    return false;
                }

                if (string.IsNullOrEmpty(sapDoc.CardName))
                {
                    _logger.LogWarning("Document {DocEntry} has empty CardName", sapDoc.DocEntry);
                    return false;
                }

                if (sapDoc.DocTotal <= 0)
                {
                    _logger.LogWarning("Document {DocEntry} has invalid DocTotal: {DocTotal}", sapDoc.DocEntry, sapDoc.DocTotal);
                    return false;
                }

                // Check if document is in valid status
                if (sapDoc.DocStatus != "O")
                {
                    _logger.LogWarning("Document {DocEntry} is not in Open status: {DocStatus}", sapDoc.DocEntry, sapDoc.DocStatus);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating document {DocEntry}", sapDoc.DocEntry);
                return false;
            }
        }

        /// <summary>
        /// Get transformation summary
        /// </summary>
        public TransformationSummary GetTransformationSummary(List<SAPDocument> sapDocuments, List<QuePagarDocument> quePagarDocuments)
        {
            return new TransformationSummary
            {
                TotalSapDocuments = sapDocuments.Count,
                SuccessfullyTransformed = quePagarDocuments.Count,
                FailedTransformations = sapDocuments.Count - quePagarDocuments.Count,
                TotalNetOutcome = quePagarDocuments.Sum(d => d.NetOutcome),
                TotalAmountPaid = quePagarDocuments.Sum(d => d.AmountPaid),
                TransformationDate = DateTime.UtcNow
            };
        }
    }

    /// <summary>
    /// Summary of document transformation
    /// </summary>
    public class TransformationSummary
    {
        public int TotalSapDocuments { get; set; }
        public int SuccessfullyTransformed { get; set; }
        public int FailedTransformations { get; set; }
        public decimal TotalNetOutcome { get; set; }
        public decimal TotalAmountPaid { get; set; }
        public DateTime TransformationDate { get; set; }
    }
}

