using System.ComponentModel.DataAnnotations;

namespace SAPQuePagarModels
{
    /// <summary>
    /// Represents a SAP Business One document (Invoice or Credit Note)
    /// </summary>
    public class SAPDocument
    {
        public int DocEntry { get; set; }
        public int DocNum { get; set; }
        public string DocType { get; set; } = string.Empty; // "I" for Invoice, "C" for Credit Note
        public string CardCode { get; set; } = string.Empty;
        public string CardName { get; set; } = string.Empty;
        public DateTime DocDate { get; set; }
        public DateTime DocDueDate { get; set; }
        public decimal DocTotal { get; set; }
        public decimal PaidToDate { get; set; }
        public string Currency { get; set; } = "USD";
        public string DocStatus { get; set; } = "O"; // O = Open, C = Closed
        public DateTime? QuePagarLastSent { get; set; }
        public DateTime UpdateDate { get; set; }
        public List<SAPCreditNote> LinkedCreditNotes { get; set; } = new List<SAPCreditNote>();
        public List<SAPPayment> Payments { get; set; } = new List<SAPPayment>();
    }

    /// <summary>
    /// Represents a linked credit note
    /// </summary>
    public class SAPCreditNote
    {
        public int DocEntry { get; set; }
        public int DocNum { get; set; }
        public string SerialNumber { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    /// <summary>
    /// Represents a payment record (RCT4 table)
    /// </summary>
    public class SAPPayment
    {
        public DateTime PaymentDate { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string Reference { get; set; } = string.Empty;
        public string CheckNumber { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents an affiliated supplier
    /// </summary>
    public class AffiliatedSupplier
    {
        public string CardCode { get; set; } = string.Empty;
        public string CardName { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedDate { get; set; }
        public DateTime? LastSyncDate { get; set; }
    }

    /// <summary>
    /// Configuration settings for the integration
    /// </summary>
    public class IntegrationConfig
    {
        public string QuePagarApiKey { get; set; } = string.Empty;
        public string QuePagarBaseUrl { get; set; } = "https://quepagar.com/api/v1";
        public string SAPServer { get; set; } = string.Empty;
        public string SAPDatabase { get; set; } = string.Empty;
        public string SAPUsername { get; set; } = string.Empty;
        public string SAPPassword { get; set; } = string.Empty;
        public int SyncIntervalMinutes { get; set; } = 30;
        public int TokenExpirationMinutes { get; set; } = 60;
        public string JwtSecretKey { get; set; } = string.Empty;
        public bool EnableLogging { get; set; } = true;
        public string LogFilePath { get; set; } = string.Empty;
    }
}
