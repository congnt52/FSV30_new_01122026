using BetterConsoles.Tables.Common;
using System;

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
        string lastNRTM = "", lastFreq = "", lastBW = "";

        public void Reset()
        {
            sameMode = "";
            lastNRTM = lastFreq = lastBW = "";
        }
        /// <summary>
        /// Log Adapter
        /// </summary>
        LogAdapter log = LogAdapter.Instance;
        public void Log(string text, LogLevel logLevel = LogLevel.INFO)
        {
            log.Log(text, logLevel,"", "_5GACLR");
        }
        public void DashedLineLog(string title = "")
        {
            log.Log(title, LogLevel.DASH);
        }
        //==============
        public void ACLRMeasurement(VSA vsa, BBU bbu, string NRTM, string setAtt, int port, string setFreq, string setPower, string setBW, out string powMeas,
            out string aclrAdjLower, out string aclrAdjUpper, out string aclrAlt1Lower, out string aclrAlt1Upper)
        {
            aclrAdjLower = "ERROR";
            aclrAdjUpper = "ERROR";
            aclrAlt1Lower = "ERROR";
            aclrAlt1Upper = "ERROR";
           
            powMeas = "ERROR";
            //setPower = 9000;
            Mode = "ACLR";
            //try
            //{
            //    System.Threading.Thread.Sleep(1000);
            //    //if (mainForm.measurementBackgroundWorker.CancellationPending) return;

            //    if (sameMode != Mode)
            //    {
            //        vsa.LoadMeasurementSetup(NRTM, setFreq, setBW);
            //        vsa.SetCenterFrequency(setFreq);                    
            //        //vsa.SetWindowTraceY("30", "ACP");
            //       bbu.Generate_NRTM(NRTM, setBW);
            //        vsa.AutoScale();
            //        vsa.SingleSweepOnOff(0);
            //        vsa.ACLRPowerMeasurement(port, NRTM, out outpMeas, out aclrAdjLower, out aclrAdjUpper, out aclrAlt1Lower, out aclrAlt1Upper);
            //        sameMode = Mode;
            //    }
            //    vsa.LoadMeasurementSetup(NRTM, setFreq, setBW);
            //    //vsa.SetParameter(setFreq, setAtt);
            //    vsa.SetCenterFrequency(setFreq);
            //    bbu.Generate_NRTM(NRTM, setBW);
            //    vsa.SetExternaAttenuator(setAtt);
            //    vsa.AutoScale();
            //    vsa.SingleSweepOnOff(0);
            //    vsa.ACLRPowerMeasurement(port, NRTM, out outpMeas, out aclrAdjLower, out aclrAdjUpper, out aclrAlt1Lower, out aclrAlt1Upper);
            //}
            //catch
            //{
            //    Log("ACLR Measurement: FAIL!", LogLevel.ERROR);
            //}

            try
            {
                System.Threading.Thread.Sleep(1000);
                vsa.SingleSweepOnOff(1);
                bool needSetup = sameMode != Mode || lastFreq != setFreq || lastBW != setBW;
                bool needNRTM = needSetup || lastNRTM != NRTM;
                int setPW = int.Parse(setPower);
           //     bbu.CHG_RRU_POWER(9000);
                if (needSetup)
                {

                    vsa.LoadMeasurementSetup(Mode, setFreq, setBW, setPower);
                    
                    vsa.SetCenterFrequency(setFreq);
                    vsa.SetExternaAttenuator(setAtt);
                    vsa.SingleSweepOnOff(1);
                    sameMode = Mode;
                    lastFreq = setFreq;
                    lastBW = setBW;
                }
                if (needNRTM)
                {
                    
                    Log($"Generate {NRTM}, BW={setBW}");
                    bbu.Generate_NRTM(NRTM, setBW);
                    bbu.CHG_RRU_POWER(setPW-1000);
                    System.Threading.Thread.Sleep(2000);
                    bbu.CHG_RRU_POWER(setPW);
                    System.Threading.Thread.Sleep(10000);
                    Log("Đợi 10s để DPD ổn định");
                    vsa.SetExternaAttenuator(setAtt);
                    lastNRTM = NRTM;
                }

                //vsa.SetExternaAttenuator(setAtt);
                //vsa.AutoScale();
                //System.Threading.Thread.Sleep(2000);
                vsa.SingleSweepOnOff(0);
                vsa.ACLRPowerMeasurement(port, NRTM, out powMeas,out powMeas, out aclrAdjLower, out aclrAdjUpper, out aclrAlt1Lower, out aclrAlt1Upper);
            }
            catch (Exception ex)
            {
                Log($"ACLR Measurement: FAIL! {ex.Message}", LogLevel.ERROR);
            }
        }
    }
}