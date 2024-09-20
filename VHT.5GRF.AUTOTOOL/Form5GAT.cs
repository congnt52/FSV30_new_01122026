using _5GAutoTool.Measurements;
using Keysight.KtM941xEx;
//using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using System.Xml.Linq;
using static System.Net.Mime.MediaTypeNames;
using Application = System.Windows.Forms.Application;
using Excel = Microsoft.Office.Interop.Excel;
using Image = System.Drawing.Image;
using Series = System.Windows.Forms.DataVisualization.Charting.Series;

namespace _5GAutoTool
{
    /// <summary>
    /// Giao diện chính Tool đo kiểm tự động
    /// </summary>
    [Guid("5BB4EA84-AD3E-4597-8A47-4D996AC0D3F2")]
    public partial class Form5GAT : Form
    {
        public LogAdapter log;
        public Form5GAT()
        {
            InitializeComponent();
            //create log first
            log = new LogAdapter(lvwLog, this);
            log.setInstance(log);

            BBU = new BBU(this);
            RRU = new RRU(this);
            VSA = new VSA(this);
            VSG1 = new VSG(this);
            VSG2 = new VSG(this);
            VSG3 = new VSG(this);
            PS = new PowerSensor(this);
            rfSwitch1 = new RFSwitch(this);
            rfSwitch2 = new RFSwitch(this);
            rfSwitch3 = new RFSwitch(this);
            Measurement = new Measurements1(this);

            frmVSA = new SetupVSA(this);
            frmVSG = new SetupVSG(this);
            frmRFSwitch = new SetupRFSwitch(this);
            frmAttenuator = new SetupAttenuator();
            frmBBU = new SetupBBU(this);
            frmRRU = new SetupRRU(this);
            frmISFreqRange = new ISFreqRange(this);
            frmDuplicateFile = new DuplicateFile(this);
            frmCreateATTFile = new CreateATTFiles(this);
            // Initialize the Timer to check Device Connection
            connectionCheckTimer = new Timer();
            connectionCheckTimer.Interval = 60000; // 1 minute interval
            connectionCheckTimer.Tick += ConnectionCheckTimer_Tick;
            instruments = new List<IInstrument>();

            //define treeview icon
            imageList.Images.Clear();
            imageList.Images.Add("TestPlan", Image.FromFile(Path.Combine(System.Windows.Forms.Application.StartupPath, "Images", "TestPlan.png")));
            imageList.Images.Add("Na", Image.FromFile(Path.Combine(System.Windows.Forms.Application.StartupPath, "Images", "Na.png")));
            imageList.Images.Add("Running", Image.FromFile(Path.Combine(System.Windows.Forms.Application.StartupPath, "Images", "Running.png")));
            imageList.Images.Add("Pending", Image.FromFile(Path.Combine(System.Windows.Forms.Application.StartupPath, "Images", "Pending.png")));
            imageList.Images.Add("Passed", Image.FromFile(Path.Combine(System.Windows.Forms.Application.StartupPath, "Images", "Passed.png")));
            imageList.Images.Add("Failed", Image.FromFile(Path.Combine(System.Windows.Forms.Application.StartupPath, "Images", "Failed.png")));
            trvTestCases.ImageList = imageList;
            TestcasePending = new List<TestcaseNode>();
            testingPortList = new List<int>();

            // Khai báo backgroundWorker
            measurementBackgroundWorker = new BackgroundWorker();
            measurementBackgroundWorker.WorkerSupportsCancellation = true; // cho phep dung tien trinh
            measurementBackgroundWorker.WorkerReportsProgress = true; // cho phep bao cao tien trinh
            measurementBackgroundWorker.DoWork += measurementBackgroundWorker_DoWork;
            measurementBackgroundWorker.RunWorkerCompleted += measurementBackgroundWorker_Completed;

        }

        #region Declare variable
        //Khai báo biến\
        public BBU BBU;
        public RRU RRU;
        public VSA VSA;
        public VSG VSG1, VSG2, VSG3;
        public PowerSensor PS;
        Measurements1 Measurement;
        public RFSwitch rfSwitch1, rfSwitch2, rfSwitch3;
        public string ProcessInfo;

        //Frame
        SetupVSA frmVSA;
        SetupVSG frmVSG;
        SetupAttenuator frmAttenuator;
        SetupRFSwitch frmRFSwitch;
        SetupBBU frmBBU;
        SetupRRU frmRRU;
        ISFreqRange frmISFreqRange;
        DuplicateFile frmDuplicateFile;
        CreateATTFiles frmCreateATTFile;
        private Timer connectionCheckTimer;
        List<IInstrument> instruments;
        public BackgroundWorker measurementBackgroundWorker;
        UploadFIle uploadtoServer = new UploadFIle();

        //info thong tin cac bai do
        public DateTime now = DateTime.Now;
        public string testCase = null; //testCase name: "Downlink"; "Uplink"
        public string specName = null; //Specification  Abbreviation. Ex: Prat, ACLR, SEM....
        public double channelBWLower; // Channel bandwidth Lower Edge
        public double channelBWUpper; // Channel bandwidth Upper Edge
        public double deltaFoobValue = 60;
        public string RruType;

        //CONFIGURATION
        string setFrequency, setPower, setBandwidth;
        string instrBBU, ipBBU, userBBU, passBBU;
        public string RruSerial = ""; // thông tin RRU
        bool[] setPort = new bool[32];   //kiểm tra lại khai báo mảng này
        List<int> testingPortList;
        string fileReport = "";

        string[] getSN = new string[6];
        string[] readSN = new string[6];
        Result getresult;
        string pass = "PASS";
        string fail = "FAIL";
        string error = "ERROR";
        string taetmp = "ERROR";

        //INSTRUMENT
        string statusVSA = "";
        string statusVSG1 = "";
        string statusVSG2 = "";
        string statusVSG3 = "";
        string statusRFS = "";
        string statusRRU = "";
        string statusBBU = "";
        string ipVSA, ipRFS1, ipRFS2, ipRFS3, ipRRU, ipVSG1, ipVSG2, ipVSG3;
        string[] arrAttDL = new string[32];
        string[] arrAttUL = new string[32];
        string attIMD = "", attIMD1 = "";
        string attOnOff = "";
        string testingMode = "TX";


        string rfs1Ax, rfs2Ax, rfs3Ax;

        //TreeView_Cac bai do
        string[,] loadExcelClause = new string[50, 25];
        string[,] measClause = new string[50, 25];
        string[,] submeasClause = new string[50, 30];
        int numbersubmeasClause = 0;
        int numberMeasClause = 0; // số bài đo đã chọn
        int numberPortChecked = 0; // số Port đã chọn
        int count = 0; // số mục đã đo;
        int time = 0;
        DateTime timeStep;
        TimeSpan tactTime;
        //string beginningTime = "";
        string endingTime = "";
        //Data_Cac bai do 
        // data downlink
        string[,] dataCalibTx = new string[32, 5];
        string[,] dataPout = new string[32, 3];  // 8 port || 0 Result, 1 Testing Time, 2 Read Value.
        string[,] dataOBW = new string[32, 3];
        string[,,] dataACLR = new string[32, 2, 3];
        string[,,] dataSEM = new string[32, 2, 5];
        string[,,] dataEVM = new string[32, 6, 3];
        string[,,] dataFreqErr = new string[32, 6, 3];
        string[,] dataTotalDR = new string[32, 3];
        string[,] dataTXSUPR = new string[32, 7]; // 8 port || 0 Result, 1 testing time, 2 read value 1, 3 read value 2, 4 read value 3, 5 read value 4, 6 read value 5
        string[,] dataOnOffPower = new string[32, 3];
        string[,] dataTransient = new string[32, 3];
        string[,] dataTAE = new string[32, 3];
        List<SpuriousRange> spurRanges;
        //TestCaseTreeView testCaseTreeView;

        // data uplink
        string[] dataCalibRx = new string[5];
        string[,] dataPsen = new string[32, 4];     // 8 port || 0 PASS/FAIL, 1 testing time, 2 throughPut, 3 Testing Power
        string[,] dataDR = new string[32, 4];       // 8 port || 0 PASS/FAIL, 1 testing time, 2 throughPut, 3 Testing Power
        string[,] dataICS = new string[32, 4];  // 8 port  || 0 PASS/FAIL, 1 testing time, 2 throughPut, 3 Testing Power
        string[,,] dataACS = new string[32, 2, 4];  // 8 port  || 0 PASS/FAIL, 1 testing time, 2 throughPut, 3 Testing Power
        string[,,] dataINB = new string[32, 2, 4];  // 8 port  || 0 PASS/FAIL, 1 testing time, 2 throughPut, 3 Testing Power
        string[,,] dataNBB = new string[32, 2, 4];  // 8 port  || 0 PASS/FAIL, 1 testing time, 2 throughPut, 3 Testing Power
        string[,,] dataOBB = new string[32, 2, 4];  // 8 port  || 0 PASS/FAIL, 1 testing time, 2 throughPut, 3 Testing Power
        string[,] dataRXSUPR = new string[32, 5];
        string[,,,] dataRXIMD = new string[2, 32, 2, 4];
        public List<double[]> ListISFreqRange = new List<double[]>(); //25.3.2024 - List luu lai cac dai nhieu cho bai out of band Co-location

        // flag event
        bool clearFlag = false;
        public bool OOBexcludeColocationRange; //27.3.2024 - option for OOB measurement
        #endregion
        public string directionPathTemplate = @"C:\test3gpp\OQC\32T32R10W\templates\";
        public string directionPathLogs = @"C:\test3gpp\OQC\32T32R10W\logs\";
        public string directionPathResults = @"C:\test3gpp\OQC\32T32R10W\results\";
        public string portMappingFile = @"C:\test3gpp\OQC\32T32R10W\templates\AntennaPort_Mapping.xlsx"; //Port Mapping - Redhat


        //khai bao thu muc / duong dan chua cac file CSV suy hao
        public string rruCSVFilePathTX = @"C:\test3gpp\Configurations\LossConfig\Transmitters\Txn";
        public string rruCSVFilePathIMDTX = @"C:\test3gpp\Configurations\LossConfig\Transmitters\TxIntermodulations";
        public string rruCSVFilePathOnOff = @"C:\test3gpp\Configurations\LossConfig\Transmitters\OnOffpowers";
        public string wsCSVFilePathRX = @"C:\test3gpp\Configurations\LossConfig\Receivers\Wantedsignal";
        public string isCSVFilePathRX = @"C:\test3gpp\Configurations\LossConfig\Receivers\Interfersignal";
        public string cwCSVFilePathRX = @"C:\test3gpp\Configurations\LossConfig\Receivers\Cwsignal";
        public string RXspurFilePath = @"C:\test3gpp\Configurations\LossConfig\Receivers\RXSpurious";
        public PortMapping currPort = new PortMapping();
        public List<PortMapping> portMappings = new List<PortMapping>();
        public List<TestcaseNode> TestcaseNodes = new List<TestcaseNode>();
        string treeViewName = "root";
        ImageList imageList = new ImageList();
        List<TestcaseNode> TestcasePending;


