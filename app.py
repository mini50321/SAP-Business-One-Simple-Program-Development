import os
import sys
import json
import time
import logging
import sqlite3
import threading
import requests
from datetime import datetime, timedelta
from flask import Flask, request, jsonify, send_file, render_template
import pandas as pd
import tempfile
import uuid
from functools import wraps

# Platform-specific imports
import platform
IS_WINDOWS = platform.system() == "Windows"

if IS_WINDOWS:
    try:
        import win32com.client
        import pythoncom
        SAP_AVAILABLE = True
    except ImportError:
        SAP_AVAILABLE = False
        print("Warning: pywin32 not available. SAP integration will use mock data.")
else:
    SAP_AVAILABLE = False
    print("Info: Running on non-Windows platform. SAP integration will use mock data.")

# Configure logging
logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(name)s - %(levelname)s - %(message)s',
    handlers=[
        logging.FileHandler("sap_integration.log"),
        logging.StreamHandler(sys.stdout)
    ]
)
logger = logging.getLogger("SAPIntegration")

# Configuration
API_KEY = "ABC"
API_BASE_URL = "https://quepagar.com/api/v1"
FREELANCER_ID = "YOUR_FREELANCER_ID"
DB_FILE = "sap_integration.db"
SYNC_INTERVAL_MINUTES = 5  # Default sync interval

app = Flask(__name__)

def require_api_key(f):
    @wraps(f)
    def decorated_function(*args, **kwargs):
        if request.headers.get('X-API-Key') != API_KEY and request.args.get('apikey') != API_KEY:
            return jsonify({"success": False, "error": "Invalid API key"}), 401
        return f(*args, **kwargs)
    return decorated_function

