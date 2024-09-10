using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class _5GOutputPower
    {
        public Form5GAT mainForm;
        public _5GOutputPower(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string oldNRTM = "";
        public void Reset()
        {
            oldNRTM = "";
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

        public void OutputPowerMeasurement(VSA vsa, BBU bbu, string NRTM, string setAtt, int port, string setFreq, string setPower, string setBW, out string TXPower)
        {
            TXPower = "ERROR";
            Console.WriteLine("Executing OutputPowerMeasurement function");  //for debuging
            try
            {

                if (NRTM == oldNRTM)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(3000);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.OutputPowerMeasurement(port, bbu, out TXPower);
                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    vsa.LoadMeasurementSetup(NRTM, setFreq);
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(5000);
                    bbu.Generate_NRTM(NRTM);
                    Console.WriteLine(setFreq);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.OutputPowerMeasurement(port, bbu, out TXPower);
                    oldNRTM = NRTM;
                    Console.WriteLine("Executed OutputPowerMeasurement function");  //for debuging
                }
            }
            catch
            {
                Console.WriteLine("Channel power Measurement: FAIL");
            }
        }
    }
}
