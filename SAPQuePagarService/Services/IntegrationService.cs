using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SAPQuePagarDataAccess;
using SAPQuePagarModels;

namespace SAPQuePagarService.Services
{
    /// <summary>
    /// Main integration service that orchestrates the sync process
    /// </summary>
    public class IntegrationService
    {
        private readonly ILogger<IntegrationService> _logger;
        private readonly SAPConnectionManager _connectionManager;
        private readonly SAPDocumentRepository _documentRepository;
        private readonly DocumentTransformer _documentTransformer;
        private readonly QuePagarApiService _quePagarApiService;
        private readonly IntegrationConfig _config;

        public IntegrationService(
            ILogger<IntegrationService> logger,
            SAPConnectionManager connectionManager,
            SAPDocumentRepository documentRepository,
            DocumentTransformer documentTransformer,
            QuePagarApiService quePagarApiService,
            IConfiguration configuration)
        {
            _logger = logger;
            _connectionManager = connectionManager;
            _documentRepository = documentRepository;
            _documentTransformer = documentTransformer;
            _quePagarApiService = quePagarApiService;
            _config = configuration.GetSection("IntegrationConfig").Get<IntegrationConfig>() ?? new IntegrationConfig();
        }

        /// <summary>
        /// Main sync method that processes all documents
        /// </summary>
        public async Task<SyncResult> SyncDocumentsAsync()
        {
            var result = new SyncResult();

            try
            {
                _logger.LogInformation("Starting document synchronization process");

                // Step 1: Connect to SAP
                if (!_connectionManager.Connect(_config))
                {
                    result.Success = false;
                    result.Message = "Failed to connect to SAP Business One";
                    return result;
                }

                // Step 2: Test QuePagar connection
                if (!await _quePagarApiService.TestConnectionAsync())
                {
                    result.Success = false;
                    result.Message = "Failed to connect to QuePagar API";
                    return result;
                }

                // Step 3: Get affiliated suppliers
                var suppliers = _documentRepository.GetAffiliatedSuppliers();
                if (!suppliers.Any())
                {
                    result.Success = true;
                    result.Message = "No affiliated suppliers found";
                    return result;
                }

                _logger.LogInformation("Found {Count} affiliated suppliers", suppliers.Count);

                // Step 4: Get documents for sync
                var supplierCodes = suppliers.Select(s => s.CardCode).ToList();
                var sapDocuments = _documentRepository.GetDocumentsForSync(supplierCodes);

                if (!sapDocuments.Any())
                {
                    result.Success = true;
                    result.Message = "No documents found for synchronization";
                    return result;
                }

                _logger.LogInformation("Found {Count} documents for synchronization", sapDocuments.Count);

                // Step 5: Transform documents
                var quePagarDocuments = _documentTransformer.TransformDocuments(sapDocuments);
                if (!quePagarDocuments.Any())
                {
                    result.Success = false;
                    result.Message = "Failed to transform any documents";
                    return result;
                }

                _logger.LogInformation("Successfully transformed {Count} documents", quePagarDocuments.Count);

                // Step 6: Send documents to QuePagar
                var apiResponse = await _quePagarApiService.SendDocumentsAsync(quePagarDocuments);

                if (apiResponse.Success)
                {
                    // Step 7: Update SAP with success status
                    var docEntries = sapDocuments.Select(d => d.DocEntry).ToList();
                    var docTypes = sapDocuments.Select(d => d.DocType).Distinct().ToList();

                    foreach (var docType in docTypes)
                    {
                        var typeDocEntries = sapDocuments
                            .Where(d => d.DocType == docType)
                            .Select(d => d.DocEntry)
                            .ToList();

                        _documentRepository.UpdateDocumentLastSent(typeDocEntries, docType);
                    }

                    result.Success = true;
                    result.Message = "Documents synchronized successfully";
                    result.ProcessedCount = quePagarDocuments.Count;
                    result.SentCount = quePagarDocuments.Count;

                    _logger.LogInformation("Successfully synchronized {Count} documents", quePagarDocuments.Count);
                }
                else
                {
                    result.Success = false;
                    result.Message = $"QuePagar API error: {apiResponse.Message}";
                    result.Errors = apiResponse.Errors;

                    _logger.LogError("Failed to send documents to QuePagar: {Message}", apiResponse.Message);
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = $"Exception during sync: {ex.Message}";
                result.Errors = new List<string> { ex.Message };

                _logger.LogError(ex, "Exception during document synchronization");
            }
            finally
            {
                // Always disconnect from SAP
                _connectionManager.Disconnect();
            }

            return result;
        }

        /// <summary>
        /// Sync specific documents by IDs
        /// </summary>
        public async Task<SyncResult> SyncDocumentsByIdsAsync(List<string> docIds)
        {
            var result = new SyncResult();

            try
            {
                _logger.LogInformation("Starting sync for specific documents: {DocIds}", string.Join(", ", docIds));

                // Connect to SAP
                if (!_connectionManager.Connect(_config))
                {
                    result.Success = false;
                    result.Message = "Failed to connect to SAP Business One";
                    return result;
                }

                // Test QuePagar connection
                if (!await _quePagarApiService.TestConnectionAsync())
                {
                    result.Success = false;
                    result.Message = "Failed to connect to QuePagar API";
                    return result;
                }

                // Get specific documents
                var sapDocuments = _documentRepository.GetDocumentsByIds(docIds);
                if (!sapDocuments.Any())
                {
                    result.Success = false;
                    result.Message = "No documents found with the specified IDs";
                    return result;
                }

                // Transform and send
                var quePagarDocuments = _documentTransformer.TransformDocuments(sapDocuments);
                if (!quePagarDocuments.Any())
                {
                    result.Success = false;
                    result.Message = "Failed to transform documents";
                    return result;
                }

                var apiResponse = await _quePagarApiService.SendDocumentsAsync(quePagarDocuments);

                if (apiResponse.Success)
                {
                    // Update SAP
                    var docEntries = sapDocuments.Select(d => d.DocEntry).ToList();
                    var docTypes = sapDocuments.Select(d => d.DocType).Distinct().ToList();

                    foreach (var docType in docTypes)
                    {
                        var typeDocEntries = sapDocuments
                            .Where(d => d.DocType == docType)
                            .Select(d => d.DocEntry)
                            .ToList();

                        _documentRepository.UpdateDocumentLastSent(typeDocEntries, docType);
                    }

                    result.Success = true;
                    result.Message = "Documents synchronized successfully";
                    result.ProcessedCount = quePagarDocuments.Count;
                    result.SentCount = quePagarDocuments.Count;
                }
                else
                {
                    result.Success = false;
                    result.Message = $"QuePagar API error: {apiResponse.Message}";
                    result.Errors = apiResponse.Errors;
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = $"Exception during sync: {ex.Message}";
                result.Errors = new List<string> { ex.Message };
                _logger.LogError(ex, "Exception during document synchronization by IDs");
            }
            finally
            {
                _connectionManager.Disconnect();
            }

            return result;
        }

        /// <summary>
        /// Get sync status and statistics
        /// </summary>
        public async Task<SyncStatus> GetSyncStatusAsync()
        {
            try
            {
                if (!_connectionManager.Connect(_config))
                {
                    return new SyncStatus
                    {
                        IsConnected = false,
                        Message = "Failed to connect to SAP Business One"
                    };
                }

                var suppliers = _documentRepository.GetAffiliatedSuppliers();
                var supplierCodes = suppliers.Select(s => s.CardCode).ToList();
                var documents = _documentRepository.GetDocumentsForSync(supplierCodes);

                var quePagarConnected = await _quePagarApiService.TestConnectionAsync();

                return new SyncStatus
                {
                    IsConnected = true,
                    QuePagarConnected = quePagarConnected,
                    AffiliatedSuppliersCount = suppliers.Count,
                    PendingDocumentsCount = documents.Count,
                    LastSyncTime = DateTime.UtcNow,
                    Message = "System is operational"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting sync status");
                return new SyncStatus
                {
                    IsConnected = false,
                    Message = $"Error: {ex.Message}"
                };
            }
            finally
            {
                _connectionManager.Disconnect();
            }
        }
    }

    /// <summary>
    /// Result of a sync operation
    /// </summary>
    public class SyncResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int ProcessedCount { get; set; }
        public int SentCount { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Current sync status
    /// </summary>
    public class SyncStatus
    {
        public bool IsConnected { get; set; }
        public bool QuePagarConnected { get; set; }
        public int AffiliatedSuppliersCount { get; set; }
        public int PendingDocumentsCount { get; set; }
        public DateTime? LastSyncTime { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