class SAPIntegration:
    def __init__(self):
        self.db_conn = sqlite3.connect(DB_FILE, check_same_thread=False)
        self.init_db()
        self.last_successful_sync = self.get_last_successful_sync()
        self.sap_company = None
        self.sap_connected = False
        
        if SAP_AVAILABLE and IS_WINDOWS:
            self.connect_to_sap()
        else:
            logger.info("SAP integration running in mock mode (non-Windows platform or pywin32 not available)")
        
    def connect_to_sap(self):
        """Connect to SAP Business One using DI API (Windows only)"""
        if not SAP_AVAILABLE or not IS_WINDOWS:
            logger.info("SAP connection not available on this platform")
            return False
            
        try:
            pythoncom.CoInitialize()
            self.sap_company = win32com.client.Dispatch("SAPbobsCOM.Company")
            self.sap_company.Server = os.getenv("SAP_SERVER", "localhost")
            self.sap_company.CompanyDB = os.getenv("SAP_COMPANY_DB", "SBODEMOUS")
            self.sap_company.UserName = os.getenv("SAP_USERNAME", "manager")
            self.sap_company.Password = os.getenv("SAP_PASSWORD", "1234")
            self.sap_company.DbServerType = int(os.getenv("SAP_DB_TYPE", "9"))  # 9 = MSSQL
            
            result = self.sap_company.Connect()
            if result != 0:
                error_msg = self.sap_company.GetLastErrorDescription()
                logger.error(f"SAP Connection Error: {error_msg}")
                return False
            logger.info("Successfully connected to SAP Business One")
            self.sap_connected = True
            return True
        except Exception as e:
            logger.error(f"Failed to connect to SAP: {str(e)}")
            return False
    
    def init_db(self):
        cursor = self.db_conn.cursor()
        
        cursor.execute('''
            CREATE TABLE IF NOT EXISTS affiliated_suppliers (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                supplier_code TEXT UNIQUE,
                supplier_name TEXT,
                tax_id TEXT,
                created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
            )
        ''')
        
        cursor.execute('''
            CREATE TABLE IF NOT EXISTS sync_history (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                sync_time TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                documents_sent INTEGER,
                success BOOLEAN,
                error_message TEXT
            )
        ''')
        
        cursor.execute('''
            CREATE TABLE IF NOT EXISTS sent_documents (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                document_type TEXT,
                serial_number TEXT UNIQUE,
                last_sent TIMESTAMP,
                success BOOLEAN
            )
        ''')
        
        cursor.execute('''
            CREATE TABLE IF NOT EXISTS settings (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                sync_interval INTEGER DEFAULT 5,
                last_modified TIMESTAMP DEFAULT CURRENT_TIMESTAMP
            )
        ''')
        
        # Initialize settings if not exists
        cursor.execute('SELECT COUNT(*) FROM settings')
        if cursor.fetchone()[0] == 0:
            cursor.execute('INSERT INTO settings (sync_interval) VALUES (?)', (SYNC_INTERVAL_MINUTES,))
            self.db_conn.commit()
        
        # Add some sample suppliers for testing on non-Windows platforms
        if not SAP_AVAILABLE or not IS_WINDOWS:
            sample_suppliers = [
                ('SUP001', 'Sample Supplier 1', '12345678901'),
                ('SUP002', 'Sample Supplier 2', '12345678902'),
                ('SUP003', 'Sample Supplier 3', '12345678903')
            ]
            
            for supplier_code, supplier_name, tax_id in sample_suppliers:
                try:
                    cursor.execute('INSERT INTO affiliated_suppliers (supplier_code, supplier_name, tax_id) VALUES (?, ?, ?)', 
                                  (supplier_code, supplier_name, tax_id))
                except sqlite3.IntegrityError:
                    pass  # Supplier already exists
            
            self.db_conn.commit()
        
    def get_last_successful_sync(self):
        cursor = self.db_conn.cursor()
        cursor.execute('SELECT sync_time FROM sync_history WHERE success = 1 ORDER BY sync_time DESC LIMIT 1')
        result = cursor.fetchone()
        return result[0] if result else None
    
    def get_sync_interval(self):
        cursor = self.db_conn.cursor()
        cursor.execute('SELECT sync_interval FROM settings ORDER BY id DESC LIMIT 1')
        result = cursor.fetchone()
        return result[0] if result else SYNC_INTERVAL_MINUTES
    
    def update_sync_interval(self, interval):
        cursor = self.db_conn.cursor()
        cursor.execute('INSERT INTO settings (sync_interval) VALUES (?)', (interval,))
        self.db_conn.commit()
        return True
    
    def add_affiliated_supplier(self, supplier_code, supplier_name, tax_id):
        cursor = self.db_conn.cursor()
        try:
            cursor.execute('INSERT INTO affiliated_suppliers (supplier_code, supplier_name, tax_id) VALUES (?, ?, ?)', 
                          (supplier_code, supplier_name, tax_id))
            self.db_conn.commit()
            return True
        except sqlite3.IntegrityError:
            logger.warning(f"Supplier {supplier_code} already exists")
            return False
    
    def remove_affiliated_supplier(self, supplier_code):
        cursor = self.db_conn.cursor()
        cursor.execute('DELETE FROM affiliated_suppliers WHERE supplier_code = ?', (supplier_code,))
        self.db_conn.commit()
        return cursor.rowcount > 0
    
    def get_affiliated_suppliers(self):
        cursor = self.db_conn.cursor()
        cursor.execute('SELECT supplier_code, supplier_name, tax_id FROM affiliated_suppliers ORDER BY supplier_name')
        suppliers = []
        for row in cursor.fetchall():
            suppliers.append({
                'supplier_code': row[0],
                'supplier_name': row[1],
                'tax_id': row[2]
            })
        return suppliers
    
    def import_suppliers_from_excel(self, file_path):
        try:
            df = pd.read_excel(file_path)
            imported_count = 0
            for _, row in df.iterrows():
                supplier_code = str(row.iloc[0]) if len(row) > 0 else f"SUP_{uuid.uuid4().hex[:8]}"
                supplier_name = str(row.iloc[1]) if len(row) > 1 else "Unknown Supplier"
                tax_id = str(row.iloc[2]) if len(row) > 2 else "00000000000"
                
                if self.add_affiliated_supplier(supplier_code, supplier_name, tax_id):
                    imported_count += 1
            return True, f"Imported {imported_count} suppliers"
        except Exception as e:
            return False, f"Error importing suppliers: {str(e)}"
    
    def get_api_token(self):
        try:
            response = requests.get(
                f"{API_BASE_URL}/token",
                params={"apikey": API_KEY},
                timeout=30
            )
            response.raise_for_status()
            return response.json().get("token")
        except Exception as e:
            logger.error(f"Error getting API token: {str(e)}")
            return None
    
    def get_company_tax_id(self):
        """Get the company's tax ID from SAP or return default"""
        if not SAP_AVAILABLE or not IS_WINDOWS or not self.sap_connected:
            return "20592433570"  # Default company tax ID for testing
            
        try:
            if not self.sap_company.Connected:
                self.connect_to_sap()
                
            recordset = win32com.client.Dispatch("SAPbobsCOM.Recordset")
            recordset.DoQuery("SELECT TaxIdNum FROM OADM")
            if not recordset.EoF:
                return recordset.Fields.Item("TaxIdNum").Value
            return "20592433570"  # Default if not found
        except Exception as e:
            logger.error(f"Error getting company tax ID: {str(e)}")
            return "20592433570"
    
    def get_supplier_tax_id(self, card_code):
        """Get supplier tax ID from SAP Business Partners or return default"""
        if not SAP_AVAILABLE or not IS_WINDOWS or not self.sap_connected:
            # Return a mock tax ID based on card code
            return f"205053296{hash(card_code) % 100:02d}"
            
        try:
            if not self.sap_company.Connected:
                self.connect_to_sap()
                
            recordset = win32com.client.Dispatch("SAPbobsCOM.Recordset")
            recordset.DoQuery(f"SELECT LicTradNum FROM OCRD WHERE CardCode = '{card_code}'")
            if not recordset.EoF:
                tax_id = recordset.Fields.Item("LicTradNum").Value
                return tax_id if tax_id else "00000000000"
            return "00000000000"
        except Exception as e:
            logger.error(f"Error getting supplier tax ID for {card_code}: {str(e)}")
            return "00000000000"
    
    def get_unpaid_invoices_from_sap(self, since_date=None):
        """Get unpaid invoices from SAP (Windows only)"""
        if not SAP_AVAILABLE or not IS_WINDOWS or not self.sap_connected:
            return []
            
        try:
            invoices = []
            affiliated_suppliers = self.get_affiliated_suppliers()
            
            if not affiliated_suppliers:
                logger.info("No affiliated suppliers found")
                return invoices
            
            # Connect to SAP if not connected
            if not self.sap_company or not self.sap_company.Connected:
                if not self.connect_to_sap():
                    logger.error("Cannot connect to SAP Business One")
                    return invoices
            
            # Get supplier codes
            supplier_codes = [s['supplier_code'] for s in affiliated_suppliers]
            supplier_codes_str = ",".join([f"'{code}'" for code in supplier_codes])
            
            # Build query to get unpaid invoices
            query = f"""
                SELECT 
                    T0.DocEntry, T0.DocNum, T0.CardCode, T0.CardName,
                    T0.DocDate, T0.TaxDate, T0.DocTotal, T0.VatSum,
                    T0.DocCur, T0.Comments, T0.DocStatus, T0.UpdateDate
                FROM OINV T0
                WHERE T0.DocStatus = 'O' 
                AND T0.CANCELED = 'N'
                AND T0.CardCode IN ({supplier_codes_str})
            """
            
            if since_date:
                query += f" AND T0.UpdateDate >= '{since_date}'"
            
            recordset = win32com.client.Dispatch("SAPbobsCOM.Recordset")
            recordset.DoQuery(query)
            
            company_tax_id = self.get_company_tax_id()
            
            while not recordset.EoF:
                card_code = recordset.Fields.Item("CardCode").Value
                supplier_tax_id = self.get_supplier_tax_id(card_code)
                
                invoice = {
                    "documentType": "INVOICE",
                    "serialNumber": recordset.Fields.Item("DocNum").Value,
                    "numDoc": recordset.Fields.Item("DocEntry").Value,
                    "buyerID": company_tax_id,
                    "issuerID": supplier_tax_id,
                    "issuerName": recordset.Fields.Item("CardName").Value,
                    "comment": recordset.Fields.Item("Comments").Value or f"Invoice {recordset.Fields.Item('DocNum').Value}",
                    "issueDate": recordset.Fields.Item("DocDate").Value.strftime("%Y-%m-%d") if hasattr(recordset.Fields.Item("DocDate").Value, 'strftime') else "2024-01-01",
                    "accountingDate": recordset.Fields.Item("TaxDate").Value.strftime("%Y-%m-%d") if hasattr(recordset.Fields.Item("TaxDate").Value, 'strftime') else "2024-01-01",
                    "currency": recordset.Fields.Item("DocCur").Value,
                    "amount": float(recordset.Fields.Item("DocTotal").Value) - float(recordset.Fields.Item("VatSum").Value),
                    "tax": float(recordset.Fields.Item("VatSum").Value),
                    "netIncome": float(recordset.Fields.Item("DocTotal").Value),
                    "deductions": 0.00,
                    "discounts": 0.00,
                    "netOutcome": float(recordset.Fields.Item("DocTotal").Value),
                    "payDateScheduled": None,
                    "payDateExecuted": None,
                    "dt_updated": datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
                    "amountPaid": 0,
                    "status": "PROGRAMMED",
                    "beneficiaryID": None,
                    "creditNotesSerials": [],
                    "compensations": [],
                    "freelancerId": FREELANCER_ID
                }
                invoices.append(invoice)
                recordset.MoveNext()
            
            return invoices
            
        except Exception as e:
            logger.error(f"Error getting invoices from SAP: {str(e)}")
            return []
    
    def get_unpaid_invoices(self, since_date=None):
        """Get unpaid invoices from SAP or generate sample data"""
        # Try to get real data from SAP first
        if SAP_AVAILABLE and IS_WINDOWS and self.sap_connected:
            sap_invoices = self.get_unpaid_invoices_from_sap(since_date)
            if sap_invoices:
                return sap_invoices
        
        # Fallback to sample data
        affiliated_suppliers = self.get_affiliated_suppliers()
        return self.get_sample_invoices(affiliated_suppliers)
    
    def get_sample_invoices(self, affiliated_suppliers):
        """Generate sample invoices for testing when SAP is not available"""
        invoices = []
        for i, supplier in enumerate(affiliated_suppliers):
            invoice = {
                "documentType": "INVOICE",
                "serialNumber": f"INV-{1000 + i}",
                "numDoc": f"6019870{i}",
                "buyerID": "20592433570",
                "issuerID": supplier['tax_id'],
                "issuerName": supplier['supplier_name'],
                "comment": f"Invoice from {supplier['supplier_name']}",
                "issueDate": "2024-01-15",
                "accountingDate": "2024-01-16",
                "currency": "USD",
                "amount": 1000.00 + (i * 500),
                "tax": 180.00 + (i * 90),
                "netIncome": 1180.00 + (i * 590),
                "deductions": 0.00,
                "discounts": 0.00,
                "netOutcome": 1180.00 + (i * 590),
                "payDateScheduled": None,
                "payDateExecuted": None,
                "dt_updated": datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
                "amountPaid": 0,
                "status": "PROGRAMMED",
                "beneficiaryID": None,
                "creditNotesSerials": [],
                "compensations": [],
                "freelancerId": FREELANCER_ID
            }
            invoices.append(invoice)
        return invoices
    
    def send_documents_to_api(self, documents):
        if not documents:
            return True, "No documents to send"
            
        token = self.get_api_token()
        if not token:
            return False, "Failed to get authentication token"
        
        try:
            headers = {
                "Authorization": f"Bearer {token}",
                "Content-Type": "application/json"
            }
            
            # Send the actual request to the API
            response = requests.post(
                f"{API_BASE_URL}/document",
                headers=headers,
                json=documents,
                timeout=60
            )
            
            if response.status_code == 200 and response.json().get("success", False):
                self.mark_documents_sent(documents)
                return True, f"Successfully sent {len(documents)} documents"
            else:
                error_msg = response.json().get("error", "Unknown error")
                return False, f"API error: {error_msg}"
                
        except Exception as e:
            return False, f"Error sending documents: {str(e)}"
    
    def mark_documents_sent(self, documents):
        cursor = self.db_conn.cursor()
        current_time = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
        
        for doc in documents:
            cursor.execute('INSERT OR REPLACE INTO sent_documents (document_type, serial_number, last_sent, success) VALUES (?, ?, ?, ?)', 
                          (doc['documentType'], doc['serialNumber'], current_time, True))
        
        cursor.execute('INSERT INTO sync_history (documents_sent, success) VALUES (?, ?)', 
                      (len(documents), True))
        
        self.db_conn.commit()
        self.last_successful_sync = current_time
    
    def sync_documents(self):
        logger.info("Starting document sync")
        
        documents = self.get_unpaid_invoices(self.last_successful_sync)
        
        if not documents:
            logger.info("No documents to sync")
            return
        
        success, message = self.send_documents_to_api(documents)
        
        if not success:
            logger.error(f"Sync failed: {message}")
            cursor = self.db_conn.cursor()
            cursor.execute('INSERT INTO sync_history (documents_sent, success, error_message) VALUES (?, ?, ?)', 
                          (len(documents), False, message))
            self.db_conn.commit()
        else:
            logger.info(f"Sync completed: {message}")
    
    def get_documents_by_ids(self, document_ids):
        # Try to get real documents from SAP first
        if SAP_AVAILABLE and IS_WINDOWS and self.sap_connected:
            try:
                if self.sap_company and self.sap_company.Connected:
                    documents = []
                    for doc_id in document_ids:
                        # Query SAP for the specific document
                        recordset = win32com.client.Dispatch("SAPbobsCOM.Recordset")
                        recordset.DoQuery(f"SELECT * FROM OINV WHERE DocNum = '{doc_id}'")
                        
                        if not recordset.EoF:
                            card_code = recordset.Fields.Item("CardCode").Value
                            supplier_tax_id = self.get_supplier_tax_id(card_code)
                            company_tax_id = self.get_company_tax_id()
                            
                            document = {
                                "documentType": "INVOICE",
                                "serialNumber": recordset.Fields.Item("DocNum").Value,
                                "numDoc": recordset.Fields.Item("DocEntry").Value,
                                "buyerID": company_tax_id,
                                "issuerID": supplier_tax_id,
                                "issuerName": recordset.Fields.Item("CardName").Value,
                                "comment": recordset.Fields.Item("Comments").Value or f"Invoice {doc_id}",
                                "issueDate": recordset.Fields.Item("DocDate").Value.strftime("%Y-%m-%d") if hasattr(recordset.Fields.Item("DocDate").Value, 'strftime') else "2024-01-01",
                                "accountingDate": recordset.Fields.Item("TaxDate").Value.strftime("%Y-%m-%d") if hasattr(recordset.Fields.Item("TaxDate").Value, 'strftime') else "2024-01-01",
                                "currency": recordset.Fields.Item("DocCur").Value,
                                "amount": float(recordset.Fields.Item("DocTotal").Value) - float(recordset.Fields.Item("VatSum").Value),
                                "tax": float(recordset.Fields.Item("VatSum").Value),
                                "netIncome": float(recordset.Fields.Item("DocTotal").Value),
                                "deductions": 0.00,
                                "discounts": 0.00,
                                "netOutcome": float(recordset.Fields.Item("DocTotal").Value),
                                "payDateScheduled": None,
                                "payDateExecuted": None,
                                "dt_updated": datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
                                "amountPaid": 0,
                                "status": "PROGRAMMED",
                                "beneficiaryID": None,
                                "creditNotesSerials": [],
                                "compensations": [],
                                "freelancerId": FREELANCER_ID
                            }
                            documents.append(document)
                    
                    if documents:
                        return documents
            except Exception as e:
                logger.error(f"Error getting documents from SAP: {str(e)}")
        
        # Fallback to sample data
        documents = []
        for i, doc_id in enumerate(document_ids):
            document = {
                "documentType": "INVOICE",
                "serialNumber": doc_id,
                "numDoc": f"6019870{i}",
                "buyerID": "20592433570",
                "issuerID": "20505329687",
                "issuerName": f"Supplier for {doc_id}",
                "comment": f"Invoice {doc_id}",
                "issueDate": "2024-01-15",
                "accountingDate": "2024-01-16",
                "currency": "USD",
                "amount": 1000.00 + (i * 100),
                "tax": 180.00 + (i * 18),
                "netIncome": 1180.00 + (i * 118),
                "deductions": 0.00,
                "discounts": 0.00,
                "netOutcome": 1180.00 + (i * 118),
                "payDateScheduled": None,
                "payDateExecuted": None,
                "dt_updated": datetime.now().strftime("%Y-%m-%d %H:%M:%S"),
                "amountPaid": 0,
                "status": "PROGRAMMED",
                "beneficiaryID": None,
                "creditNotesSerials": [],
                "compensations": [],
                "freelancerId": FREELANCER_ID
            }
            documents.append(document)
        
        return documents

    def get_sync_history(self, limit=10):
        cursor = self.db_conn.cursor()
        cursor.execute('''
            SELECT sync_time, documents_sent, success, error_message 
            FROM sync_history 
            ORDER BY sync_time DESC 
            LIMIT ?
        ''', (limit,))
        
        history = []
        for row in cursor.fetchall():
            history.append({
                'sync_time': row[0],
                'documents_sent': row[1],
                'success': bool(row[2]),
                'error_message': row[3]
            })
        return history

