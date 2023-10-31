using Keysight.SignalStudio.N7631;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SSH = Renci.SshNet;
using CsvHelper;
using CsvHelper.Configuration;
using Agilent.SA.Vsa;

namespace _5GAutoTool
{
    //TODO: MINHNT59 - define RRU's Properties
    public enum RRUType
    {
        RRU8T8R40W,
        RRU32T32R10W
    }
    public enum RFChannels
    {
        BOT,    //bottom
        MID,    //middle
        TOP,    //top
        SET,    //User set
    }
    public enum TestModel
    {
        NRTM11,
        NRTM12,
        NRTM2,
        NRTM2a,
        NRTM31,
        NRTM31a,
        NRTM32,
        NRTM33,
    }
    public enum TestCase
    {
        TX,
        RX,
    }
    public enum DownlinkSpec
    {

    }

    public enum UplinkSpec
    {

    }


    class RRU
    {
        private Form5GAT mainForm;

        public RRUType Type=RRUType.RRU32T32R10W;
        public string IPaddress="192.168.120.2";
        public string Serial="MRUxxxxxx";
        public string Status="No connection";
        public string User = "root";
        public string Password = "root";
        public string Version="";

        public double SetPowerValue;
        public RFChannels SetRFChannel;
        public double SetFrequencyValue;
        public TestCase Testcase;
        public TestModel TestModel;
        public string CurrentTestingSpec;  
        public string CurrentTestingPort;
        public double SetAttValue;

        public string AttenuatorCSVpath;
        //public List<double> AttennuatorsTX = new List<double>();
        //public List<double> AttennuatorsRX = new List<double>();
        public List<double> Attennuators = new List<double>();
        public RRU(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }

        SSH.SshClient evt1;
        string path = "export PATH=\"/usr/local/bin:/usr/bin:/bin:/usr/local/sbin:/usr/sbin:/sbin:/nr_sw/rru/running/bin:/nr_sw/rru/running/cfg:/nr_sw/rru/running/scripts:/nr_sw/rru/running/lib:/nr_sw/rru/running/inc:/tmp\"";
        public void RRUVersion(string Version_RRU)
        {
        }

        public void Connection(string ip, string user, string password, out bool flag)
        {
            //Minhnt59-test
            IPaddress=ip;
            User=user;
            Password=password;

            flag = false;
            try
            {
                evt1 = new SSH.SshClient(IPaddress, User, Password);
                evt1.Connect();
                evt1.ConnectionInfo.Timeout = TimeSpan.FromSeconds(2);
                flag = evt1.IsConnected;
                if (flag)
                {
                    mainForm.LogText("RRU 32T32R: Connected: " + IPaddress);
                    var Cmd = evt1.CreateCommand(path + "&&" +" echo $PATH");
                    Cmd.Execute();
                    string data = Cmd.Result;
                    Console.WriteLine(data);

                    Cmd = evt1.CreateCommand(path + "&&" + "rftool freq");
                    Cmd.Execute();
                    data = Cmd.Result;
                    Console.WriteLine(data);
                    Status = "Connected";
                }
                else
                {
                    mainForm.LogText("ERROR: RRU 32T32R connection fail");
                }
            }
            catch
            {
                mainForm.LogText("RRU connection fail");
            }
        }
        //==========================================
        //TODO: MINHNT59 - rewrite RRU connection
        public void Connection(out bool flag)
        {
            flag = false;
            try
            {
                evt1 = new SSH.SshClient(IPaddress, User, Password);
                evt1.Connect();
                evt1.ConnectionInfo.Timeout = TimeSpan.FromSeconds(2);
                flag = evt1.IsConnected;
                if (flag)
                {
                    mainForm.LogText($"RRU {Type} S/N:{Serial}, IP:{IPaddress} is connected successfully");
                    var Cmd = evt1.CreateCommand(path + "&&" +" echo $PATH");
                    Cmd.Execute();
                    string data = Cmd.Result;
                    Console.WriteLine(data);

                    Cmd = evt1.CreateCommand(path + "&&" + "rftool freq");
                    Cmd.Execute();
                    data = Cmd.Result;
                    Console.WriteLine(data);
                    Status = "Connected";
                }
                else
                {
                    Log($"[ERROR] RRU {Type} S/N:{Serial}, IP:{IPaddress} connection fail");
                }
            }
            catch(Exception ex)
            {
                Error(ex,"[RRU.Connection] RRU connection error!");
            }
        }
        //=====================================================================
        public void DownlinkConfig()
        {
            string Command = string.Format("cd /nr_sw/rru/running/scripts;" + "./fronthaul_reset_nocom;" + "./fpgaconfig_nocom;" + "./switch_calib.sh");
            var RunConfig = evt1.CreateCommand(Command);
            RunConfig.Execute();
        }
        public void UplinkConfig()
        {
            string Command = string.Format("cd /nr_sw/rru/running/scripts;" + "./fronthaul_reset;" + "./fpgaconfig;" + "./switch_calib.sh");
            var RunConfig = evt1.CreateCommand(Command);
            RunConfig.Execute();
        }
        public void Setfreq(string freq)
        {
            //Minhnt59-test
            //double.TryParse(freq, out double freqSet);
            //SetFrequencyValue = double.Parse(freq);
            try
            {
                if (evt1.IsConnected)
                {
                    var Cmd = evt1.CreateCommand(path + "&&" + "rftool freq " + freq);
                    mainForm.LogText("rftool freq " + freq);
                    Cmd.Execute();
                    string data = Cmd.Result;
                    mainForm.LogText(data);

                    SetFrequencyValue=double.Parse(freq);
                }
                else
                {
                    Console.WriteLine("Khong co ket noi");
                }     
            }
            catch
            {
                mainForm.LogText("ERROR: RRU set frequency fail");
            }
        }
        //===================================
        ////TODO: MINHNT59 - rewrite RRU SetFreq
        public void Setfreq()
        {
            try
            {
                if (evt1.IsConnected)
                {
                    var Cmd = evt1.CreateCommand(path + "&&" + "rftool freq " + SetFrequencyValue.ToString());
                    mainForm.LogText("rftool freq " + SetFrequencyValue.ToString());
                    Cmd.Execute();
                    string data = Cmd.Result;
                    mainForm.LogText(data);                    

                }
                else
                {
                    Log($"[ERROR] RRU {Type} S/N:{Serial}, IP:{IPaddress} {Status}");
                }
            }
            catch(Exception ex)
            {
                Error(ex, "[RRU.Setfreq] RRU Set frequency error!");
            }
        }
        //=====================================
        //===================================
        //TODO: MINHNT59 - Read Attenuator from CSV File (summaryfile)
        //public void ReadAttennuatorRRUportsfromCSV()
        //{
        //    try
        //    {
        //        var csvConfig = new CsvConfiguration(CultureInfo.CurrentCulture)
        //        {
        //            HasHeaderRecord = true,
        //            Comment = '#',
        //            AllowComments = true,
        //            Delimiter = ",",
        //        };
        //        var streamReader = new StreamReader(AttenuatorCSVpath, Encoding.UTF8);
        //        var CSV = new CsvReader(streamReader, csvConfig);
        //        double min = 1.0, tmp = 10.0;

