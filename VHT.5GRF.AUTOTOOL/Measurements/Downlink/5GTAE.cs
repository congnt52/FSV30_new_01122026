using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class _5GTAE
    {
        public Form5GAT mainForm;
        public _5GTAE(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "", sameMode = "";
        public void Reset()
        {
            sameMode = "";
        }
        double[] tmp = new double[14];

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
        public void TAEMeasurement(VSA vsa, BBU bbu, string NRTM, string setAtt, string setFreq, out string tae)
        {
            tae = "ERROR";
            Mode = "TAE_7D1S2U_100MHz";
            try
            {
                if (Mode == sameMode)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(3000);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.TAEMeasurement(setFreq, out tae);
                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    vsa.LoadMeasurementSetup("TAE_7D1S2U_100MHz", setFreq);
                    bbu.Generate_NRTM(NRTM);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.TAEMeasurement(setFreq, out tae);
                    sameMode = Mode;
                }
            }
            catch
            {
                Console.WriteLine("TAE Measurement: FAIL");
            }
        }

        public void NewTAEMeasurement(VSA vsa, BBU bbu, string NRTM, int port, string att, string setFreq, ref string taeref, ref string[] tae)
        {
            //taeref = "0";
            tae = new string[] { };
            Mode = "new_Time Aligment Error";
            try
            {
                if (Mode == sameMode)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(3000);
                    vsa.SetParameter(setFreq, att);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.NewTAEMeasurement(Mode, NRTM, port, ref taeref, ref tae);
                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    vsa.LoadMeasurementSetup(NRTM, setFreq);
                    bbu.Generate_NRTM(NRTM);
                    vsa.SetParameter(setFreq, att);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.NewTAEMeasurement(Mode, NRTM, port, ref taeref, ref tae);
                    sameMode = Mode;
                }
            }
            catch
            {
                Console.WriteLine("TAE Measurement: FAIL");
            }
        }
    }
}