# Initialize the SAP integration
sap_integration = SAPIntegration()

# Web Routes
@app.route('/')
def index():
    return render_template('index.html')

@app.route('/api/status')
@require_api_key
def api_status():
    suppliers = sap_integration.get_affiliated_suppliers()
    sync_history = sap_integration.get_sync_history(5)
    last_sync = sap_integration.last_successful_sync
    
    return jsonify({
        "status": "active",
        "platform": platform.system(),
        "sap_available": SAP_AVAILABLE,
        "sap_connected": sap_integration.sap_connected if SAP_AVAILABLE else False,
        "suppliers_count": len(suppliers),
        "last_successful_sync": last_sync,
        "sync_interval": sap_integration.get_sync_interval(),
        "recent_syncs": sync_history
    })

@app.route('/api/token', methods=['GET'])
def get_token():
    api_key = request.args.get('apikey')
    if api_key == API_KEY:
        token = f"token_{int(time.time())}"
        return jsonify({"success": True, "token": token})
    else:
        return jsonify({"success": False, "error": "Invalid API key"}), 401

@app.route('/api/queryDocuments', methods=['POST'])
@require_api_key
def query_documents():
    try:
        data = request.get_json()
        if not data:
            return jsonify({"success": False, "error": "JSON body required"}), 400
            
        if 'documentIds' not in data:
            return jsonify({"success": False, "error": "documentIds array required"}), 400
        
        document_ids = data['documentIds']
        if not isinstance(document_ids, list):
            return jsonify({"success": False, "error": "documentIds must be an array"}), 400
        
        documents = sap_integration.get_documents_by_ids(document_ids)
        return jsonify({"success": True, "documents": documents})
    except Exception as e:
        return jsonify({"success": False, "error": str(e)}), 500

