using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class _5GACLR
    {
        public Form5GAT mainForm;
        public _5GACLR(Form5GAT mMainForm)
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
        public void ACLRMeasurement(VSA vsa, BBU bbu, string NRTM, string setAtt, int port, string setFreq, string setPower, string setBW, out string outpMeas,
            out string aclrAdjLower, out string aclrAdjUpper, out string aclrAlt1Lower, out string aclrAlt1Upper)
        {
            aclrAdjLower = "ERROR";
            aclrAdjUpper = "ERROR";
            aclrAlt1Lower = "ERROR";
            aclrAlt1Upper = "ERROR";
            outpMeas = "ERROR";
            Mode = "ACLR_" + NRTM + "_" + setBW + "MHz_TDD";
            try
            {
                System.Threading.Thread.Sleep(1000);
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                
                if (sameMode != Mode)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(3000);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.ACLRPowerMeasurement(port, NRTM, out outpMeas, out aclrAdjLower, out aclrAdjUpper, out aclrAlt1Lower, out aclrAlt1Upper);

                }
                else
                {

                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    vsa.LoadMeasurementSetup("ACLR_100Mhz_TDD", setFreq);
                    bbu.Generate_NRTM(NRTM);
                    sameMode = Mode;
                }
                vsa.SetParameter(setFreq, setAtt);
                vsa.AutoScale();
                vsa.ACLRPowerMeasurement(port, NRTM, out outpMeas, out aclrAdjLower, out aclrAdjUpper, out aclrAlt1Lower, out aclrAlt1Upper);
            }
            catch
            {
                Console.WriteLine("ACLR Measurement: FAIL");
            }
        }
    }
}