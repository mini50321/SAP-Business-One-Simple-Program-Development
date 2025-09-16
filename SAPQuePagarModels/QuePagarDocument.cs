using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;

namespace SAPQuePagarModels
{
    /// <summary>
    /// Represents a document to be sent to QuePagar API
    /// </summary>
    public class QuePagarDocument
    {
        [JsonProperty("documentType")]
        [Required]
        public string DocumentType { get; set; } = string.Empty;

        [JsonProperty("documentNumber")]
        [Required]
        public string DocumentNumber { get; set; } = string.Empty;

        [JsonProperty("supplierCode")]
        [Required]
        public string SupplierCode { get; set; } = string.Empty;

        [JsonProperty("supplierName")]
        [Required]
        public string SupplierName { get; set; } = string.Empty;

        [JsonProperty("documentDate")]
        [Required]
        public DateTime DocumentDate { get; set; }

        [JsonProperty("dueDate")]
        [Required]
        public DateTime DueDate { get; set; }

        [JsonProperty("netOutcome")]
        [Required]
        public decimal NetOutcome { get; set; }

        [JsonProperty("amountPaid")]
        [Required]
        public decimal AmountPaid { get; set; }

        [JsonProperty("currency")]
        [Required]
        public string Currency { get; set; } = "USD";

        [JsonProperty("creditNotesSerials")]
        public List<string> CreditNotesSerials { get; set; } = new List<string>();

        [JsonProperty("compensations")]
        public List<Compensation> Compensations { get; set; } = new List<Compensation>();

        [JsonProperty("sapDocEntry")]
        public int SapDocEntry { get; set; }

        [JsonProperty("sapDocNum")]
        public int SapDocNum { get; set; }
    }

    /// <summary>
    /// Represents a compensation/payment record
    /// </summary>
    public class Compensation
    {
        [JsonProperty("paymentDate")]
        [Required]
        public DateTime PaymentDate { get; set; }

        [JsonProperty("amount")]
        [Required]
        public decimal Amount { get; set; }

        [JsonProperty("paymentMethod")]
        public string PaymentMethod { get; set; } = string.Empty;

        [JsonProperty("reference")]
        public string Reference { get; set; } = string.Empty;
    }

    /// <summary>
    /// Response from QuePagar API
    /// </summary>
    public class QuePagarResponse
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; } = string.Empty;

        [JsonProperty("errors")]
        public List<string> Errors { get; set; } = new List<string>();
    }

    /// <summary>
    /// Token response from QuePagar API
    /// </summary>
    public class QuePagarTokenResponse
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("token")]
        public string Token { get; set; } = string.Empty;

        [JsonProperty("expiresIn")]
        public int ExpiresIn { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; } = string.Empty;
    }
}
