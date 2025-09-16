using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SAPQuePagarDataAccess;
using SAPQuePagarModels;
using SAPQuePagarWebAPI.Services;

namespace SAPQuePagarWebAPI.Controllers
{
    /// <summary>
    /// Documents controller for querying and managing SAP documents
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DocumentsController : ControllerBase
    {
        private readonly ILogger<DocumentsController> _logger;
        private readonly IntegrationService _integrationService;
        private readonly SAPConnectionManager _connectionManager;
        private readonly SAPDocumentRepository _documentRepository;
        private readonly DocumentTransformer _documentTransformer;
        private readonly IConfiguration _configuration;

        public DocumentsController(
            ILogger<DocumentsController> logger,
            IntegrationService integrationService,
            SAPConnectionManager connectionManager,
            SAPDocumentRepository documentRepository,
            DocumentTransformer documentTransformer,
            IConfiguration configuration)
        {
            _logger = logger;
            _integrationService = integrationService;
            _connectionManager = connectionManager;
            _documentRepository = documentRepository;
            _documentTransformer = documentTransformer;
            _configuration = configuration;
        }

        /// <summary>
        /// Query documents by IDs
        /// </summary>
        /// <param name="request">Request containing document IDs to query</param>
        /// <returns>List of documents in QuePagar format</returns>
        [HttpPost("query")]
        public async Task<ActionResult<QueryDocumentsResponse>> QueryDocuments([FromBody] QueryDocumentsRequest request)
        {
            try
            {
                _logger.LogInformation("Document query request received for {Count} document IDs", request.DocIds.Count);

                if (request.DocIds == null || !request.DocIds.Any())
                {
                    return BadRequest(new QueryDocumentsResponse
                    {
                        Success = false,
                        Message = "Document IDs are required"
                    });
                }

                // Connect to SAP
                var config = _configuration.GetSection("IntegrationConfig").Get<IntegrationConfig>() ?? new IntegrationConfig();
                if (!_connectionManager.Connect(config))
                {
                    return StatusCode(500, new QueryDocumentsResponse
                    {
                        Success = false,
                        Message = "Failed to connect to SAP Business One"
                    });
                }

                try
                {
                    // Get documents from SAP
                    var sapDocuments = _documentRepository.GetDocumentsByIds(request.DocIds);
                    if (!sapDocuments.Any())
                    {
                        return Ok(new QueryDocumentsResponse
                        {
                            Success = true,
                            Message = "No documents found with the specified IDs",
                            Documents = new List<QuePagarDocument>(),
                            Count = 0
                        });
                    }

                    // Transform documents
                    var quePagarDocuments = _documentTransformer.TransformDocuments(sapDocuments);

                    _logger.LogInformation("Successfully queried {Count} documents", quePagarDocuments.Count);

                    return Ok(new QueryDocumentsResponse
                    {
                        Success = true,
                        Message = "Documents retrieved successfully",
                        Documents = quePagarDocuments,
                        Count = quePagarDocuments.Count
                    });
                }
                finally
                {
                    _connectionManager.Disconnect();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error querying documents");
                return StatusCode(500, new QueryDocumentsResponse
                {
                    Success = false,
                    Message = "Internal server error during document query"
                });
            }
        }

        /// <summary>
        /// Get all documents for affiliated suppliers
        /// </summary>
        /// <returns>List of all documents for affiliated suppliers</returns>
        [HttpGet("affiliated")]
        public async Task<ActionResult<QueryDocumentsResponse>> GetAffiliatedDocuments()
        {
            try
            {
                _logger.LogInformation("Affiliated documents query request received");

                // Connect to SAP
                var config = _configuration.GetSection("IntegrationConfig").Get<IntegrationConfig>() ?? new IntegrationConfig();
                if (!_connectionManager.Connect(config))
                {
                    return StatusCode(500, new QueryDocumentsResponse
                    {
                        Success = false,
                        Message = "Failed to connect to SAP Business One"
                    });
                }

                try
                {
                    // Get affiliated suppliers
                    var suppliers = _documentRepository.GetAffiliatedSuppliers();
                    if (!suppliers.Any())
                    {
                        return Ok(new QueryDocumentsResponse
                        {
                            Success = true,
                            Message = "No affiliated suppliers found",
                            Documents = new List<QuePagarDocument>(),
                            Count = 0
                        });
                    }

                    // Get documents for affiliated suppliers
                    var supplierCodes = suppliers.Select(s => s.CardCode).ToList();
                    var sapDocuments = _documentRepository.GetDocumentsForSync(supplierCodes);

                    if (!sapDocuments.Any())
                    {
                        return Ok(new QueryDocumentsResponse
                        {
                            Success = true,
                            Message = "No documents found for affiliated suppliers",
                            Documents = new List<QuePagarDocument>(),
                            Count = 0
                        });
                    }

                    // Transform documents
                    var quePagarDocuments = _documentTransformer.TransformDocuments(sapDocuments);

                    _logger.LogInformation("Successfully retrieved {Count} affiliated documents", quePagarDocuments.Count);

                    return Ok(new QueryDocumentsResponse
                    {
                        Success = true,
                        Message = "Affiliated documents retrieved successfully",
                        Documents = quePagarDocuments,
                        Count = quePagarDocuments.Count
                    });
                }
                finally
                {
                    _connectionManager.Disconnect();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving affiliated documents");
                return StatusCode(500, new QueryDocumentsResponse
                {
                    Success = false,
                    Message = "Internal server error during affiliated documents query"
                });
            }
        }

        /// <summary>
        /// Sync specific documents with QuePagar
        /// </summary>
        /// <param name="request">Request containing document IDs to sync</param>
        /// <returns>Sync result</returns>
        [HttpPost("sync")]
        public async Task<ActionResult<ApiResponse<SyncResult>>> SyncDocuments([FromBody] QueryDocumentsRequest request)
        {
            try
            {
                _logger.LogInformation("Document sync request received for {Count} document IDs", request.DocIds.Count);

                if (request.DocIds == null || !request.DocIds.Any())
                {
                    return BadRequest(new ApiResponse<SyncResult>
                    {
                        Success = false,
                        Message = "Document IDs are required"
                    });
                }

                // Perform sync
                var result = await _integrationService.SyncDocumentsByIdsAsync(request.DocIds);

                _logger.LogInformation("Document sync completed. Success: {Success}, Processed: {Count}", 
                    result.Success, result.ProcessedCount);

                return Ok(new ApiResponse<SyncResult>
                {
                    Success = result.Success,
                    Data = result,
                    Message = result.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error syncing documents");
                return StatusCode(500, new ApiResponse<SyncResult>
                {
                    Success = false,
                    Message = "Internal server error during document sync"
                });
            }
        }

        /// <summary>
        /// Get sync status
        /// </summary>
        /// <returns>Current sync status</returns>
        [HttpGet("status")]
        public async Task<ActionResult<ApiResponse<SyncStatus>>> GetSyncStatus()
        {
            try
            {
                _logger.LogInformation("Sync status request received");

                var status = await _integrationService.GetSyncStatusAsync();

                return Ok(new ApiResponse<SyncStatus>
                {
                    Success = true,
                    Data = status,
                    Message = "Sync status retrieved successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting sync status");
                return StatusCode(500, new ApiResponse<SyncStatus>
                {
                    Success = false,
                    Message = "Internal server error during status retrieval"
                });
            }
        }

        /// <summary>
        /// Get affiliated suppliers
        /// </summary>
        /// <returns>List of affiliated suppliers</returns>
        [HttpGet("suppliers")]
        public async Task<ActionResult<ApiResponse<List<AffiliatedSupplier>>>> GetAffiliatedSuppliers()
        {
            try
            {
                _logger.LogInformation("Affiliated suppliers query request received");

                // Connect to SAP
                var config = _configuration.GetSection("IntegrationConfig").Get<IntegrationConfig>() ?? new IntegrationConfig();
                if (!_connectionManager.Connect(config))
                {
                    return StatusCode(500, new ApiResponse<List<AffiliatedSupplier>>
                    {
                        Success = false,
                        Message = "Failed to connect to SAP Business One"
                    });
                }

                try
                {
                    var suppliers = _documentRepository.GetAffiliatedSuppliers();

                    _logger.LogInformation("Successfully retrieved {Count} affiliated suppliers", suppliers.Count);

                    return Ok(new ApiResponse<List<AffiliatedSupplier>>
                    {
                        Success = true,
                        Data = suppliers,
                        Message = "Affiliated suppliers retrieved successfully"
                    });
                }
                finally
                {
                    _connectionManager.Disconnect();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving affiliated suppliers");
                return StatusCode(500, new ApiResponse<List<AffiliatedSupplier>>
                {
                    Success = false,
                    Message = "Internal server error during suppliers query"
                });
            }
        }
    }
}
