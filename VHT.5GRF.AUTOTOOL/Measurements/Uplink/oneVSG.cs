using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace _5GAutoTool
{
    class oneVSG
    {
        public Form5GAT mainForm;
        public oneVSG(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "";
        public void Reset()
        {
            Mode = "";
        }
        string[] tmpArr = new string[4];
        //TODO: Define Measurement function for SEN and DYN items
        // Parameters
        // vsg1 
        // bbu
        // mode: "SEN", "DYN"
        //

        public void Measurement(VSG vsg1, BBU bbu, string mode, int repeatNumber, string spec, double step, string setAtt, int setPort, string setPower, string setFreq, out double TP)
        {
            string throughput = "";
            TP = 0;
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                Thread.Sleep(1);
                if (setPort == 1)
                {
                    if (mode == "SEN")
                    {
                        vsg1.SetPsenWaveform(setPower, setFreq);
                    }
                    else if (mode == "DR")
                    {
                        vsg1.SetDRWaveform(setPower, setFreq);
                    }
                }
                else
                {
                    vsg1.SetPower(setPower);
                }

                if (mode == "SEN")
                {
                    bbu.NEW_RXSENS(out throughput);
                }
                else if (mode == "DR")
                {
                    bbu.NEW_RXDYN(out throughput);
                }

                tmpArr = throughput.Split(' ');

                if (setPort < 9)
                {
                    TP = double.Parse(tmpArr[setPort - 1]);
                }
                else if (setPort >= 9 && setPort < 17 )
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
                string tmp1 = (double.Parse(setPower) - double.Parse(setAtt)).ToString();
                mainForm.LogText("LOG: Thoughtput = " + TP + "%" + " Power =" + tmp1);
                if (TP < 95) mainForm.LogText("LOG: Throughput < 95% => FAILED!");
                else mainForm.LogText("LOG: Throughput > 95% => PASSED!");
                mainForm.LogText("========================================");
                mainForm.csvRecord(mode, setPort.ToString(), setFreq, tmp1, null, null, null, null, TP.ToString());
            }
            catch( Exception ex)
            {
                mainForm.LogText(ex.Message );
            }
        }
    }
}