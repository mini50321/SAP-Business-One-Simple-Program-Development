using System;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using SAPbobsCOM;
using SAPQuePagarModels;

namespace SAPQuePagarDataAccess
{
    /// <summary>
    /// Manages SAP Business One DI API connections
    /// </summary>
    public class SAPConnectionManager : IDisposable
    {
        private readonly ILogger<SAPConnectionManager> _logger;
        private Company? _company;
        private bool _disposed = false;

        public SAPConnectionManager(ILogger<SAPConnectionManager> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Get SAP Company object
        /// </summary>
        public Company GetCompany()
        {
            if (_company == null)
            {
                throw new InvalidOperationException("SAP connection not established. Call Connect() first.");
            }
            return _company;
        }

        /// <summary>
        /// Connect to SAP Business One
        /// </summary>
        public bool Connect(IntegrationConfig config)
        {
            try
            {
                _logger.LogInformation("Connecting to SAP Business One...");

                _company = new Company();
                _company.Server = config.SAPServer;
                _company.DbServerType = BoDataServerTypes.dst_MSSQL2019; // Adjust based on your DB version
                _company.CompanyDB = config.SAPDatabase;
                _company.UserName = config.SAPUsername;
                _company.Password = config.SAPPassword;
                _company.LicenseServer = config.SAPServer; // Adjust if different
                _company.UseTrusted = false;

                int result = _company.Connect();
                if (result == 0)
                {
                    _logger.LogInformation("Successfully connected to SAP Business One");
                    return true;
                }
                else
                {
                    string error = _company.GetLastErrorDescription();
                    _logger.LogError("Failed to connect to SAP Business One: {Error}", error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception while connecting to SAP Business One");
                return false;
            }
        }

        /// <summary>
        /// Test the connection
        /// </summary>
        public bool TestConnection()
        {
            try
            {
                if (_company == null)
                {
                    _logger.LogWarning("No active SAP connection");
                    return false;
                }

                // Try to get company info
                var companyInfo = _company.GetCompanyInfo();
                if (companyInfo != null)
                {
                    _logger.LogInformation("SAP connection test successful");
                    return true;
                }
                else
                {
                    _logger.LogWarning("SAP connection test failed - unable to get company info");
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during SAP connection test");
                return false;
            }
        }

        /// <summary>
        /// Disconnect from SAP Business One
        /// </summary>
        public void Disconnect()
        {
            try
            {
                if (_company != null)
                {
                    _company.Disconnect();
                    _logger.LogInformation("Disconnected from SAP Business One");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception while disconnecting from SAP Business One");
            }
        }

        /// <summary>
        /// Dispose resources
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    Disconnect();
                    
                    if (_company != null)
                    {
                        Marshal.ReleaseComObject(_company);
                        _company = null;
                    }
                }
                _disposed = true;
            }
        }

        ~SAPConnectionManager()
        {
            Dispose(false);
        }
    }
}
