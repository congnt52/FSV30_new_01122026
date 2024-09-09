using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class _5GOBW
    {
        public Form5GAT mainForm;
        public _5GOBW(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "", sameMode = "";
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

        public void OBWMeasurement(VSA vsa, BBU bbu, string NRTM, string setAtt, int port, string setFreq, string setBW, out string obwMeas)
        {
            obwMeas = "ERROR";
            Mode = "OBW_" + setBW + "MHz_TDD";
            try
            {
                if (Mode == sameMode)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    vsa.AutoScale();
                    System.Threading.Thread.Sleep(5000);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.OBWMeasurement(port, out obwMeas);
                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1000);
                    vsa.LoadMeasurementSetup(Mode, setFreq);
                    bbu.Generate_NRTM(NRTM);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.OBWMeasurement(port, out obwMeas);
                    sameMode = Mode;
                }
            }
            catch
            {
                obwMeas = "ERROR";
                Console.WriteLine("OBW Measurement: FAIL");
            }
        }
    }
}