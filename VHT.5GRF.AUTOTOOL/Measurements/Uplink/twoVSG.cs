using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace _5GAutoTool
{
    class twoVSG
    {
        public Form5GAT mainForm;
        public twoVSG(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "";
        public void Reset()
        {
            Mode = "";
        }
        string[] tmpArr = new string[4];
        public void Measurement(VSG vsg1, VSG vsg2, BBU bbu, string mode, string WsRBOffset, string IsRBOffset, double step, string setAtt, int setPort, string wsPower, string wsFreq, string isPower, string isFreq, out double TP)
        {
            TP = 0;
            string throughput;
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                if (setPort == 1)
                {
                    // Generate wanted signal in vsg1
                    vsg1.SetPsenWaveform(wsPower, wsFreq);
                    // Generate interfering signal in vsg2
                    if (mode == "ACS")
                    {
                        vsg2.SetACSWaveform(isPower, isFreq);
                    }
                    else if (mode == "ICS")
                    {
                        vsg2.SetICSWaveform(isPower, isFreq, IsRBOffset);
                    }
                    else if (mode == "INB")
                    {
                        vsg2.SetIBBWaveform(isPower, isFreq);
                    }
                    else if (mode == "NBB" && double.Parse(isFreq) > double.Parse(wsFreq))
                    {
                        vsg2.SetNBBWaveform(isPower, isFreq, IsRBOffset);
                    }
                    else if (mode == "NBB" && double.Parse(isFreq) < double.Parse(wsFreq))
                    {
                        vsg2.SetNBBWaveform(isPower, isFreq, IsRBOffset);
                    }
                    else if (mode == "OOBB")
                    {
                        vsg2.SetCWWaveform(isPower, isFreq);
                    }
                }
                else
                {
                    // Set power to vsg1
                    vsg1.SetPower(wsPower);
                    // Set power to vsg2
                    vsg2.SetPower(isPower);
                }

                bbu.NEW_RXSENS(out throughput);
                tmpArr = throughput.Split(' ');
                if (setPort < 9)
                {
                    TP = double.Parse(tmpArr[setPort - 1]);
                }
                else if (setPort >= 9 && setPort < 17)
                {
                    TP = double.Parse(tmpArr[setPort - 9]);
                }
                else if (setPort >= 17 && setPort < 25)
                {
                    TP = double.Parse(tmpArr[setPort - 17]);
                }
                else
                {
                    TP = double.Parse(tmpArr[setPort - 25]);
                }
                string tmp1 = (double.Parse(wsPower) - double.Parse(setAtt)).ToString();
                string tmp2 = (double.Parse(isPower) - double.Parse(setAtt)).ToString();
                mainForm.LogText("LOG: Thoughtput = " + TP + "%" + " WS Power =" + tmp1 + " WS Power =" + tmp2);
                if (TP < 95) mainForm.LogText("LOG: Throughput < 95% => FAILED!");
                else mainForm.LogText("LOG: Throughput > 95% => PASSED!");
                mainForm.LogText("========================================");
                mainForm.csvRecord(mode, setPort.ToString(), wsFreq, tmp1, isFreq, tmp2, null, null, TP.ToString());
            }
            catch
            {
                mainForm.LogText("ERROR: Can not find throughput");
            }

        }
    }
}