        //        for (int i = 0; i < 2; i++)
        //        {
        //            if (!CSV.Read()) break;
        //        }

        //        while (CSV.Read())
        //        {
        //            double.TryParse(CSV.GetField(0), out double freq);  //first column contains range of Frequency
        //            tmp = Math.Abs((SetFrequencyValue - freq) / 1000000);
        //            if (tmp < min)
        //            {
        //                for (int i = 0; i <CSV.ColumnCount; i++)
        //                {
        //                    RRUAttennuators.Add(double.Parse(CSV.GetField(i+1)));
        //                }
        //                break;
        //            }
        //        }
        //        CSV.Dispose();

        //        //print result - for debuging
        //        Log($"RRU S/N:{Serial}(IP={IPaddress}) has been set Attenuator from {AttenuatorCSVpath}");
        //        for (int j = 1; j < RRUAttennuators.Count; j++)
        //        {
        //            Log($"ATT_Port[{j+1}] = {RRUAttennuators[j+1]}");
        //        }
        //    }
        //    catch(Exception ex)
        //    {
        //        Error(ex, "[RRU ReadAttennuatorRRUportsfromCSV] Read ATT from CSVFile got error!");
        //    }
        //}
        //=====================================
        //===================================
        //TODO: MINHNT59 - Read Attenuator from CSV File (separated CSVfile)
        public void ReadAttennuatorRRUportsfromCSV(string dir,TestCase tc, double FindFreq)
        {
            var list = Directory.GetFiles(dir,"*.csv");
            for (int j = 1; j <= list.Count(); j++)
            {
                string path = $@"{dir}\{tc}{j}.csv";
                //if (tc==TestCase.TX)
                //{
                //    AttennuatorsTX.Add(ReadATTValuefromCSVFile(path, FindFreq));
                //    Log($"Read RRU ATT_port{j}(TX)={AttennuatorsTX[j-1]} from {path}");
                //}
                //if (tc==TestCase.RX) 
                //{
                //    AttennuatorsRX.Add(ReadATTValuefromCSVFile(path, FindFreq));
                //    Log($"Read RRU ATT_port{j}(RX)={AttennuatorsRX[j-1]} from {path}");
                //} 
                Attennuators.Add(ReadATTValuefromCSVFile(path, FindFreq));
                Log($"Read RRU ATT_port{j}({tc})={Attennuators[j-1]} from {path}");

                //if(File.Exists(path))
                //{
                //    try
                //    {
                //        var csvConfig = new CsvConfiguration(CultureInfo.CurrentCulture)
                //        {
                //            HasHeaderRecord = true,
                //            Comment = '#',
                //            AllowComments = true,
                //            Delimiter = ",",
                //        };
                //        var streamReader = new StreamReader(path, Encoding.UTF8);
                //        var CSV = new CsvReader(streamReader, csvConfig);
                //        double min = 1.0, tmp = 10.0;

                //        for (int i = 0; i < 3; i++)
                //        {
                //            if (!CSV.Read()) break;
                //        }

                //        while (CSV.Read())
                //        {
                //            double.TryParse(CSV.GetField(0), out double freq);  //first column contains range of Frequency
                //            tmp = Math.Abs((FindFreq - freq) / 1000000);
                //            if (tmp < min)
                //            {
                //                if(tc==TestCase.TX) AttennuatorsTX.Add(double.Parse(CSV.GetField(1)));
                //                if (tc==TestCase.RX) AttennuatorsRX.Add(double.Parse(CSV.GetField(1)));
                //            }
                //        }
                //        CSV.Dispose();
                //    }
                //    catch (Exception ex)
                //    {
                //        Error(ex, "[RRU ReadATTValuefromCSVFile] Read ATT from CSVFile got error!");
                //    }
                //}

            }
        }
        //=====================================
        //TODO: MINHNT59 - Read Attenuator of specific port from CSV File (separated CSVfile)
        public double ReadATTValuefromCSVFile(string path, double FindFreq)
        {
            double tempVal = 0.0;
            if (File.Exists(path))
            {                
                try
                {
                    var csvConfig = new CsvConfiguration(CultureInfo.CurrentCulture)
                    {
                        HasHeaderRecord = true,
                        Comment = '#',
                        AllowComments = true,
                        Delimiter = ",",
                    };
                    var streamReader = new StreamReader(path, Encoding.UTF8);
                    var CSV = new CsvReader(streamReader, csvConfig);
                    double min = 1.0, tmp = 10.0;

                    for (int i = 0; i < 3; i++)
                    {
                        if (!CSV.Read()) break;
                    }

                    while (CSV.Read())
                    {
                        double.TryParse(CSV.GetField(0), out double freq);  //first column contains range of Frequency
                        tmp = Math.Abs((FindFreq - freq) / 1000000);
                        if (tmp < min)
                        {
                            double.TryParse(CSV.GetField(1), out tempVal);
                        }
                    }
                    CSV.Dispose();
                }
                catch (Exception ex)
                {
                    Error(ex, $"[RRU ReadATTValuefromCSVFile] Read ATT from CSVFile:{path} got error!");
                }
            }
            else Log($"[RRU ReadATTValuefromCSVFile] CSVFile:{path} not exist!");

            return tempVal;
        }
        //=====================================
        public void SetGainTX(string port, double gain)
        {
            try
            {
                if (evt1.IsConnected)
                {
                    var Cmd = evt1.CreateCommand(path + "&&" + "rftool gain tx " + port + " " + gain);
                    mainForm.LogText("rftool gain tx " + port + " " + gain);
                    Cmd.Execute();
                    string data = Cmd.Result;
                    mainForm.LogText(data);
                }
                else
                {
                    Console.WriteLine("Khong co ket noi");
                }      
            }
            catch (Exception e)
            {
                mainForm.LogText("ERROR: RRU Set Gain Fail" + "\n" + e.Message);
            }
        }

