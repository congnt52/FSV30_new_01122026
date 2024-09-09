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
        internal void IntraSEMMeasurement(VSA vsa, VSG vsg1, BBU bbu, string NRTM, string setAtt, int port, string setFreq, string setPower, string setBW, string isPower, out double absP1, out double absP2, out double absP3, ref double intraSem)
        {
            absP1 = 0;
            absP2 = 0;
            absP3 = 0;
            Mode = "SEM_" + NRTM + "_" + setBW + "MHz_TDD";
            try
            {
                if (Mode == sameMode)
                {

                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(3000);
                    vsg1.SetNRTM11FDD(isPower, setFreq);
                    //vsa.LoadMeasurementSetup("SEM_100MHz_TDD", setFreq);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.SEMMeasurement(port, NRTM, out absP1, out absP2, out absP3, out intraSem);


                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    vsg1.SetNRTM11FDD(isPower, setFreq);
                    vsa.LoadMeasurementSetup("SEM_100MHz_TDD", setFreq);
                    bbu.Generate_NRTM(NRTM);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.SEMMeasurement(port, NRTM, out absP1, out absP2, out absP3, out intraSem);
                    sameMode = Mode;
                }
            }
            catch
            {
                Console.WriteLine("SEM Measurement: FAIL");
            }
        }
    }
}