@app.route('/api/suppliers', methods=['GET', 'POST', 'DELETE'])
@require_api_key
def manage_suppliers():
    try:
        if request.method == 'GET':
            suppliers = sap_integration.get_affiliated_suppliers()
            return jsonify({"success": True, "suppliers": suppliers, "count": len(suppliers)})
        
        elif request.method == 'POST':
            data = request.get_json()
            if not data:
                return jsonify({"success": False, "error": "JSON body required"}), 400
                
            if 'supplier_code' not in data or 'supplier_name' not in data or 'tax_id' not in data:
                return jsonify({"success": False, "error": "Missing required fields: supplier_code, supplier_name, tax_id"}), 400
            
            success = sap_integration.add_affiliated_supplier(
                data['supplier_code'],
                data['supplier_name'],
                data['tax_id']
            )
            
            if success:
                return jsonify({"success": True, "message": "Supplier added successfully"})
            else:
                return jsonify({"success": False, "error": "Supplier already exists"}), 400
        
        elif request.method == 'DELETE':
            data = request.get_json()
            if not data:
                return jsonify({"success": False, "error": "JSON body required"}), 400
                
            if 'supplier_code' not in data:
                return jsonify({"success": False, "error": "Supplier code required"}), 400
            
            success = sap_integration.remove_affiliated_supplier(data['supplier_code'])
            
            if success:
                return jsonify({"success": True, "message": "Supplier removed successfully"})
            else:
                return jsonify({"success": False, "error": "Supplier not found"}), 404
    except Exception as e:
        return jsonify({"success": False, "error": str(e)}), 500

