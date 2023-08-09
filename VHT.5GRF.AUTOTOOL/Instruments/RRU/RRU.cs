using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SSH = Renci.SshNet;

namespace _5GAutoTool
{

    class RRU
    {

        private Form5GAT mainForm;

        public RRU(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }

        SSH.SshClient evt1;
        string path = "export PATH=\"/usr/local/bin:/usr/bin:/bin:/usr/local/sbin:/usr/sbin:/sbin:/nr_sw/rru/running/bin:/nr_sw/rru/running/cfg:/nr_sw/rru/running/scripts:/nr_sw/rru/running/lib:/nr_sw/rru/running/inc:/tmp\"";
        public void RRUVersion(string Version_RRU)
        {
        }

        public void Connection(string IP, string Username, string Password, out bool flag)
        {
            flag = false;
            try
            {
                evt1 = new SSH.SshClient(IP, Username, Password);
                evt1.Connect();
                evt1.ConnectionInfo.Timeout = TimeSpan.FromSeconds(2);
                flag = evt1.IsConnected;
                if (flag)
                {
                    mainForm.LogText("RRU 32T32R: Connected: " + IP);
                    var Cmd = evt1.CreateCommand(path + "&&" +" echo $PATH");
                    Cmd.Execute();
                    string data = Cmd.Result;
                    Console.WriteLine(data);

                    Cmd = evt1.CreateCommand(path + "&&" + "rftool freq");
                    Cmd.Execute();
                    data = Cmd.Result;
                    Console.WriteLine(data);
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
        public void Setfreq(string FREQ)
        {
            try
            {
                if (evt1.IsConnected)
                {
                    var Cmd = evt1.CreateCommand(path + "&&" + "rftool freq " + FREQ);
                    mainForm.LogText("rftool freq " + FREQ);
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
                mainForm.LogText("ERROR: RRU set frequency fail");
            }
        }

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

    }
}
