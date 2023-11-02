using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    public class RFSwitch
    {
        Telnet rfs;
        private Form5GAT mainForm;
        public RFSwitch(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        public void Connection(string IP, int Port, out bool flagcon)
        {
            int connReturn = 0; // initial
            flagcon = false;
            try
            {
                rfs = new Telnet(IP, Port);
                rfs.WriteLine(":MN?");
                string s = rfs.Read();
                connReturn = s.IndexOf("MN=ZTVX-16-18-S") + s.IndexOf("MN=ZTVX-8-18-S");
                if (connReturn > 0)
                {
                    flagcon = true;
                    mainForm.LogText("RFSwitch: Connection to IP: " + IP);
                }
                else
                {
                    mainForm.LogText("ERROR: RFSwitch Connect fail");
                }
            }
            catch
            {
                mainForm.LogText("ERROR: RFSwitch Connect fail");
            }
        }

        public void SetSwitch(string portA, string portN, out string Respond)
        {
            Respond = "No Connection";
            try
            {
                if(rfs!=null)
                {
                    rfs.WriteLine(":PATH:" + portA + ":" + portN);
                    Respond = rfs.Read().Trim();
                    mainForm.LogText("RFSwitch: switch port: " + portA + " :" + portN);
                }                  
            }
            catch
            {
                mainForm.LogText("ERROR: RFSwitch switch port fail");
            }
        }
    }
}