@app.route('/api/importSuppliers', methods=['POST'])
@require_api_key
def import_suppliers():
    try:
        if 'file' not in request.files:
            return jsonify({"success": False, "error": "No file provided"}), 400
        
        file = request.files['file']
        if file.filename == '':
            return jsonify({"success": False, "error": "No file selected"}), 400
        
        if not (file.filename.endswith('.xlsx') or file.filename.endswith('.xls')):
            return jsonify({"success": False, "error": "Only Excel files are supported"}), 400
        
        # Create a temporary file
        temp_dir = tempfile.gettempdir()
        temp_path = os.path.join(temp_dir, f"upload_{uuid.uuid4().hex}.xlsx")
        file.save(temp_path)
        
        success, message = sap_integration.import_suppliers_from_excel(temp_path)
        
        # Clean up
        try:
            os.remove(temp_path)
        except:
            pass
        
        if success:
            return jsonify({"success": True, "message": message})
        else:
            return jsonify({"success": False, "error": message}), 400
    except Exception as e:
        return jsonify({"success": False, "error": str(e)}), 500

@app.route('/api/sampleFile', methods=['GET'])
@require_api_key
def get_sample_file():
    """Generate a sample Excel file for testing"""
    try:
        # Create sample data
        data = {
            'supplier_code': ['SUP100', 'SUP101', 'SUP102'],
            'supplier_name': ['Supplier 100', 'Supplier 101', 'Supplier 102'],
            'tax_id': ['12345678903', '12345678904', '12345678905']
        }
        
        df = pd.DataFrame(data)
        sample_path = os.path.join(tempfile.gettempdir(), 'sample_suppliers.xlsx')
        df.to_excel(sample_path, index=False)
        
        return send_file(sample_path, as_attachment=True, download_name='sample_suppliers.xlsx')
    except Exception as e:
        return jsonify({"success": False, "error": str(e)}), 500

