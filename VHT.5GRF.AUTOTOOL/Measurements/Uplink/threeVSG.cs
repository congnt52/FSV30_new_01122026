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
        public void Measurement(VSG vsg1, VSG vsg2, VSG vsg3, BBU bbu, string mode, int repeatNumber, string spec, double step ,string setAtt, int setPort, string wsPowerStr, string wsFreq, string isPowerStr, string isFreq, string cwFreq, out double TP)
        {
            TP = 0;
            string throughput;

            //double _setAtt = double.Parse(setAtt);
            double _wsPower = double.Parse(wsPowerStr);
            double _isPower = double.Parse(isPowerStr);
            // Cw signal power equal Interferting signal power
            double _cwPower = double.Parse(isPowerStr);
            double _wsATT = vsg1.Attenuators[setPort - 1];
            double _isATT = vsg2.Attenuators[setPort - 1];
            double _cwATT = vsg3.Attenuators[setPort - 1];

            mainForm.LogText($"{vsg1.Name}: Expected Power Level={_wsPower} dBm\tATT Level={_wsATT} dB");
            mainForm.LogText($"{vsg2.Name}: Expected Power Level={_isPower} dBm\tATT Level={_isATT} dB");
            mainForm.LogText($"{vsg3.Name}: Expected Power Level={_cwPower} dBm\tATT Level={_cwATT} dB");

            string wsPower = (_wsPower + _wsATT).ToString(); //công suất tai cong output cua VSG1 WS
            string isPower = (_isPower + _isATT).ToString(); //công suất tai cong output cua VSG2 IS
            // Set cw power to VSG3
            string cwPower = (_cwPower + _cwATT).ToString();

            try
            {
                //int port = 1;
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                //doc gia tri suy hao cua VSGs

                vsg1.SetPsenWaveform(wsPower, wsFreq);
                if (mode == "GenIMD")
                {
                    vsg2.SetGeneralIMDWaveform(isPower, isFreq);
                }
                else if (mode == "NBIMD" && double.Parse(isFreq) > double.Parse(wsFreq))
                {
                    vsg2.SetNBUpperIMDWaveform(isPower, isFreq);
                }
                else if (mode == "NBIMD" && double.Parse(isFreq) < double.Parse(wsFreq))
                {
                    vsg2.SetNBLowerIMDWaveform(isPower, isFreq);
                }
                vsg3.SetCWWaveform(cwPower, cwFreq);
                bbu.NEW_RXSENS(out throughput);
                tmpArr = throughput.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                int index = (setPort-1) % tmpArr.Length;
                TP=double.Parse(tmpArr[index]);
                //if (setPort < 9)
                //{
                //    TP = double.Parse(tmpArr[setPort - 1]);
                //}
                //else if (setPort >= 9 && setPort < 17)
                //{
                //    TP = double.Parse(tmpArr[setPort - 9]);
                //}
                //else if (setPort >= 17 && setPort < 25)
                //{
                //    TP = double.Parse(tmpArr[setPort - 17]);
                //}
                //else
                //{
                //    TP = double.Parse(tmpArr[setPort - 25]);
                //}
                string tmp1 = (double.Parse(wsPower) - double.Parse(setAtt)).ToString();
                string tmp2 = (double.Parse(isPower) - double.Parse(setAtt)).ToString();
                mainForm.LogText("LOG: Thoughtput = " + TP + "%" + " WS Power =" + tmp1 + " IS Power =" + tmp2);
                if (TP < 95) mainForm.LogText("LOG: Throughput < 95% => FAILED!");
                else mainForm.LogText("LOG: Throughput > 95% => PASSED!");
                mainForm.LogText("========================================");
                mainForm.csvRecord(mode, setPort.ToString(), wsFreq, tmp1, isFreq, tmp2, cwFreq, tmp2, TP.ToString());
            }
            catch
            {
                mainForm.LogText("ERROR: Can not find throughput");
            }
        }
    }
}