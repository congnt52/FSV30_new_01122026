using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    public class RFSwitch
    {
        public string Name= "ZTVX";
        public string IpAddress;
        public int Port=23;
        public string Serial;
        public string Model;
        public string Manufacturer="Mini-Circuits";
        public string Status;
        public string CurrentNodeA;
        public string CurrentNodeN;
        Telnet rfs;
        private Form5GAT mainForm;
        public RFSwitch(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }

        /// <summary>
        /// Log Adapter
        /// </summary>
        LogAdapter log = LogAdapter.Instance;
        public void Log(string text, LogLevel logLevel = LogLevel.INFO)
        {
            log.Log(text, logLevel);
        }
        public void DashedLineLog(string title = "")
        {
            log.Log(title, LogLevel.DASH);
        }
        //==============
        public void Connection(string ip, int port, out bool flagcon)
        {            
            Status = "No Connection";
            int connReturn = 0; // initial
            flagcon = false;
            try
            {
                rfs = new Telnet(ip, port);
                rfs.WriteLine(":MN?");
                string s = rfs.Read();              
                connReturn = s.IndexOf("MN=ZTVX-16-18-S") + s.IndexOf("MN=ZTVX-8-18-S");
                if (connReturn > 0)
                {
                    flagcon = true;
                    Log($"[RFSwitch] IP:{ip} is connected successfully");

                    Status = "Connected";
                    IpAddress = ip;
                    Port = port;
                    Model = s.IndexOf("MN=ZTVX-16-18-S")>0 ? "ZTVX-16-18-S" : Model;
                    Model = s.IndexOf("MN=ZTVX-8-18-S")>0 ? "ZTVX-8-18-S" : Model;
                }
                else
                {
                    Log($"[RFSwitch] IP:{ip} is no connection");
                }
            }
            catch (Exception ex)
            {
                Error(ex,$"[RFSwitch] IP:{ip} connection.");
            }
        }

        public void SetSwitch(string portA, string portN, out string Respond)
        {            
            Respond = "No Connection";
            try
            {
                if (rfs!=null)
                {
                    rfs.WriteLine(":PATH:" + portA + ":" + portN);
                    Respond = rfs.Read().Trim();
                    Log($"[RFSwitch]: switched port  {portA} : {portN}");
                    CurrentNodeA = portA;
                    CurrentNodeN = portN;
                }                  
            }
            catch(Exception ex)
            {
                Error(ex, $"[RFSwitch]IP:{IpAddress} switch port fail");
            }
        }

        public void ShowInfoCommand()
        {
            Log($"RF Switch information: {Name}");
            Log($"Model:{Model}\tS/N:{Serial}\tManufacturer:{Manufacturer}");
            Log($"IP:{IpAddress}\tStatus:{Status}");
            Log($"Current Path: {CurrentNodeA} - {CurrentNodeN}");
        }

        //TODO: MINHNT59 - Format Log & error message
        private void Log(string message)
        {
            mainForm.LogText(message);
        }
        private void LogDashedLine(string message = "")
        {
            mainForm.LogTextDashedLine(message);
        }
        private void Error(Exception ex, string message = "")
        {
            mainForm.LogText($"[ERROR]: {message} " + ex.ToString(), LogLevel.ERROR);
        }
    }
}