@app.route('/api/settings/sync-interval', methods=['GET', 'POST'])
@require_api_key
def manage_sync_interval():
    try:
        if request.method == 'GET':
            interval = sap_integration.get_sync_interval()
            return jsonify({"success": True, "sync_interval": interval})
        
        elif request.method == 'POST':
            data = request.get_json()
            if not data or 'interval' not in data:
                return jsonify({"success": False, "error": "Interval value required"}), 400
                
            interval = int(data['interval'])
            if interval < 1 or interval > 1440:  # Between 1 minute and 24 hours
                return jsonify({"success": False, "error": "Interval must be between 1 and 1440 minutes"}), 400
            
            success = sap_integration.update_sync_interval(interval)
            if success:
                return jsonify({"success": True, "message": f"Sync interval updated to {interval} minutes"})
            else:
                return jsonify({"success": False, "error": "Failed to update sync interval"}), 500
    except Exception as e:
        return jsonify({"success": False, "error": str(e)}), 500

@app.route('/api/manual-sync', methods=['POST'])
@require_api_key
def manual_sync():
    try:
        sap_integration.sync_documents()
        return jsonify({"success": True, "message": "Manual sync initiated"})
    except Exception as e:
        return jsonify({"success": False, "error": str(e)}), 500

def cron_job():
    """Background job to sync documents periodically"""
    while True:
        try:
            interval = sap_integration.get_sync_interval()
            sap_integration.sync_documents()
            time.sleep(interval * 60)
        except Exception as e:
            logger.error(f"Error in cron job: {str(e)}")
            time.sleep(60)  # Wait a minute before retrying if error occurs

