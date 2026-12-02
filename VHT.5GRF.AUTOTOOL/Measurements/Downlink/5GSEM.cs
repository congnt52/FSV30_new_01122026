
using System;
using System.Threading;

namespace _5GAutoTool
{
    class _5GSEM
    {
        public Form5GAT mainForm;

        public _5GSEM(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }

        string Mode = "SEM";
        string sameMode = "";

        string lastNRTM = "";
        string lastFreq = "";
        string lastBW = "";
        string lastPower = "";

        public void Reset()
        {
            sameMode = "";
            lastNRTM = "";
            lastFreq = "";
            lastBW = "";
            lastPower = "";
        }

        LogAdapter log = LogAdapter.Instance;

        public void Log(
            string text,
            LogLevel logLevel = LogLevel.INFO)
        {
            log.Log(text, logLevel, "", "_5GSEM");
        }

        public void DashedLineLog(string title = "")
        {
            log.Log(title, LogLevel.DASH);
        }

        public void SEMMeasurement(
            VSA vsa,
            BBU bbu,
            string NRTM,
            string setAtt,
            int port,
            string setFreq,
            string setPower,
            string setBW,
            out double absP1,
            out double absP2,
            out double absP3,
            out double semLimit)
        {
            absP1 = double.NaN;
            absP2 = double.NaN;
            absP3 = double.NaN;
            semLimit = double.NaN;

            try
            {
                if (mainForm.measurementBackgroundWorker
                    .CancellationPending)
                    return;

                bool needSetup =
                    sameMode != Mode ||
                    lastFreq != setFreq ||
                    lastBW != setBW;

                bool needNRTM =
                    needSetup ||
                    lastNRTM != NRTM ||
                    lastPower != setPower;

                int setPW = int.Parse(setPower);

                // 1. Recall setup SEM
                if (needSetup)
                {
                    Log("Loading SEM setup");

                    vsa.LoadMeasurementSetup(
                        Mode,
                        setFreq,
                        setBW,
                        setPower);

                    vsa.SetCenterFrequency(setFreq);

                    sameMode = Mode;
                    lastFreq = setFreq;
                    lastBW = setBW;
                }

                // 2. Cập nhật suy hao theo từng RF port
                vsa.SetExternaAttenuator(setAtt);

                // 3. Phát NRTM khi cần thiết
                if (needNRTM)
                {
                    Log($"Generate {NRTM}, BW={setBW}");

                    bbu.Generate_NRTM(NRTM, setBW);

                    if (mainForm.measurementBackgroundWorker
                        .CancellationPending)
                    {
                        Reset();
                        return;
                    }

                    // Giữ logic ổn định DPD như ACLR
                    bbu.CHG_RRU_POWER(setPW - 1000);

                    Thread.Sleep(2000);

                    bbu.CHG_RRU_POWER(setPW);

                    Log("Đợi 10s để DPD ổn định");

                    Thread.Sleep(10000);

                    lastNRTM = NRTM;
                    lastPower = setPower;
                }

                if (mainForm.measurementBackgroundWorker
                    .CancellationPending)
                {
                    Reset();
                    return;
                }

                // 4. Đo SEM
                // FSV30.SEMMeas tự kích hoạt sweep mới
                vsa.SEMMeasurement(
                    port,
                    NRTM,
                    out absP1,
                    out absP2,
                    out absP3,
                    out semLimit);

                if (double.IsNaN(semLimit) ||
                    double.IsInfinity(semLimit))
                {
                    throw new Exception(
                        "Invalid SEM measurement result");
                }

                Log($"SEM P{port}: " +
                    $"Delta Limit = {semLimit:F2} dB");
            }
            catch (Exception ex)
            {
                Reset();

                absP1 = double.NaN;
                absP2 = double.NaN;
                absP3 = double.NaN;
                semLimit = double.NaN;

                Log("SEM Measurement: ERROR! " +
                    ex.Message, LogLevel.ERROR);
            }
        }
    }
}




//using System;

//namespace _5GAutoTool
//{
//    class _5GSEM
//    {
//        public Form5GAT mainForm;
//        public _5GSEM(Form5GAT mMainForm)
//        {
//            mainForm = mMainForm;
//        }
//        string Mode = "", sameMode = "";
//        public void Reset()
//        {
//            sameMode = "";
//        }

//        /// <summary>
//        /// Log Adapter
//        /// </summary>
//        LogAdapter log = LogAdapter.Instance;
//        public void Log(string text, LogLevel logLevel = LogLevel.INFO)
//        {
//            log.Log(text, logLevel,"", "_5GSEM");
//        }
//        public void DashedLineLog(string title = "")
//        {
//            log.Log(title, LogLevel.DASH);
//        }
//        //==============
//        public void SEMMeasurement(VSA vsa, BBU bbu, string NRTM, string setAtt, int port, string setFreq, string setPower, string setBW, out double absP1, out double absP2, out double absP3, out double semLimit)
//        {
//            semLimit = 1;
//            absP1 = 0;
//            absP2 = 0;
//            absP3 = 0;
//            Mode = NRTM;
//            try
//            {
//                if (Mode != sameMode)
//                {
//                    vsa.LoadMeasurementSetup($"SEM", setFreq, setBW);
//                    vsa.SetCenterFrequency(setFreq);
//                    vsa.SetWindowTraceX(setFreq, "SEM");
//                    vsa.SetWindowTraceY("30", "SEM");
//                    bbu.Generate_NRTM(NRTM, setBW);
//                    sameMode = Mode;
//                }

//                vsa.SetExternaAttenuator(setAtt);
//                vsa.AutoScale();
//                vsa.SingleSweepOnOff(0);
//                vsa.SEMMeasurement(port, NRTM, out absP1, out absP2, out absP3, out semLimit);

//            }
//            catch (Exception ex)
//            {
//                Log("SEM Measurement: FAIL! " + ex.Message, LogLevel.ERROR);
//            }
//        }
//    }
//}