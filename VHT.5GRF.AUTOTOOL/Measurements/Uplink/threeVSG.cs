using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace _5GAutoTool
{
    class threeVSG
    {
        public Form5GAT mainForm;
        public threeVSG(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "";
        public void Reset()
        {
            Mode = "";
        }
        string[] tmpArr = new string[4];
        public void Measurement(VSG vsg1, VSG vsg2, VSG vsg3, BBU bbu, string mode, int repeatNumber, string spec, double step ,string setAtt, int setPort, string wsPower, string wsFreq, string isPower, string is1Freq, string is2Freq, out double TP)
        {
            TP = 0;
            string throughput;
            try
            {
                int port = 1;
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                //doc gia tri suy hao cua VSGs


                vsg1.SetPsenWaveform(wsPower, wsFreq);
                if (mode == "GenIMD")
                {
                    vsg2.SetGeneralIMDWaveform(isPower, is1Freq);
                }
                else if (mode == "NBIMD" && double.Parse(is1Freq) > double.Parse(wsFreq))
                {
                    vsg2.SetNBUpperIMDWaveform(isPower, is1Freq);
                }
                else if (mode == "NBIMD" && double.Parse(is1Freq) < double.Parse(wsFreq))
                {
                    vsg2.SetNBLowerIMDWaveform(isPower, is1Freq);
                }
                vsg3.SetCWWaveform(isPower, is2Freq);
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
                mainForm.csvRecord(mode, setPort.ToString(), wsFreq, tmp1, is1Freq, tmp2, is2Freq, tmp2, TP.ToString());
            }
            catch
            {
                mainForm.LogText("ERROR: Can not find throughput");
            }
        }
    }
}