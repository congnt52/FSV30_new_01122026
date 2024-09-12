using System;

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
            DashedLineLog("-- Executing Output Power Measurement --");  //for debuging
            try
            {
                if (NRTM != oldNRTM)
                {
                    vsa.LoadMeasurementSetup(NRTM, setFreq);
                    bbu.Generate_NRTM(NRTM);
                    oldNRTM = NRTM;
                }

                vsa.SetParameter(setFreq, setAtt);
                vsa.AutoScale();
                vsa.SingleSweepOnOff(0);
                vsa.OutputPowerMeasurement(port, bbu, out TXPower);

            }
            catch (Exception ex)
            {
                Log("Channel power Measurement: FAIL! " + ex.Message, LogLevel.ERROR);
            }
        }
    }
}