        #region button event cick
        string ruIP = "192.168.120.3";
        string ruUser = "root";
        string ruPW = "root";
        bool ruConflag = false;
        private void btnStart_Click(object sender, EventArgs e)
        {
            //Reading device information
            ProgressLabel("Reading Measurement Parameter...");
            RruSerial = txtRRUSerial.Text;
            
            frmBBU.infor(out instrBBU, out ipBBU, out port, out userBBU, out passBBU);

            //Step 1 Login BBU
            ProgressLabel($"Logging in to OAM: {ipBBU}");
            BBU.loginOAM(ipBBU, port, out flagConnectedtoOAM);
            if (flagConnectedtoOAM)
            {
                LogText($@"Socket connected to {ipBBU}", LogLevel.SUCCESS);
            }

            //Checking input validation
            ProgressLabel($"Validating RRU Serial in combobox...");
            if (RruSerial.Contains("RU") || RruSerial.Contains("AIO")) //&& rruSerial.Length == 10
            {
                Config();
                TestcasePending = GetTestcasesByStatus(TestcaseNodes, TestcaseStatus.Pending);                
                if (TestcasePending.Count > 0 && testingPortList.Count >= 0)
                {
                    if (clearFlag)
                    {
                        DialogResult deleteResult = MessageBox.Show("Xóa dữ liệu hiển thị trên màn hình ?", "Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (deleteResult == DialogResult.Yes)
                        {
                            ClearResult();
                        }
                        clearFlag = false;
                    }
                    RruSerial = txtRRUSerial.Text;
                    if (measurementBackgroundWorker.IsBusy)
                    {
                        measurementBackgroundWorker.CancelAsync();
                        measurementBackgroundWorker.RunWorkerAsync();
                    }
                    else
                    {
                        measurementBackgroundWorker.RunWorkerAsync();

                    }
                    timerProcess.Start();
                    connectionCheckTimer.Start();
                    btnStop.Enabled = true;
                    //calculate Progressbar
                    UpdateProgressBar(0);
                    //add instrument list
                    AddInstrumenttoList();
                }
                //TODO: Code cu
                //if (numberMeasClause != 0 && numberPortChecked != 0)
                //{
                //    if (clearFlag)
                //    {
                //        DialogResult deleteResult = MessageBox.Show("Xóa dữ liệu hiển thị trên màn hình ?", "Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                //        if (deleteResult == DialogResult.Yes)
                //        {
                //            ClearResult();
                //        }
                //        clearFlag = false;
                //    }
                //    RruSerial = txtRRUSerial.Text;
                //    if (measurementBackgroundWorker.IsBusy)
                //    {
                //        measurementBackgroundWorker.CancelAsync();
                //        measurementBackgroundWorker.RunWorkerAsync();
                //    }
                //    else
                //    {
                //        measurementBackgroundWorker.RunWorkerAsync();

                //    }
                //    timerProcess.Start();
                //    connectionCheckTimer.Start();
                //    btnStop.Enabled = true;
                //    prgLoad_ValueChange(numberPortChecked * numberMeasClause, 0);
                //    //add instrument list
                //    addInstrumenttoList();
                //}
                //else
                //{
                //    MessageBox.Show("Chưa chọn port hoặc chỉ tiêu cần đo", "Thông báo", MessageBoxButtons.OK);
                //}
            }
            else
            {
                DialogResult deleteResult = MessageBox.Show("Mã Scan sai định dạng hoặc đang bỏ trống");
                txtRRUSerial.Text = "";
            }
        }

        private void ChangeTestcaseNodeStatus(string tcName, TestcaseStatus status)
        {
            TestcaseNode nodeInList = TestcaseNodes.FirstOrDefault(n => n.Text == tcName);
            if (nodeInList != null)
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => nodeInList.Status = status));
                }
                else
                {
                    nodeInList.Status = status;
                }
                //nodeInList.SetNodeProperties();
                UpdateToTreeView();
            }
        }
        private void ChangeTestcaseNodeStatus(TestcaseNode tc, TestcaseStatus status)
        {
            if(TestcaseNodes.Contains(tc))
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() => tc.Status = status));
                }
                else
                {
                    tc.Status = status;
                }
                //nodeInList.SetNodeProperties();
                UpdateToTreeView();
            }
        }
        public void btnStop_Click(object sender, EventArgs e)
        {
            BBU.StopProcess();
            clearFlag = true;
            if (measurementBackgroundWorker.IsBusy == true)
            {
                measurementBackgroundWorker.CancelAsync();
                Console.WriteLine("Measurement has been Stopped! Please wait until running task completed........");
                lblStatusProgress_TextChanged("Đang dừng");
            }
            timerProcess.Stop();
            btnConnect_Enable();
            instruments.Clear();
        }
        bool rfsFlagconnect = false, rruSync = false, duSync = false, sync = false, statusConnection = false, flagConnectedtoOAM = false;
        int port = 1970, portRFS = 0;
        string manufacturerVSA = "", instrVSA = "", modelVSA = "", serialVSA = "";
        private void btnConnect_Click(object sender, EventArgs e)
        {
            frmBBU.infor(out instrBBU, out ipBBU, out port, out userBBU, out passBBU);
            BBU.loginOAM(ipBBU, port, out flagConnectedtoOAM);
            while (RruType == "8T8R")
            {
                BBU.TDDMODE("CALIB");
                break;
            }
            BBU.CHG_RRU_POWER(int.Parse(txtPWR.Text));
            if (flagConnectedtoOAM)
            {
                LogText($@"Socket connected to {ipBBU}", LogLevel.SUCCESS);
                BBU.StopProcess();
                lblStatusProgress.Text = "Đã đồng bộ";
                btnConnect.Enabled = false;
                //int sync_cpri = BBU.check_CPRI_SYNC();
                //if (sync_cpri == 1)
                //{
                //    lblStatusProgress.Text = "Chưa đồng bộ";
                //}
                //else
                //{

                //    lblStatusProgress.Text = "Đã đồng bộ";
                //    btnConnect.Enabled = false;
                //}
            }
            else
            {
                lblStatusProgress.Text = "Chưa đồng bộ";
                LogText("Connection refuse: Please run !!" + "\n" + "/nr_sw/running/scripts/sw_start.sh)", LogLevel.WARN);
            }
            if (testingMode == "TX")
            {
                frmVSA.info(out instrVSA, out ipVSA);
                if (manufacturerVSA == "")
                {
                    VSAConnection(ipVSA, "*IDN?", instrVSA, out manufacturerVSA, out modelVSA, out serialVSA);
                    if (manufacturerVSA == "Rohde&Schwarz") { frmVSA.statusConnection(manufacturerVSA, modelVSA, serialVSA); }
                    else if (manufacturerVSA == "Agilent Technologies") { frmVSA.statusConnection(manufacturerVSA, modelVSA, serialVSA); }
                    else if (manufacturerVSA == "Keysight Technologies") { frmVSA.statusConnection(manufacturerVSA, modelVSA, serialVSA); }
                }
            }
            else if (testingMode == "RX")
            {

            }
        }

        private void btnAttenuator_Click(object sender, EventArgs e)
        {
            frmAttenuator.ShowDialog();
        }
        #endregion
        public void ClearResult()
        {
            lvwResult.Items.Clear();
            prgLoad_ValueChange(1000, 0);
            timerProcess.Stop();
            time = 0;
            TimeSpan timeCount = TimeSpan.FromSeconds(time);
            lblRuntime.Text = timeCount.ToString();
            //TODO: xoa chart 21.2.2024
            chart1.Series.Clear();

            // xoa gia tri o mang cu

            dataCalibTx = new string[32, 5];
            dataPout = new string[32, 3];  // 8 port || 0 Result, 1 Testing Time, 2 Read Value.
            dataOBW = new string[32, 3];
            dataACLR = new string[32, 2, 3];
            dataSEM = new string[32, 2, 5];
            dataEVM = new string[32, 6, 3];
            dataFreqErr = new string[32, 6, 3];
            dataTotalDR = new string[32, 3];
            dataTXSUPR = new string[32, 7];

            dataPsen = new string[32, 4];     // 8 port || 0 PASS/FAIL, 1 testing time, 2 throughPut, 3 Testing Power
            dataDR = new string[32, 4];       // 8 port || 0 power, 1 PASS/FAIL, 2 tp
            dataICS = new string[32, 4];  // 8 port  || 0 lower , 1 upper || 0 power, 1 PASS/FAIL, 2 tp
            dataACS = new string[32, 2, 4];  // 8 port  || 0 lower , 1 upper || 0 power, 1 PASS/FAIL, 2 tp
            dataINB = new string[32, 2, 4];  // 8 port  || 0 lower , 1 upper || 0 power, 1 PASS/FAIL, 2 tp
            dataNBB = new string[32, 2, 4];  // 8 port  || 0 lower , 1 upper || 0 power, 1 PASS/FAIL, 2 tp
            dataOBB = new string[32, 2, 4];  // 8 port  || 0 lower , 1 upper || 0 power, 1 PASS/FAIL, 2 tp
            dataRXSUPR = new string[32, 5];
            dataRXIMD = new string[2, 32, 2, 4];

            //clear TestcaseNodes status but still keep Parameters
            ResetTestcaseNodesStatus();
            UpdateToTreeView();
        }
        public void Config()
        {
            ProgressLabel($"Configuring measurement parameters...");
            btnStart.Enabled = true;
            timerProcess.Stop();
            time = 0;
            numberMeasClause = 0;
            numberPortChecked = 0;
            prgLoad_ValueChange(1000, 0);
            VSA.RRUinfo(RruSerial);

            //Reseting measurement process parameters
            ProgressLabel($"Reseting process parameters...");
            Measurement.Reset();
            TimeSpan timeCount = TimeSpan.FromSeconds(time);
            lblRuntime.Text = timeCount.ToString();
            setFrequency = Convert.ToString((double.Parse(txtFrequency.Text) * 1e6));    // chuyen doi frequency tu MHz sang Hz
            setPower = txtPWR.Text;

            setBandwidth = textBandwidth.Text;
            //send value to RRU Properties
            double.TryParse(setFrequency, out RRU.SetFrequencyValue);
            double.TryParse(txtPower.Text, out RRU.SetPowerLevel);
            double.TryParse(setBandwidth, out RRU.SetBandWidth);

            //20.2.2024 - bandwidth edges - depend on setFrequency => n41 or n78 (tam thoi, do chua co cai dat tu giao dien)
            if (RRU.SetFrequencyValue >= 2496e6 & RRU.SetFrequencyValue <= 2690e6)
            {
                RRU.ChannelBWBottom = 2500e6; // kenh n41;
                RRU.ChannelBWTop = 2690e6; // kenh n41; tam thoi
            }
            else if (RRU.SetFrequencyValue >= 3600e6 & RRU.SetFrequencyValue <= 3800e6)
            {
                RRU.ChannelBWBottom = 3600e6; // kenh n78;
                RRU.ChannelBWTop = 3800e6; // kenh n78; tam thoi
            }

            channelBWLower = RRU.ChannelBWBottom;
            channelBWUpper = RRU.ChannelBWTop;
            RRU.Serial = RruSerial;
            //Collecting List of Testing Port
            ProgressLabel($"Collecting List of Testing Port...");
            testingPortList.Clear();
            for (int i = 0; i < setPort.Length; i++)
            {                
                string chkPortIndex = "chkPort" + (i + 1);
                CheckBox checkbox = (CheckBox)this.Controls.Find(chkPortIndex, true)[0];
                setPort[i] = checkbox.Checked;
                if (checkbox.Checked)
                {
                    numberPortChecked++;
                    //26.5.2024 - update cho phan redhat
                    testingPortList.Add(i + 1); //add port  (i + 1) to list of testing port
                }
            }
            LogText($"Testing Ports List: {string.Join(", ",testingPortList)}");
            //Setup RF switches system
            ProgressLabel($"Setting RF switches system...");
            frmRFSwitch.RFSwitchSetup(out rfs1Ax, out rfs2Ax, out rfs3Ax);            
        }


        // Loading Progress Bar
        public void prgLoad_ValueChange(int max, int value)
        {
            ProgressBar status = proLoad;
            status.Invoke(new MethodInvoker(delegate ()
            {
                if (value <= max)
                {
                    proLoad.Maximum = max;
                    proLoad.Minimum = 0;
                    proLoad.Value = value;
                }
                else
                {
                    value = 0;
                };
                ProgressLabel($"Completed task:{value/max}%");
            }));
        }
        private void lblStatusProgress_TextChanged(string text)
        {
            Label status = lblStatusProgress;
            status.Invoke(new MethodInvoker(delegate ()
            {
                lblStatusProgress.Text = text;
            }));
        }
        private void txtSerial_TextChanged(string text)
        {
            Label status = lblStatusProgress;
            status.Invoke(new MethodInvoker(delegate ()
            {
                txtRRUSerial.Text = text;
            }));
        }
        private void btnConnect_Enable()
        {
            Button status = btnConnect;
            status.Invoke(new MethodInvoker(delegate ()
            {
                btnConnect.Enabled = true;
            }));
        }
        private void chkAllPort_CheckedChanged(object sender, EventArgs e)
        {
            for (int i = 0; i < 32; i++)  // Loop from chkPort1->8
            {
                string chkboxIndex = "chkPort" + (i + 1);
                CheckBox checkbox = (CheckBox)this.Controls.Find(chkboxIndex, true)[0];
                checkbox.Checked = chkALL.Checked;
            }
        }
        //==========================================================================

        //++++++++++++++++++++ TOOLSTRIP MENU ITEMS ++++++++++++++++++++++++++++++++

        // File -> Load
        //
        private void LoadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string filename = directionPathTemplate + "OQC_DL_SETUP_3GPP.xlsx";
            clTmp.Text = "NRTM";
            testingMode = "TX";
            OpenFileData(filename);
        }
        private void tsmUL_Click(object sender, EventArgs e)
        {
            string filename = directionPathTemplate + "OQC_UL_SETUP_3GPP.xlsx";
            clTmp.Text = "ThroughPut";
            testingMode = "RX";
            portMappingFromExcel(portMappingFile);
            OpenFileData(filename);
        }

        private void ExitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        //
        // INSTRUMENT -> VSA

        private void VSAToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmVSA.flagConn(statusVSA);
            frmVSA.ShowDialog();
            frmVSA.StatusConnection(out ipVSA, out statusVSA);
        }
        //
        // INSTRUMENT -> VSG
        //
        private void VSGToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmVSG.flagConn1(statusVSG1);
            frmVSG.flagConn2(statusVSG2);
            frmVSG.flagConn3(statusVSG3);
            frmVSG.ShowDialog();
            frmVSG.StatusConnection1(out ipVSG1, out statusVSG1);
            frmVSG.StatusConnection2(out ipVSG2, out statusVSG2);
            frmVSG.StatusConnection3(out ipVSG3, out statusVSG3);
        }
        //
        // INSTRUMENT -> RFSWITCH
        //
        private void RFSwitchToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmRFSwitch.ShowDialog();
            //  frmRFSwitch.StatusConnection(out ipRFS, out statusRFS);
        }
        //
        // INSTRUMENT -> ATTENUATOR
        //
        private void AttenuatorToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmAttenuator.ShowDialog();
        }
        private void HelpToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // mở file theo đường dẫn
            string filename = directionPathTemplate + "Autotool_manual.doc";
            // Check if file exists
            if (!File.Exists(filename))
            {
                MessageBox.Show("File does not exist.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Process.Start(filename);
        }
        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++

        //================= TREEVIEW FUNCTION ================================
        public void OpenFileData(string filename)
        {
            CreateTreeViewFromExcel(filename);
        }
        public void CreateTreeViewFromExcel(string filePath)
        {
            PopulateTestcaseNodesFromExcel(filePath);
            UpdateToTreeView(true);
        }

        private void PopulateTestcaseNodesFromExcel(string filePath)
        {
            var testcaseNodes = new List<TestcaseNode>();
            Excel.Application excelApp = null;
            Excel.Workbook workbook = null;
            Excel.Worksheet worksheet = null;

            ProgressLabel($"Opening file: {filePath}");
            try
            {
                excelApp = new Excel.Application();
                workbook = excelApp.Workbooks.Open(filePath);

                if (workbook.Sheets.Count == 0)
                {
                    MessageBox.Show("No sheets in the workbook.");
                    LogText($"No sheets in the workbook {filePath}", LogLevel.ERROR);
                    return;
                }

                worksheet = (Excel.Worksheet)workbook.Sheets[1];
                Excel.Range usedRange = worksheet.UsedRange;
                treeViewName = usedRange.Cells[2, 1].Value?.ToString() ?? "Root";
                int headerCount = usedRange.Columns.Count;
                string[] headers = new string[headerCount];
                for (int i = 1; i <= headerCount; i++)
                {
                    headers[i - 1] = usedRange.Cells[1, i].Value?.ToString() ?? string.Empty;
                }

                var nodeDictionary = new Dictionary<int, TestcaseNode>(); // Dictionary to keep nodes by their level

                for (int row = 3; row <= usedRange.Rows.Count; row++)
                {
                    string nodeName = worksheet.Cells[row, 1].Value?.ToString();
                    if (string.IsNullOrEmpty(nodeName)) continue;

                    int level = nodeName.TakeWhile(c => c == '+').Count();
                    string trimmedNodeName = nodeName.TrimStart('+').Trim();

                    TestcaseNode testcaseNode = new TestcaseNode(trimmedNodeName);

                    for (int col = 2; col <= headerCount; col++)
                    {
                        testcaseNode.Parameters.Columns.Add(headers[col - 1]);
                    }

                    DataRow rowTable = testcaseNode.Parameters.NewRow();
                    for (int col = 2; col <= headerCount; col++)
                    {
                        rowTable[col - 2] = usedRange.Cells[row, col].Value?.ToString() ?? string.Empty;
                    }
                    testcaseNode.Parameters.Rows.Add(rowTable);
                    testcaseNode.Checked = true; //checkbox status

                    // Add the node to the list and dictionary
                    if (level == 1)
                    {
                        testcaseNodes.Add(testcaseNode);
                    }
                    else if (nodeDictionary.TryGetValue(level - 1, out TestcaseNode parentNode))
                    {
                        parentNode.Nodes.Add(testcaseNode);
                    }

                    nodeDictionary[level] = testcaseNode;
                }
                //update to TestcaseNodes
                TestcaseNodes = testcaseNodes;
                ProgressLabel($"Create Testcases List from file, done!");
                foreach(TestcaseNode tc in testcaseNodes)
                {
                    LogText($"+ {tc.Text}");
                    if(tc.Nodes.Count > 0)
                    {
                        foreach(TestcaseNode node in tc.Nodes)
                        {
                            LogText($"+ {node.Text}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading Excel data: " + ex.Message);
                LogText($"Loading Excel file: {filePath} FAIL! {ex.Message}", LogLevel.ERROR);
            }
            finally
            {
                if (worksheet != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(worksheet);
                if (workbook != null)
                {
                    workbook.Close(false);
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook);
                }
                if (excelApp != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(excelApp);
            }

        }
        public void UpdateFromTreeView(TreeView trvw)
        {
            ProgressLabel($"Updating status from Treeview...");
            foreach (TreeNode trvwNode in trvw.Nodes)
            {
                UpdateFromTreeView(trvwNode);
            }

        }

        private void UpdateFromTreeView(TreeNode trvwNode, bool isStartup = false)
        {
            if (trvwNode.Tag is TestcaseNode tcsNode)
            {
                TestcaseNode nodeInList = TestcaseNodes.FirstOrDefault(n => n.Name == tcsNode.Name);
                if (nodeInList != null)
                {
                    nodeInList.Checked = trvwNode.Checked;
                    //Log($"{nodeInList.Name}: check = {nodeInList.Checked}");
                    if (nodeInList.Checked && nodeInList.Status == TestcaseStatus.Na)
                    {
                        nodeInList.Status = TestcaseStatus.Pending;
                        //nodeInList.UpdateProperties();
                    }
                    else if (!nodeInList.Checked && nodeInList.Status == TestcaseStatus.Pending)
                    {
                        nodeInList.Status = TestcaseStatus.Na;
                        //nodeInList.UpdateProperties();
                    }

                }
            }
            //update chidren nodes
            foreach (TreeNode child in trvwNode.Nodes)
            {
                UpdateFromTreeView(child);
            }

        }

        public void ShowNodeProperties(TestcaseNode tcs)
        {
            LogText($"{tcs.Text}: checked = {tcs.Checked} Status = {tcs.Status} Color = {tcs.ForeColor} Image = {tcs.ImageKey}");
            if (tcs.Nodes.Count > 0)
            {
                foreach (TestcaseNode node in tcs.Nodes)
                {
                    ShowNodeProperties(node);
                }
            }

        }

        private void UpdateToTreeView(bool isStartup = false)
        {
            ProgressLabel($"Updating to Treeview...");
            if (trvTestCases.InvokeRequired)
            {
                // We're on a different thread, invoke the update on the UI thread
                trvTestCases.Invoke(new Action(() => UpdateToTreeView(isStartup)));
            }
            else
            {
                trvTestCases.BeginUpdate();

                trvTestCases.Nodes.Clear();
                trvTestCases.ImageList = imageList;
                var rootNode = new TreeNode(treeViewName)
                {
                    Checked = true,
                    ImageKey = "TestPlan",
                    SelectedImageKey = "TestPlan",
                };
                trvTestCases.Nodes.Add(rootNode);

                // Add nodes to the TreeView
                foreach (TestcaseNode node in TestcaseNodes)
                {
                    AddNodeToTreeView(node, rootNode, isStartup);
                }

                if (trvTestCases.Nodes.Count > 0)
                {
                    //trvTestCases.Nodes[0].Checked = true;
                    trvTestCases.Nodes[0].EnsureVisible();
                    trvTestCases.ExpandAll();
                }

                trvTestCases.EndUpdate();
                ProgressLabel($"Updating to Treeview... => DONE!");
            }
            
        }

        public void UpdateNodeStatusToTreeView(TreeNode trvwNode)
        {

            TestcaseNode nodeInList = TestcaseNodes.FirstOrDefault(n => n.Text == trvwNode.Text);
            if (nodeInList != null)
            {
                trvwNode.Checked = nodeInList.Checked;
                trvwNode.ForeColor = nodeInList.ForeColor;
                trvwNode.ImageKey = nodeInList.ImageKey;
                trvwNode.SelectedImageKey = nodeInList.SelectedImageKey;
            }
            if (trvwNode.Nodes.Count > 0)
            {
                foreach (TreeNode node in trvwNode.Nodes)
                {
                    UpdateNodeStatusToTreeView(node);
                }
            }
        }

        public void UpdateNodeStatusToTreeView(TestcaseNode tcs, TreeNode tree)
        {
            foreach(TreeNode node in tree.Nodes)
            {
                if (node.Tag==tcs)
                {
                    node.Checked = tcs.Checked;
                    node.ForeColor = tcs.ForeColor;
                    node.ImageKey = tcs.ImageKey;
                    node.SelectedImageKey=tcs.SelectedImageKey;
                }
                if(node.Nodes.Count > 0)
                {
                    foreach(TreeNode n in node.Nodes)
                    {
                        UpdateNodeStatusToTreeView(tcs, n);
                    }
                }
            }
        }

        private void AddNodeToTreeView(TestcaseNode testcaseNode, TreeNode parentNode, bool isStartup)
        {
            ProgressLabel($"Adding Testcases Node to Treeview...");
            var treeNode = new TreeNode(testcaseNode.Text)
            {
                Tag = testcaseNode,
                Checked = testcaseNode.Checked,
                ForeColor = testcaseNode.ForeColor,
                ImageKey = testcaseNode.ImageKey,
                SelectedImageKey = testcaseNode.SelectedImageKey,
            };
            if (isStartup)
            {
                treeNode.ImageKey = "Pending";
                treeNode.SelectedImageKey = treeNode.ImageKey;
            }
            parentNode.Nodes.Add(treeNode);
            foreach (TestcaseNode node in testcaseNode.Nodes)
            {
                AddNodeToTreeView(node, treeNode, isStartup);
            }
            ProgressLabel($"Adding Testcases Node to Treeview..., DONE!");
        }
        public void GetNodesProperties(TreeNode tc)
        {
            if (tc.Tag is TestcaseNode tcsNode)
            {
                TestcaseNode nodeInList = TestcaseNodes.FirstOrDefault(n => n.Name == tcsNode.Name);
                if (nodeInList != null)
                {
                    // nodeInList.UpdateProperties();
                }
            }
        }
        private List<TreeNode> GetCheckedNodes(TreeNodeCollection nodes)
        {
            ProgressLabel($"Collecting Testcases Checked Node...");
            List<TreeNode> checkedNodes = new List<TreeNode>();

            foreach (TreeNode node in nodes)
            {
                if (node.Checked)
                {
                    checkedNodes.Add(node);
                }

                // Recursive call for child nodes
                if (node.Nodes.Count > 0)
                {
                    checkedNodes.AddRange(GetCheckedNodes(node.Nodes));
                }
            }
            return checkedNodes;
        }


        //Print Parameters
        private void PrintParamsToConsole(TestcaseNode node)
        {
            //data table 
            PrintDataTable(node.Parameters);
            if (node.Nodes.Count > 0)
            {
                foreach (TestcaseNode node2 in node.Nodes) { PrintParamsToConsole(node2); }
            }
        }
        public static void PrintDataTable(System.Data.DataTable table)
        {
            if (table == null || table.Columns.Count == 0)
            {
                Console.WriteLine("The DataTable is empty.");
                return;
            }

            // Print column headers
            foreach (DataColumn column in table.Columns)
            {
                Console.Write($"{column.ColumnName,-10}");
            }
            Console.WriteLine();

            // Print rows
            foreach (DataRow row in table.Rows)
            {
                foreach (var item in row.ItemArray)
                {
                    Console.Write($"{item,-20}");
                }
                Console.WriteLine();
            }
        }

        private void PrintTestcaseNodeParamsToLog(TestcaseNode tcs)
        {
            if (tcs.Parameters == null || tcs.Parameters.Columns.Count == 0)
            {
                LogText($"[{tcs.Text}]The Parameters DataTable is empty.");
                return;
            }
            LogText($"[{tcs.Text}] DataTable: ");
            var headers = new List<string>(tcs.Parameters.Columns.Cast<DataColumn>().Select(x => x.ColumnName).ToList());
            //var rowData = tcs.Parameters.Rows.Cast<string[]>().ToList();
            var rowData = new List<string[]>();

            foreach (DataRow row in tcs.Parameters.Rows)
            {
                // Convert each DataRow to a string array
                var rowValues = row.ItemArray.Select(item => item?.ToString()).ToArray();
                rowData.Add(rowValues);
            }
            PrintTable(headers, rowData); 
        }
        private string ReadValueByHeader(DataTable dt, string headerName, int rowIndex = 0)
        {
            string strVal = "";

            // Check if DataTable is not null and contains the specified column
            if (dt != null && dt.Columns.Contains(headerName))
            {
                try
                {
                    // Check if the row index is within bounds
                    if (rowIndex >= 0 && rowIndex < dt.Rows.Count)
                    {
                        //var value = dt.Rows[rowIndex][headerName];
                        //strVal = value != DBNull.Value ? value.ToString() : string.Empty; // Handle DBNull
                        strVal = dt.Rows[rowIndex][headerName].ToString();
                    }
                    else
                    {
                        LogText($"Cannot get value in DataTable! Row index {rowIndex} is out of range.", LogLevel.ERROR);
                    }
                }
                catch (Exception e)
                {
                    LogText($"Error accessing DataTable: {e.Message}", LogLevel.ERROR);
                }
            }
            else
            {
                LogText($"Cannot get value in DataTable! Column {headerName} not found!", LogLevel.ERROR);
            }

            return strVal;
        }

        private List<TestcaseNode> GetTestcasesByStatus(List<TestcaseNode> tcs, TestcaseStatus stt)
        {
            List < TestcaseNode > lst = new List < TestcaseNode >();
            foreach(TestcaseNode node in tcs)
            {
                if(node.Status == stt)
                {
                   lst.Add(node);
                }  
            }
            return lst;
        }
        private void ResetTestcaseNodesStatus()
        {
            ProgressLabel($"Reseting Testcases Status...");
            foreach (TestcaseNode node in TestcaseNodes)
            {
                if(node.Status != TestcaseStatus.Na)
                {
                    node.ResetStatus();
                }
            }
        }
        //==========================================================================

        //++++++++++++++++++++ TREVIEW MENU ITEMS ++++++++++++++++++++++++++++++++

        void trvTestCases_AfterCheck(object sender, TreeViewEventArgs e)
        {
            //interaction check/uncheck
            if (e.Action != TreeViewAction.Unknown)
            {
                NodeCheckChange(e.Node);
                if (e.Node.Nodes.Count > 0)
                {
                    this.CheckAllChildNodes(e.Node, e.Node.Checked);
                }
                SelectParents(e.Node, e.Node.Checked);

                //UpdateToTreeView();
                UpdateNodeStatusToTreeView(e.Node);                
                //ShowTestcaseNodesProperties();
            }
        }

        //
        //CheckAllChildNodes
        //
        private void CheckAllChildNodes(TreeNode treeNode, bool nodeChecked)
        {
            foreach (TreeNode node in treeNode.Nodes)
            {
                node.Checked = nodeChecked;
                NodeCheckChange(node);                
                if (node.Nodes.Count > 0)
                {
                    // If the current node has child nodes, call the CheckAllChildsNodes method recursively.
                    this.CheckAllChildNodes(node, nodeChecked);
                }
            }
        }

        private void NodeCheckChange(TreeNode trvNode)
        {
            TestcaseNode nodeInList = TestcaseNodes.FirstOrDefault(n => n.Text == trvNode.Text);
            if (nodeInList != null)
            {
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action(() =>
                    {
                        nodeInList.Checked = trvNode.Checked;
                        if (nodeInList.Checked && nodeInList.Status == TestcaseStatus.Na)
                        {
                            nodeInList.Status = TestcaseStatus.Pending;
                        }
                        else if (!nodeInList.Checked && nodeInList.Status == TestcaseStatus.Pending)
                        {
                            nodeInList.Status = TestcaseStatus.Na;
                        }
                    }));
                }
                else
                {
                    nodeInList.Checked = trvNode.Checked;
                    if (nodeInList.Checked && nodeInList.Status == TestcaseStatus.Na)
                    {
                        nodeInList.Status = TestcaseStatus.Pending;
                    }
                    else if (!nodeInList.Checked && nodeInList.Status == TestcaseStatus.Pending)
                    {
                        nodeInList.Status = TestcaseStatus.Na;
                    }
                }
                //LogText($"[TestcaseNodes]{nodeInList.Text}: Change status to {nodeInList.Status}");
            }
        }
        private void NodeCheckChange()
        {
            foreach (TreeNode node in trvTestCases.Nodes)
            {
                TestcaseNode tc = node as TestcaseNode;
                TestcaseNode nodeInList = TestcaseNodes.FirstOrDefault(n => n.Tag == tc);
                if (nodeInList != null)
                {
                    nodeInList.Checked = node.Checked;
                    if (nodeInList.Checked && nodeInList.Status == TestcaseStatus.Na)
                    {
                        nodeInList.Status = TestcaseStatus.Pending;
                    }
                    else if (!nodeInList.Checked && nodeInList.Status == TestcaseStatus.Pending)
                    {
                        nodeInList.Status = TestcaseStatus.Na;
                    }
                }
            }
            //// Update the node's status in the list based on the checked state of the TreeNode
            //TestcaseNode nodeInList = testCaseTreeView.TestcaseNodes.FirstOrDefault(n => n.Name == node.Name);
            //if (nodeInList != null)
            //{
            //    nodeInList.Checked = node.Checked;
            //    nodeInList.Status = node.Checked ? TestcaseStatus.Pending : TestcaseStatus.Na;
            //    //LogText($"{nodeInList.Name}:Checked = {nodeInList.Checked}\tStatus = {nodeInList.Status}");
            //}
        }

        //
        //SelectParents
        //
        private void SelectParents(TreeNode node, Boolean isChecked)
        {
            var parent = node.Parent;

            if (parent == null)
                return;
            if (!isChecked && HasCheckedNode(parent))
                return;
            parent.Checked = isChecked;
            SelectParents(parent, isChecked);
        }
        //
        //HasCheckedNode
        private bool HasCheckedNode(TreeNode node)
        {
            return node.Nodes.Cast<TreeNode>().Any(n => n.Checked);
        }

        #region Testing Log functions
        //Export result to HTML file
        public void ExporttoHtml()
        {
            try
            {
                string directoryPath = @"C:\test3gpp\OQC\32T32R10W\results\htmlfile";
                if (testingMode == "TX")
                {
                    directoryPath = directionPathResults + "Downlink" + "\\" + DateTime.Now.ToString("ddMMyyyy");
                }
                else
                {
                    directoryPath = directionPathResults + "Uplink" + "\\" + DateTime.Now.ToString("ddMMyyyy");
                }
                string filename = RruSerial.Trim() + "_PERFORMANCE-TEST_" + DateTime.Now.ToString("HHmm") + "_" + DateTime.Now.ToString("ddMMyyyy");
                DirectoryInfo directory = new DirectoryInfo(directoryPath);
                directory.Create();
                string resultFile = System.IO.Path.Combine(directoryPath, filename);
                resultFile = resultFile + ".html";
                StringBuilder strHTMLBuilder = new StringBuilder();
                strHTMLBuilder.Append("<html >");
                strHTMLBuilder.Append("<head >");
                strHTMLBuilder.Append("<body >");
                strHTMLBuilder.Append("<table border='1px' cellpadding='1' cellspacing='1' bgcolor='lightyellow' style='font-family:Garamond; font-size:smaller'>");
                strHTMLBuilder.Append("<tr >");
                lvwResult.Invoke(new MethodInvoker(delegate ()
                {
                    foreach (ColumnHeader ch in lvwResult.Columns)
                    {
                        strHTMLBuilder.Append("<td >");
                        strHTMLBuilder.Append(ch.Text);
                        strHTMLBuilder.Append("</td>");
                    }
                    foreach (ListViewItem lvi in lvwResult.Items)
                    {
                        strHTMLBuilder.Append("<tr >");
                        foreach (ListViewItem.ListViewSubItem lvs in lvi.SubItems)
                        {
                            strHTMLBuilder.Append("<td >");
                            strHTMLBuilder.Append(lvs.Text);
                            strHTMLBuilder.Append("</td>");
                        }
                        strHTMLBuilder.Append("</tr>");
                    }
                }));
                strHTMLBuilder.Append("</tr>");
                strHTMLBuilder.Append("</table>");
                strHTMLBuilder.Append("</body>");
                strHTMLBuilder.Append("</head>");
                strHTMLBuilder.Append("</html>");
                string htmltext = strHTMLBuilder.ToString();
                System.IO.File.WriteAllText(resultFile, htmltext);
            }
            catch (Exception e)
            {
                LogText("Export to HTML: FAIL! " + e.Message, LogLevel.ERROR );

            }
        }
        public void ExportReport()
        {
            try
            {
                string flagPassFail = pass;
                for (int i = 0; i < 32; i++)
                {
                    if (dataPout[i, 0] == fail) { flagPassFail = fail; };
                    if (dataOBW[i, 0] == fail) { flagPassFail = fail; };
                    if (dataACLR[i, 0, 0] == fail) { flagPassFail = fail; };
                    if (dataACLR[i, 1, 0] == fail) { flagPassFail = fail; };
                    if (dataTotalDR[i, 0] == fail) { flagPassFail = fail; };
                    if (dataSEM[i, 0, 0] == fail) { flagPassFail = fail; };
                    if (dataSEM[i, 1, 0] == fail) { flagPassFail = fail; };
                    if (dataTXSUPR[i, 0] == fail) { flagPassFail = fail; };
                    for (int j = 0; j < 6; j++)
                    {
                        if (dataEVM[i, j, 0] == fail) { flagPassFail = fail; };
                        if (dataFreqErr[i, j, 0] == fail) { flagPassFail = fail; };
                    }

                    if (dataPsen[i, 0] == fail) { flagPassFail = fail; };
                    if (dataDR[i, 0] == fail) { flagPassFail = fail; };
                    if (dataACS[i, 0, 0] == fail) { flagPassFail = fail; };
                    if (dataINB[i, 0, 0] == fail) { flagPassFail = fail; };
                    if (dataNBB[i, 0, 0] == fail) { flagPassFail = fail; };
                    if (dataOBB[i, 0, 0] == fail) { flagPassFail = fail; };
                    if (dataICS[i, 0] == fail) { flagPassFail = fail; };
                    if (dataRXIMD[0, i, 0, 0] == fail) { flagPassFail = fail; };
                    if (dataRXIMD[1, i, 0, 0] == fail) { flagPassFail = fail; };
                }
                RruSerial = txtRRUSerial.Text;
                string resultFile = "";
                string filename = "";
                string time = DateTime.Now.ToString("ddMMyyyy");
                string directoryPath = @"C:\test3gpp\OQC\32T32R10W\Report";
                DirectoryInfo directory = new DirectoryInfo(directoryPath);
                directory.Create();
                filename = RruSerial.Trim() + "_PERFORMANCE-TEST_" + DateTime.Now.ToString("HHmm") + "_" + time + "_" + flagPassFail;
                resultFile = System.IO.Path.Combine(directoryPath, filename);
                resultFile = resultFile + ".xlsx";
                if (!File.Exists(resultFile))
                {
                    System.IO.File.Copy(@"C:\test3gpp\OQC\32T32R10W\Templates\MRU32T32R_Report_Template_v1_update.xlsx", resultFile);
                }
                // Set curor as hoursglass
                //Cursor.Current = Cursors.WaitCursor;
                Application.UseWaitCursor = true; //09.1.2024
                Excel.Application xlApp = new Excel.Application();
                Excel.Workbook xlWorkbook = xlApp.Workbooks.Open(resultFile);
                Excel._Worksheet worksheet5 = xlWorkbook.Sheets[5]; //worksheet TXRESULT
                Excel._Worksheet worksheet6 = xlWorkbook.Sheets[6]; //worksheet RXRESULT
                Excel.Range xlRange = worksheet5.UsedRange;
                xlApp.Visible = false;
                xlApp.UserControl = false;
                if (testingMode == "TX")
                {
                    for (int i = 0; i < 32; i++)
                    {
                        // Mang data[i,j]
                        // switch(j)
                        // j = 0 PASS/FAIL
                        // j = 1 Time
                        //j = 2 Result
                        //dataPout
                        worksheet5.Cells[i + 1, 5] = dataPout[i, 2];
                        worksheet5.Cells[i + 1, 8] = dataPout[i, 1];
                        worksheet5.Cells[i + 1, 9] = dataPout[i, 0];

                        //dataOBW
                        worksheet5.Cells[i + 33, 5] = dataOBW[i, 2];
                        worksheet5.Cells[i + 33, 8] = dataOBW[i, 1];
                        worksheet5.Cells[i + 33, 9] = dataOBW[i, 0];

                        //dataACLR
                        worksheet5.Cells[i + 65, 5] = dataACLR[i, 0, 2];
                        worksheet5.Cells[i + 65, 8] = dataACLR[i, 0, 1];
                        worksheet5.Cells[i + 65, 9] = dataACLR[i, 0, 0];

                        worksheet5.Cells[i + 97, 5] = dataACLR[i, 1, 2];
                        worksheet5.Cells[i + 97, 8] = dataACLR[i, 1, 1];
                        worksheet5.Cells[i + 97, 9] = dataACLR[i, 1, 0];

                        //dataOBUE
                        worksheet5.Cells[i + 129, 5] = dataSEM[i, 0, 2];
                        worksheet5.Cells[i + 129, 8] = dataSEM[i, 0, 1];
                        worksheet5.Cells[i + 129, 9] = dataSEM[i, 0, 0];

                        worksheet5.Cells[i + 161, 5] = dataSEM[i, 1, 2];
                        worksheet5.Cells[i + 161, 8] = dataSEM[i, 1, 1];
                        worksheet5.Cells[i + 161, 9] = dataSEM[i, 1, 0];

                        //dataEVM
                        for (int j = 0; j < 6; j++)
                        {
                            worksheet5.Cells[i + 193 + 32 * j, 5] = dataEVM[i, j, 2];
                            worksheet5.Cells[i + 193 + 32 * j, 8] = dataEVM[i, j, 1];
                            worksheet5.Cells[i + 193 + 32 * j, 9] = dataEVM[i, j, 0];
                        }

                        //dataFreqError
                        for (int j = 0; j < 6; j++)
                        {
                            worksheet5.Cells[i + 385 + 32 * j, 5] = dataFreqErr[i, j, 2];
                            worksheet5.Cells[i + 385 + 32 * j, 8] = dataFreqErr[i, j, 1];
                            worksheet5.Cells[i + 385 + 32 * j, 9] = dataFreqErr[i, j, 0];
                        }

                        //DataDynamic
                        worksheet5.Cells[i + 577, 5] = dataTotalDR[i, 2];
                        worksheet5.Cells[i + 577, 8] = dataTotalDR[i, 1];
                        worksheet5.Cells[i + 577, 9] = dataTotalDR[i, 0];

                        //DataOnOffPower
                        worksheet5.Cells[i + 609, 5] = dataOnOffPower[i, 2];
                        worksheet5.Cells[i + 609, 8] = dataOnOffPower[i, 1];
                        worksheet5.Cells[i + 609, 9] = dataOnOffPower[i, 0];

                        //DataOnOffTransient
                        worksheet5.Cells[i + 641, 5] = dataTransient[i, 2];
                        worksheet5.Cells[i + 641, 8] = dataTransient[i, 1];
                        worksheet5.Cells[i + 641, 9] = dataTransient[i, 0];

                        //DataTAE
                        worksheet5.Cells[i + 673, 5] = dataTAE[i, 2];
                        worksheet5.Cells[i + 673, 8] = dataTAE[i, 1];
                        worksheet5.Cells[i + 673, 9] = dataTAE[i, 0];
                        //DataSpurious
                        //DataIMD
                    }
                }

                else if (testingMode == "RX")
                {
                    for (int i = 0; i < 32; i++)
                    {
                        // Data Psen
                        //worksheet6.Cells[i + 272, 11] = dataPsen[i, 3];
                        //worksheet6.Cells[i + 272, 14] = dataPsen[i, 2];
                        //// Data Dynamic range 
                        //worksheet6.Cells[i + 280, 11] = dataDR[i, 3];
                        //worksheet6.Cells[i + 280, 14] = dataDR[i, 2];
                        //// Data ACS 
                        //worksheet6.Cells[i + 288, 11] = dataACS[i, 0, 3];
                        //worksheet6.Cells[i + 288, 14] = dataACS[i, 0, 2];
                        //// Data In band blocking
                        //worksheet6.Cells[i + 296, 11] = dataINB[i, 0, 3];
                        //worksheet6.Cells[i + 296, 14] = dataINB[i, 0, 2];
                        //// Data Narrow band blocking 
                        //worksheet6.Cells[i + 304, 11] = dataNBB[i, 0, 3];
                        //worksheet6.Cells[i + 304, 14] = dataNBB[i, 0, 2];
                        //// Data out of band blocking
                        //worksheet6.Cells[i + 312, 11] = dataOBB[i, 0, 3];
                        //worksheet6.Cells[i + 312, 14] = dataOBB[i, 0, 2];
                        // Data Receiver S
                        //worksheetx.Cells[67 + i, 7 - j] = dataICS[i, j];
                        // Data Gen IMD colum 76
                        // worksheetx.Cells[76 + i, 7 - j] = dataRXIMD[0, i, 0, j];
                        // Data Narrowband IMD colum 85
                        //worksheetx.Cells[85 + i, 7 - j] = dataRXIMD[1, i, 0, j];


                    }
                }

                //
                xlWorkbook.Save();
                Console.WriteLine(resultFile);

                //cleanup
                GC.Collect();
                GC.WaitForPendingFinalizers();

                // release com object to fully kill excel process running in the backgound
                Marshal.ReleaseComObject(xlRange);
                Marshal.ReleaseComObject(worksheet5);

                //close and release
                xlWorkbook.Close();
                Marshal.ReleaseComObject(xlWorkbook);

                //quit and release
                xlApp.Quit();
                Marshal.ReleaseComObject(xlApp);

                //Set cursor as default arrow
                //Cursor.Current = Cursors.Default;
                Application.UseWaitCursor = false;  //09.1.2024                
                lblStatusProgress_TextChanged("Kết quả đo: " + flagPassFail);
                //uploadtoServer.Send(testingMode, resultFile);
            }
            catch (Exception e)
            {
                LogText("Export report: FAIL! " + e.Message, LogLevel.ERROR);
                lblStatusProgress_TextChanged("Save Results: FAIL");
            }
        }
        private void exportToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ExportListView();
        }
        public void ExportListView()
        {
            try
            {
                string resultFile = "", filename;
                string directoryPath = @"C:\test3gpp\OQC\32T32R10W\results";
                if (testingMode == "TX")
                {
                    directoryPath = directionPathResults + "Downlink" + "\\" + DateTime.Now.ToString("ddMMyyyy");
                }
                else
                {
                    directoryPath = directionPathResults + "Uplink" + "\\" + DateTime.Now.ToString("ddMMyyyy");
                }
                filename = RruSerial.Trim() + "_PERFORMANCE-TEST_" + DateTime.Now.ToString("HHmm") + "_" + DateTime.Now.ToString("ddMMyyyy");
                DirectoryInfo directory;
                directory = new DirectoryInfo(directoryPath);
                directory.Create();
                resultFile = System.IO.Path.Combine(directoryPath, filename);
                resultFile = resultFile + ".xlsx";
                //Cursor.Current = Cursors.WaitCursor;
                Application.UseWaitCursor = true; //09.01.2024
                Excel.Application xlApp = new Excel.Application();
                xlApp.Visible = false;
                xlApp.DisplayAlerts = false;
                xlApp.UserControl = false;
                Excel.Workbook xlWorkbook = xlApp.Workbooks.Add(Type.Missing);
                Excel._Worksheet workSheet1 = xlWorkbook.Sheets[1];
                workSheet1 = (Excel._Worksheet)xlWorkbook.ActiveSheet;
                Excel.Range xlRange = workSheet1.UsedRange;
                workSheet1.Name = "sheet1";

                int i = 1;
                int j = 2;
                foreach (ColumnHeader ch in lvwResult.Columns)
                {
                    workSheet1.Cells[1, i] = ch.Text;
                    i++;
                }
                lvwResult.Invoke(new MethodInvoker(delegate ()
                {
                    foreach (ListViewItem lvi in lvwResult.Items)
                    {
                        i = 1;
                        {
                            foreach (ListViewItem.ListViewSubItem lvs in lvi.SubItems)
                            {
                                workSheet1.Cells[j, i] = lvs.Text;
                                i++;
                            }
                            j++;
                        }
                    }
                }));
                workSheet1.Cells.Select();
                workSheet1.Cells.EntireColumn.AutoFit();
                xlWorkbook.SaveAs(resultFile);
                xlApp.Quit();
                Console.WriteLine(resultFile);
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Marshal.ReleaseComObject(xlRange);
                Marshal.ReleaseComObject(workSheet1);
                Marshal.ReleaseComObject(xlWorkbook);
                Marshal.ReleaseComObject(xlApp);
                ExporttoHtml();
                //Set cursor as default arrow
                //Cursor.Current = Cursors.Default;
                Application.UseWaitCursor = false; //09.01.2024
            }
            catch
            {
                LogText("Export file fail", LogLevel.ERROR);
            }
        }

        public void LogText(string text, LogLevel logLevel = LogLevel.INFO)
        {
            log.Log(text, logLevel);
            if(logLevel==LogLevel.INFO)
            {
                ProgressLabel(text);
            }
            
        }
        public void LogTextDashedLine(string title = "")
        {
            log.Log(title, LogLevel.DASH);
        }

        public void DLCsvRecord(string[] data, object[] value, string[] result, string mode, string TM, int nvalue, int nresult, int port)
        {
            // data[]: la mang HEADER cua log VSA
            // value[]: la mang ket qua cua VSA tra ve
            // result[]: mang ket qua so sanh gia tri xau nhat
            // nvalue: so luong ket qua may do tra ve tuy moi bai do
            // nresult: so luong ket qua tuy moi bai do

            string time = DateTime.Now.ToString("ddMMyyyy");
            string directoryPath = @"C:\test3gpp\OQC\32T32R10W\logs\csv\" + "\\" + time;
            DirectoryInfo directory = new DirectoryInfo(directoryPath);
            directory.Create();
            string filepath = directoryPath + "\\" + RruSerial + "_" + mode + ".csv";
            bool fileExists = File.Exists(filepath);
            using (StreamWriter sw = new StreamWriter(filepath, true))
            {
                if (!fileExists)
                {
                    // Ghi các tên cột vào tệp nếu tệp chưa tồn tại
                    string[] header = new string[8] { "DATE", "TIME", "TYPE OF RRU", "CONFIG POWER", "FREQUENCY(MHz)", "MODE", "PORT", "TEST MODEL" };

                    for (int i = 0; i < 8; i++)
                    {
                        sw.Write(header[i] + ",");

                    }
                    for (int i = 0; i < (nvalue + nresult); i++)
                    {
                        sw.Write(data[i] + ",");
                    }
                }
                // Ghi dòng dữ liệu mới vào tệp
                try
                {
                    sw.Write("\n" + DateTime.Now.ToString("ddMMyyyy") + ",");
                    sw.Write(DateTime.Now.ToString("HH:mm:ss") + ",");
                    sw.Write("Pluto" + ",");
                    sw.Write(txtPower.Text + ",");
                    sw.Write(txtFrequency.Text + ",");
                    sw.Write(mode + ",");
                    sw.Write(port.ToString() + ",");
                    sw.Write(TM + ",");
                    for (int i = 0; i < nvalue; i++)
                    {
                        sw.Write(value[i].ToString() + ",");

                    }
                    for (int i = 0; i < nresult; i++)
                    {
                        sw.Write(result[i].ToString() + ",");
                    }
                }
                catch (Exception e)
                {
                    LogText("Save Log to CSV file: FAIL! " + e.Message, LogLevel.ERROR);
                }
            }
        }

        private void ToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            frmRRU.ShowDialog();
        }
        //26.2.2024 - viet lai ham UL CSVLog
        public void ULCsvRecord(string specName, List<string> header, List<string> data)
        {
            string time = DateTime.Now.ToString("ddMMyyyy");
            string directoryPath = $@"{directionPathLogs}\csv\{time}";
            DirectoryInfo directory = new DirectoryInfo(directoryPath);
            directory.Create();
            string filepath = $@"{directoryPath}\{RruSerial.Trim()}_{specName}.csv";
            //Console.WriteLine(File.Exists(filepath).ToString());
            //Console.WriteLine(string.Join(",", header));

            if (!File.Exists(filepath))
            {
                using (StreamWriter sWriter = new StreamWriter(filepath))
                {
                    //write header
                    sWriter.WriteLine(string.Join(",", header));
                }
            }

            using (StreamWriter sWriter = new StreamWriter(filepath, append: true))
            {
                //write data
                sWriter.WriteLine(string.Join(",", data));
            }
        }

        public void ListViewShow(string switchRF, string Clause, string Spec, string limitMin, string result, string limitMax, string NRTM, string PassFail, string note)
        {
            count++;
            System.Threading.Thread.Sleep(100);
            ListView lvwresult = lvwResult;
            ListViewItem item = new ListViewItem();
            lvwResult.Invoke(new MethodInvoker(delegate ()
            {
                item.Text = switchRF;
                item.SubItems.Add(Clause);
                item.SubItems.Add(Spec);
                item.SubItems.Add(limitMin);
                item.SubItems.Add(result);
                item.SubItems.Add(limitMax);
                item.SubItems.Add(NRTM);
                //item.SubItems.Add(note);
                lvwresult.Items.Add(item);
                item.SubItems.Add(DateTime.Now.ToString("hh:mm:ss"));
                if (PassFail == pass)
                {
                    item.SubItems.Add(pass);
                    item.BackColor = Color.Green;
                }
                else
                {
                    item.SubItems.Add(fail);
                    item.BackColor = Color.Red;
                }
                item.SubItems.Add(note);  //tactTime
                lvwResult.Items[lvwResult.Items.Count - 1].EnsureVisible();
                System.Windows.Forms.Application.DoEvents();
            }));
        }
        public void deleteListView()
        {
            ListView lvwresult = lvwResult;
            ListViewItem item = new ListViewItem();
            lvwresult.Invoke(new MethodInvoker(delegate ()
            {
                lvwresult.Items[lvwResult.Items.Count - 1].Remove();
            }
            ));
        }
        #endregion

        public void VSG1Connection(string IP1, string Cmd1, string instrument1, out string manufacturer1, out string model1, out string serial1)
        {
            VSG1.Instrument(instrument1);
            VSG1.Connection(IP1, Cmd1, out manufacturer1, out model1, out serial1);
        }


        //VSG2Connection
        //
        public void VSG2Connection(string IP2, string Cmd2, string instrument2, out string manufacturer2, out string model2, out string serial2)
        {
            VSG2.Instrument(instrument2);
            VSG2.Connection(IP2, Cmd2, out manufacturer2, out model2, out serial2);
        }

        private void DUToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmBBU.flagConn(statusBBU);
            frmBBU.ShowDialog();
            frmBBU.statusConnection(out ipBBU, out statusBBU);
        }

        private void Form5GAT_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (MessageBox.Show(this, "Thoát chương trình?", "Thông báo", MessageBoxButtons.OKCancel) != System.Windows.Forms.DialogResult.OK)
            {
                e.Cancel = true;
            }
        }

        private void tsmiExport_Click(object sender, EventArgs e)
        {
            ExportReport();
        }

        private void chkOOB3_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox chkOOB = sender as CheckBox;
            deltaFoob.Enabled = chkOOB.Checked;
            txtOOB1.Enabled = chkOOB.Checked;
            txtOOB2.Enabled = chkOOB.Checked;
        }


        private void txtPWR_TextChanged(object sender, EventArgs e)
        {
            if (Int32.Parse(txtPWR.Text) < 1000 || Int32.Parse(txtPWR.Text) > 40000)
            {
                MessageBox.Show("Giá trị công suất nằm ngoài dải cho phép", "Thông báo");
                txtPWR.Text = "40000";
            }
        }

        private void cbbRruType_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComboBox cmbType = (ComboBox)sender;
            RruType = cmbType.SelectedItem.ToString();
            Console.WriteLine(RruType);
            switch (RruType)
            {
                case "8T8R":
                    //preset for 8T8R
                    break;
                case "32T32R":
                    //preset for 32T32R
                    break;
                default:
                    break;
            }

        }

        //VSG3Connection
        //
        public void VSG3Connection(string IP3, string Cmd3, string instrument3, out string manufacturer3, out string model3, out string serial3)
        {
            VSG3.Instrument(instrument3);
            VSG3.Connection(IP3, Cmd3, out manufacturer3, out model3, out serial3);
        }

        private void duplicateFromFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmDuplicateFile.ShowDialog();
        }

        private void createATTFilesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmCreateATTFile.ShowDialog();
        }

        private void Form5GAT_Load(object sender, EventArgs e)
        {
            //log view
            lvwLog.Clear();
            lvwLog.View = System.Windows.Forms.View.Details;
            lvwLog.HeaderStyle = ColumnHeaderStyle.None;            
            lvwLog.Columns.Add("Timestamp");
            lvwLog.Columns.Add("Level");
            lvwLog.Columns.Add("Message");
            lvwLog.AutoResizeColumns(ColumnHeaderAutoResizeStyle.ColumnContent);
            log.setInstance(log);

            string filename = directionPathTemplate + "OQC_DL_SETUP_3GPP.xlsx";
            string textFile = directionPathTemplate + "config.txt";
            testingMode = "TX";
            cbbRruType.SelectedItem = "32T32R";
            try
            {
                string[] text = new string[File.ReadAllLines(textFile).Length];
                text = File.ReadAllLines(textFile);
                ipBBU = text[0].Substring(text[0].IndexOf(":") + 1).Trim();
                frmBBU.updateIP(ipBBU);
                ipRFS1 = text[1].Substring(text[1].IndexOf(":") + 1).Trim();
                ipRFS2 = text[2].Substring(text[2].IndexOf(":") + 1).Trim();
                ipRFS3 = text[3].Substring(text[3].IndexOf(":") + 1).Trim();
                frmRFSwitch.updateIP(ipRFS1, ipRFS2, ipRFS3);
                ipVSG1 = text[4].Substring(text[4].IndexOf(":") + 1).Trim();
                ipVSG2 = text[5].Substring(text[5].IndexOf(":") + 1).Trim();
                ipVSG3 = text[6].Substring(text[6].IndexOf(":") + 1).Trim();
                frmVSG.updateIP(ipVSG1, ipVSG2, ipVSG3);
                string VSA_name = text[7].Substring(text[7].IndexOf(":") + 1).Trim();
                ipVSA = text[8].Substring(text[8].IndexOf(":") + 1).Trim();
                frmVSA.updateIP(VSA_name, ipVSA);
                //openfile excel
                OpenFileData(filename);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }

        private void diagramsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Chapter6_1 fm = new Chapter6_1();
            fm.ShowDialog();
        }

        public void VSGSendCmd(string vsg, string Cmd, out string respond)
        {
            if (vsg == "VSG1")
            {
                VSG1.SendCmd(Cmd, out respond);
            }
            else if (vsg == "VSG2")
            {
                VSG2.SendCmd(Cmd, out respond);
            }
            else if (vsg == "VSG3")
            {
                VSG3.SendCmd(Cmd, out respond);
            }
            else
            {
                respond = error;
            }
        }
        public void VSGD1isconnect()
        {
            VSG1.Disconnect();
        }
        public void VSGD2isconnect()
        {
            VSG1.Disconnect();
            VSG2.Disconnect();
        }
        public void VSGD3isconnect()
        {
            VSG1.Disconnect();
            VSG2.Disconnect();
            VSG3.Disconnect();
        }

        private void trvTestCases_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (e.Node.Tag is TestcaseNode testcaseNode)
            {
                ShowParameters(grdParams, testcaseNode);
                PrintDataTable(testcaseNode.Parameters);
            }
            
        }
        public static void ShowParameters(DataGridView dtGridView, TestcaseNode testcaseNode)
        {
            dtGridView.DataSource = testcaseNode.Parameters;             
            dtGridView.AutoResizeColumns((DataGridViewAutoSizeColumnsMode)ColumnHeaderAutoResizeStyle.ColumnContent);
            
        }
        //VSAConnection
        //
        public void VSAConnection(string IP, string Cmd, string instrument, out string manufacturer, out string model, out string serial)
        {
            VSA.Instrument(instrument);
            VSA.Connection(IP, Cmd, out manufacturer, out model, out serial);
        }
        public void VSADisconnect()
        {
            VSA.Disconnect();
        }
        //
        //RFSwitchConnCheck
        //

        public void RFSwitchConnection1(string IP, int port, out bool rfsFlagconnect)
        {
            rfSwitch1.Connection(IP, port, out rfsFlagconnect);
        }
        public void RFSwitchConnection2(string IP, int port, out bool rfsFlagconnect)
        {
            rfSwitch2.Connection(IP, port, out rfsFlagconnect);
        }
        public void RFSwitchConnection3(string IP, int port, out bool rfsFlagconnect)
        {
            rfSwitch3.Connection(IP, port, out rfsFlagconnect);
        }

        public void SetSwitchRFS1(string Aport, string Nport, out string Respon)
        {
            rfSwitch1.SetSwitch(Aport, Nport, out Respon);
        }
        public void SetSwitchRFS2(string Aport, string Nport, out string Respon)
        {
            rfSwitch2.SetSwitch(Aport, Nport, out Respon);
        }
        public void SetSwitchRFS3(string Aport, string Nport, out string Respon)
        {
            rfSwitch3.SetSwitch(Aport, Nport, out Respon);
        }
        //TimerMeasurementProgress
        //
        private void timerProcess_Tick(object sender, EventArgs e)
        {
            time++;
            TimeSpan timeCount = TimeSpan.FromSeconds(time);
            lblRuntime.Text = timeCount.ToString();
        }
        //Update progressbar
        private void UpdateProgressBar(int value)
        {
            //calculate Progressbar
            List<TestcaseNode> TestcaseNa = GetTestcasesByStatus(TestcaseNodes, TestcaseStatus.Na);
            int progressBarMax = TestcaseNodes.Count - TestcaseNa.Count;
            prgLoad_ValueChange(testingPortList.Count * progressBarMax, value);            
        }
        //
        //Swap function
        //
        public void BBUConnection(string instrument, string IP, string User, string Pass, out bool connStatus)
        {
            BBU.BBUVersion(instrument);
            BBU.Connection(IP, User, Pass, out connStatus);
        }
        public void RRUConnection(string IP, string Username, string Password, out bool flagCon)
        {
            RRU.Connection(IP, Username, Password, out flagCon);
        }
        private void RFSwitchRRUPort(string testcase, int port)
        {
            string response;
            string nodeA = "";
            //Quy uoc port bat dau = 0
            if (testcase == "TX") nodeA = "A1";
            if (testcase == "RX") nodeA = "A2";
            //he 3 switch
            if (rfSwitch2.Status == "Connected" & rfSwitch3.Status == "Connected")  //05.3.2024 - tam thoi ngat bo kiem tra switch1
            {
                int station = port / 16; //station = 0,1
                int node = (port % 16) + 1; //node = 1~16             
                switch (station)
                {
                    case 0:
                        rfSwitch1.SetSwitch(nodeA, "N1", out response);
                        rfSwitch2.SetSwitch("A1", "N" + node, out response);
                        break;
                    case 1:
                        rfSwitch1.SetSwitch(nodeA, "N2", out response);
                        rfSwitch3.SetSwitch("A1", "N" + node, out response);
                        break;
                    default:
                        LogText("ERROR: (RFSwitches) Port Number is out of range!", LogLevel.ERROR);
                        break;
                }
            }
            //he 1 switch
            else if (rfSwitch1.Status == "Connected")
            {
                rfSwitch1.SetSwitch(nodeA, "N" + (port + 1), out response);
            }
        }
        private void ShowTestcaseParametersInfo()
        {
            //dashline header
            LogTextDashedLine(RRU.CurrentTestingSpec + " Info");
            if (RRU.Testcase == TestCase.TX) VSA.ShowInfoCommand();
            if (RRU.Testcase == TestCase.RX)
            {
                if (VSG1 != null) VSG1.ShowInfoCommand();
                if (VSG2 != null) VSG2.ShowInfoCommand();
                if (VSG3 != null) VSG3.ShowInfoCommand();
            }
            if (rfSwitch1 != null) rfSwitch1.ShowInfoCommand();
            if (rfSwitch2 != null) rfSwitch2.ShowInfoCommand();
            if (rfSwitch3 != null) rfSwitch3.ShowInfoCommand();

            RRU.ShowInfoCommand();
            //dashline footer
            LogTextDashedLine();
        }
        private void GeneralDataSetupTX(string losspath, string clause, int testingPort, string mode, out double attSetVal)
        {
            if (measurementBackgroundWorker.CancellationPending) { attSetVal = 0; return; }
            
            System.Threading.Thread.Sleep(1);

            //tactTime
            timeStep = DateTime.Now;
            //update data RRU
            RRU.Testcase = TestCase.TX;
            testCase = "Downlink";
            RRU.CurrentTestingPort = testingPort;
            RRU.CurrentTestingSpec = clause;
            RRU.TestModel = mode;
            LogTextDashedLine($"++++++++ {RRU.CurrentTestingSpec}:Port {testingPort} ++++++++");
            lblStatusProgress_TextChanged(RRU.CurrentTestingSpec + " :Port " + (testingPort));
            //doc csv
            RRU.ReadATTfromCSVdir(rruCSVFilePathTX, "TX", double.Parse(setFrequency));  //23.7.2024 - dang co van de o ham nay test bo lenh nay di
            string path = $@"{rruCSVFilePathTX}\TX{testingPort}.csv";
            double.TryParse(setFrequency, out double freq);
            attSetVal = RRU.ReadATTfromCSVFile(path, freq);
            
            LogText($"[{RRU.Serial}][PORT:{testingPort}]: ATT Level={RRU.Attenuators[testingPort-1]} dB at f={RRU.SetFrequencyValue / 1000000} MHz");
            LogText($"RRU {RRU.Serial}: Path = {RRU.AttenuatorCSVpath}");



            //Update vao AttDL[] - tam thoi, sau se bo
            for (int i = 0; i < RRU.Attenuators.Count; i++)
            {
                arrAttDL[i] = RRU.Attenuators[i].ToString();
            }
            //update vaof frame ATT
            frmAttenuator.UpdateAttDL(arrAttDL);            

            RFSwitchRRUPort("TX", testingPort - 1);

        }
        private void GeneralDataSetupRX(string clause, int portIndex)
        {
            //tactTime
            timeStep = DateTime.Now;
            //update data RRU
            RRU.Testcase = TestCase.RX;
            testCase = "Uplink";
            RRU.CurrentTestingPort = portIndex + 1;
            RRU.CurrentTestingSpec = clause;
            LogTextDashedLine($"++++++++ {RRU.CurrentTestingSpec}:Port {portIndex + 1} ++++++++");
            //LogText(RRU.CurrentTestingSpec + " :Port " + (portIndex+1));
            lblStatusProgress_TextChanged(RRU.CurrentTestingSpec + " :Port " + (portIndex + 1));
            //doc csv
            if (VSG1 != null)
            {
                VSG1.ReadATTfromCSVdir(wsCSVFilePathRX, "RX", VSG1.SetFrequencyValue);
                VSG1.AssignAlias("Wanted Signal");
            }
            LogText($"{VSG1.Name}: Set ATT_Port{portIndex + 1}={VSG1.Attenuators[portIndex]} dB at f={VSG1.SetFrequencyValue / 1e6} MHz");
            LogText($"{VSG1.Name}: Path = {VSG1.AttenuatorCSVpath}");
            //if (VSG2!=null) VSG2.ReadATTfromCSVdir(wsCSVFilePathRX, "ISRX", double.Parse(setFrequency));
            //if (VSG3!=null) VSG3.ReadATTfromCSVdir(wsCSVFilePathRX, "CWRX", double.Parse(setFrequency));

            if (measurementBackgroundWorker.CancellationPending) return;
            System.Threading.Thread.Sleep(1);

            RFSwitchRRUPort("RX", portIndex);
            //BBU.Switch(portIndex);
            //Update vao AttUL[] - tam thoi, sau se bo
            for (int i = 0; i < VSG1.Attenuators.Count; i++)
            {
                arrAttUL[i] = VSG1.Attenuators[i].ToString();
            }
            //update vao frame ATT
            frmAttenuator.UpdateAttUL(arrAttUL);

        }

        //19.02.2024 - Chart
        long chartCount = 0;
        public void PopulateMeasurementChart(string seriesName, string portName, string strValue, string strLimitL, string strLimitH)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => PopulateMeasurementChart(seriesName, portName, strValue, strLimitL, strLimitH)));
                return;
            }

            double value, limitL, limitH;

            if (!double.TryParse(strLimitL, out limitL))
            {
                limitL = 0;
            }
            if (!double.TryParse(strLimitH, out limitH))
            {
                limitH = 0;
            }
            if (!double.TryParse(strValue, out value))
            {
                //Random rand = new Random();
                //value = rand.NextDouble()*(limitH-limitL +10) +limitH -5; //test-xoa bo
                //value = Math.Round(value, 3);
                value = 0;
            }

            ChartArea chartArea = chart1.ChartAreas[0];
            chartArea.CursorX.IsUserSelectionEnabled = true;

            // Check if the series with the given name already exists in the chart
            Series existingSeries = chart1.Series.FindByName(seriesName);
            Series limitLSeries = new Series($"Limit_L");
            limitLSeries.ChartType = SeriesChartType.Line;
            limitLSeries.Color = Color.Magenta;

            Series limitHSeries = new Series($"Limit_H");
            limitHSeries.ChartType = SeriesChartType.Line;
            limitHSeries.Color = Color.Magenta;

            if (existingSeries == null)
            {
                //clear chart's series
                chart1.Series.Clear();
                chartCount = 0;

                // Create a new series "seriesName"
                Series newSeries = new Series(seriesName);
                //Type
                if (seriesName.Contains("Blocking"))
                {
                    newSeries.ChartType = SeriesChartType.Line;
                }
                else
                {
                    newSeries.ChartType = SeriesChartType.Column;
                }

                newSeries.Color = Color.Blue;


                chart1.Series.Add(newSeries);
                existingSeries = newSeries;

                // clear limit line
                chartArea.AxisY.StripLines.Clear();
                limitLSeries.Points.Clear();
                chart1.Series.Add(limitLSeries);
                limitHSeries.Points.Clear();
                chart1.Series.Add(limitHSeries);
            }



            // Add data point to the series
            existingSeries.Points.AddXY(portName, value);
            chartCount++;

            //add limit lines
            limitLSeries.Points.AddXY(portName, limitL);
            StripLine stripline1 = new StripLine();
            stripline1.Interval = 0;
            stripline1.IntervalOffset = limitL;
            stripline1.StripWidth = 0.1;
            stripline1.BackColor = Color.Magenta;
            chartArea.AxisY.StripLines.Add(stripline1);

            limitHSeries.Points.AddXY(portName, limitH);
            StripLine stripline2 = new StripLine();
            stripline2.Interval = 0;
            stripline2.IntervalOffset = limitH;
            stripline2.StripWidth = 0.1;
            stripline2.BackColor = Color.Magenta;
            chartArea.AxisY.StripLines.Add(stripline2);

            chartArea.AxisX.Title = seriesName;
            chartArea.AxisY.Title = "Measurement Value";
            chartArea.AxisY.LabelStyle.Format = "0.00";

            // Set axis scrollbar properties
            chartArea.AxisX.ScrollBar.Enabled = true;
            chartArea.AxisX.ScrollBar.ButtonStyle = ScrollBarButtonStyles.All;

            // Set the minimum and maximum values for the Y-axis
            double minValue = Math.Min(existingSeries.Points.FindMinByValue().YValues[0], limitL);
            double maxValue = Math.Max(existingSeries.Points.FindMaxByValue().YValues[0], limitH);
            double range = maxValue - minValue;
            double offset = range * 0.1; // 20% offset
            chartArea.AxisY.Minimum = minValue - offset;
            chartArea.AxisY.Maximum = maxValue + offset;

            // Adjust visible range X-axis
            int startIndex = Math.Max(0, existingSeries.Points.Count - 100);
            int endIndex = existingSeries.Points.Count - 1;
            chartArea.AxisX.ScaleView.Size = 50;
            chartArea.AxisX.ScaleView.Position = startIndex;

            foreach (DataPoint point in existingSeries.Points)
            {
                if (point.YValues[0] < limitL || point.YValues[0] > limitH)
                {
                    Invoke(new Action(() => point.Color = Color.Red));
                    point.IsValueShownAsLabel = true;
                }
                else
                {
                    Invoke(new Action(() => point.Color = existingSeries.Color));
                    point.IsValueShownAsLabel = false;
                }
            }
            Invoke(new Action(() => chart1.Invalidate()));
        }

        //10.1.2024 - Get XRan & Stream from PortValue - Chua test
        public void GetIndicesFromPortValue(int[,] tArr, int portValue, out int rowIndex, out int colIndex)
        {
            int numRows = tArr.GetLength(0);
            int numCols = tArr.GetLength(1);

            rowIndex = -1;
            colIndex = -1;

            for (int i = 0; i < numRows; i++)
            {
                for (int j = 0; j < numCols; j++)
                {
                    if (tArr[i, j] == portValue)
                    {
                        rowIndex = i;
                        colIndex = j;
                        return;
                    }
                }
            }
        }

        //19.2.2024 - VSA Screen Shot
        private void TakeScreenshotVSA(VSA vsa, string testCase, string specName, string port, string freq)
        {
            string screenShotFilePath = $"C:\\Screenshots\\{DateTime.Now.ToString("ddMMyyyy")}\\{RruSerial}\\{testCase}\\{specName}\\{(double.Parse(freq)/1e6).ToString()}MHz\\{port}_{DateTime.Now.ToString("HHmmss")}.png";
            vsa.TakeScreenshot(screenShotFilePath);
            System.Threading.Thread.Sleep(3000);
            vsa.SingleSweepOnOff(1); //change to Continous Sweep
        }
        // 22.3.2024 - VSA Store CSV trace
        public void SaveCSVdata(VSA vsa, string testCase, string specName, string port, string freq)
        {
            string filePath = $"C:\\CSVData\\{DateTime.Now.ToString("ddMMyyyy")}";
            vsa.MakeDir(filePath);
            vsa.SaveCSVFile($"{filePath}\\{testCase}_{freq}_{port}_{DateTime.Now.ToString("HHmmss")}.csv");
        }

        //10.4.2024
        private async void ConnectionCheckTimer_Tick(object sender, EventArgs e)
        {
            // Start all connection checks concurrently
            Task<bool>[] connectionTasks = instruments.Select(instrument => instrument.IsConnectedAsync()).ToArray();

            // Await all connection checks to complete
            bool[] isConnected = await Task.WhenAll(connectionTasks);

            // Process the results for each instrument
            for (int i = 0; i < instruments.Count; i++)
            {
                if (!isConnected[i])
                {
                    Console.WriteLine($"[{DateTime.Now.ToString("hh:mm:ss:fff")}] {instruments[i].GetType().Name}  is not connected!");
                }
            }
        }
        private void AddInstrumenttoList()
        {
            //test
            if (VSG1.IsConnected)
            {
                instruments.Add(VSG1);
            }
            if (VSG2.IsConnected)
            {
                instruments.Add(VSG2);
            }
            if (VSG3.IsConnected)
            {
                instruments.Add(VSG3);
            }
        }
        //====== 26.5.2024 - Code cho he Redhat =============
        private void portMappingFromExcel(string filename)
        {
            //xoa list
            portMappings.Clear();
            int xRan = -1;
            int stream = -1;

            LogText($"Reading PortMapping from:{filename}");
            Excel.Application xlApp = new Excel.Application();
            Excel.Workbook xlWorkbook = xlApp.Workbooks.Open(filename);
            Excel._Worksheet xlWorksheet = xlWorkbook.Sheets[1];
            Excel.Range xlRange = xlWorksheet.UsedRange;
            int rowCount = xlRange.Rows.Count;
            int colCount = xlRange.Columns.Count;

            //List<string> mappingPortHeaders = new List<string>() { "Stream Index", "Group 1", "Group 2", "Group 3", "Group 4" };
            List<string> mappingPortHeaders = new List<string>();
            List<string[]> mappingData = new List<string[]>();
            try
            {
                for (int i = 1; i <= rowCount; i++)
                {
                    string[] tmpData = new string[colCount];
                    for (int j = 1; j <= colCount; j++)
                    {
                        //doc header
                        if (i == 1)
                        {
                            mappingPortHeaders.Add(xlRange.Cells[1, j].Value.ToString());
                        }
                        else
                        {
                            //add mapping data
                            tmpData[j - 1] = xlRange.Cells[i, j].Value.ToString();

                            if (j > 1)
                            {
                                int portNum = int.Parse(xlRange.Cells[i, j].Value.ToString());
                                if (portNum > 0)
                                {
                                    //get xRan value and Stream Value
                                    string header1 = xlRange.Cells[1, j].Value.ToString();
                                    string header2 = xlRange.Cells[i, 1].Value.ToString();
                                    if (header1.Contains("Stream") || header1.Contains("Index"))
                                    {
                                        xRan = int.Parse(string.Join("", header2.Where(Char.IsDigit)));
                                        stream = int.Parse(string.Join("", header1.Where(Char.IsDigit)));
                                    }
                                    else if (header2.Contains("Stream") || header2.Contains("Index"))
                                    {
                                        xRan = int.Parse(string.Join("", header1.Where(Char.IsDigit)));
                                        stream = int.Parse(string.Join("", header2.Where(Char.IsDigit)));
                                    }

                                    PortMapping port = new PortMapping(portNum, xRan, stream);
                                    portMappings.Add(port);
                                }
                            }
                        }
                    }
                    if (i > 1)
                    {
                        //add data to list
                        mappingData.Add(tmpData);
                    }
                }


                //print data to console
                PrintTable(mappingPortHeaders, mappingData);
            }
            catch (Exception ex)
            {
                LogText($"Reading data got an error! {filename}" + ex.Message, LogLevel.ERROR);
            }
            finally
            {
                // Close Excel workbook and quit Excel application
                xlWorkbook?.Close(false);
                xlApp?.Quit();
                // Release COM objects
                System.Runtime.InteropServices.Marshal.ReleaseComObject(xlWorkbook);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(xlApp);
                // Force garbage collection to release memory
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }

        //TODO:Read data from XML - 13.6.2024
        private List<SpuriousRange> ReadSpurRangeFromXML(string filePath)
        {
            List<SpuriousRange> ranges = new List<SpuriousRange>();
            try
            {
                //Đọc file XML
                //log.Info("Load XML file from: " + filePath);
                LogText("Load XML file from: " + filePath);
                XDocument document = XDocument.Load(filePath);
                // Query CorrectionFile path
                string correctionFileValue = document
                    .Descendants("Specification")
                    .Where(spec => (string)spec.Attribute("Name") == "Transmitter Spurious Emissions")
                    .Elements("CorrectionFile")
                    .Select(cf => (string)cf)
                    .FirstOrDefault();

                // Query the data and populate the list
                ranges = document
                    .Descendants("Specification")
                    .Where(spec => ((string)spec.Attribute("Name")).Contains("Transmitter Spurious Emissions"))
                    .Elements("RangeList")
                    .Elements("Range")
                    .Select(r => new SpuriousRange
                    {
                        Id = (int)r.Attribute("Id"),
                        Name = (string)r.Attribute("Name"),
                        StartFreq = (string)r.Attribute("StartFreq"),
                        StopFreq = (string)r.Attribute("StopFreq"),
                        ResBW = (string)r.Attribute("ResBW"),
                        VidBW = (string)r.Attribute("VidBW"),
                        RFCoupling = (string)r.Attribute("RFCoupling"),
                        SweepTime = (string)r.Attribute("sweepTime"),
                        TraceType = (string)r.Attribute("TraceType"),
                        Detector = (string)r.Attribute("Detector"),
                        AveNum = (int)r.Attribute("AveNum"),
                        Category = (string)r.Attribute("Category"),
                        ABSStartLim = (string)r.Attribute("ABSStartLim"),
                        ABSStopLim = (string)r.Attribute("ABSStopLim"),
                        CorrectionFile = correctionFileValue
                        //RruFreq = (string)r.Attribute("RruFreq"),
                        //RruNRTM = (string)r.Attribute("RruNRTM"),
                    }).ToList();
            }
            catch (Exception ew)
            {
                //log.Error(ew.Message);
                LogText($"[Read Xml]: {ew.Message}");
            }
            return ranges;
        }

        private void NewSpuriousMeasurement()
        {
            List<SpuriousRange> resultList = new List<SpuriousRange>();
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "XML Files|*.xml";
            openFileDialog.Title = "Chọn tệp tin XML";
            //openFileDialog.InitialDirectory = "..\\..\\XmlTestPlans";

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string filePath = openFileDialog.FileName;
                string fileName = System.IO.Path.GetFileName(filePath);
                spurRanges = ReadSpurRangeFromXML(filePath);
            }

            //test - chay ham setup Swept SA bai do Spurious emissions
            foreach (var rng in spurRanges)
            {
                //phat RRU
                //MessageBox.Show("Đổi sang Port" + (j + 1));
                if (measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                BBU.CHG_RRU_POWER(int.Parse(txtPWR.Text));

                //if (submeasClause[i1, 0] == "++ General")
                //{
                //    limitMax = double.Parse(submeasClause[i1, 3]);
                //    BBU.CHG_RRU_POWER(int.Parse(txtPWR.Text));
                //    // Spurious General 
                //    Measurement.Spur5G(VSA, BBU, "General", NRTM, arrAttDL[j], j + 1, setFrequency, "", out tseRS);
                //    //==============19.2.2024 save screen shot =====================
                //    SaveCSVdata(VSA, "General", measClause[i, 0], "P" + (j + 1), setFrequency);
                //    TakeScreenshotVSA(VSA, "General", measClause[i, 0], "P" + (j + 1), setFrequency);
                //    BBU.CHG_RRU_POWER(1000);
                //    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                //    for (int i2 = 0; i2 < tseRS.Length; i2++)
                //    {
                //        if (tseRS[i2] != null)
                //        {
                //            TSE[0, i2] = tseRS[i2];
                //            if (TSE[0, i2] > 0)
                //            {
                //                reTest = true;
                //            }
                //            else { reTest = false; }
                //        }
                //    }
                //}
                //delay time
                System.Threading.Thread.Sleep(3000);

                //get result and save data to csv
                VSA.SetupIMDTSE(rng);
                resultList.Add(rng);
                // Luu ket qua vao file csv tren may tinh
                List<string> csvHeader = new List<string> { "RangeID", "RangeName", "StartFreq", "StopFreq", "LimStart", "LimStop", "ResultFreq", "ResultLevel", "Pass/Fail" };
                List<string> csvData = new List<string> { rng.Id.ToString(), rng.Name, rng.StartFreq, rng.StopFreq, rng.ABSStartLim, rng.ABSStopLim, rng.ResultFreq, rng.ResultLevel, rng.ResultPassFail };

                ULCsvRecord("Transmitter Spurious Emission - General", csvHeader, csvData);
            }
            //test doc ket qua - sau thay bang ham luu csv file
            LogText("Spurious Measurement Results:");
            string line = string.Format("|{0,-10}|{1,-10}|{2,-10}|{3,-10}|{4,-10}|{5,-10}|{6,-15}|{7,-10}|{8,-10}|", "RangeID", "RangeName", "StartFreq", "StopFreq", "LimStart", "LimStop", "ResultFreq", "ResultLevel", "Pass/Fail");
            //Console.WriteLine($"RangeID\tRangeName\tStartFreq\tStopFreq\tLimStart\tLimStop\tResultFreq\tResultLevel\tPass/Fail");
            //Console.WriteLine("{0,10}|{1,10}|{2,10}|{3,10}|{4,10}|{5,10}|{6,15}|{7,10}|{8,10}", "RangeID", "RangeName", "StartFreq", "StopFreq", "LimStart", "LimStop", "ResultFreq", "ResultLevel", "Pass/Fail");
            for (int i = 0; i < line.Length; i++)
            {
                Console.Write("-");
            }
            Console.WriteLine();
            Console.WriteLine(line);
            for (int i = 0; i < line.Length; i++)
            {
                Console.Write("-");
            }
            Console.WriteLine();

            foreach (SpuriousRange r in resultList)
            {
                //Console.WriteLine($"{r.Id}\t{r.Name}\t{r.StartFreq}\t{r.StopFreq}\t{r.ABSStartLim}\t{r.ABSStopLim}\t{r.ResultFreq}\t{r.ResultLevel}\t{r.ResultPassFail}");
                //Console.WriteLine("{0,10}|{1,10}|{2,10}|{3,10}|{4,10}|{5,10}|{6,15}|{7,10}|{8,10}", r.Id, r.Name, r.StartFreq, r.StopFreq, r.ABSStartLim, r.ABSStopLim,r.ResultFreq,r.ResultLevel,r.ResultPassFail);
                Console.WriteLine("{0,-10}|{1,-10}|{2,-10}|{3,-10}|{4,-10}|{5,-10}|{6,-15}|{7,-10}|{8,-10}", r.Id, r.Name, r.StartFreq, r.StopFreq, r.ABSStartLim, r.ABSStopLim, r.ResultFreq, r.ResultLevel, r.ResultPassFail);
            }

        }
        public void ProgressLabel(string text)
        {
            if (runningTask.InvokeRequired)
            {
                runningTask.Invoke(new Action(() => runningTask.Text = text));
            }
            else
            {
                runningTask.Text = text;
            }
        }
        private void PrintTable(List<string> headers, List<string[]> data)
        {
            log.PrintTable(headers, data);
        }
    }
}