if __name__ == "__main__":
    # Create templates directory if it doesn't exist
    if not os.path.exists('templates'):
        os.makedirs('templates')
        print("Created templates directory")
    
    # Start cron job in background
    cron_thread = threading.Thread(target=cron_job, daemon=True)
    cron_thread.start()
    
    print("Starting SAP Business One Integration API...")
    print(f"Platform: {platform.system()}")
    print(f"SAP Available: {SAP_AVAILABLE}")
    if not SAP_AVAILABLE:
        print("Note: Running in mock mode - sample data will be used instead of real SAP data")
    print("Available endpoints:")
    print("  GET  / - Web interface")
    print("  GET  /api/status - API status")
    print("  GET  /api/token?apikey=ABC - Get authentication token")
    print("  POST /api/queryDocuments - Query documents by IDs")
    print("  GET  /api/suppliers - List all suppliers")
    print("  POST /api/suppliers - Add a new supplier")
    print("  DELETE /api/suppliers - Remove a supplier")
    print("  POST /api/importSuppliers - Import suppliers from Excel")
    print("  GET  /api/sampleFile - Download sample Excel file")
    print("  GET|POST /api/settings/sync-interval - Get/Set sync interval")
    print("  POST /api/manual-sync - Trigger manual sync")
    print("\nServer running on http://127.0.0.1:5000")
    
    app.run(host='0.0.0.0', port=5000, debug=True, use_reloader=False)