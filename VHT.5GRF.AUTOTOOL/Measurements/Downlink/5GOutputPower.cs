
using System;
using System.Threading;

namespace _5GAutoTool
{
    class _5GOutputPower
    {
        public Form5GAT mainForm;

        string Name = "Base station output power";

        LogAdapter log = LogAdapter.Instance;

        public _5GOutputPower(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }

        string Mode = "OutputPower";

        string sameMode = "";
        string oldNRTM = "";
        string lastFreq = "";
        string lastBW = "";
        string lastPower = "";

        public void Reset()
        {
            sameMode = "";
            oldNRTM = "";
            lastFreq = "";
            lastBW = "";
            lastPower = "";
        }

        public void Log(
            string text,
            LogLevel logLevel = LogLevel.INFO)
        {
            log.Log(text, logLevel, "", "_5GOutputPower");
        }

        public void DashedLineLog(string title = "")
        {
            log.Log(title, LogLevel.DASH);
        }

        public void OutputPowerMeasurement(
            VSA vsa,
            BBU bbu,
            string NRTM,
            string setAtt,
            int port,
            string setFreq,
            string setPower,
            string setBW,
            out string TXPower)
        {
            TXPower = "ERROR";

            try
            {
                if (mainForm.measurementBackgroundWorker
                    .CancellationPending)
                    return;

                // Giữ nguyên luồng đo của các máy khác
                if (!vsa.IsFSV30)
                {
                    if (NRTM != oldNRTM)
                    {
                        vsa.LoadMeasurementSetup(
                            NRTM, setFreq, setBW);

                        vsa.SetCenterFrequency(setFreq);

                        bbu.Generate_NRTM(NRTM, setBW);

                        oldNRTM = NRTM;
                    }

                    vsa.SetExternaAttenuator(setAtt);
                    vsa.AutoScale();
                    vsa.SingleSweepOnOff(0);

                    vsa.OutputPowerMeasurement(
                        port, bbu, out TXPower);

                    return;
                }

                // ======== FSV30 OUTPUT POWER ========

                bool needSetup =
                    sameMode != Mode ||
                    lastFreq != setFreq ||
                    lastBW != setBW;

                bool needNRTM =
                    needSetup ||
                    oldNRTM != NRTM ||
                    lastPower != setPower;

                int setPW = int.Parse(setPower);

                // 1. Recall setup
                if (needSetup)
                {
                    Log("Loading Output Power setup");

                    vsa.LoadMeasurementSetup(
                        Mode,
                        setFreq,
                        setBW,
                        setPower);

                    vsa.SetCenterFrequency(setFreq);
                }

                // 2. Cập nhật external attenuation
                // cho tất cả các port
                vsa.SetExternaAttenuator(setAtt);

                // 3. Generate NRTM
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

                    // Giữ cơ chế ổn định DPD như ACLR
                    bbu.CHG_RRU_POWER(setPW - 1000);

                    Thread.Sleep(2000);

                    bbu.CHG_RRU_POWER(setPW);

                    Log("Đợi 10s để DPD ổn định");

                    Thread.Sleep(10000);
                }

                if (mainForm.measurementBackgroundWorker
                    .CancellationPending)
                {
                    Reset();
                    return;
                }

                // 4. Đo Channel Power
                // Driver FSV30 tự trigger và chờ sweep
                vsa.OutputPowerMeasurement(
                    port,
                    bbu,
                    out TXPower);

                if (TXPower == "ERROR")
                {
                    Reset();
                    return;
                }

                // Chỉ cập nhật cache khi đo thành công
                sameMode = Mode;
                oldNRTM = NRTM;
                lastFreq = setFreq;
                lastBW = setBW;
                lastPower = setPower;

                Log($"Output Power P{port}: " +
                    TXPower + " dBm");

                try
                {
                    double measuredPower = double.Parse(
                        TXPower,
                        System.Globalization.CultureInfo.InvariantCulture);

                    string[] header =
                    {
        "TX POWER(dBm)",
        "EXTERNAL OFFSET(dB)"
    };

                    object[] csvValues =
                    {
        measuredPower.ToString(
            "F2",
            System.Globalization.CultureInfo.InvariantCulture),

        setAtt
    };

                    string[] calculatedResult = new string[0];

                    mainForm.DLCsvRecord(
                        header,
                        csvValues,
                        calculatedResult,
                        "Pout",
                        NRTM,
                        csvValues.Length,
                        calculatedResult.Length,
                        port);
                }
                catch (Exception csvEx)
                {
                    Log("Pout CSV: ERROR! " + csvEx.Message,
                        LogLevel.ERROR);
                }

            }
            catch (Exception ex)
            {
                Reset();

                TXPower = "ERROR";

                Log("Channel Power Measurement: FAIL! " +
                    ex.Message, LogLevel.ERROR);
            }
        }
    }
}

//using DocumentFormat.OpenXml.VariantTypes;
//using System;

//namespace _5GAutoTool
//{
//    class _5GOutputPower
//    {
//        public Form5GAT mainForm;
//        string Name = "Base station output power";
//        LogAdapter log = LogAdapter.Instance;
//        public _5GOutputPower(Form5GAT mMainForm)
//        {
//            mainForm = mMainForm;
//        }
//        string oldNRTM = "";
//        public void Reset()
//        {
//            oldNRTM = "";
//        }

//        /// <summary>
//        /// Log Adapter
//        /// </summary>

//        public void Log(string text, LogLevel logLevel = LogLevel.INFO)
//        {
//            log.Log(text, logLevel,"", "_5GOutputPower");
//        }
//        public void DashedLineLog(string title = "")
//        {
//            log.Log(title, LogLevel.DASH);
//        }
//        //==============


//        public void OutputPowerMeasurement(VSA vsa, BBU bbu, string NRTM, string setAtt, int port, string setFreq, string setPower, string setBW,  out string TXPower)
//        {
//            TXPower = "ERROR";
//           // pw = "ERROR";
//            try
//            {
//                if (NRTM != oldNRTM)
//                {
//                    vsa.LoadMeasurementSetup(NRTM, setFreq, setBW);
//                    vsa.SetCenterFrequency(setFreq);
//                   // vsa.SetWindowTraceX(setFreq, "EVM");
//                  //  vsa.SetWindowTraceY("30", "EVM");
//                    bbu.Generate_NRTM(NRTM, setBW);
//                    oldNRTM = NRTM;
//                }

//                //vsa.SetParameter(setFreq, setAtt);
//                vsa.SetExternaAttenuator(setAtt);
//                vsa.AutoScale();
//                vsa.SingleSweepOnOff(0);
//                vsa.OutputPowerMeasurement(port, bbu, out TXPower);

//            }
//            catch (Exception ex)
//            {
//                Log("Channel power Measurement: FAIL! " + ex.Message, LogLevel.ERROR);
//            }
//        }
//    }
//}
