using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class _5GSpur
    {
        public Form5GAT mainForm;
        public _5GSpur(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "", sameMode = "", RBW = "", NRTMcheck = "";
        public void Reset()
        {
            sameMode = "";
            RBW = "";
            NRTMcheck = "";
        }
        double?[] tmp = new double?[20];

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
        public void SpurMeasurement(VSA vsa, BBU bbu, string mode, string NRTM, string setAtt, int port, string setFreq, string setRBW, out double?[] spur)
        {
            spur = tmp;
            try
            {
                if (mode == "Rx-Spurious")
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;

                    vsa.LoadMeasurementSetup("Spur_100MHz_TDD", setFreq, mode, setRBW);
                    System.Threading.Thread.Sleep(5000);
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    System.Threading.Thread.Sleep(1000);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.SpurMeasurement(port, setAtt, setFreq, out spur);
                }
                else
                {
                    if (NRTM == NRTMcheck && setRBW == RBW && mode == sameMode)
                    {
                        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                        System.Threading.Thread.Sleep(5000);

                        //===19.2.2024 change VSA to single mode ===
                        vsa.SingleSweepOnOff(0);
                        System.Threading.Thread.Sleep(1000);
                        //++++++++++++++++++++++++++++++++++++++++++
                        vsa.SpurMeasurement(port, setAtt, setFreq, out spur);
                    }
                    else if (NRTM != NRTMcheck)
                    {
                        if (mainForm.measurementBackgroundWorker.CancellationPending) return;

                        vsa.LoadMeasurementSetup("Spur_100MHz_TDD", setFreq, mode, setRBW);
                        System.Threading.Thread.Sleep(5000);
                        bbu.Generate_NRTM(NRTM);
                        //===19.2.2024 change VSA to single mode ===
                        vsa.SingleSweepOnOff(0);
                        System.Threading.Thread.Sleep(1000);
                        //++++++++++++++++++++++++++++++++++++++++++
                        vsa.SpurMeasurement(port, setAtt, setFreq, out spur);
                        NRTMcheck = NRTM;
                    }
                    else if (mode != sameMode || setRBW != RBW)
                    {
                        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                        System.Threading.Thread.Sleep(5000);
                        vsa.LoadMeasurementSetup("Spur_100MHz_TDD", setFreq, mode, setRBW);
                        //===19.2.2024 change VSA to single mode ===
                        vsa.SingleSweepOnOff(0);
                        System.Threading.Thread.Sleep(1000);
                        //++++++++++++++++++++++++++++++++++++++++++
                        vsa.SpurMeasurement(port, setAtt, setFreq, out spur);
                        RBW = setRBW;
                        sameMode = mode;
                    }
                }
            }
            catch
            {
                Console.WriteLine("Spurious measurement: FAIL");
            }
        }
        public void SpurTest(VSA vsa, string mode, string NRTM, string setAtt, int port, string setFreq, string setRBW, out double?[] spur)
        {
            spur = tmp;
            try
            {
                if (mode == sameMode && setRBW == RBW)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(3000);

                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    System.Threading.Thread.Sleep(1000);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.SpurMeasurement(port, setAtt, setFreq, out spur);
                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(3000);
                    vsa.LoadMeasurementSetup("Spur_100MHz_TDD", setFreq, mode, setRBW);
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    System.Threading.Thread.Sleep(1000);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.SpurMeasurement(port, setAtt, setFreq, out spur);
                    sameMode = mode;
                    RBW = setRBW;
                }
            }
            catch
            {
                Console.WriteLine("Spurious measurement: FAIL");
            }
        }
    }
}