        public void sendMeasValue(string port, string mode, double measValue)
        {
            try
            {
                if (evt1.IsConnected)
                {
                    var Cmd = evt1.CreateCommand(path + "&&" + "calibtool tx meas " + mode + " " + port + " " + measValue);
                    mainForm.LogText("calibtool tx meas " + mode + " " + port + " " + measValue);
                    Cmd.Execute();
                    string data = Cmd.Result;
                    mainForm.LogText(data);
                }
                else
                {
                    Console.WriteLine("Khong co ket noi");
                }
            }
            catch
            {
                mainForm.LogText("ERROR: send measurement power Fail");
            }
        }
        public void calib(string port, string lowRange, string highRange)
        {
            try
            {
                if (evt1.IsConnected)
                {
                    var Cmd = evt1.CreateCommand(path + "&&" + "calibtool tx calib " + port + " " + lowRange + " " + highRange);
                    mainForm.LogText("calibtool tx calib " + port + " " + lowRange + " " + highRange);
                    Cmd.Execute();
                    string data = Cmd.Result;
                    Console.WriteLine(data);
                }
                else
                {
                    Console.WriteLine("Khong co ket noi");
                }
            
            }
            catch
            {
                mainForm.LogText("ERROR: RRU calib Fail");
            }
        }

        //TODO: MINHNT59 - Format Log & error message
        private void Log (string message)
        {
            mainForm.LogText(message);
        }
        private void Error(Exception ex, string message="")
        {
            mainForm.LogText($"[ERROR]: {message} " + ex.ToString());
        }

    }
}
