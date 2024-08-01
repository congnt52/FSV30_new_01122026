using Agilent.SA.VsaImplementation;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Rebar;
using System.Windows.Forms.DataVisualization.Charting;
using Excel = Microsoft.Office.Interop.Excel;
//using Microsoft.Office.Interop.Excel;
using Agilent.SA.Vsa;
using Newtonsoft.Json.Linq;
using Application = System.Windows.Forms.Application;
//using Microsoft.Office.Interop.Word;
using Series = System.Windows.Forms.DataVisualization.Charting.Series;
using System.Threading.Tasks;
using System.Xml.Linq;
using _5GAutoTool.Measurements;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Header;
//using CheckBox = System.Windows.Forms.CheckBox;

namespace _5GAutoTool
{
    /// <summary>
    /// Giao diện chính Tool đo kiểm tự động
    /// </summary>
    [Guid("5BB4EA84-AD3E-4597-8A47-4D996AC0D3F2")]
    public partial class Form5GAT : Form
    {
        public Form5GAT()
        {
            InitializeComponent();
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
            //test
            portMappingFromExcel(portMappingFile);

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
        string rruSerial = ""; // thông tin RRU
        bool[] setPort = new bool[32];   //kiểm tra lại khai báo mảng này
        List<int> portList = new List<int>();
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
        string[,] loadExcelClause = new string[50, 20];
        string[,] measClause = new string[50, 20];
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
        //ma tran port theo xran & stream
        //column = stream#, row = xran# 
        //int[,] arrPort = new int[,]
        //{
        //    {1,2,9,10,17,18,25,26},
        //    {3,4,11,12,19,20,27,28},
        //    {5,6,13,14,21,22,29,30},
        //    {7,8,15,16,23,24,31,32},
        //};
        //========
        // Port mapping format [xRan,stream]
        public PortMapping currPort = new PortMapping();
        public List<PortMapping> portMappings = new List<PortMapping>();

        #region button event cick
        string ruIP = "192.168.120.3";
        string ruUser = "root";
        string ruPW = "root";
        bool ruConflag = false;
        private void btnStart_Click(object sender, EventArgs e)
        {
            rruSerial = txtRRUSerial.Text;
            frmBBU.infor(out instrBBU, out ipBBU, out port, out userBBU, out passBBU);

            //Step 1 Login BBU
            BBU.loginOAM(ipBBU, port, out flagConnectedtoOAM);
            if (flagConnectedtoOAM)
            {
                LogText($@"Socket connected to {ipBBU}");
            }
            if (rruSerial.Contains("RU") || rruSerial.Contains("AIO")) //&& rruSerial.Length == 10
            {
                if (txtStation.Text == "" || txtTestName.Text == "")
                {
                    MessageBox.Show("Vui lòng nhập thông tin trạm đo và người đo kiểm", "Thông báo");
                }
                else
                {
                    Config();
                    Measurement.Reset();
                    if (numberMeasClause != 0 && numberPortChecked != 0)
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
                        rruSerial = txtRRUSerial.Text;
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
                        prgLoad_ValueChange(numberPortChecked * numberMeasClause, 0);
                        //add instrument list
                        addInstrumenttoList();
                    }
                    else
                    {
                        MessageBox.Show("Chưa chọn port hoặc chỉ tiêu cần đo", "Thông báo", MessageBoxButtons.OK);
                    }
                }
            }
            else
            {
                DialogResult deleteResult = MessageBox.Show("Mã Scan sai định dạng hoặc đang bỏ trống");
                txtRRUSerial.Text = "";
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
            while(RruType == "8T8R")
            {
                BBU.TDDMODE("CALIB");
                break;
            }
            BBU.CHG_RRU_POWER(int.Parse(txtPWR.Text));
            if (flagConnectedtoOAM)
            {
                LogText($@"Socket connected to {ipBBU}");
                BBU.StopProcess();
                lblStatusProgress.Text = "Đã đồng bộ";
                btnConnect.Enabled = false;
                if(RruType =="32T32R")
                {
                    int sync_cpri = BBU.check_CPRI_SYNC();
                    if (sync_cpri == 1)
                    {
                        lblStatusProgress.Text = "Chưa đồng bộ";
                    }
                    else
                    {

                        lblStatusProgress.Text = "Đã đồng bộ";
                        btnConnect.Enabled = false;
                    }
                }  
            }
            else
            {
                lblStatusProgress.Text = "Chưa đồng bộ";
                LogText("Connection refuse: Please run !!" + "\n" + "/nr_sw/running/scripts/sw_start.sh)");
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
            count = 0;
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
        }
        public void Config()
        {
            btnStart.Enabled = true;
            timerProcess.Stop();
            time = 0;
            numberMeasClause = 0;
            numberPortChecked = 0;
            prgLoad_ValueChange(1000, 0);
            count = 0;
            VSA.RRUinfo(rruSerial);

            //...............................info RRU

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
            RRU.Serial = rruSerial;


            for (int i = 0; i < setPort.Length; i++)
            {
                string chkPortIndex = "chkPort" + (i + 1);
                CheckBox checkbox = (CheckBox)this.Controls.Find(chkPortIndex, true)[0];
                setPort[i] = checkbox.Checked;
                if (checkbox.Checked)
                {
                    numberPortChecked++;
                    //26.5.2024 - update cho phan redhat
                    portList.Add(i+1); //add port  (i + 1) to list of testing port
                }
            }
            frmRFSwitch.RFSwitchSetup(out rfs1Ax, out rfs2Ax, out rfs3Ax);
            Array.Clear(measClause, 0, measClause.Length);
            try
            {
                int l = 0, m = 0;
                foreach (TreeNode node in trvTestCases.Nodes)
                {
                    if (node.Checked)
                    {
                        foreach (TreeNode childnode in node.Nodes)
                        {
                            if (childnode.Checked)
                            {

                                Console.WriteLine(childnode.Text);
                                for (int i = 0; i < loadExcelClause.GetLength(0); i++)
                                {
                                    if (loadExcelClause[i, 0] != null)
                                    {
                                        for (int j = 0; j < loadExcelClause.GetLength(1); j++)
                                        {
                                            if (loadExcelClause[i, j] == childnode.Text)
                                            {
                                                measClause[l, m] = loadExcelClause[i, j];
                                                measClause[l, m + 1] = loadExcelClause[i, j + 1];
                                                measClause[l, m + 2] = loadExcelClause[i, j + 2];
                                                measClause[l, m + 3] = loadExcelClause[i, j + 3];
                                                measClause[l, m + 4] = loadExcelClause[i, j + 4];
                                                measClause[l, m + 5] = loadExcelClause[i, j + 5];
                                                measClause[l, m + 6] = loadExcelClause[i, j + 6];
                                                measClause[l, m + 7] = loadExcelClause[i, j + 7];
                                                measClause[l, m + 8] = loadExcelClause[i, j + 8];
                                                measClause[l, m + 8] = loadExcelClause[i, j + 8];
                                                measClause[l, m + 9] = loadExcelClause[i, j + 9];
                                                measClause[l, m + 10] = loadExcelClause[i, j + 10];
                                                measClause[l, m + 11] = loadExcelClause[i, j + 11];
                                                measClause[l, m + 12] = loadExcelClause[i, j + 12];
                                                measClause[l, m + 13] = loadExcelClause[i, j + 13];
                                                measClause[l, m + 14] = loadExcelClause[i, j + 14];
                                                measClause[l, m + 15] = loadExcelClause[i, j + 15];
                                                measClause[l, m + 16] = loadExcelClause[i, j + 16];
                                                measClause[l, m + 17] = loadExcelClause[i, j + 17];
                                                measClause[l, m + 18] = loadExcelClause[i, j + 18];
                                                l++;
                                                m = 0;
                                                numberMeasClause++;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                bool haveSwap = false;
                for (int i = 0; i < l - 1; i++)
                {
                    for (int j = 0; j < l - i - 1; j++)
                    {
                        if (Convert.ToInt32(measClause[j, 19]) > Convert.ToInt32(measClause[j + 1, 19]))
                        {
                            Swap(measClause, j);
                            haveSwap = true;
                        }
                    }
                    if (haveSwap == false)
                    {
                        break;
                    }
                }
            }
            catch
            {
                Console.WriteLine("Load Clause : Fail");
            }
            //===== 26.5.2024 - Port maping Redhat ====
            //portMappingFromExcel(portMappingFile);
        }

        // VALUE CHANGED EVENT ======================================

        // Loading Progress Bar
        //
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
                }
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
        //
        // ALLPORT checked / unchecked Event
        //
        private void chkAllPort_CheckedChanged(object sender, EventArgs e)
        {
            for (int i = 0; i < 32; i++)  // Loop from chkPort1->8
            {
                string chkboxIndex = "chkPort" + (i + 1);
                CheckBox checkbox = (CheckBox)this.Controls.Find(chkboxIndex, true)[0];
                checkbox.Checked = chkALL.Checked;
            }
        }
        //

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
            OpenFileData(filename);
        }
        //====== code cu ==============
        //public void OpenFileData(string filename)
        //{
        //    //try
        //    //{
        //    //// Open file bai do
        //    string content = "";
        //    Excel.Application xlApp = new Excel.Application();
        //    Excel.Workbook xlWorkbook = xlApp.Workbooks.Open(filename);
        //    Excel._Worksheet xlWorksheet = xlWorkbook.Sheets[1];
        //    Excel.Range xlRange = xlWorksheet.UsedRange;
        //    int rowCount = xlRange.Rows.Count;
        //    int colCount = xlRange.Columns.Count;
        //    //Load noi dung bai do tu file excel vao mang loadExcel
        //    Array.Clear(loadExcelClause, 0, loadExcelClause.Length);
        //    //code cu - tam xoa
        //    //for (int i = 2; i <= rowCount; i++)
        //    //{
        //    //    if (xlRange.Cells[i, 1].Value != null)
        //    //    {
        //    //        content += xlRange.Cells[i, 1].Value.ToString() + '\n';
        //    //    }
        //    //    for (int j = 1; j <= 20; j++)
        //    //    {
        //    //        if (xlRange.Cells[i, 1].Value != null && xlRange.Cells[i, j].Value != null)
        //    //        {
        //    //            string str = xlRange.Cells[i, j].Value.ToString();
        //    //            loadExcelClause[i - 1, j - 1] = str;
        //    //        }
        //    //    }
        //    //}
        //    //04.4.2024 - Sua lai phan doc du lieu tu file excel
        //    for (int i = 2; i <= rowCount; i++)
        //    {
        //        //string tmp = xlRange.Cells[i, 1].Value.ToString(); && xlRange.Cells[i, 1].Value.StartsWith("+ ")
        //        if (xlRange.Cells[i, 1].Value != null)
        //        {
        //            string tmp = xlRange.Cells[i, 1].Value.ToString();
        //            if (tmp.StartsWith("+ "))
        //            {
        //                Console.WriteLine($"tmp{i}= {tmp}");
        //            }

        //            content += xlRange.Cells[i, 1].Value.ToString() + '\n';
        //        }
        //        for (int j = 1; j <= 20; j++)
        //        {
        //            if (xlRange.Cells[i, 1].Value != null && xlRange.Cells[i, j].Value != null)
        //            {
        //                string str = xlRange.Cells[i, j].Value.ToString();
        //                loadExcelClause[i - 1, j - 1] = str;
        //            }
        //        }
        //    }

        //    // Xu ly noi dung tren Treeview
        //    trvTestCases.Nodes.Clear();
        //    string file_contents = content;
        //    //Console.WriteLine(content);
        //    string[] lines = file_contents.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        //    int node, root;
        //    Dictionary<int, TreeNode> parents = new Dictionary<int, TreeNode>();
        //    foreach (string text_line in lines)
        //    {
        //        // See how many tabs are at the start of the line.
        //        int level = text_line.Length - text_line.TrimStart('+').Length;
        //        node = level;
        //        root = level - 1;
        //        // Add the new node.
        //        if (level == 0)
        //        {
        //            parents[level] = trvTestCases.Nodes.Add(text_line.Trim());
        //        }
        //        else
        //        {
        //            parents[level] = parents[level - 1].Nodes.Add(text_line.Trim());
        //        }
        //        parents[level].EnsureVisible();
        //        parents[level].Checked = true;
        //    }
        //    if (trvTestCases.Nodes.Count > 0)
        //        trvTestCases.Nodes[0].EnsureVisible();
        //    System.Runtime.InteropServices.Marshal.ReleaseComObject(xlApp);
        //    System.Diagnostics.Process[] process = System.Diagnostics.Process.GetProcessesByName("Excel");
        //    foreach (System.Diagnostics.Process p in process)
        //    {
        //        if (!string.IsNullOrEmpty(p.ProcessName))
        //        {
        //            try
        //            {
        //                p.Kill();
        //            }
        //            catch { }
        //        }
        //    }
        //    Console.WriteLine("Load Setup File: " + filename);
        //    //}
        //    //catch(Exception e)
        //    //{
        //    //    Console.WriteLine("Load Setup File: FAIL");
        //    //}
        //}

        //
        // File -> Exit
        //
        public void OpenFileData(string filename)
        {
            // Create Excel application instance
            Excel.Application xlApp = new Excel.Application();
            Excel.Workbook xlWorkbook = null;
            string content = "";

            try
            {
                // Open the Excel file
                xlWorkbook = xlApp.Workbooks.Open(filename);
                Excel.Worksheet xlWorksheet = xlWorkbook.Sheets[1]; // Assuming data is on the first sheet
                Excel.Range xlRange = xlWorksheet.UsedRange;
                int rowCount = xlRange.Rows.Count;
                int colCount = xlRange.Columns.Count;
                //Load noi dung bai do tu file excel vao mang loadExcel
                Array.Clear(loadExcelClause, 0, loadExcelClause.Length);
                for (int i = 2; i <= rowCount; i++)
                {
                    //string tmp = xlRange.Cells[i, 1].Value.ToString(); && xlRange.Cells[i, 1].Value.StartsWith("+ ")
                    if (xlRange.Cells[i, 1].Value != null)
                    {
                        string tmp = xlRange.Cells[i, 1].Value.ToString();
                        if (tmp.StartsWith("+ "))
                        {
                            //Console.WriteLine($"tmp{i}= {tmp}");
                        }

                        content += xlRange.Cells[i, 1].Value.ToString() + '\n';
                    }
                    for (int j = 1; j <= 20; j++)
                    {
                        if (xlRange.Cells[i, 1].Value != null && xlRange.Cells[i, j].Value != null)
                        {
                            string str = xlRange.Cells[i, j].Value.ToString();
                            loadExcelClause[i - 1, j - 1] = str;
                        }
                    }
                }

                // Clear existing nodes
                trvTestCases.Nodes.Clear();
                string file_contents = content;
                //Console.WriteLine(content);
                string[] lines = file_contents.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                int node, root;
                Dictionary<int, TreeNode> parents = new Dictionary<int, TreeNode>();
                foreach (string text_line in lines)
                {
                    // See how many tabs are at the start of the line.
                    int level = text_line.Length - text_line.TrimStart('+').Length;
                    node = level;
                    root = level - 1;
                    // Add the new node.
                    if (level == 0)
                    {
                        parents[level] = trvTestCases.Nodes.Add(text_line.Trim());
                    }
                    else
                    {
                        parents[level] = parents[level - 1].Nodes.Add(text_line.Trim());
                    }
                    parents[level].EnsureVisible();
                    parents[level].Checked = true;
                }
                if (trvTestCases.Nodes.Count > 0)
                    trvTestCases.Nodes[0].EnsureVisible();

                // Expand all nodes
                trvTestCases.ExpandAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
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

        //==========================================================================

        //++++++++++++++++++++ TREVIEW MENU ITEMS ++++++++++++++++++++++++++++++++

        //treeView1_NodeMouseClick 
        //
        void trvTestCases_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            //lblCurrentNode.Text = e.Node.Text;

            //selectedNode = e.Node;
            //dgvNodeParams.DataSource = null;
            //dgvNodeParams.Rows.Clear();
            //dgvNodeParams.Columns.Clear();
            //dgvNodeParams.DefaultCellStyle.Font = new Font("Arial", 10);



            //if (e.Node.Text == "Devices List")
            //{
            //    dgvNodeParams.DataSource = ToDataTable(SelectedPlan.Devices);
            //    //chi cho phep cot IP va Port duoc sua
            //    foreach (DataGridViewColumn col in dgvNodeParams.Columns)
            //    {
            //        if (col.Name != "IpAddress" && col.Name != "Port")
            //        {
            //            col.ReadOnly = true;
            //        }
            //    }
            //}
            //else
            //{
            //    TreeNodeModel currentNode = e.Node.Tag as TreeNodeModel;
            //    TreeNodeModel node = FindTreeItemsTreeNodeModel(currentNode, TreeItems);
            //    if (node != null)
            //    {
            //        if (node.TestModel is Specification specs)
            //        {
            //            //define datagridview headers
            //            dgvNodeParams.Columns.Add("PARAMETER", "PARAMETER");
            //            dgvNodeParams.Columns.Add("VALUE", "VALUE");
            //            dgvNodeParams.Columns.Add("UNIT", "UNIT");
            //            dgvNodeParams.Columns.Add("DESCRIPTION", "DESCRIPTION");
            //            foreach (Parameter param in specs.Parameters)
            //            {
            //                dgvNodeParams.Rows.Add(param.Name, param.Value, param.Unit, param.Description);
            //            }
            //            //disable Cell Editable
            //            dgvNodeParams.Columns[0].ReadOnly = true;
            //            dgvNodeParams.Columns[2].ReadOnly = true;
            //            dgvNodeParams.Columns[3].ReadOnly = true;
            //            dgvNodeParams.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            //        }
            //    }
            //}
        }

        public void LoadVSGSetup(string powervsg, string freqvsg)
        {
            //VSG2.SetICSWaveform(powervsg, freqvsg);
            VSG2.SetACSWaveform(powervsg, freqvsg);
        }

        private void HelpToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // mở file theo đường dẫn
            string filename = directionPathTemplate + "Autotool_manual.doc";
            Process.Start(filename);
        }

        //
        //treeView1_AfterCheck
        //
        void trvTestCases_AfterCheck(object sender, TreeViewEventArgs e)
        {
            if (e.Action != TreeViewAction.Unknown)
            {
                if (e.Node.Nodes.Count > 0)
                {
                    /* Calls the CheckAllChildNodes method, passing in the current 

                    Checked value of the TreeNode whose checked state changed. */
                    this.CheckAllChildNodes(e.Node, e.Node.Checked);
                }
            }
            SelectParents(e.Node, e.Node.Checked);
        }

        //
        //CheckAllChildNodes
        //
        private void CheckAllChildNodes(TreeNode treeNode, bool nodeChecked)
        {
            foreach (TreeNode node in treeNode.Nodes)
            {
                node.Checked = nodeChecked;

                if (node.Nodes.Count > 0)
                {
                    // If the current node has child nodes, call the CheckAllChildsNodes method recursively.
                    this.CheckAllChildNodes(node, nodeChecked);
                }
            }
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
        //

        //==========================================================================
        //TODO: Background worker
        //++++++++++++++++++ BACKGROUND WORKER +++++++++++++++++++++++++++++++++++++

        //measurementBackgroundWorker_DoWork
        //
        public void measurementBackgroundWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            // in put
            string PassFail = fail;
            string[] Result = new string[5];

            double[] dbRS = new double[20];
            double?[] tseRS = new double?[20];
            double limitMin = 0;
            double limitMax = 0;
            string result = "";
            double tp = 0;
            double RS = 0;
            double? nRS;
            string mode = "";
            string NRTM = "";
            string note = "";
            // out put
            string[] transPeriod = new string[32];
            string aclrAdjLower = "";
            string aclrAdjUpper = "";
            string aclrAlt1Lower = "";
            string aclrAlt1Upper = "";
            string[] evm = new string[13];
            string[,] freqError = new string[32, 6];
            string[] taeMeas = new string[32];
            string[] tse = new string[9];
            double[] imdACLR = new double[6];
            double[] imdSEM = new double[6];
            double?[,] TSE = new double?[20, 20];
            double[] intraACLR = new double[4];
            double[] intraSEM = new double[4];
            string[,] OFDM = new string[32, 6];
            string[,] Transient = new string[32, 6];
            string[] noise = new string[32];
            int loopTime = 3;
            int timeout = 0;

            // Set frequency for RRU
            LogText($"LOG: Set frequency to RRU: {setFrequency} MHz");
            //set tan so cho thiet bi
            BBU.CHG_Freq(setFrequency);
            OOBexcludeColocationRange = chckExcludeCoLoRange.Checked; //27.3.2024 - OOB option - include/exclude Co-location Bands
            //BBU.TDD_MODE("CALIB");

            //TODO: Assign Role
            VSG1.Name = "Wanted Signal";
            VSG2.Name = "Interference Signal";
            VSG3.Name = "CW Signal";
            rfSwitch1.Name = "RFS-Master";
            rfSwitch2.Name = "RFS-D1";
            rfSwitch3.Name = "RFS-D2";

            deltaFoobValue = double.Parse(deltaFoob.Text) * 1e6; //in Hz

            //10.1.2024 - clear Chart
            //chart1.Series.Clear();



            //start time 
            LogText("-----------------------------------------------------------");
            LogText("MEASUREMENT START: " + DateTime.Now.ToString("f"));
            LogText("-----------------------------------------------------------");

            for (int i = 0; i < numberMeasClause; i++) //    measClause.GetLength(0)    
            {
                if (measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                if (measClause[i, 0] != null)
                {
                    #region LoadBlock
                    //if (measClause[i, 5] == "1")
                    //{
                    //    if (loadBlock != "Chapter6_1")
                    //    {
                    //        Chapter6_1 chapter6_1Form = new Chapter6_1();
                    //        chapter6_1Form.ShowDialog();
                    //        loadBlock = "Chapter6_1";

                    //    }

                    //}
                    //else if (measClause[i, 5] == "2")
                    //{
                    //    if (loadBlock != "Chapter6_2")
                    //    {
                    //        Chapter6_3 chapter6_2Form = new Chapter6_3();
                    //        chapter6_2Form.ShowDialog();
                    //        loadBlock = "Chapter6_2";
                    //    }
                    //}
                    //else if (measClause[i, 5] == "3")
                    //{
                    //    if (loadBlock != "Chapter6_3")
                    //    {
                    //        Chapter6_3 chapter6_3Form = new Chapter6_3();
                    //        chapter6_3Form.ShowDialog();
                    //        loadBlock = "Chapter6_3";
                    //    }
                    //}
                    //else if (measClause[i, 5] == "4")
                    //{
                    //    if (loadBlock != "Chapter6_4")
                    //    {
                    //        Chapter6_4 chapter6_4Form = new Chapter6_4();
                    //        chapter6_4Form.ShowDialog();
                    //        loadBlock = "Chapter6_4";
                    //    }
                    //}
                    //else if (measClause[i, 5] == "5")
                    //{
                    //    if (loadBlock != "Chapter6_5")
                    //    {
                    //        Chapter6_5 chapter6_5Form = new Chapter6_5();
                    //        chapter6_5Form.ShowDialog();
                    //        loadBlock = "Chapter6_5";
                    //    }
                    //}
                    #endregion
                    if(testingMode=="TX")
                    {
                        //set cong xuat dau ra cho thiet bi
                        BBU.CHG_RRU_POWER(int.Parse(setPower));
                    }
                    
                    //========= 25.5.2024 - Sửa code cho server Redhat ===========
                    for (int j = 0; j < setPort.Length; j++)
                    {                        
                        while (timeout < loopTime)
                        {
                            bool reTest = false;// Switch den port Nx
                            if (setPort[j]) // checking Port J is checked or not , if Port J is checked the return value is true
                            {                                
                                //when switch a new port, check if background worker is canceled.
                                if (measurementBackgroundWorker.CancellationPending) return;
                                System.Threading.Thread.Sleep(1);

                                if (measClause[i, 0] == "+ TX Calibration")
                                {
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);
                                    string gainDefault = measClause[i, 5];
                                    string powerExpected = txtPower.Text;
                                    limitMax = double.Parse(powerExpected) + 0.5;
                                    limitMin = double.Parse(powerExpected) - 0.5;
                                    Measurement.calibTX(VSA, BBU, RRU, "1", (j + 1).ToString(), mode, arrAttDL[j], setFrequency, gainDefault, powerExpected, out Result[0], out Result[1], out Result[2]);
                                    bool isSuccess = double.TryParse(Result[0], out RS);
                                    string gain;
                                    BBU.SHW_TX_GAIN((j + 1).ToString(), out gain);
                                    if (isSuccess)
                                    {
                                        RS = Math.Round(RS, 1);
                                        if ((RS < limitMin || RS > limitMax))
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                        BBU.PREPARE_CALIB_RRU((j + 1).ToString(), gainDefault);
                                    }
                                    BBU.CHG_RRU_POWER(1000);
                                    LogText("TRX" + (j + 1) + " Power : vsa reading " + RS + "dBm"); //+ " rru reading " + antPower + "dBm"
                                    dataCalibTx[j, 0] = measClause[i, 2]; // 0 Min limit, 1 Reading Value, 2 Max limit, 3 Testing Time, 4 Result. 
                                    dataCalibTx[j, 1] = result;     // 1 Reading Value
                                    dataCalibTx[j, 2] = measClause[i, 3]; // 2 Max limit
                                    dataCalibTx[j, 3] = DateTime.Now.ToString("hh:mm:ss");
                                    dataCalibTx[j, 4] = PassFail;
                                }
                                #region Downlink 
                                #region Pout
                                if (measClause[i, 0] == "+ Base station output power")
                                {
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    limitMax = double.Parse(measClause[i, 3].ToString());
                                    limitMin = double.Parse(measClause[i, 2].ToString());

                                    Measurement.Output5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out Result[0]); //arrAttDL duoc update tu ham doc csv
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++

                                    bool isSuccess = double.TryParse(Result[0], out RS);
                                    if (isSuccess)
                                    {
                                        RS = Math.Round(RS, 1);
                                        if (RS < limitMin || RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataPout[j, 0] = PassFail;  // 4 Result
                                    dataPout[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataPout[j, 2] = result;     // 1 Reading Value
                                }
                                #endregion
                                #region OBW
                                else if (measClause[i, 0] == "+ Occupied bandwidth")
                                {
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    limitMin = 0;

                                    Measurement.OBW5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setBandwidth, out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++

                                    double tmp;
                                    bool isSuccess = double.TryParse(Result[0], out tmp);
                                    if (isSuccess)
                                    {
                                        RS = Math.Abs(tmp / 1000000);
                                        RS = Math.Round(RS, 1);
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {

                                            PassFail = pass;

                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataOBW[j, 0] = PassFail;  // 4 Result
                                    dataOBW[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataOBW[j, 2] = result;     // 1 Reading Value
                                }
                                #endregion
                                #region ACLR
                                else if (measClause[i, 0] == "+ Adjacent channel leakage power TM1.1")
                                {
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 2], out limitMin);

                                    Measurement.ACLRPower5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out Result[1], out aclrAdjLower, out aclrAdjUpper, out aclrAlt1Lower, out aclrAlt1Upper);

                                    if (double.TryParse(aclrAdjLower, out double tmp))
                                    {
                                        double.TryParse(aclrAdjLower, out double tmp1);
                                        double.TryParse(aclrAdjUpper, out double tmp2);
                                        double.TryParse(aclrAlt1Lower, out double tmp3);
                                        double.TryParse(aclrAlt1Upper, out double tmp4);
                                        double tmp5 = Math.Max(tmp1, tmp2);
                                        double tmp6 = Math.Max(tmp3, tmp4);
                                        RS = Math.Abs(Math.Max(tmp5, tmp6));
                                        RS = Math.Round(RS, 1);
                                        if (RS < limitMin)
                                        {
                                            //BBU.CHG_RRU_POWER(int.Parse(setPower));
                                            PassFail = fail;
                                            reTest = true;
                                            if (timeout == loopTime-1)
                                            {
                                                TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                            }
                                        }
                                        else
                                        {
                                            TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataACLR[j, 0, 0] = PassFail;  // 4 Result
                                    dataACLR[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataACLR[j, 0, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Adjacent channel leakage power TM1.2")
                                {
                                    mode = "NRTM_12";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 2], out limitMin);

                                    Measurement.ACLRPower5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out Result[1], out aclrAdjLower, out aclrAdjUpper, out aclrAlt1Lower, out aclrAlt1Upper);
;
                                    if (double.TryParse(aclrAdjLower, out double tmp))
                                    {
                                        double.TryParse(aclrAdjLower, out double tmp1);
                                        double.TryParse(aclrAdjUpper, out double tmp2);
                                        double.TryParse(aclrAlt1Lower, out double tmp3);
                                        double.TryParse(aclrAlt1Upper, out double tmp4);
                                        double tmp5 = Math.Max(tmp1, tmp2);
                                        double tmp6 = Math.Max(tmp3, tmp4);
                                        RS = Math.Abs(Math.Max(tmp5, tmp6));
                                        RS = Math.Round(RS, 1);
                                        if (RS < limitMin)
                                        {
                                            //BBU.CHG_RRU_POWER(int.Parse(setPower));
                                            PassFail = fail;
                                            reTest = true;
                                            if (timeout == loopTime-1)
                                            {
                                                TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                            }
                                        }                                        
                                        else
                                        {
                                            TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataACLR[j, 1, 0] = PassFail;  // 4 Result
                                    dataACLR[j, 1, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataACLR[j, 1, 2] = result;     // 1 Reading Value
                                }
                                #endregion
                                #region OBUE
                                else if (measClause[i, 0] == "+ Operating band Unwanted emissions TM1.1")
                                {
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);

                                    Measurement.SEM5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out dbRS[1], out dbRS[2], out dbRS[3], out dbRS[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    //TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1));
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    RS = Math.Round(dbRS[0], 1);
                                    if (RS > limitMax)
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    else
                                    {
                                        TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                        PassFail = pass;
                                    }
                                    result = RS.ToString();
                                    dataSEM[j, 0, 0] = PassFail;
                                    dataSEM[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataSEM[j, 0, 2] = Math.Round(dbRS[1], 1).ToString();
                                    dataSEM[j, 0, 3] = Math.Round(dbRS[2], 1).ToString();
                                    dataSEM[j, 0, 4] = Math.Round(dbRS[3], 1).ToString();
                                }
                                else if (measClause[i, 0] == "+ Operating band Unwanted emissions TM1.2")
                                {
                                    mode = "NRTM_12";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 3], out limitMax);

                                    Measurement.SEM5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out dbRS[1], out dbRS[2], out dbRS[3], out dbRS[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    //TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1));
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    RS = Math.Round(dbRS[0], 1);
                                    if (RS > limitMax)
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    else
                                    {
                                        TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                        PassFail = pass;
                                    }
                                    result = RS.ToString();
                                    dataSEM[j, 1, 0] = PassFail;
                                    dataSEM[j, 1, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataSEM[j, 1, 2] = dbRS[1].ToString();
                                    dataSEM[j, 1, 3] = dbRS[2].ToString();
                                    dataSEM[j, 1, 4] = dbRS[3].ToString();
                                }
                                #endregion
                                #region EVM
                                else if (measClause[i, 0] == "+ Modulation quality TM2.0")
                                {
                                    mode = "NRTM_20";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    Measurement.EVMFreqErr5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out evm, out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    dataFreqErr[j, 0, 0] = Result[0];
                                    bool isSuccess = double.TryParse(evm[2], out RS); //evm[3] giá trị EVM 256QAM
                                    if (isSuccess)
                                    {
                                        RS = Math.Round(RS, 1);
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataEVM[j, 0, 0] = PassFail;  // 4 Result
                                    dataEVM[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataEVM[j, 0, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Frequency error TM2.0")
                                {
                                    mode = "NRTM_20";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    limitMax = double.Parse(measClause[i, 3]);
                                    bool isSuccess = double.TryParse(dataFreqErr[j, 0, 0], out RS);
                                    if (isSuccess)
                                    {
                                        RS = Math.Abs(Math.Round(RS, 1));
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataFreqErr[j, 0, 0] = PassFail;  // 4 Result
                                    dataFreqErr[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataFreqErr[j, 0, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Modulation quality TM2.0a")
                                {
                                    mode = "NRTM_20a";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    Measurement.EVMFreqErr5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out evm, out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    OFDM[j, 0] = evm[10]; // giá trị OFDM power 2.0a
                                    dataFreqErr[j, 1, 0] = Result[0];
                                    limitMax = double.Parse(measClause[i, 3]);
                                    bool isSuccess = double.TryParse(evm[3], out RS); //evm[3] giá trị EVM 256QAM
                                    if (isSuccess)
                                    {
                                        RS = Math.Round(RS, 1);
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataEVM[j, 1, 0] = PassFail;  // 4 Result
                                    dataEVM[j, 1, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataEVM[j, 1, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Frequency error TM2.0a")
                                {
                                    mode = "NRTM_20a";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    limitMax = double.Parse(measClause[i, 3]);
                                    bool isSuccess = double.TryParse(dataFreqErr[j, 1, 0], out RS);
                                    if (isSuccess)
                                    {
                                        RS = Math.Abs(Math.Round(RS, 1));
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataFreqErr[j, 1, 0] = PassFail;  // 4 Result
                                    dataFreqErr[j, 1, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataFreqErr[j, 1, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Modulation quality TM3.1")
                                {
                                    mode = "NRTM_31";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    Measurement.EVMFreqErr5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out evm, out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    dataFreqErr[j, 2, 0] = Result[0];
                                    bool isSuccess = double.TryParse(evm[2], out RS); //evm[3] giá trị EVM 64QAM
                                    if (isSuccess)
                                    {
                                        RS = Math.Round(RS, 1);
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataEVM[j, 2, 0] = PassFail;  // 4 Result
                                    dataEVM[j, 2, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataEVM[j, 2, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Frequency error TM3.1")
                                {
                                    mode = "NRTM_31";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    limitMax = double.Parse(measClause[i, 3]);
                                    bool isSuccess = double.TryParse(dataFreqErr[j, 3, 0], out RS);
                                    if (isSuccess)
                                    {
                                        RS = Math.Abs(Math.Round(RS, 1));
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataFreqErr[j, 2, 0] = PassFail;  // 4 Result
                                    dataFreqErr[j, 2, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataFreqErr[j, 2, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Modulation quality TM3.1a")
                                {
                                    mode = "NRTM_31a";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    Measurement.EVMFreqErr5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out evm, out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    OFDM[j, 1] = evm[10]; // giá trị OFDM power 2.0a
                                    dataFreqErr[j, 3, 0] = Result[0];
                                    bool isSuccess = double.TryParse(evm[3], out RS); //evm[3] giá trị EVM 256QAM
                                    if (isSuccess)
                                    {
                                        RS = Math.Round(RS, 1);
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataEVM[j, 3, 0] = PassFail;  // 4 Result
                                    dataEVM[j, 3, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataEVM[j, 3, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Frequency error TM3.1a")
                                {
                                    mode = "NRTM_31a";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    limitMax = double.Parse(measClause[i, 3]);
                                    bool isSuccess = double.TryParse(dataFreqErr[j, 3, 0], out RS);
                                    if (isSuccess)
                                    {
                                        RS = Math.Abs(Math.Round(RS, 1));
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataFreqErr[j, 3, 0] = PassFail;  // 4 Result
                                    dataFreqErr[j, 3, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataFreqErr[j, 3, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Modulation quality TM3.2")
                                {
                                    mode = "NRTM_32";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    Measurement.EVMFreqErr5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out evm, out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    dataFreqErr[j, 4, 0] = Result[0];
                                    bool isSuccess = double.TryParse(evm[1], out RS); //giá trị EVM 16QAM
                                    if (isSuccess)
                                    {
                                        RS = Math.Round(RS, 1);
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataEVM[j, 4, 0] = PassFail;  // 4 Result
                                    dataEVM[j, 4, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataEVM[j, 4, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Frequency error TM3.2")
                                {
                                    mode = "NRTM_32";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    limitMax = double.Parse(measClause[i, 3]);
                                    bool isSuccess = double.TryParse(dataFreqErr[j, 4, 0], out RS);
                                    if (isSuccess)
                                    {
                                        RS = Math.Abs(Math.Round(RS, 1));
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataFreqErr[j, 4, 0] = PassFail;  // 4 Result
                                    dataFreqErr[j, 4, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataFreqErr[j, 4, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Modulation quality TM3.3")
                                {
                                    mode = "NRTM_33";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    Measurement.EVMFreqErr5G(VSA, BBU, mode, arrAttDL[j], (j + 1), setFrequency, setPower, setBandwidth, out evm, out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    dataFreqErr[j, 5, 0] = Result[0];
                                    bool isSuccess = double.TryParse(evm[0], out RS); //giá trị EVM QPSK
                                    if (isSuccess)
                                    {
                                        RS = Math.Round(RS, 1);
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataEVM[j, 5, 0] = PassFail;  // 4 Result
                                    dataEVM[j, 5, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataEVM[j, 5, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Frequency error TM3.3")
                                {
                                    mode = "NRTM_33";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    limitMax = double.Parse(measClause[i, 3]);
                                    bool isSuccess = double.TryParse(dataFreqErr[j, 5, 0], out RS);
                                    if (isSuccess)
                                    {
                                        RS = Math.Abs(Math.Round(RS, 1));
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataFreqErr[j, 5, 0] = PassFail;  // 4 Result
                                    dataFreqErr[j, 5, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataFreqErr[j, 5, 2] = result;     // 1 Reading Value
                                }
                                #endregion
                                #region TDR
                                else if (measClause[i, 0] == "+ Total power dynamic range")
                                {
                                    mode = "NRTM_31";
                                    //code hien tai bai do nay chua chay doc lap duoc 
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    limitMin = double.Parse(measClause[i, 2]);
                                    RS = Math.Abs(double.Parse(OFDM[j, 1]) - double.Parse(OFDM[j, 0]));
                                    RS = Math.Round(RS, 1);
                                    if (RS >= limitMin)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    result = RS.ToString();
                                    dataTotalDR[j, 0] = PassFail;  // 4 Result
                                    dataTotalDR[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataTotalDR[j, 2] = result;     // 1 Reading Value
                                }
                                #endregion TDR
                                #region SPUR
                                else if (measClause[i, 0] == "+ Transmitter spurious emissions")
                                {
                                    NRTM = "NRTM_11";
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    lblStatusProgress_TextChanged(measClause[i, 0] + " :Port " + (j + 1));
                                    PassFail = pass;

                                    while (PassFail == pass) // Neu 1 chi tieu FAIL thi thoat vong lap ko do chi tieu khac nua
                                    {
                                        for (int i1 = 0; i1 < numbersubmeasClause; i1++)
                                        {
                                            int count = 0;
                                            while (count < 3)
                                            {
                                                if (measurementBackgroundWorker.CancellationPending) return;
                                                System.Threading.Thread.Sleep(1);
                                                if (submeasClause[i1, 0] != null)
                                                {
                                                    MessageBox.Show("Đổi sang Port" + (j + 1));
                                                    if (measurementBackgroundWorker.CancellationPending) return;
                                                    System.Threading.Thread.Sleep(1);

                                                    if (submeasClause[i1, 0] == "++ General")
                                                    {
                                                        limitMax = double.Parse(submeasClause[i1, 3]);
                                                        BBU.CHG_RRU_POWER(int.Parse(txtPWR.Text));
                                                        // Spurious General 
                                                        Measurement.Spur5G(VSA, BBU, "General", NRTM, arrAttDL[j], j + 1, setFrequency, "", out tseRS);
                                                        //==============19.2.2024 save screen shot =====================
                                                        SaveCSVdata(VSA, "General", measClause[i, 0], "P" + (j + 1), setFrequency);
                                                        TakeScreenshotVSA(VSA, "General", measClause[i, 0], "P" + (j + 1), setFrequency);
                                                        BBU.CHG_RRU_POWER(1000);
                                                        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                                        for (int i2 = 0; i2 < tseRS.Length; i2++)
                                                        {
                                                            if (tseRS[i2] != null)
                                                            {
                                                                TSE[0, i2] = tseRS[i2];
                                                                if (TSE[0, i2] > 0)
                                                                {
                                                                    reTest = true;
                                                                }
                                                                else { reTest = false; }
                                                            }
                                                        }
                                                    }
                                                    else if (submeasClause[i1, 0] == "++ Protection")
                                                    {
                                                        limitMax = double.Parse(submeasClause[i1, 3]);
                                                        BBU.CHG_RRU_POWER(int.Parse(txtPWR.Text));
                                                        // Spurious Protection
                                                        Measurement.Spur5G(VSA, BBU, "Protection", NRTM, arrAttDL[j], j + 1, setFrequency, "", out tseRS);
                                                        //==============19.2.2024 save screen shot =====================
                                                        SaveCSVdata(VSA, "Protection", measClause[i, 0], "P" + (j + 1), setFrequency);
                                                        TakeScreenshotVSA(VSA, "Protection", measClause[i, 0], "P" + (j + 1), setFrequency);
                                                        BBU.CHG_RRU_POWER(1000);
                                                        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                                        for (int i2 = 0; i2 < tseRS.Length; i2++)
                                                        {
                                                            if (tseRS[i2] != null)
                                                            {
                                                                TSE[1, i2] = tseRS[i2];
                                                                if (TSE[1, i2] > 0)
                                                                {
                                                                    reTest = true;
                                                                }
                                                                else { reTest = false; }
                                                            }
                                                        }
                                                    }
                                                    else if (submeasClause[i1, 0] == "++ Co existence")
                                                    {
                                                        limitMax = double.Parse(submeasClause[i1, 3]);
                                                        BBU.CHG_RRU_POWER(int.Parse(txtPWR.Text));
                                                        // Spurious Co-ex BW100K
                                                        Measurement.Spur5G(VSA, BBU, "Co-existance", NRTM, arrAttDL[j], j + 1, setFrequency, "100kHz", out tseRS);
                                                        //==============19.2.2024 save screen shot =====================
                                                        SaveCSVdata(VSA, "Co-existance", measClause[i, 0], "P" + (j + 1), setFrequency);
                                                        TakeScreenshotVSA(VSA, "Co-existance", measClause[i, 0], "P" + (j + 1), setFrequency);
                                                        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                                        for (int i2 = 0; i2 < tseRS.Length; i2++)
                                                        {
                                                            if (tseRS[i2] != null)
                                                            {
                                                                TSE[2, i2] = tseRS[i2];
                                                                if (TSE[2, i2] > 0)
                                                                {
                                                                    reTest = true;
                                                                }
                                                                else { reTest = false; }
                                                            }
                                                        }
                                                        // Spurious Co-ex BW1M
                                                        Measurement.Spur5G(VSA, BBU, "Co-existance", NRTM, arrAttDL[j], j + 1, setFrequency, "1MHz", out tseRS);
                                                        //==============19.2.2024 save screen shot =====================
                                                        SaveCSVdata(VSA, "Co-existance", measClause[i, 0], "P" + (j + 1), setFrequency);
                                                        TakeScreenshotVSA(VSA, "Co-existance", measClause[i, 0], "P" + (j + 1), setFrequency);
                                                        BBU.CHG_RRU_POWER(1000);
                                                        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                                        for (int i2 = 0; i2 < tseRS.Length; i2++)
                                                        {
                                                            if (tseRS[i2] != null)
                                                            {
                                                                TSE[3, i2] = tseRS[i2];
                                                                if (TSE[3, i2] > 0)
                                                                {
                                                                    reTest = true;
                                                                }
                                                                else { reTest = false; }
                                                            }
                                                        }
                                                    }
                                                    else if (submeasClause[i1, 0] == "++ Co location")
                                                    {
                                                        limitMax = double.Parse(submeasClause[i1, 3]);
                                                        BBU.CHG_RRU_POWER(int.Parse(txtPWR.Text));
                                                        // Spurious Co-lo 
                                                        Measurement.Spur5G(VSA, BBU, "Co-location", NRTM, arrAttDL[j], j + 1, setFrequency, "", out tseRS);
                                                        //==============19.2.2024 save screen shot =====================
                                                        SaveCSVdata(VSA, "Co-location", measClause[i, 0], "P" + (j + 1), setFrequency);
                                                        TakeScreenshotVSA(VSA, "Co-location", measClause[i, 0], "P" + (j + 1), setFrequency);
                                                        BBU.CHG_RRU_POWER(1000);
                                                        //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                                        for (int i2 = 0; i2 < tseRS.Length; i2++)
                                                        {
                                                            if (tseRS[i2] != null)
                                                            {
                                                                TSE[4, i2] = tseRS[i2];
                                                                if (TSE[4, i2] > 0)
                                                                {
                                                                    reTest = true;
                                                                }
                                                                else { reTest = false; }
                                                            }
                                                        }
                                                    }
                                                    // Neu reTest fail
                                                    if (reTest)
                                                    {
                                                        count++;
                                                    }
                                                    else
                                                    { count = 3; break; }
                                                }
                                            }
                                            //tseRS[] : Mang ket qua tra ve cua moi lan do. tseRS[i] co the la null
                                            // TSE[,] : Mang ket qua cua moi lan do 
                                            // 
                                            nRS = -100;
                                            for (int i11 = 0; i11 < tseRS.Length; i11++)
                                            {
                                                if ((tseRS[i11] != null))
                                                {
                                                    for (int i2 = 0; i2 < tseRS.Length; i2++)
                                                    {
                                                        if ((TSE[i11, i2] != null))
                                                        {
                                                            if (TSE[i11, i2] > nRS)
                                                            {
                                                                nRS = TSE[i11, i2];
                                                            }
                                                        }
                                                    }
                                                }
                                            } // Tim max tseRS[]
                                            if (nRS > 0) { PassFail = fail; }
                                            else { PassFail = pass; }
                                            result = Math.Round((double)nRS, 1).ToString();
                                        }
                                        break; // 
                                    }
                                    dataTXSUPR[j, 0] = PassFail;  // Result
                                    dataTXSUPR[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // Testing Time
                                    Console.WriteLine("Ket qua cuoi cung  " + result);
                                }
                                #endregion SPUR
                                #region ON/OFF Power
                                else if (measClause[i, 0] == "+ Transmitter OFF Power")
                                {
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathOnOff, measClause[i, 0], j, mode);

                                    RFSwitchRRUPort("TX", j);
                                    //RRU properties
                                    RRU.Testcase = TestCase.TX;
                                    RRU.CurrentTestingPort = j + 1;
                                    RRU.CurrentTestingSpec = measClause[i, 0].Replace("+ ", "");
                                    RRU.ReadATTfromCSVdir(rruCSVFilePathOnOff, "TX", double.Parse(setFrequency));
                                    MessageBox.Show("Đổi sang port " + (j + 1), "Thông báo");
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    BBU.CHG_RRU_POWER(int.Parse(setPower));
                                    lblStatusProgress_TextChanged(measClause[i, 0] + " :Port " + (j + 1));
                                    LogText(measClause[i, 0] + " :Port " + (j + 1));
                                    LogText("Test time: " + (timeout + 1));
                                    limitMax = double.Parse(measClause[i, 3]);
                                    Measurement.OnOffPower5G(VSA, BBU, mode, j + 1, arrAttDL[j], setFrequency, out Result[0], out Result[1]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    LogText("On/Off Power port " + (j + 1) + ":" + Result[0] + " dBm/MHz");
                                    LogText("On/Off Transient port " + (j + 1) + ":" + Result[1] + " us");
                                    Transient[j, 1] = Result[1];
                                    bool isSuccess = double.TryParse(Result[0], out RS);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    BBU.CHG_RRU_POWER(1000);
                                    if (isSuccess)
                                    {
                                        RS = Math.Round(RS, 1);
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataOnOffPower[j, 0] = PassFail;  // 4 Result
                                    dataOnOffPower[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataOnOffPower[j, 2] = result;     // 1 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Transmitter transient period")
                                {
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathOnOff, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    limitMax = double.Parse(measClause[i, 3]);
                                    RS = double.Parse(Transient[j, 1]);
                                    if (RS <= limitMax)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    result = RS.ToString();
                                    dataTransient[j, 0] = PassFail;  // 4 Result
                                    dataTransient[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataTransient[j, 2] = result;     // 1 Reading Value
                                }
                                #endregion
                                #region TAE
                                else if (measClause[i, 0] == "+ Time alignment error")
                                {
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    LogText("Test time: " + (timeout + 1));
                                    limitMin = double.Parse(measClause[i, 2]);
                                    limitMax = double.Parse(measClause[i, 3]);

                                    string taeref = taetmp;
                                    Measurement.TAEMeasurement(VSA, BBU, mode, (j + 1), arrAttDL[j], setFrequency, ref taeref, ref Result);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    taetmp = taeref;
                                    bool isSuccess = double.TryParse(Result[0], out RS);
                                    if (isSuccess)
                                    {
                                        RS = Math.Round(RS, 1);
                                        if (limitMin > RS || RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                    }
                                    else
                                    {
                                        result = error;
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    dataTAE[j, 0] = PassFail;  // 4 Result
                                    dataTAE[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataTAE[j, 2] = result;     // 1 Reading Value
                                }
                                #endregion
                                #region IMD ACLR
                                else if (measClause[i, 0] == "+ Transmitter intermodulation (ACLR)")
                                {
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathIMDTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    MessageBox.Show("Đổi sang Port" + (j + 1), "Thông báo");
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);
                                    BBU.CHG_RRU_POWER(int.Parse(setPower));
                                    for (int i1 = 0; i1 < 6; i1++)
                                    {
                                        if (double.Parse(measClause[i, 6]) < double.Parse(measClause[i, i1 + 7]))
                                        {
                                            MessageBox.Show($"Công suất {measClause[i, i1 + 7]} vượt quá giá trị cho phép", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                            BBU.StopProcess();
                                            clearFlag = true;
                                            if (measurementBackgroundWorker.IsBusy == true)
                                            {
                                                measurementBackgroundWorker.CancelAsync();
                                            }
                                            timerProcess.Stop();
                                            btnConnect_Enable();
                                            lblStatusProgress_TextChanged("Đã dừng");
                                        }
                                    }
                                    Measurement.IMDACLR5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setBandwidth, "-25", measClause[i, 7], out RS);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -25", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdACLR[0] = RS;
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDACLR5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setBandwidth, "25", measClause[i, 12], out RS);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +25", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdACLR[1] = RS;
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDACLR5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setBandwidth, "-15", measClause[i, 8], out RS);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -15", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdACLR[2] = RS;
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDACLR5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setBandwidth, "15", measClause[i, 11], out RS);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +15", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdACLR[3] = RS;
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDACLR5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setBandwidth, "-5", measClause[i, 9], out RS);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -5", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdACLR[4] = RS;
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDACLR5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setBandwidth, "5", measClause[i, 10], out RS);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +5", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdACLR[5] = RS;
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    BBU.CHG_RRU_POWER(1000);

                                    RS = 100;
                                    for (int x = 0; x < 6; x++)
                                    {
                                        if (imdACLR[x] < RS)
                                        {
                                            RS = imdACLR[x];
                                        }
                                    }
                                    Console.WriteLine("Kết quả cuối cùng  " + RS);
                                    if (RS < limitMin)
                                    {
                                        BBU.CHG_RRU_POWER(int.Parse(setPower));
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    else
                                    {
                                        PassFail = pass;
                                    }
                                    result = Math.Round(RS, 1).ToString();
                                }
                                #endregion
                                #region IMD SEM
                                else if (measClause[i, 0] == "+ Transmitter intermodulation (SEM)")
                                {
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathIMDTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    MessageBox.Show("Đổi sang Port" + (j + 1), "Thông báo");
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);

                                    BBU.CHG_RRU_POWER(int.Parse(setPower));
                                    for (int i1 = 0; i1 < 6; i1++)
                                    {
                                        if (double.Parse(measClause[i, 6]) < double.Parse(measClause[i, i1 + 7]))
                                        {
                                            MessageBox.Show($"Công suất {measClause[i, i1 + 7]} vượt quá giá trị cho phép", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                            BBU.StopProcess();
                                            clearFlag = true;
                                            if (measurementBackgroundWorker.IsBusy == true)
                                            {
                                                measurementBackgroundWorker.CancelAsync();
                                            }
                                            timerProcess.Stop();
                                            btnConnect_Enable();
                                            lblStatusProgress_TextChanged("Đã dừng");
                                        }
                                    }
                                    Measurement.IMDSEM5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setPower, setBandwidth, "-25", measClause[i, 7], out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -25", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdSEM[0] = double.Parse(Result[0]);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDSEM5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setPower, setBandwidth, "25", measClause[i, 12], out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +25", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdSEM[1] = double.Parse(Result[0]);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDSEM5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setPower, setBandwidth, "-15", measClause[i, 8], out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -15", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdSEM[2] = double.Parse(Result[0]);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDSEM5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setPower, setBandwidth, "15", measClause[i, 11], out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +15", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdSEM[3] = double.Parse(Result[0]);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDSEM5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setPower, setBandwidth, "-5", measClause[i, 9], out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -5", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdSEM[4] = double.Parse(Result[0]);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    Measurement.IMDSEM5G(VSA, VSG1, BBU, (j + 1), mode, arrAttDL[j], setFrequency, setPower, setBandwidth, "5", measClause[i, 10], out Result[0]);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +5", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    imdSEM[5] = double.Parse(Result[0]);
                                    BBU.CHG_RRU_POWER(1000);
                                    RS = -100;
                                    for (int x = 0; x < 6; x++)
                                    {
                                        if (imdSEM[x] > RS)
                                        {
                                            RS = imdSEM[x];
                                        }
                                    }
                                    Console.WriteLine("Kết quả cuối cùng  " + RS);

                                    if (RS <= limitMax)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    result = Math.Round(RS, 1).ToString();
                                }
                                #endregion
                                #region IMD SPUR
                                else if (measClause[i, 0] == "+ Transmitter intermodulation (SPUR)")
                                {
                                    mode = "NRTM_11";
                                    //GeneralDataSetupTX(rruCSVFilePathIMDTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    lblStatusProgress_TextChanged(measClause[i, 0] + " :Port " + (j + 1));
                                    MessageBox.Show("Đổi sang Port" + (j + 1), "Thông báo");

                                    double.TryParse(measClause[i, 3], out limitMax);
                                    BBU.CHG_RRU_POWER(int.Parse(setPower));
                                    for (int i1 = 0; i1 < 6; i1++)
                                    {
                                        if (double.Parse(measClause[i, 6]) < double.Parse(measClause[i, i1 + 7]))
                                        {
                                            MessageBox.Show($"Công suất {measClause[i, i1 + 7]} vượt quá giá trị cho phép", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                            BBU.StopProcess();
                                            clearFlag = true;
                                            if (measurementBackgroundWorker.IsBusy == true)
                                            {
                                                measurementBackgroundWorker.CancelAsync();
                                            }
                                            timerProcess.Stop();
                                            btnConnect_Enable();
                                            lblStatusProgress_TextChanged("Đã dừng");
                                        }
                                    }
                                    Measurement.IMDTSE5G(VSA, VSG1, BBU, mode, arrAttDL[j], j, setFrequency, setPower, setBandwidth, "-25", measClause[i, 7], out tseRS);
                                    //==============19.2.2024 save screen shot =====================
                                    SaveCSVdata(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -25", setFrequency);
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -25", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    for (int i1 = 0; i1 < tseRS.Length; i1++)
                                    {
                                        if (tseRS[i1] != null)
                                        {
                                            TSE[0, i1] = tseRS[i1];
                                        }
                                    }
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDTSE5G(VSA, VSG1, BBU, mode, arrAttDL[j], j, setFrequency, setPower, setBandwidth, "25", measClause[i, 12], out tseRS);
                                    //==============19.2.2024 save screen shot =====================

                                    SaveCSVdata(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +25", setFrequency);
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +25", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    for (int i1 = 0; i1 < tseRS.Length; i1++)
                                    {
                                        if (tseRS[i1] != null)
                                        {
                                            TSE[0, i1] = tseRS[i1];
                                        }
                                    }
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDTSE5G(VSA, VSG1, BBU, mode, arrAttDL[j], j, setFrequency, setPower, setBandwidth, "-15", measClause[i, 8], out tseRS);
                                    //==============19.2.2024 save screen shot =====================

                                    SaveCSVdata(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -15", setFrequency);
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -15", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    for (int i1 = 0; i1 < tseRS.Length; i1++)
                                    {
                                        if (tseRS[i1] != null)
                                        {
                                            TSE[2, i1] = tseRS[i1];
                                        }
                                    }
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDTSE5G(VSA, VSG1, BBU, mode, arrAttDL[j], j, setFrequency, setPower, setBandwidth, "15", measClause[i, 11], out tseRS);
                                    //==============19.2.2024 save screen shot =====================

                                    SaveCSVdata(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +15", setFrequency);
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +15", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    for (int i1 = 0; i1 < tseRS.Length; i1++)
                                    {
                                        if (tseRS[i1] != null)
                                        {
                                            TSE[3, i1] = tseRS[i1];
                                        }
                                    }
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDTSE5G(VSA, VSG1, BBU, mode, arrAttDL[j], j, setFrequency, setPower, setBandwidth, "-5", measClause[i, 9], out tseRS);
                                    //==============19.2.2024 save screen shot =====================

                                    SaveCSVdata(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -5", setFrequency);
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET -5", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    for (int i1 = 0; i1 < tseRS.Length; i1++)
                                    {
                                        if (tseRS[i1] != null)
                                        {
                                            TSE[4, i1] = tseRS[i1];
                                        }
                                    }
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    Measurement.IMDTSE5G(VSA, VSG1, BBU, mode, arrAttDL[j], j, setFrequency, setPower, setBandwidth, "5", measClause[i, 10], out tseRS);
                                    //==============19.2.2024 save screen shot =====================
                                    SaveCSVdata(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +5", setFrequency);
                                    TakeScreenshotVSA(VSA, "TX", measClause[i, 0], $"P{j + 1}_OFFSET +5", setFrequency);
                                    //++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++
                                    for (int i1 = 0; i1 < tseRS.Length; i1++)
                                    {
                                        if (tseRS[i1] != null)
                                        {
                                            TSE[5, i1] = tseRS[i1];
                                        }
                                    }
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    BBU.CHG_RRU_POWER(1000);
                                    nRS = -100;
                                    for (int x = 0; x < TSE.Length; x++)
                                    {
                                        for (int y = 0; y < TSE.Length; y++)
                                        {
                                            if (TSE[x, y] > RS)
                                            {
                                                nRS = TSE[x, y];
                                            }
                                        }
                                    }
                                    if (nRS > limitMax)
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    else
                                    {
                                        PassFail = pass;
                                    }
                                    result = Math.Round((double)nRS, 1).ToString();
                                    Console.WriteLine("Ket qua cuôi cùng  " + result);
                                }
                                #endregion
                                #region Intra ACLR
                                else if (measClause[i, 0] == "+ Intra-system ACLR")
                                {
                                    double limitInterfer, limitInterferSetup;
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathIMDTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    BBU.TDDMODE("TX_ONLY");
                                    MessageBox.Show("Đổi sang Port" + (j + 1), "Thông báo");
                                    double.TryParse(measClause[i, 2], out limitMin);
                                    double.TryParse(measClause[i, 6], out limitInterfer);
                                    double.TryParse(measClause[i, 13], out limitInterferSetup);
                                    if (limitInterfer < limitInterferSetup)
                                    {
                                        MessageBox.Show($"Công suất {measClause[i, 12]} vượt quá giá trị cho phép", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                        BBU.StopProcess();
                                        clearFlag = true;
                                        if (measurementBackgroundWorker.IsBusy == true)
                                        {
                                            measurementBackgroundWorker.CancelAsync();
                                        }
                                        timerProcess.Stop();
                                        btnConnect_Enable();
                                        lblStatusProgress_TextChanged("Đã dừng");
                                    }
                                    else
                                    {
                                        BBU.CHG_RRU_POWER(int.Parse(setPower));
                                        Measurement.IntraACLR5G(VSA, VSG1, BBU, mode, arrAttDL[j], port, setFrequency, setPower, setBandwidth, measClause[i, 13], ref RS);
                                        TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                        if (measurementBackgroundWorker.CancellationPending) return;
                                        System.Threading.Thread.Sleep(1);
                                        BBU.CHG_RRU_POWER(1000);
                                        RS = Math.Abs(RS);
                                        if (RS < limitMin)
                                        {
                                            BBU.CHG_RRU_POWER(int.Parse(setPower));
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = Math.Round(RS, 1).ToString();
                                    }

                                }
                                #endregion
                                #region Intra SEM
                                else if (measClause[i, 0] == "+ Intra-system SEM")
                                {
                                    double limitInterfer, limitInterferSetup;
                                    mode = "NRTM_11";
                                    GeneralDataSetupTX(rruCSVFilePathIMDTX, measClause[i, 0], j, mode);
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    BBU.TDDMODE("TX_ONLY");
                                    MessageBox.Show("Đổi sang Port" + (j + 1), "Thông báo");
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 6], out limitInterfer);
                                    double.TryParse(measClause[i, 13], out limitInterferSetup);
                                    if (limitInterfer < limitInterferSetup)
                                    {
                                        MessageBox.Show($"Công suất {measClause[i, 12]} vượt quá giá trị cho phép", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                        BBU.StopProcess();
                                        clearFlag = true;
                                        if (measurementBackgroundWorker.IsBusy == true)
                                        {
                                            measurementBackgroundWorker.CancelAsync();
                                        }
                                        timerProcess.Stop();
                                        btnConnect_Enable();
                                        lblStatusProgress_TextChanged("Đã dừng");
                                    }
                                    else
                                    {
                                        BBU.CHG_RRU_POWER(int.Parse(setPower));
                                        Measurement.IntraSem(VSA, VSG1, BBU, mode, arrAttDL[j], port, setFrequency, setPower, setBandwidth, measClause[i, 13], out dbRS[0], out dbRS[1], out dbRS[2], ref RS);
                                        TakeScreenshotVSA(VSA, "TX", measClause[i, 0], "P" + (j + 1), setFrequency);
                                        if (measurementBackgroundWorker.CancellationPending) return;
                                        System.Threading.Thread.Sleep(1);
                                        BBU.CHG_RRU_POWER(1000);
                                        RS = Math.Round(dbRS[0], 1);
                                        if (RS > limitMax)
                                        {
                                            PassFail = fail;
                                            reTest = true;
                                        }
                                        else
                                        {
                                            PassFail = pass;
                                        }
                                        result = RS.ToString();
                                        dataSEM[j, 0, 0] = PassFail;
                                        dataSEM[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                        dataSEM[j, 0, 2] = Math.Round(dbRS[1], 1).ToString();
                                        dataSEM[j, 0, 3] = Math.Round(dbRS[2], 1).ToString();
                                        dataSEM[j, 0, 4] = Math.Round(dbRS[3], 1).ToString();
                                    }

                                }
                                #endregion
                                #endregion
                                #region uplink
                                else if (measClause[i, 0] == "RX Power Calibration" && j == 0)
                                {
                                    //RRU properties
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);

                                    bool flagrx = true;
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);
                                    BBU.StopProcess();

                                    Measurement.calibRX(BBU, rfSwitch1, rfSwitch2, rfSwitch3, VSG1, setFrequency, "-30", out RS, out flagrx);
                                    if (flagrx == true)
                                    {
                                        if (RS <= limitMax)
                                        {
                                            result = RS.ToString();
                                            PassFail = "PASS";
                                        }
                                        else
                                        {
                                            PassFail = "FAIL";
                                            result = RS.ToString();
                                        }
                                    }
                                    else
                                    {
                                        PassFail = "FAIL";
                                        result = RS.ToString();
                                    }
                                    dataCalibRx[0] = measClause[i, 2]; // 0 Min limit
                                    dataCalibRx[1] = result;     // 1 Reading Value
                                    dataCalibRx[2] = measClause[i, 3]; // 2 Max limit
                                    dataCalibRx[3] = DateTime.Now.ToString("hh:mm:ss");  // 3 Testing Time
                                    dataCalibRx[4] = PassFail;  // 4 Result
                                    ListViewShow("PORT" + (j + 1), measClause[i, 0].Remove(0, 2), measClause[i, 1], measClause[i, 2], result, measClause[i, 3], mode, PassFail, Math.Ceiling((DateTime.Now - timeStep).TotalSeconds).ToString());
                                }
                                /// cac bai do phia uplink chuong 7 3GPP
                                // TODO: Reference Sensitivity Level
                                else if (measClause[i, 0] == "+ Reference Sensitivity Level")
                                {
                                    //RRU properties
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);                                
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);
                                    string Power = measClause[i, 8]; //gia tri cong suat theo 3gpp

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip
                                    double ReferenceSensitivityThreshold = Measurement.oneVSGMode(VSG1, BBU, "SEN", int.Parse(measClause[i, 6]), measClause[i, 3], double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), Power, setFrequency, out tp);
                                    if ((tp >= 95) && (ReferenceSensitivityThreshold <= double.Parse(Power)))
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    result = ReferenceSensitivityThreshold.ToString();
                                    mode = tp.ToString();
                                    dataPsen[j, 0] = PassFail;  // 0 Result
                                    dataPsen[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataPsen[j, 2] = tp.ToString();     // 3 Reading Value
                                    dataPsen[j, 3] = result;     // 4 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Dynamic Range")
                                {
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);
                                    string wsPower = measClause[i, 8];

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip
                                    Measurement.oneVSGMode(VSG1, BBU, "DR", int.Parse(measClause[i, 6]), measClause[i, 2], double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, out tp);
                                    if (tp >= 95)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    mode = tp.ToString();
                                    result = measClause[i, 9];
                                    dataDR[j, 0] = PassFail;  // 0 Result
                                    dataDR[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataDR[j, 2] = tp.ToString();     // 3 Reading Value
                                    dataDR[j, 3] = result;     // 4 Reading Value
                                }
                                else if (measClause[i, 0] == "+ In-Channel Selectivity (ICS)")
                                {
                                    //VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    //GeneralDataSetupRX(measClause[i, 0], j);
                                    //double.TryParse(measClause[i, 3], out limitMax);
                                    //double.TryParse(measClause[i, 2], out limitMin);
                                    //string wsPower = measClause[i, 8];
                                    //string isPower = measClause[i, 9];
                                    //string offset = measClause[i, 11];
                                    //string isFreq="";                                    

                                    //if (measurementBackgroundWorker.CancellationPending) return;
                                    //System.Threading.Thread.Sleep(1);
                                    //BBU.Switch(j);
                                    //if (VSG2 != null)
                                    //{
                                    //    VSG2.SetFrequencyValue = double.Parse(setFrequency) + double.Parse(offset)*1000000;
                                    //    isFreq = VSG2.SetFrequencyValue.ToString();
                                    //    VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", VSG2.SetFrequencyValue);
                                    //    LogText($"{VSG2.Name}: Set ATT_Port{j + 1}={VSG2.Attenuators[j]} dB at f={VSG2.SetFrequencyValue/1000000}MHz");
                                    //    LogText($"{VSG2.Name}: CSV Path:{VSG2.VSGConfigurationPath}");
                                    //}

                                    //if (measurementBackgroundWorker.CancellationPending) return;
                                    //System.Threading.Thread.Sleep(1);
                                    //Measurement.twoVSGMode(VSG1, VSG2, BBU, "ICS", measClause[i, 6], "51", double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreq, null, null, out tp);
                                    //if (tp >= 95)
                                    //{
                                    //    PassFail = pass;
                                    //}
                                    //else
                                    //{
                                    //    PassFail = fail;
                                    //    reTest = true;
                                    //}
                                    //result = measClause[i, 9];
                                    //mode = tp.ToString();
                                    //dataICS[j, 0] = PassFail;  // 0 Result
                                    //dataICS[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    //dataICS[j, 2] = tp.ToString();     // 3 Reading Value
                                    //dataICS[j, 3] = result;     // 4 Reading Value
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip


                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);

                                    string wsPower = measClause[i, 8];
                                    string isPower = measClause[i, 9];

                                    string wsOffsetL = measClause[i, 14];
                                    string isOffsetH = measClause[i, 11];

                                    string wsOffsetH = measClause[i, 15];
                                    string isOffsetL = measClause[i, 10];

                                    string isFreq = "";

                                    if (VSG2 != null)
                                    {
                                        //VSG2.SetFrequencyValue = double.Parse(setFrequency) + double.Parse(offset)*1000000;
                                        //isFreq = VSG2.SetFrequencyValue.ToString();
                                        VSG2.SetFrequencyValue = double.Parse(setFrequency);
                                        isFreq = VSG2.SetFrequencyValue.ToString(); //23.2.2024
                                        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", VSG2.SetFrequencyValue);
                                        LogText($"{VSG2.Alias}: Set ATT_Port{j + 1}={VSG2.Attenuators[j]} dB at f={VSG2.SetFrequencyValue / 1e6}MHz");
                                        LogText($"{VSG2.Alias}: CSV Path:{VSG2.AttenuatorCSVpath}");
                                    }

                                    //IS at upper edge
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    Measurement.twoVSGMode(VSG1, VSG2, BBU, "ICS", wsOffsetL, isOffsetH, double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreq, null, null, out tp);
                                    double tmpTP = tp;

                                    //IS at lower edge
                                    LogTextDashedLine();
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    Measurement.twoVSGMode(VSG1, VSG2, BBU, "ICS", wsOffsetH, isOffsetL, double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreq, null, null, out tp);
                                    tp = Math.Min(tmpTP, tp);
                                    if (tp >= 95 & tp <= 100)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    result = measClause[i, 9];
                                    mode = tp.ToString();
                                    dataICS[j, 0] = PassFail;  // 0 Result
                                    dataICS[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataICS[j, 2] = tp.ToString();     // 3 Reading Value
                                    dataICS[j, 3] = result;     // 4 Reading Value


                                }
                                else if (measClause[i, 0] == "+ Adjacent Channel Selectivity (ACS)")
                                {
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);
                                    string wsPower = measClause[i, 8];
                                    string isPower = measClause[i, 9];
                                    string offset = measClause[i, 11];  // xem lại giá trị này
                                    string isFreqUpper = Convert.ToString(double.Parse(setFrequency) + (double.Parse(setBandwidth) * 1000000) / 2 + (double.Parse(offset) * 1000000));
                                    string isFreqLower = Convert.ToString(double.Parse(setFrequency) - (double.Parse(setBandwidth) * 1000000) / 2 - (double.Parse(offset) * 1000000));
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);
                                    
                                    //upper
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);                                    
                                    if (VSG2 != null) 
                                    {
                                        VSG2.SetFrequencyValue = double.Parse(isFreqUpper);
                                        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", double.Parse(isFreqUpper));
                                        LogText($"{VSG2.Name}: Set ATT_Port{j + 1} Level={VSG2.Attenuators[j]} dBm at f={VSG2.SetFrequencyValue/1000000}MHz");
                                        LogText($"{VSG2.Name}: CSV Path:{VSG2.AttenuatorCSVpath}");
                                        VSG2.AssignAlias("Interfering Signal");
                                    }

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip
                                    Measurement.twoVSGMode(VSG1, VSG2, BBU, "ACS", measClause[i, 15], measClause[i, 17], double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqUpper, null, null, out tp);
                                    dataACS[j, 0, 2] = tp.ToString();

                                    //lower
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    if (VSG2 != null)
                                    {
                                        VSG2.SetFrequencyValue = double.Parse(isFreqLower);
                                        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", double.Parse(isFreqLower));
                                        LogText($"{VSG2.Name}: Set ATT_Port{j + 1} Level={VSG2.Attenuators[j]} dBm at f={VSG2.SetFrequencyValue}");
                                        LogText($"{VSG2.Name}: CSV Path:{VSG2.AttenuatorCSVpath}");
                                        VSG2.AssignAlias("Interfering Signal");
                                    }

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    Measurement.twoVSGMode(VSG1, VSG2, BBU, "ACS", measClause[i, 14], measClause[i, 16], double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqLower, null, null, out tp);
                                    dataACS[j, 1, 2] = tp.ToString();

                                    if (double.Parse(dataACS[j, 0, 2]) > double.Parse(dataACS[j, 1, 2]))
                                    {
                                        tp = double.Parse(dataACS[j, 1, 2]);
                                    }
                                    else
                                    {
                                        tp = double.Parse(dataACS[j, 0, 2]);
                                    }
                                    if (tp >= 95)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    result = measClause[i, 9];
                                    mode = tp.ToString();
                                    dataACS[j, 0, 0] = PassFail;  // 0 Result
                                    dataACS[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataACS[j, 0, 2] = tp.ToString();     // 3 Reading Value
                                    dataACS[j, 0, 3] = result;     // 4 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Inband Blocking")
                                {
                                    //code chay voi time sequence 10s
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip
                                    string wsPower = measClause[i, 8];
                                    string isPower = measClause[i, 9];
                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);
                                    double.TryParse(deltaFoob.Text, out double delta_Foob); //in MHz
                                    delta_Foob *= 1e6; //MHz to Hz
                                    LogText($"Delta FOOB: {delta_Foob / 1e6} MHz");
                                    double.TryParse(setFrequency, out double tmpFc);  //in Hz                                  
                                    //define temp variables to store the worst case
                                    double isFrequencyMinL = 0;
                                    double isFrequencyMinR = 0;
                                    double isThroughputMinL = 110;
                                    double isThroughputMinR = 110;
                                    double isFreqSweep = 1e6; //sweep 1MHz

                                    //Left side
                                    //WS set RbOffset = 223 => TBD
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    double isLowerOffset = double.Parse(measClause[i, 10]) * 1e6; //=30MHz = 30*1e6 Hz
                                    double isUpperOffset = double.Parse(measClause[i, 11]) * 1e6;
                                    double isFreqLowerTo = double.Parse(setFrequency) - double.Parse(setBandwidth) * 1e6 / 2 - isLowerOffset;
                                    double isFreqLowerFrom = RRU.ChannelBWBottom - delta_Foob;
                                    double isFreqUpperFrom = double.Parse(setFrequency) + double.Parse(setBandwidth) * 1e6 / 2 + isUpperOffset;
                                    //double isFreqUpperTo = RRU.ChannelBWTop + delta_Foob;

                                    double isFreq = isFreqLowerFrom;
                                    string wsRbOffset = measClause[i, 14];
                                    string isRbOffset = measClause[i, 16];
                                    

                                    if (VSG2 != null)
                                    {
                                        VSG2.AssignAlias("Interfering Signal");
                                        VSG2.SetFrequencyValue = isFreqLowerFrom;
                                        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", isFreqLowerFrom);
                                        LogText($"{VSG2.Alias}: Set ATT_Port{j + 1} Level={VSG2.Attenuators[j]} dBm at f={VSG2.SetFrequencyValue} Hz");
                                        LogText($"{VSG2.Alias}: CSV Path:{VSG2.AttenuatorCSVpath}");
                                        
                                    }
                                    Measurement.twoVSGMode(VSG1, VSG2, BBU, "INB2", wsRbOffset, isRbOffset, isFreqSweep, arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreq.ToString(), isFreqLowerTo.ToString(), isFreqUpperFrom.ToString(), out tp);
                                    //da test chay - tam thoi comment lai
                                    //Measurement.twoVSGMode(VSG1, VSG2, BBU, "INB2", wsRbOffset, isRbOffset, isFreqSweep, arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreq.ToString(), isFreqLowerFrom.ToString(), isFreqLowerTo.ToString(), out tp);
                                    //isThroughputMinL = tp;
                                    ////right side
                                    ////WS set RbOffset = 223
                                    //if (measurementBackgroundWorker.CancellationPending) return;
                                    //System.Threading.Thread.Sleep(1);

                                    //double isUpperOffset = double.Parse(measClause[i, 11]) * 1e6;
                                    //double isFreqUpperFrom = double.Parse(setFrequency) + double.Parse(setBandwidth) * 1e6 / 2 + isUpperOffset;
                                    //double isFreqUpperTo = RRU.ChannelBWTop + delta_Foob;
                                    //isFreq = isFreqUpperFrom;
                                    //wsRbOffset = measClause[i, 15];
                                    //isRbOffset = measClause[i, 17];
                                    
                                    //if (VSG2 != null)
                                    //{
                                    //    VSG2.SetFrequencyValue = isFreqUpperFrom;
                                    //    VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", isFreqUpperFrom);
                                    //    LogText($"{VSG2.Name}: Set ATT_Port{j + 1} Level={VSG2.Attenuators[j]} dBm at f={VSG2.SetFrequencyValue}");
                                    //    LogText($"{VSG2.Name}: CSV Path:{VSG2.AttenuatorCSVpath}");
                                    //    VSG2.AssignAlias("Interfering Signal");
                                    //}
                                    ////from edge
                                    //Measurement.twoVSGMode(VSG1, VSG2, BBU, "INB2", wsRbOffset, isRbOffset, isFreqSweep, arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreq.ToString(), isFreqUpperFrom.ToString(), isFreqUpperTo.ToString(), out tp);
                                    //isThroughputMinR = tp;                                                                       

                                    ////get the minimum throughput to evaluate
                                    //tp = (isThroughputMinR < isThroughputMinL) ? isThroughputMinR : isThroughputMinL;
                                    if (tp >= 95 && tp <= 100)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        //reTest = true;
                                    }
                                    result = measClause[i, 9];
                                    mode = tp.ToString();
                                    dataINB[j, 0, 0] = PassFail;  // 0 Result
                                    dataINB[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataINB[j, 0, 2] = tp.ToString();     // 3 Reading Value
                                    dataINB[j, 0, 3] = result;     // 4 Reading Value
                                    //++++++++++++++ code cu (chay NEW_RXSENS) +++++++++++++++
                                    //VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    //GeneralDataSetupRX(measClause[i, 0], j);
                                    //BBU.Switch(j);
                                    //string wsPower = measClause[i, 8];
                                    //string isPower = measClause[i, 9];
                                    //double.TryParse(measClause[i, 3], out limitMax);
                                    //double.TryParse(measClause[i, 2], out limitMin);
                                    //double.TryParse(deltaFoob.Text, out double delta_Foob); //in MHz
                                    //delta_Foob *= 1e6; //MHz to Hz
                                    //LogText($"Delta FOOB: {delta_Foob / 1e6} MHz");
                                    //double.TryParse(setFrequency, out double tmpFc);  //in Hz                                  
                                    ////define temp variables to store the worst case
                                    //double isFrequencyMinL = 0;
                                    //double isFrequencyMinR = 0;
                                    //double isThroughputMinL = 110;
                                    //double isThroughputMinR = 110;

                                    ////right side
                                    ////WS set RbOffset = 223
                                    //if (measurementBackgroundWorker.CancellationPending) return;
                                    //System.Threading.Thread.Sleep(1);

                                    //double isUpperOffset = double.Parse(measClause[i, 11]) * 1e6;
                                    //double isFreqUpperFrom = double.Parse(setFrequency) + double.Parse(setBandwidth) * 1e6 / 2 + isUpperOffset;
                                    //double isFreqUpperTo = RRU.ChannelBWTop + delta_Foob;
                                    //double isFreq = isFreqUpperFrom;
                                    //string wsRbOffset = measClause[i, 15];
                                    //string isRbOffset = measClause[i, 17];
                                    //while (isFreq <= isFreqUpperTo)
                                    //{
                                    //    if (measurementBackgroundWorker.CancellationPending) return;
                                    //    System.Threading.Thread.Sleep(1);

                                    //    LogText($"Change IS frequency to {isFreq / 1e6} MHz");
                                    //    if (VSG2 != null)
                                    //    {

                                    //        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", isFreq);
                                    //        VSG2.SetFrequencyValue = isFreq;
                                    //        LogText($"{VSG2.Name}: Set ATT_Port{j + 1} Level={VSG2.Attenuators[j]} dBm at {VSG2.SetFrequencyValue / 1e6} MHz");
                                    //        //LogText($"{VSG2.Name}: CSV Path:{VSG2.VSGConfigurationPath}");
                                    //    }

                                    //    if (measurementBackgroundWorker.CancellationPending) return;
                                    //    System.Threading.Thread.Sleep(1);
                                    //    Measurement.twoVSGMode(VSG1, VSG2, BBU, "INB", wsRbOffset, isRbOffset, double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreq.ToString(), null, null, out tp);

                                    //    if (tp < isThroughputMinR)
                                    //    {
                                    //        isThroughputMinR = tp;
                                    //        isFrequencyMinR = isFreq;
                                    //    }
                                    //    LogText($"[INB](Upper): Minimum Throughput= {isThroughputMinR}% when IS Fc at {isFrequencyMinR / 1e6} MHz");
                                    //    //TODO: Add value to chart
                                    //    PopulateMeasurementChart($"{measClause[i, 0]}: Port {j + 1}", (isFreq/1e6).ToString("N3"), tp.ToString("N3"), "95", "100");
                                    //    //next step
                                    //    isFreq += 1e6; //sweep 1MHz                                        
                                    //    LogTextDashedLine();
                                    //}

                                    ////Left side
                                    ////WS set RbOffset = 223
                                    //if (measurementBackgroundWorker.CancellationPending) return;
                                    //System.Threading.Thread.Sleep(1);

                                    //double isLowerOffset = double.Parse(measClause[i, 10]) * 1e6; //=30MHz = 30*1e6 Hz
                                    //double isFreqLowerTo = double.Parse(setFrequency) - double.Parse(setBandwidth) * 1000000 / 2 - isLowerOffset;
                                    //double isFreqLowerFrom = RRU.ChannelBWBottom - delta_Foob;

                                    //isFreq = isFreqLowerFrom;
                                    //wsRbOffset = measClause[i, 14];
                                    //isRbOffset = measClause[i, 16];
                                    //while (isFreq <= isFreqLowerTo)
                                    //{
                                    //    if (measurementBackgroundWorker.CancellationPending) return;
                                    //    System.Threading.Thread.Sleep(1);

                                    //    LogText($"Change IS frequency to {isFreq / 1e6} MHz");
                                    //    if (VSG2 != null)
                                    //    {

                                    //        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", isFreq);
                                    //        VSG2.SetFrequencyValue = isFreq;
                                    //        LogText($"{VSG2.Name}: Set ATT_Port{j + 1} Level={VSG2.Attenuators[j]} dBm at {VSG2.SetFrequencyValue / 1e6} MHz");
                                    //        //LogText($"{VSG2.Name}: CSV Path:{VSG2.VSGConfigurationPath}");
                                    //    }

                                    //    if (measurementBackgroundWorker.CancellationPending) return;
                                    //    System.Threading.Thread.Sleep(1);

                                    //    Measurement.twoVSGMode(VSG1, VSG2, BBU, "INB", wsRbOffset, isRbOffset, double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreq.ToString(), null, null, out tp);

                                    //    if (tp < isThroughputMinL)
                                    //    {
                                    //        isThroughputMinL = tp;
                                    //        isFrequencyMinL = isFreq;
                                    //    }
                                    //    LogText($"[INB](Lower): Minimum Throughput= {isThroughputMinL}% when IS Fc at {isFrequencyMinL / 1e6} MHz");
                                    //    //TODO: Add value to chart
                                    //    PopulateMeasurementChart($"{measClause[i, 0]}: Port {j + 1}", (isFreq/1e6).ToString("N3"), tp.ToString("N3"), "95", "100");

                                    //    //next step
                                    //    isFreq += 1000000; //sweep 1MHz
                                    //    LogTextDashedLine();
                                    //}

                                    ////get the minimum throughput to evaluate
                                    //tp = (isThroughputMinR < isThroughputMinL) ? isThroughputMinR : isThroughputMinL;
                                    //if (tp >= 95 && tp <= 100)
                                    //{
                                    //    PassFail = pass;
                                    //}
                                    //else
                                    //{
                                    //    PassFail = fail;
                                    //    reTest = true;
                                    //}
                                    //result = measClause[i, 9];
                                    //mode = tp.ToString();
                                    //dataINB[j, 0, 0] = PassFail;  // 0 Result
                                    //dataINB[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    //dataINB[j, 0, 2] = tp.ToString();     // 3 Reading Value
                                    //dataINB[j, 0, 3] = result;     // 4 Reading Value
                                    //=====================================
                                }
                                else if (measClause[i, 0] == "+ Narrow band blocking")
                                {
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip
                                    string wsPower = measClause[i, 8];
                                    string isPower = measClause[i, 9];
                                    string isLowerOffset = measClause[i, 10];
                                    string isUpperOffset = measClause[i, 11];

                                    string isFreqUpper = Convert.ToString(double.Parse(setFrequency) + (double.Parse(setBandwidth) * 1e6) / 2 + (double.Parse(isUpperOffset) * 1e6));
                                    string isFreqLower = Convert.ToString(double.Parse(setFrequency) - (double.Parse(setBandwidth) * 1e6) / 2 - (double.Parse(isLowerOffset) * 1e6));

                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);


                                    //19.2.2024 ====== sua lai bai NBB
                                    //IS on right side
                                    string wsRbOffset = measClause[i, 15];
                                    string []arrRBoffsetR = measClause[i, 17].Split(new  char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                                    double minTP = 101;

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    if (VSG2 != null)
                                    {

                                        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", double.Parse(isFreqUpper));
                                        VSG2.SetFrequencyValue = double.Parse(isFreqUpper);
                                        LogText($"Interfering Signal: Set ATT_Port{j + 1} Level={VSG2.Attenuators[j]} dBm at f={VSG2.SetFrequencyValue}");
                                        LogText($"Interfering Signal: CSV Path:{VSG2.AttenuatorCSVpath}");
                                        VSG2.AssignAlias("Interfering Signal");
                                    }
                                    if (arrRBoffsetR.Length > 0)
                                    {
                                        for (int step1NBB = 0; step1NBB < arrRBoffsetR.Length; step1NBB++)
                                        {                                            
                                            if (measurementBackgroundWorker.CancellationPending) return;
                                            LogTextDashedLine();
                                            System.Threading.Thread.Sleep(1);
                                            LogText($"Set IS RBOffset at position:{arrRBoffsetR[step1NBB]}");
                                            Measurement.twoVSGMode(VSG1, VSG2, BBU, "NBB", wsRbOffset, arrRBoffsetR[step1NBB], double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqUpper, null, null, out tp);
                                            minTP = Math.Min(minTP, tp);
                                        }
                                    }
                                    else
                                    {
                                        if (measurementBackgroundWorker.CancellationPending) return;
                                        System.Threading.Thread.Sleep(1);
                                        Measurement.twoVSGMode(VSG1, VSG2, BBU, "NBB", wsRbOffset, "0", double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqUpper, null, null, out tp);
                                        minTP = Math.Min(minTP, tp);
                                    }
                                        
                                    //Measurement.twoVSGMode(VSG1, VSG2, BBU, "NBB", measClause[i, 6], "0", double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqUpper, null, null, out tp);
                                    //dataNBB[j, 0, 2] = tp.ToString();
                                    dataNBB[j, 0, 2] = minTP.ToString();

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    //19.2.2024 ====== sua lai bai NBB
                                    //IS on left side
                                    wsRbOffset = measClause[i, 14];
                                    string [] arrRBoffsetL = measClause[i, 16].Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                                    minTP = 101;
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    if (VSG2 != null)
                                    {
                                        VSG2.SetFrequencyValue = double.Parse(isFreqLower);
                                        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", double.Parse(isFreqLower));
                                        LogText($"Interfering Signal: Set ATT_Port{j + 1} Level={VSG2.Attenuators[j]} dBm at f={VSG2.SetFrequencyValue}");
                                        LogText($"Interfering Signal: CSV Path:{VSG2.AttenuatorCSVpath}");
                                        VSG2.AssignAlias("Interfering Signal");
                                    }
                                    if (arrRBoffsetL.Length >0 )
                                    {
                                        for (int step2NBB = 0; step2NBB < arrRBoffsetL.Length; step2NBB++)
                                        {
                                            if (measurementBackgroundWorker.CancellationPending) return;
                                            LogTextDashedLine();
                                            System.Threading.Thread.Sleep(1);
                                            LogText($"Set IS RBOffset at position:{arrRBoffsetL[step2NBB]}");
                                            Measurement.twoVSGMode(VSG1, VSG2, BBU, "NBB", wsRbOffset, arrRBoffsetL[step2NBB], double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqLower, null, null, out tp);
                                            minTP = Math.Min(minTP, tp);
                                        }
                                    }
                                    else
                                    {
                                        if (measurementBackgroundWorker.CancellationPending) return;
                                        System.Threading.Thread.Sleep(1);
                                        Measurement.twoVSGMode(VSG1, VSG2, BBU, "NBB", wsRbOffset, "0", double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqLower, null, null, out tp);
                                        minTP = Math.Min(minTP, tp);
                                    }

                                    //Measurement.twoVSGMode(VSG1, VSG2, BBU, "NBB", measClause[i, 6], "99", double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqLower, null, null, out tp);
                                    //dataNBB[j, 1, 2] = tp.ToString();
                                    dataNBB[j, 1, 2] = minTP.ToString();

                                    //lay gia tri xau nhat
                                    tp = Math.Min(double.Parse(dataNBB[j, 0, 2]),double.Parse(dataNBB[j, 1, 2]));

                                    if (tp >= 95)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    result = measClause[i, 9];
                                    mode = tp.ToString();
                                    dataNBB[j, 0, 0] = PassFail;  // 0 Result
                                    dataNBB[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataNBB[j, 0, 2] = tp.ToString();     // 3 Reading Value
                                    dataNBB[j, 0, 3] = result;     // 4 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Out-of-band Blocking")
                                {
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);
                                    testCase = "Uplink";
                                    specName = "OBB";
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip

                                    //code cu
                                    string wsPower = measClause[i, 8];
                                    string isPower = measClause[i, 9];
                                    string offset = measClause[i, 11];
                                    string isFreqUpper = Convert.ToString(2690e6 + (double.Parse(offset) * 1e6)); // band n41 2496 – 2690
                                    string isFreqLower = Convert.ToString(2500e6 - (double.Parse(offset) * 1e6));

                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);

                                    double isFreq = 1e6; //OOBB - CW start at 1MHz
                                    double stepOOBB = 1e6; //step sweep CW signal _1MHz 

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    if (chkOOB3.Checked)
                                    {
                                        deltaFoobValue = double.Parse(deltaFoob.Text) * 1e6; //in Hz
                                        LogText($"Set CW Signal delta_Foob = {deltaFoobValue / 1e6} MHz");

                                        double.TryParse(txtOOB1.Text, out double tmpLowerFreq);
                                        double.TryParse(txtOOB2.Text, out double tmpUpperFreq);
                                        //string isFreqLowerSpec = Convert.ToString(tmpLowerFreq * 1e6);
                                        //string isFreqUpperSpec = Convert.ToString(tmpUpperFreq * 1e6);
                                        //27.3.2024 - sua code
                                        string isFreqLowerSpec = Convert.ToString(tmpLowerFreq); // MHz
                                        string isFreqUpperSpec = Convert.ToString(tmpUpperFreq); // MHz
                                        LogText($"Set CW Signal frequency range from {tmpLowerFreq} MHz to {tmpUpperFreq} MHz");

                                        if (measurementBackgroundWorker.CancellationPending) return;
                                        System.Threading.Thread.Sleep(1);
                                        Measurement.twoVSGMode(VSG1, VSG2, BBU, "OOB2", measClause[i, 15], measClause[i, 17], stepOOBB, arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreq.ToString(), isFreqLowerSpec, isFreqUpperSpec, out tp);
                                    }
                                    else
                                    {
                                        LogText("ERROR: You don't config these parameters for Out-of-band");
                                    }

                                    if (tp >= 95)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        //reTest = true;
                                    }
                                    result = measClause[i, 9];
                                    mode = tp.ToString();
                                    dataOBB[j, 0, 0] = PassFail;  // 0 Result
                                    dataOBB[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataOBB[j, 0, 2] = tp.ToString();     // 3 Reading Value
                                    dataOBB[j, 0, 3] = result;     // 4 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Out-of-band Blocking Co-location")
                                {
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);
                                    testCase = "Uplink";
                                    specName = "OOB1";
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip

                                    //code cu
                                    string wsPower = measClause[i, 8];
                                    string isPower = measClause[i, 9];
                                    string offset = measClause[i, 11];
                                    string isFreqUpper = Convert.ToString(2690e6 + (double.Parse(offset) * 1e6)); // band n41 2496 – 2690
                                    string isFreqLower = Convert.ToString(2500e6 - (double.Parse(offset) * 1e6));

                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);

                                    double isFreq = 1e6; //OOBB - CW start at 1MHz
                                    double stepOOBB = 1e6; //step sweep CW signal _1MHz 
                                    double.TryParse(txtOOB1.Text, out double tmpLowerFreq);
                                    double.TryParse(txtOOB2.Text, out double tmpUpperFreq);
                                    string isFreqLowerSpec = Convert.ToString(tmpLowerFreq * 1e6);
                                    string isFreqUpperSpec = Convert.ToString(tmpUpperFreq * 1e6);

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    Measurement.twoVSGMode(VSG1, VSG2, BBU, "OOB1", measClause[i, 15], measClause[i, 17], stepOOBB, arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreq.ToString(), isFreqLowerSpec, isFreqUpperSpec, out tp);

                                    if (tp >= 95)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        //reTest = true;
                                    }
                                    result = measClause[i, 9];
                                    mode = tp.ToString();
                                    dataOBB[j, 0, 0] = PassFail;  // 0 Result
                                    dataOBB[j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataOBB[j, 0, 2] = tp.ToString();     // 3 Reading Value
                                    dataOBB[j, 0, 3] = result;     // 4 Reading Value
                                }
                                // TODO: General intermodulation
                                else if (measClause[i, 0] == "+ General intermodulation")
                                {
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip

                                    string wsPower = measClause[i, 8];
                                    string isPower = measClause[i, 9];
                                    string isLowerOffset = measClause[i, 10];
                                    string isUpperOffset = measClause[i, 11];

                                    string isFreqLower = Convert.ToString(double.Parse(setFrequency) - (double.Parse(setBandwidth) * 1000000) / 2 - (double.Parse(isLowerOffset) * 1000000));
                                    string isFreqUpper = Convert.ToString(double.Parse(setFrequency) + (double.Parse(setBandwidth) * 1000000) / 2 + (double.Parse(isUpperOffset) * 1000000));
                                    string cwLowerOffset = measClause[i, 12];
                                    string cwUpperOffset = measClause[i, 13];
                                    string cwFreqLower = Convert.ToString(double.Parse(setFrequency) - (double.Parse(setBandwidth) * 1000000) / 2 - (double.Parse(cwLowerOffset) * 1000000));
                                    string cwFreqUpper = Convert.ToString(double.Parse(setFrequency) + (double.Parse(setBandwidth) * 1000000) / 2 + (double.Parse(cwUpperOffset) * 1000000));

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    if ((VSG2 != null) && (VSG3 != null))
                                    {
                                        // Get att value for VSG2 or 5G NR Interfering singal at Upper edge
                                        VSG2.SetFrequencyValue = double.Parse(isFreqUpper);
                                        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", double.Parse(isFreqUpper));
                                        LogText($"{VSG2.Name}: Set ATT_Port{j + 1} Level={VSG2.Attenuators[j]} dB at {VSG2.SetFrequencyValue / 1000000} MHz");
                                        LogText($"{VSG2.Name}: CSV Path:{VSG2.AttenuatorCSVpath}");

                                        // Get att value for VSG3 or Cw signal at Upper edge
                                        VSG3.SetFrequencyValue = double.Parse(cwFreqUpper);
                                        VSG3.ReadATTfromCSVdir(cwCSVFilePathRX, "CWRX", double.Parse(cwFreqUpper));
                                        LogText($"{VSG3.Name}: Set ATT_Port {j + 1} Level = {VSG3.Attenuators[j]} dB at {VSG3.SetFrequencyValue / 1000000} MHz");
                                        LogText($"{VSG3.Name}: CSV Path: {VSG3.AttenuatorCSVpath}");
                                    }

                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    Measurement.threeVSGMode(VSG1, VSG2, VSG3, BBU, "GenIMD", measClause[i, 15], measClause[i, 17], double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqUpper, cwFreqUpper, out tp);
                                    dataRXIMD[0, j, 0, 2] = tp.ToString();

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    if ((VSG2 != null) && (VSG3 != null))
                                    {
                                        // Get att value for VSG2 or 5G NR Interfering singal at Lower edge
                                        VSG2.SetFrequencyValue = double.Parse(isFreqLower);
                                        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", double.Parse(isFreqLower));
                                        LogText($"{VSG2.Name}: Set ATT_Port{j + 1} Level= {VSG2.Attenuators[j]} dB at {VSG2.SetFrequencyValue / 1000000} MHz");
                                        LogText($"{VSG2.Name}: CSV Path: {VSG2.AttenuatorCSVpath}");

                                        // Get att value for VSG3 or Cw signal at Lower edge
                                        VSG3.SetFrequencyValue = double.Parse(cwFreqLower);
                                        VSG3.ReadATTfromCSVdir(cwCSVFilePathRX, "CWRX", double.Parse(cwFreqLower));
                                        LogText($"{VSG3.Name}: Set ATT_Port {j + 1} Level = {VSG3.Attenuators[j]} dB at {VSG3.SetFrequencyValue / 1000000} MHz");
                                        LogText($"{VSG3.Name}: CSV Path: {VSG3.AttenuatorCSVpath}");
                                    }

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    Measurement.threeVSGMode(VSG1, VSG2, VSG3, BBU, "GenIMD", measClause[i, 14], measClause[i, 16], double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqLower, cwFreqLower, out tp);
                                    dataRXIMD[0, j, 1, 2] = tp.ToString();

                                    if (double.Parse(dataRXIMD[0, j, 0, 2]) > double.Parse(dataRXIMD[0, j, 1, 2]))
                                    {
                                        tp = double.Parse(dataRXIMD[0, j, 1, 2]);
                                    }
                                    else
                                    {
                                        tp = double.Parse(dataRXIMD[0, j, 0, 2]);
                                    }
                                    if (tp >= 95)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    result = measClause[i, 9];
                                    mode = tp.ToString();
                                    dataRXIMD[0, j, 0, 0] = PassFail;  // 0 Result
                                    dataRXIMD[0, j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataRXIMD[0, j, 0, 2] = tp.ToString();     // 3 Reading Value
                                    dataRXIMD[0, j, 0, 3] = result;     // 4 Reading Value
                                }
                                // TODO: Narrow-band intermodulation
                                else if (measClause[i, 0] == "+ Narrow-band intermodulation")
                                {
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip

                                    //string wsPower = (double.Parse(measClause[i, 8]) + double.Parse(arrAttUL[j])).ToString();
                                    //string isPowerLower = (double.Parse(measClause[i, 9]) + double.Parse(arrAttUL[j])).ToString();
                                    //string isPowerUpper = (double.Parse(measClause[i, 10]) + double.Parse(arrAttUL[j])).ToString();

                                    string wsPower = measClause[i, 8];
                                    string isPower = measClause[i, 9];
                                    //string isPowerUpper = measClause[i, 10];
                                    string isLowerOffset = measClause[i, 10];
                                    string isUpperOffset = measClause[i, 11];

                                    string isFreqLower = Convert.ToString(double.Parse(setFrequency) - (double.Parse(setBandwidth) * 1000000) / 2 - (double.Parse(isLowerOffset) * 1000000));
                                    string isFreqUpper = Convert.ToString(double.Parse(setFrequency) + (double.Parse(setBandwidth) * 1000000) / 2 + (double.Parse(isUpperOffset) * 1000000));
                                    string cwLowerOffset = measClause[i, 12];
                                    string cwUpperOffset = measClause[i, 13];
                                    string cwFreqLower = Convert.ToString(double.Parse(setFrequency) - (double.Parse(setBandwidth) * 1000000) / 2 - (double.Parse(cwLowerOffset) * 1000000));
                                    string cwFreqUpper = Convert.ToString(double.Parse(setFrequency) + (double.Parse(setBandwidth) * 1000000) / 2 + (double.Parse(cwUpperOffset) * 1000000));

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    if ((VSG2 != null) && (VSG3 != null))
                                    {
                                        // Get att value for VSG2 or 5G NR Interfering singal at Upper edge
                                        VSG2.SetFrequencyValue = double.Parse(isFreqUpper);
                                        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", double.Parse(isFreqUpper));
                                        LogText($"{VSG2.Name}: Set ATT_Port{j + 1} Level={VSG2.Attenuators[j]} dB at {VSG2.SetFrequencyValue / 1000000} MHz");
                                        LogText($"{VSG2.Name}: CSV Path:{VSG2.AttenuatorCSVpath}");

                                        // Get att value for VSG3 or Cw signal at Upper edge
                                        VSG3.SetFrequencyValue = double.Parse(cwFreqUpper);
                                        VSG3.ReadATTfromCSVdir(cwCSVFilePathRX, "CWRX", double.Parse(cwFreqUpper));
                                        LogText($"{VSG3.Name}: Set ATT_Port {j + 1} Level = {VSG3.Attenuators[j]} dB at {VSG3.SetFrequencyValue / 1000000} MHz");
                                        LogText($"{VSG3.Name}: CSV Path: {VSG3.AttenuatorCSVpath}");
                                    }

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    Measurement.threeVSGMode(VSG1, VSG2, VSG3, BBU, "NBIMD", measClause[i, 15], measClause[i, 17], double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqUpper, cwFreqUpper, out tp);
                                    dataRXIMD[1, j, 0, 2] = tp.ToString();

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);

                                    if ((VSG2 != null) && (VSG3 != null))
                                    {
                                        // Get att value for VSG2 or 5G NR Interfering singal at Lower edge
                                        VSG2.SetFrequencyValue = double.Parse(isFreqLower);
                                        VSG2.ReadATTfromCSVdir(isCSVFilePathRX, "ISRX", double.Parse(isFreqLower));
                                        LogText($"{VSG2.Name}: Set ATT_Port{j + 1} Level= {VSG2.Attenuators[j]} dB at {VSG2.SetFrequencyValue / 1000000} MHz");
                                        LogText($"{VSG2.Name}: CSV Path: {VSG2.AttenuatorCSVpath}");

                                        // Get att value for VSG3 or Cw signal at Lower edge
                                        VSG3.SetFrequencyValue = double.Parse(cwFreqLower);
                                        VSG3.ReadATTfromCSVdir(cwCSVFilePathRX, "CWRX", double.Parse(cwFreqLower));
                                        LogText($"{VSG3.Name}: Set ATT_Port {j + 1} Level = {VSG3.Attenuators[j]} dB at {VSG3.SetFrequencyValue / 1000000} MHz");
                                        LogText($"{VSG3.Name}: CSV Path: {VSG3.AttenuatorCSVpath}");
                                    }

                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    Measurement.threeVSGMode(VSG1, VSG2, VSG3, BBU, "NBIMD", measClause[i, 14], measClause[i, 16], double.Parse(measClause[i, 7]), arrAttUL[j], (j + 1), wsPower, setFrequency, isPower, isFreqLower, cwFreqLower, out tp);
                                    dataRXIMD[1, j, 1, 2] = tp.ToString();

                                    if (double.Parse(dataRXIMD[1, j, 0, 2]) > double.Parse(dataRXIMD[1, j, 1, 2]))
                                    {
                                        tp = double.Parse(dataRXIMD[1, j, 1, 2]);
                                    }
                                    else
                                    {
                                        tp = double.Parse(dataRXIMD[1, j, 0, 2]);
                                    }
                                    if (tp >= 95)
                                    {
                                        PassFail = pass;
                                    }
                                    else
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    result = measClause[i, 9];
                                    mode = tp.ToString();
                                    dataRXIMD[1, j, 0, 0] = PassFail;  // 0 Result
                                    dataRXIMD[1, j, 0, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataRXIMD[1, j, 0, 2] = tp.ToString();     // 3 Reading Value
                                    dataRXIMD[1, j, 0, 3] = result;     // 4 Reading Value
                                }
                                else if (measClause[i, 0] == "+ Receiver spurious emission")
                                {
                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    NRTM = "NRTM_11";
                                    lblStatusProgress_TextChanged($"{measClause[i, 0]} Port {j + 1}");
                                    //GeneralDataSetupTX(RXspurFilePath, measClause[i, 0], j, mode);
                                    limitMax = double.Parse(measClause[i, 3]);
                                    MessageBox.Show("Đổi sang Port" + (j + 1), "Thông báo");
                                    BBU.TDDMODE("RX_ONLY");
                                    Measurement.Spur5G(VSA, BBU, "Rx-Spurious", NRTM, arrAttDL[j], j + 1, setFrequency, setBandwidth, out tseRS);
                                    //==============19.2.2024 save screen shot =====================
                                    TakeScreenshotVSA(VSA, "RX", "Rx-Spurious", $"P{j + 1}", setFrequency);
                                    nRS = -100;
                                    for (int i1 = 0; i1 < tseRS.Length; i1++)
                                    {
                                        if (nRS < tseRS[i1])
                                        {
                                            nRS = tseRS[i1];
                                        }
                                    }
                                    if (nRS > limitMax)
                                    {
                                        PassFail = fail;
                                        reTest = true;
                                    }
                                    else
                                    {
                                        PassFail = pass;
                                        result = Math.Round((double)nRS, 1).ToString();
                                        Console.WriteLine("Ket qua cuoi cung  " + result);
                                    }
                                }
                                #endregion
                                if (measClause[i, 0] != "+ RX Power Calibration")
                                    ListViewShow("PORT" + (j + 1), measClause[i, 0].Remove(0, 2), measClause[i, 1], measClause[i, 2], result, measClause[i, 3], mode, PassFail, Math.Ceiling((DateTime.Now - timeStep).TotalSeconds).ToString()) ;

                                #region Characteristic receiver
                                // TODO: Characterise sensitivity
                                if (measClause[i, 0] == "+ Characterise sensitivity")
                                {
                                    VSG1.SetFrequencyValue = double.Parse(setFrequency);
                                    GeneralDataSetupRX(measClause[i, 0], j);
                                    //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip


                                    double.TryParse(measClause[i, 3], out limitMax);
                                    double.TryParse(measClause[i, 2], out limitMin);
                                    string Power = (double.Parse(measClause[i, 8]) + double.Parse(arrAttUL[j])).ToString();
                                    string modeMeas = "SEN";
                                    double stepdB = double.Parse(measClause[i, 7]);

                                    if (measurementBackgroundWorker.CancellationPending) return;
                                    System.Threading.Thread.Sleep(1);
                                    Measurement.oneVSGModeCharacterise(VSG1, BBU, modeMeas, stepdB, arrAttUL[j], (j + 1), Power, setFrequency, out tp);
                                    result = measClause[i, 8];
                                    mode = tp.ToString();
                                    dataPsen[j, 0] = PassFail;  // 0 Result
                                    dataPsen[j, 1] = DateTime.Now.ToString("hh:mm:ss");  // 2 Testing Time
                                    dataPsen[j, 2] = tp.ToString();     // 3 Reading Value
                                    dataPsen[j, 3] = result;     // 4 Reading Value
                                }
                                #endregion Characteristic receiver
                            }
                            int maxValue = (numberMeasClause * numberPortChecked);
                            prgLoad_ValueChange(maxValue, count);
                            if (reTest)
                            {
                                timeout++;
                                if (timeout == loopTime)
                                {
                                    //TODO: add data to chart 21.2.2024
                                    if (!measClause[i, 0].Contains("Blocking"))
                                    {
                                        if (testCase=="Downlink")
                                        {
                                            PopulateMeasurementChart(measClause[i, 0], $"PORT{j + 1}", result, limitMin.ToString("N3"), limitMax.ToString("N3"));
                                        }
                                        else if (testCase == "Uplink")
                                        {
                                            PopulateMeasurementChart(measClause[i, 0], $"PORT{j + 1}", tp.ToString(), "95", "100");
                                        }

                                    }
                                    timeout = 0;                                    
                                    break;
                                }
                                deleteListView();
                            }
                            else
                            {
                                //TODO: add data to chart 21.2.2024
                                if (!measClause[i, 0].Contains("Blocking"))
                                {
                                    PopulateMeasurementChart(measClause[i, 0], $"PORT{j + 1}", result, limitMin.ToString("N3"), limitMax.ToString("N3"));
                                }
                                timeout = 0;
                                break;
                            }
                        }
                    }
                }
            }
            clearFlag = true;
            //dung phat 
            VSG1.OnOffSignal(0);
            VSG2.OnOffSignal(0);
            VSG3.OnOffSignal(0);
            BBU.StopProcess();
            measurementBackgroundWorker.CancelAsync();
            endingTime = lblRuntime.Text;
            lblStatusProgress_TextChanged("Đang lưu File kết quả");
            timerProcess.Stop();
            ExporttoHtml();
            ExportListView();
            //lblStatusProgress_TextChanged("Quá trình đo đã kết thúc");
            txtSerial_TextChanged("");
            btnConnect_Enable();
        }
        public void measurementBackgroundWorker_Completed(object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Cancelled)
            {
                Console.WriteLine("Measurement Canceled!");
            }
            else if (e.Error != null)
            {
                Console.WriteLine($"An Error occured: {e.Error.Message}");
            }
            else
            {
                Console.WriteLine("Measurement Completed!");
            }

            //dung phat 
            VSG1.OnOffSignal(0);
            VSG2.OnOffSignal(0);
            VSG3.OnOffSignal(0);
            BBU.StopProcess();

            lblStatusProgress_TextChanged("Quá trình đo đã kết thúc");
        }

        #region Testing log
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
                string filename = rruSerial.Trim() + "_PERFORMANCE-TEST_" + DateTime.Now.ToString("HHmm") + "_" + DateTime.Now.ToString("ddMMyyyy");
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
                Console.WriteLine(e.Message);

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
                rruSerial = txtRRUSerial.Text;
                string resultFile = "";
                string filename = "";
                string time = DateTime.Now.ToString("ddMMyyyy");
                //string directoryPath = @"C:\test3gpp\results\Downlink";
                string directoryPath = @"C:\test3gpp\OQC\32T32R10W\Report";
                DirectoryInfo directory = new DirectoryInfo(directoryPath);
                directory.Create();
                filename = rruSerial.Trim() + "_PERFORMANCE-TEST_" + DateTime.Now.ToString("HHmm") + "_" + time + "_" + flagPassFail;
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
                Console.WriteLine(e.Message);
                lblStatusProgress_TextChanged("Save Results: FAIL");
            }
        }
        public void ExportListViewReport()
        {
            try
            {
                string resultFile = "", filename;
                string directoryPath = @"C:\test3gpp\OQC\32T32R10W\results";
                //directoryPath = directoryPath + DateTime.Now.ToString("ddMMyyyy");
                filename = rruSerial.Trim() + "_PERFORMANCE-TEST_" + DateTime.Now.ToString("HHmm") + "_" + DateTime.Now.ToString("ddMMyyyy");
                DirectoryInfo directory = new DirectoryInfo(directoryPath);
                directory.Create();
                resultFile = System.IO.Path.Combine(directoryPath, filename);
                resultFile = resultFile + ".xlsx";
                if (!File.Exists(resultFile))
                {
                    System.IO.File.Copy(@"C:\test3gpp\OQC\32T32R10W\Templates\MRU32T32R_Report_Template_v1.0.xlsx", resultFile);
                }
                //Cursor.Current = Cursors.WaitCursor;
                Application.UseWaitCursor = true; //09.01.2024
                Excel.Application xlApp = new Excel.Application();
                xlApp.Visible = false;
                xlApp.DisplayAlerts = false;
                xlApp.UserControl = false;
                Excel.Workbook xlWorkbook = xlApp.Workbooks.Add(Type.Missing);
                Excel._Worksheet workSheet6 = xlWorkbook.Sheets[6];
                workSheet6 = (Excel._Worksheet)xlWorkbook.ActiveSheet;
                Excel.Range xlRange = workSheet6.UsedRange;
                workSheet6.Name = "TXRESULT";

                int i = 1;
                int j = 2;
                foreach (ColumnHeader ch in lvwResult.Columns)
                {
                    workSheet6.Cells[1, i] = ch.Text;
                    i++;
                }
                lvwResult.Invoke(new MethodInvoker(delegate ()
                {
                    foreach (ListViewItem lvi in lvwResult.Items)
                    {
                        i = 1;
                        foreach (ListViewItem.ListViewSubItem lvs in lvi.SubItems)
                        {
                            workSheet6.Cells[j, i] = lvs.Text;
                            i++;
                        }
                        j++;
                    }
                }));
                workSheet6.Cells.Select();
                workSheet6.Cells.EntireColumn.AutoFit();
                xlWorkbook.SaveAs(resultFile);
                xlApp.Quit();
                Console.WriteLine(resultFile);
                //cleanup
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Marshal.ReleaseComObject(xlRange);
                Marshal.ReleaseComObject(workSheet6);
                Marshal.ReleaseComObject(xlWorkbook);
                Marshal.ReleaseComObject(xlApp);
                //Set cursor as default arrow
                //Cursor.Current = Cursors.Default;
                Application.UseWaitCursor = false; //09.01.2024
            }
            catch
            {
                LogText("Export file fail");
            }
        }
        private void FileToolStripMenuItem_Click(object sender, EventArgs e)
        {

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
                filename = rruSerial.Trim() + "_PERFORMANCE-TEST_" + DateTime.Now.ToString("HHmm") + "_" + DateTime.Now.ToString("ddMMyyyy");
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
                        //workSheet1.Cells.Select();
                        //workSheet1.Cells.EntireColumn.AutoFit();
                        //xlWorkbook.SaveAs(resultFile);
                        //xlApp.Quit();
                        //Console.WriteLine(resultFile);
                        ////cleanup
                        //GC.Collect();
                        //GC.WaitForPendingFinalizers();
                        //Marshal.ReleaseComObject(xlRange);
                        //Marshal.ReleaseComObject(workSheet1);
                        //Marshal.ReleaseComObject(xlWorkbook);
                        //Marshal.ReleaseComObject(xlApp);
                        //foreach (ListViewItem.ListViewSubItem lvs in lvi.SubItems)
                        //{
                        //    workSheet1.Cells[j, i] = lvs.Text;
                        //    i++;
                        //}
                        //j++;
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
                LogText("Export file fail");
            }
        }

        public void LogText(string text)
        {
            Console.WriteLine(text);
            string time = DateTime.Now.ToString("ddMMyyyy");
            string directoryPath = directionPathTemplate + "logs" + "\\" + time;
            DirectoryInfo directory = new DirectoryInfo(directoryPath);
            directory.Create();
            string filepath = directoryPath + "\\" + rruSerial.Trim() + "_" + time + ".txt";
            FileStream fs = new FileStream(filepath, FileMode.Append);
            StreamWriter sWriter = new StreamWriter(fs, Encoding.UTF8);
            sWriter.WriteLine(DateTime.Now.ToString("yyyy-MM-dd hh:mm:ss") + ": " + text);
            sWriter.Flush();
            fs.Close();
        }
        public void LogTextDashedLine(string title = "")
        {
            string tmpTitle = $"----------{title}----------";
            Console.WriteLine(tmpTitle);
            string time = DateTime.Now.ToString("ddMMyyyy");
            string directoryPath = directionPathTemplate + "logs" + "\\" + time;
            DirectoryInfo directory = new DirectoryInfo(directoryPath);
            directory.Create();
            string filepath = directoryPath + "\\" + rruSerial.Trim() + "_" + time + ".txt";
            FileStream fs = new FileStream(filepath, FileMode.Append);
            StreamWriter sWriter = new StreamWriter(fs, Encoding.UTF8);
            sWriter.WriteLine(tmpTitle);
            sWriter.Flush();
            fs.Close();
        }
        public void LogTextWithoutTime(string message)
        {
            Console.WriteLine(message);
            string directoryPath = directionPathTemplate + "logs" + "\\" + time;
            DirectoryInfo directory = new DirectoryInfo(directoryPath);
            directory.Create();
            string filepath = directoryPath + "\\" + rruSerial.Trim() + "_" + time + ".txt";
            FileStream fs = new FileStream(filepath, FileMode.Append);
            StreamWriter sWriter = new StreamWriter(fs, Encoding.UTF8);
            sWriter.WriteLine(message);
            sWriter.Flush();
            fs.Close();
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
            string filepath = directoryPath + "\\" + rruSerial + "_" + mode + ".csv";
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
                    Console.WriteLine(e.Message);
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
            string filepath = $@"{directoryPath}\{rruSerial.Trim()}_{specName}.csv";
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
            System.Threading.Thread.Sleep(200);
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

        #region connect to server
        public void Connect2Server()
        {
            try
            {

            }
            catch
            {

            }
        }
        public void GetSerial()
        {

        }
        #endregion

        //==========================================================================

        //++++++++++++++++++ LIST VIEW +++++++++++++++++++++++++++++++++++++++++

        // LIST VIEW STATUS

        //setStatusLogs
        //

        //

        //==========================================================================

        //++++++++++++++++++ VOID FUNCTION +++++++++++++++++++++++++++++++++++++++++
        //VSG1Connection
        //
        public void VSG1Connection(string IP1, string Cmd1, string instrument1, out string manufacturer1, out string model1, out string serial1)
        {
            VSG1.Instrument(instrument1);
            VSG1.Connection(IP1, Cmd1, out manufacturer1, out model1, out serial1);
        }

        private void txtRRUSerial_TextChanged(object sender, EventArgs e)
        {

        }

        private void chkPort20_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort17_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort18_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort19_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort21_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort22_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort23_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort24_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort27_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort28_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort26_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort25_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void chkPort29_CheckedChanged(object sender, EventArgs e)
        {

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

        private void button3_Click(object sender, EventArgs e)
        {
            BBU.PREPARE_CALIB_RRU("1", "25000");
        }

        private void chkOOB3_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox chkOOB = sender as CheckBox;
            deltaFoob.Enabled = chkOOB.Checked;
            txtOOB1.Enabled = chkOOB.Checked;
            txtOOB2.Enabled = chkOOB.Checked;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            bool flagConnected;
            BBU.loginOAM("192.168.120.187", 1969, out flagConnected);
        }

        private void txtPWR_TextChanged(object sender, EventArgs e)
        {
            if (Int32.Parse(txtPWR.Text) < 1000 || Int32.Parse(txtPWR.Text) > 40000)
            {
                MessageBox.Show("Giá trị công suất nằm ngoài dải cho phép", "Thông báo");
                txtPWR.Text = "40000";
            }
        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            string[] noise = new string[8];
            BBU.Noise(out noise);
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

        private void btnSetRange_Click(object sender, EventArgs e)
        {
            frmISFreqRange.ShowDialog();
        }

        private void duplicateFromFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmDuplicateFile.ShowDialog();
        }

        private void txtTestID_TextChanged(object sender, EventArgs e)
        {

        }

        private void txtTestName_TextChanged(object sender, EventArgs e)
        {

        }

        private void txtLine_TextChanged(object sender, EventArgs e)
        {

        }

        private void txtStation_TextChanged(object sender, EventArgs e)
        {

        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            ClearResult();
        }

        private void createATTFilesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmCreateATTFile.ShowDialog();
        }

        private void tabPage1_Click(object sender, EventArgs e)
        {

        }

        private void Form5GAT_Load(object sender, EventArgs e)
        {
            Console.WriteLine("Loading Main Window...");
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
        //VSAConnection
        //
        public void VSAConnection(string IP, string Cmd, string instrument, out string manufacturer, out string model, out string serial)
        {
            VSA.Instrument(instrument);
            VSA.Connection(IP, Cmd, out manufacturer, out model, out serial);
            if (instrument == "FSV3030")
            {

            }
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
        //
        //Swap function
        //
        public void Swap(string[,] x, int i)
        {
            string[,] temp = new string[1, 9];
            for (int j = 0; j < 9; j++)
            {
                temp[0, j] = x[i, j];
                x[i, j] = x[i + 1, j];
                x[i + 1, j] = temp[0, j];

            }
        }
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
            if (rfSwitch2.Status=="Connected" & rfSwitch3.Status=="Connected")  //05.3.2024 - tam thoi ngat bo kiem tra switch1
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
                        LogText("ERROR: (RFSwitches) Port Number is out of range!");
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

        private void SetTestcaseParameters(int tcIndex, int port)
        {
            if (measurementBackgroundWorker.CancellationPending) return;
            System.Threading.Thread.Sleep(1);

            RRU.CurrentTestingSpec = measClause[tcIndex, 0];
            RRU.CurrentTestingPort = port;
            //BBU.Switch(j); Redhat- tam thoi khong su dung switch chip
            //set parameters
            switch (RRU.CurrentTestingSpec)
            {
                case "+ TX Calibration":
                    RRU.Testcase = TestCase.TX;
                    RRU.TestModel = "NRTM_11";

                    break;

                case "+ Base station output power":
                    RRU.Testcase = TestCase.TX;
                    RRU.TestModel = "NRTM_11";

                    break;
                case "+ Occupied bandwidth (NRTM1.1)":

                    break;

                default:
                    break;

            }
            //GeneralDataSetup(tcIndex, port);
            //Show testcase info
            ShowTestcaseParametersInfo();
        }
        private void GeneralDataSetupTX(string losspath, string clause, int portIndex, string mode)
        {
            //tactTime
            timeStep = DateTime.Now;
            //update data RRU
            RRU.Testcase = TestCase.TX;
            testCase = "Downlink";
            RRU.CurrentTestingPort = portIndex+1;
            RRU.CurrentTestingSpec = clause;
            RRU.TestModel = mode;
            LogTextDashedLine(RRU.CurrentTestingSpec + " :Port " + (portIndex+1));
            //LogText(RRU.CurrentTestingSpec + " :Port " + (portIndex+1));
            lblStatusProgress_TextChanged(RRU.CurrentTestingSpec + " :Port " + (portIndex+1));
            //doc csv
            RRU.ReadATTfromCSVdir(rruCSVFilePathTX, "TX", double.Parse(setFrequency));  //23.7.2024 - dang co van de o ham nay
            LogText($"RRU {RRU.Serial}: Set ATT Level={RRU.Attenuators[portIndex]} dB at f={RRU.SetFrequencyValue / 1000000} MHz");
            LogText($"RRU {RRU.Serial}: Path = {RRU.AttenuatorCSVpath}");



            //Update vao AttDL[] - tam thoi, sau se bo
            for (int i = 0; i < RRU.Attenuators.Count; i++)
            {
                arrAttDL[i] = RRU.Attenuators[i].ToString();
            }
            //update vaof frame ATT
            frmAttenuator.UpdateAttDL(arrAttDL);

            if (measurementBackgroundWorker.CancellationPending) return;
            System.Threading.Thread.Sleep(1);

            RFSwitchRRUPort("TX", portIndex);

        }
        private void GeneralDataSetupRX(string clause, int portIndex)
        {
            //tactTime
            timeStep = DateTime.Now;
            //update data RRU
            RRU.Testcase = TestCase.RX;
            testCase = "Uplink";
            RRU.CurrentTestingPort = portIndex+1;
            RRU.CurrentTestingSpec = clause;
            LogTextDashedLine(RRU.CurrentTestingSpec + " :Port " + (portIndex+1));
            //LogText(RRU.CurrentTestingSpec + " :Port " + (portIndex+1));
            lblStatusProgress_TextChanged(RRU.CurrentTestingSpec + " :Port " + (portIndex+1));
            //doc csv
            if(VSG1!=null)
            {
                VSG1.ReadATTfromCSVdir(wsCSVFilePathRX, "RX", VSG1.SetFrequencyValue);
                VSG1.AssignAlias("Wanted Signal");
            }
            LogText($"{VSG1.Name}: Set ATT_Port{portIndex +1}={VSG1.Attenuators[portIndex]} dB at f={VSG1.SetFrequencyValue / 1e6} MHz");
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
                if (point.YValues[0] < limitL || point.YValues[0]>limitH)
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
            string screenShotFilePath = $"C:\\Screenshots\\{DateTime.Now.ToString("ddMMyyyy")}\\{rruSerial}\\{testCase}\\{specName}\\{freq}\\{port}_{DateTime.Now.ToString("HHmmss")}.png";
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
        private void addInstrumenttoList()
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

            Console.WriteLine($"Reading PortMapping from:{filename}");
            Excel.Application xlApp = new Excel.Application();
            Excel.Workbook xlWorkbook = xlApp.Workbooks.Open(filename);
            Excel._Worksheet xlWorksheet = xlWorkbook.Sheets[1];
            Excel.Range xlRange = xlWorksheet.UsedRange;
            int rowCount = xlRange.Rows.Count;
            int colCount = xlRange.Columns.Count;
            Console.WriteLine($"Column Count = {colCount} / Row Count = {rowCount}");
            //columnA is included name of xRan (xRan index in Row)
            //row1 is included name of Stream (Stream index in column)
            try
            {
                for (int i = 2; i <= rowCount; i++)
                {
                    for (int j = 2; j <= colCount; j++)
                    {
                        //Console.WriteLine(xlRange.Cells[i, j].Value);
                        //int.TryParse(xlRange.Cells[i, j].Value, out int portNum);
                        int portNum = int.Parse(xlRange.Cells[i, j].Value.ToString());
                        if (portNum > 0)
                        {
                            //get xRan value and Stream Value
                            string header1 = xlRange.Cells[1, j].Value.ToString();
                            string header2 = xlRange.Cells[i, 1].Value.ToString();
                            if (header1.Contains("Stream"))
                            {
                                xRan = int.Parse(string.Join("", header2.Where(Char.IsDigit)));
                                stream = int.Parse(string.Join("", header1.Where(Char.IsDigit)));
                            }
                            else if (header2.Contains("Stream"))
                            {
                                xRan = int.Parse(string.Join("", header1.Where(Char.IsDigit)));
                                stream = int.Parse(string.Join("", header2.Where(Char.IsDigit)));
                            }

                            PortMapping port = new PortMapping(portNum, xRan, stream);
                            portMappings.Add(port);
                        }

                    }
                }
                //diagnostic
                foreach (PortMapping port in portMappings)
                {
                    Console.WriteLine($"[{port.Port},{port.XRanIndex},{port.StreamIndex}]");
                }
            }
            catch (Exception ex)
            {
                LogText($"Reading data got an error! {filename}" + ex.Message);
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

                //// Print the data
                //Console.WriteLine("Id\tStartFreq\tStopFreq\tResBW\tRFCoupling\tSweepTime\tDetector\tCategory\tABSStartLim\tABSStopLim");
                //foreach (var range in spurRanges)
                //{
                //    Console.WriteLine($"{range.Id}\t{range.StartFreq}\t{range.StopFreq}\t{range.ResBW}\t{range.RFCoupling}\t{range.SweepTime}\t{range.Detector}\t{range.Category}\t{range.ABSStartLim}\t{range.ABSStopLim}");
                //}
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
            Console.WriteLine("Ket qua do bai do Spurious:");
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
    }
}
