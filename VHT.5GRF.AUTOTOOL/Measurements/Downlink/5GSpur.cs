using System;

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
        string lastFreq = "";
        string lastBW = "";
        //public void Reset()
        //{
        //    sameMode = "";
        //    RBW = "";
        //    NRTMcheck = "";
        //}

        public void Reset()
        {
            sameMode = "";
            RBW = "";
            NRTMcheck = "";
            lastFreq = "";
            lastBW = "";
        }
        double?[] tmp = new double?[20];

        /// <summary>
        /// Log Adapter
        /// </summary>
        LogAdapter log = LogAdapter.Instance;
        public void Log(string text, LogLevel logLevel = LogLevel.INFO)
        {
            log.Log(text, logLevel,"", "_5GSpur");
        }
        public void DashedLineLog(string title = "")
        {
            log.Log(title, LogLevel.DASH);
        }
        //==============
        public void SpurMeasurement(VSA vsa, BBU bbu, string mode, string NRTM, string setAtt, int port, string setFreq, string setBW, string setRBW, out double?[] spur)
        {
            spur = new double?[20];
            try
            {

                if (vsa.IsFSV30)
                {
                    if (mode != "General")
                    {
                        throw new Exception(
                            "FSV30 Spur mode not implemented: " + mode);
                    }

                    if (mainForm.measurementBackgroundWorker
                        .CancellationPending)
                        return;

                    bool needSetup =
                        mode != sameMode ||
                        setRBW != RBW ||
                        setFreq != lastFreq ||
                        setBW != lastBW;

                    bool needNRTM =
                        NRTM != NRTMcheck ||
                        setFreq != lastFreq ||
                        setBW != lastBW;

                    if (needSetup)
                    {
                        Log("FSV30 Load Spurious General");

                        vsa.LoadSpurSetup(
                            mode, setFreq, setRBW);
                    }

                    if (mainForm.measurementBackgroundWorker
                        .CancellationPending)
                    {
                        Reset();
                        return;
                    }

                    if (needNRTM)
                    {
                        Log("Generate NRTM: " + NRTM);

                        bbu.Generate_NRTM(NRTM, setBW);
                    }

                    if (mainForm.measurementBackgroundWorker
                        .CancellationPending)
                    {
                        Reset();
                        return;
                    }

                    System.Threading.Thread.Sleep(1000);

                    Log($"5GSpur: Start measurement Port {port}");

                    vsa.SpurMeasurement(
                        port, setAtt, setFreq, out spur);

                    int validCount = 0;

                    if (spur != null)
                    {
                        foreach (double? value in spur)
                        {
                            if (value.HasValue)
                                validCount++;
                        }
                    }

                    Log($"5GSpur: Received {validCount} valid ranges");

                    bool valid = spur != null;

                    if (valid)
                    {
                        int count = 0;

                        foreach (double? value in spur)
                        {
                            if (value.HasValue)
                                count++;
                        }

                        valid = count == 5;
                    }

                    if (!valid)
                    {
                        Reset();

                        spur = new double?[20];

                        Log("FSV30 Spurious result incomplete",
                            LogLevel.ERROR);

                        return;
                    }

                    sameMode = mode;
                    RBW = setRBW;
                    NRTMcheck = NRTM;
                    lastFreq = setFreq;
                    lastBW = setBW;

                    return;
                }

                if (mode == "Rx-Spurious")
                {
                    vsa.LoadMeasurementSetup("Spur_100MHz_TDD", setFreq, mode, setRBW);
                    System.Threading.Thread.Sleep(5000);
                    vsa.SingleSweepOnOff(0);
                    System.Threading.Thread.Sleep(1000);
                    vsa.SpurMeasurement(port, setAtt, setFreq, out spur);
                }
                else
                {
                    if (NRTM == NRTMcheck && setRBW == RBW && mode == sameMode)
                    {
                        System.Threading.Thread.Sleep(5000);
                        vsa.SingleSweepOnOff(0);
                        System.Threading.Thread.Sleep(1000);
                        vsa.SpurMeasurement(port, setAtt, setFreq, out spur);
                    }
                    else if (NRTM != NRTMcheck)
                    {
                        vsa.LoadMeasurementSetup("Spur_100MHz_TDD", setFreq, mode, setRBW);
                        System.Threading.Thread.Sleep(5000);
                        bbu.Generate_NRTM(NRTM, setBW);
                        vsa.SingleSweepOnOff(0);
                        System.Threading.Thread.Sleep(1000);
                        vsa.SpurMeasurement(port, setAtt, setFreq, out spur);
                        NRTMcheck = NRTM;
                    }
                    else if (mode != sameMode || setRBW != RBW)
                    {
                        System.Threading.Thread.Sleep(5000);
                        vsa.LoadMeasurementSetup("Spur_100MHz_TDD", setFreq, mode, setRBW);
                        vsa.SingleSweepOnOff(0);
                        System.Threading.Thread.Sleep(1000);
                        vsa.SpurMeasurement(port, setAtt, setFreq, out spur);
                        RBW = setRBW;
                        sameMode = mode;
                    }
                }
            }
            catch (Exception ex)
            {
                Reset();

                spur = new double?[20];

                Log("Spurious measurement FAIL: " +
                    ex.Message, LogLevel.ERROR);
            }
        }
    }
}