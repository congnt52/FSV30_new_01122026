using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace _5GAutoTool
{
    class _5GIMDTSE
    {
        public Form5GAT mainForm;
        public _5GIMDTSE(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "", sameMode = "";
        string vsgFreq;
        public void Reset()
        {
            sameMode = "";
        }
        double?[] tmp = new double?[100];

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
        public void IMDTSEmissionMeasurement(VSA vsa, VSG vsg1, BBU bbu, string NRTM, string setAtt, int port, string setFreq, string setPower, string setBW, string offSet, string isPower, out double?[] imdTSE)
        {
            imdTSE = tmp;
            Mode = "TSE_" + setBW + "MHz_TDD";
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
                    Console.WriteLine("Offset: " + offSet);
                    vsg1.SetTXIMDWaveform(isPower, vsgFreq);
                    Thread.Sleep(3000);
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.IMDTSEMeasurement(port, setFreq, setAtt, out imdTSE);
                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    Thread.Sleep(1);
                    Console.WriteLine("Offset: " + offSet);
                    vsg1.SetTXIMDWaveform(isPower, vsgFreq);
                    bbu.Generate_NRTM(NRTM);
                    vsa.LoadIMDSetup(offSet, "TSE", setFreq);
                    Thread.Sleep(3000);
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.IMDTSEMeasurement(port, setFreq, setAtt, out imdTSE);
                }
            }
            catch
            {
                Console.WriteLine("IMD Spurious Emission measurement: FAIL");
            }
        }
    }
}