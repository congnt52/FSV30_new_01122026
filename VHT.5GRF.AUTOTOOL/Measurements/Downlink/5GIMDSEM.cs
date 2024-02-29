using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace _5GAutoTool
{
    class _5GIMDSEM
    {
        public Form5GAT mainForm;
        public _5GIMDSEM(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "", sameMode = "";
        string vsgFreq;
        public void Reset()
        {
            sameMode = "";
        }
        public void IMDSEMMeasurement(VSA vsa, VSG vsg1, BBU bbu, int port, string NRTM, string setAtt, string setFreq, string setPower, string setBW, string offSet, string isPower, out string semLimit)
        {
            semLimit = "ERROR";
            Mode = NRTM;
            try
            {

                if (double.Parse(offSet) > 0)
                {
                    vsgFreq = Convert.ToString((double.Parse(setFreq)) + (double.Parse(setBW)) * 500000 + (double.Parse(offSet)) * 1000000);
                }
                else
                {
                    vsgFreq = Convert.ToString((double.Parse(setFreq)) - (double.Parse(setBW)) * 500000 + (double.Parse(offSet)) * 1000000);
                }
                if (Mode == sameMode)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    Thread.Sleep(1);
                    vsg1.SetTXIMDWaveform(isPower, vsgFreq);
                    vsa.LoadIMDSetup(offSet, "SEM", setFreq);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    Thread.Sleep(2000);
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.IMDSEMMeasurement(setAtt, setFreq, offSet, out semLimit, NRTM, port);
                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    Thread.Sleep(1);
                    vsg1.SetTXIMDWaveform(isPower, vsgFreq);
                    vsa.LoadIMDSetup(offSet, "SEM", setFreq);
                    vsa.SetParameter(setFreq, setAtt);
                    bbu.Generate_NRTM(NRTM);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.IMDSEMMeasurement(setAtt, setFreq, offSet, out semLimit, NRTM, port);
                    sameMode = Mode;
                }
            }
            catch
            {
                Console.WriteLine("ACLR Measurement: FAIL");
            }
        }
    }
}
