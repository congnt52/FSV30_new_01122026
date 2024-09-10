using _5GAutoTool.Measurements;
using Microsoft.Office.Interop.Excel;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition.Primitives;
using System.Diagnostics.PerformanceData;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace _5GAutoTool
{
    public enum L1TestMacMode
    {
        RXSEN,
        RXSENS_V2,
        RXSENS_V3,
    }

    public class oneVSG
    {
        public Form5GAT mainForm;
        public string AttenuatorPath;
        private static bool flagStep = false;
        public oneVSG(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
            AttenuatorPath = mainForm.isCSVFilePathRX;
        }
        string Mode = "";
        public void Reset()
        {
            Mode = "";
        }
        //string[] tmpArr = new string[4];
        string[] tmpArr =null; //16.2.2024 - revise
        //26.2.2024 - khai bao header csv log
        List<string> csvHeader = new List<string> { "DATE", "TIME", "TYPE", "SPEC", "PORT", "WS FREQ", "WS PWR LVL", "THROUGHPUT" };
        PortMapping currPort;

        //TODO: Define Measurement function for SEN and DYN items
        // Parameters
        // vsg1 
        // bbu
        // mode: "SEN", "DYN"
        //chu y: setpower la gia tri cong suat theo 3gpp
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
        public double Measurement(VSG vsg1, BBU bbu, string mode, int repeatNumber, string spec, double step, string setAtt, int setPort, string setPower, string setFreq, out double TP)
        {                      
            TP = -1;
            string throughput = "";
            //ServerRedhat - finding PortMapping
            if(mainForm.RruType != "8T8R")
            {
                currPort = mainForm.portMappings.FirstOrDefault(item => item.Port == setPort);

                bbu.SwitchGroup(currPort.XRanIndex.ToString());
                //for debugging
                Console.WriteLine($"Current Testing Port = {currPort.Port}\tXran = {currPort.XRanIndex}\tStream = {currPort.StreamIndex}");
            }
            currPort = mainForm.portMappings.FirstOrDefault(item => item.Port == setPort);
            bbu.SwitchGroup(currPort.XRanIndex.ToString());
            //for debugging
            Console.WriteLine($"Current Testing Port = {currPort.Port}\tXran = {currPort.XRanIndex}\tStream = {currPort.StreamIndex}");
            //doc gia tri suy hao cua VSG
            double.TryParse(setPower, out double wantedSignalLevel);
            double tmpPowerThreshold = wantedSignalLevel + vsg1.Attenuators[setPort - 1];  //check laij xem la cong hay tru
            try 
            {
                //if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                Thread.Sleep(1);

                // Phat tin hieu mong muon tai vsg
                //23/02 HCM
                //if (setPort == 1)
                {
                    if (mode == "SEN")
                    {
                        vsg1.SetPsenWaveform(tmpPowerThreshold.ToString(), setFreq);
                    }
                    else if (mode == "DR")
                    {
                        vsg1.SetDRWaveform(tmpPowerThreshold.ToString(), setFreq);
                    }
                }
                //23/02 HCM
                //else
                //{
                //    vsg1.SetPower(tmpPowerThreshold.ToString());
                //}

                mainForm.LogText($"DEBUG: Gia tri step = {step} dB.");
                mainForm.LogText($"LOG: Gia tri cong suat khoi tao: {wantedSignalLevel} dBm");
                if (step > 0.0) // Do throughput theo step
                {
                    mainForm.LogText($"DEBUG: Nhay vao vong lap tim kiem threshold");
                    //tmpPowerThreshold =  FindThresholdLevel(vsg1, bbu, mode, repeatNumber, spec, step, setAtt, setPort, setPower, setFreq, out TP);
                    //test ham tim threshold
                    double initPwr = double.Parse(spec);
                    double freq = double.Parse(setFreq);
                    FindThhreshold(bbu, setPort, initPwr, step, freq, 5000);
                    
                }
                else // Do throughput tai 1 diem dat
                {
                    mainForm.LogText($"DEBUG: Nhay vao phep do 1 diem");
                    //Redhat - doc throughput
                    //throughput = GetThroughput(bbu, mode, setPort); - cu
                    throughput = GetThroughput(bbu, mode, currPort.StreamIndex);
                }
                //writeCSVThroughputValue(mode, setPort, setFreq, wantedSignalLevel.ToString(), TP);
                //mainForm.csvRecord(mode, setPort.ToString(), setFreq, wantedSignalLevel.ToString(), null, null, null, null, TP.ToString());
                writeCSVThroughputValue(mode, setPort, setFreq, wantedSignalLevel.ToString(), throughput, out TP);
            }
            catch( Exception ex)
            {
                mainForm.LogText($"ERROR: Can't get throughtput {ex.Message}", LogLevel.ERROR);
            }

            return tmpPowerThreshold - vsg1.Attenuators[setPort - 1];
        }

        // TODO: Find threshold of Ref Sen
        public double FindThresholdLevel(VSG vsg1, BBU bbu, string mode, int repeatNumber, string spec, double step, string setAtt, int setPort, string setPower, string setFreq, out double TP)
        {
            TP = 0.0;
            string throughput = "";
            double tmpPower = double.Parse(setPower);
            //throughput=GetThroughput(bbu, mode, setPort);
            //writeCSVThroughputValue(mode, setPort, setFreq, setPower, throughput, out TP);
            //if ((TP >= 95.0) && (TP <= 100.0)) // TP > 95% thi giam cong suat
            //{
            //    // Thuc hien giam cong suat WS cho den khi TP < 95%
            //    // Cong suat WS khong the nho hon -100 dBm
            //    // Neu giam den < -100 dBm, thoat khoi chuong trinh
            //    do
            //    {
            //        tmpPower -= step;
            //        vsg1.SetPower(tmpPower.ToString());
            //        Thread.Sleep(2000);
            //        GetThroughput(bbu, mode, setPort, out TP);
            //        mainForm.LogText($"LOG: Throughput is {TP}% at {tmpPower - vsg1.AttenuatorLevel} dBm.");
            //        if (TP < 95) mainForm.LogText($"LOG: Throughput is {TP}% < 95% => FAILED!");
            //        else mainForm.LogText($"LOG: Throughput is {TP}% > 95% => PASSED!");
            //        mainForm.LogText("===========================================");
            //        // if power lower than -100, stop the loop
            //        if (tmpPower <= -100.0)
            //        {
            //            mainForm.LogText($"ERROR: REF SEN is lower than -100 dBm");
            //            mainForm.LogText("ERROR: Can't find the threshold level");
            //            break;
            //        }
            //    }
            //    while (TP >= 95.0);
            //    mainForm.LogText($"LOG: Ket thuc qua trinh tim kiem REF SEN:");                
            //    tmpPower += (step + 0.1); // Tang cong suat WS tai diem truoc do
            //    mainForm.LogText($"INFO: Threshold of {mode}: {tmpPower - vsg1.AttenuatorLevel} dBm.");
            //    vsg1.SetPower(tmpPower.ToString());
            //    GetThroughputNtime(bbu, mode, setPort, repeatNumber, out TP);

            //}
            //else if ((TP >= 0.0) && (TP < 95.0))// 0.0 <= TP < 95% thi tang cong suat
            //{
            //    // Thuc hien tang cong suat WS cho den khi TP < 95%
            //    // Cong suat WS khong the lon hon -95.6 dBm
            //    // Neu tang cong suat den -95.6 dBm ma TP < 95% thi thoat chuong trinh
            //    do
            //    {
            //        tmpPower += step;
            //        vsg1.SetPower(tmpPower.ToString());
            //        Thread.Sleep(2000);
            //        GetThroughput(bbu, mode, setPort, out TP);
            //        mainForm.LogText($"LOG: Throughput is {TP}% at {tmpPower - vsg1.AttenuatorLevel} dBm.");
            //        if (TP < 95) mainForm.LogText($"LOG: Throughput is {TP}% < 95% => FAILED!");
            //        else mainForm.LogText($"LOG: Throughput is {TP}% > 95% => PASSED!");
            //        mainForm.LogText("========================================");
                    
            //        // if power higher than limit, stop the loop
            //        if (tmpPower > -95.6)
            //        {
            //            mainForm.LogText($"ERROR: REF SEN is higher than -95.6 dBm");
            //            mainForm.LogText("ERROR: Can't find the threshold level.");
            //            break;
            //        }
            //    }
            //    while (TP < 95.0);
            //    mainForm.LogText($"LOG: Ket thuc qua trinh tim kiem REF SEN:");
            //    //tmpPower -= step; // Giam cong suat WS tai diem truoc do
            //    GetThroughputNtime(bbu, mode, setPort, repeatNumber, out TP);
            //}
            return tmpPower;
        }

        public double FindThresholdLevel(BBU bbu, VSG vsg, int port, double freq, double initLevel, double step)
        {
            double threshold = 0;
            double TP = -1;
            ///B1: VSG phat tin hieu tai cong suat ban dau
            ///chay L1Testmac cau hinh V2
            ///Vong lap dieu chinh cong suat theo step
            ///Kiem tra tai nguong TP = 95% va out ra ket qua

            //Doc suy hao va phat VSG
            string path = $@"{AttenuatorPath}/ISRX{port}.csv";
            double attVal = vsg.ReadATTfromCSVFile(path, freq);
            mainForm.LogText($"[{vsg.Alias}] Set ATT_Port{port} = {attVal} dB at frequency = {freq / 1e6}MHz");
            mainForm.LogText($"[{vsg.Alias}] CSV Path:{vsg.AttenuatorCSVpath}");
            double outputVSG = initLevel - attVal;
            vsg.SetPsenWaveform(outputVSG.ToString(), freq.ToString());

            //Chay testmac
            bool isRunTM = StartL1TestMac(L1TestMacMode.RXSENS_V2, bbu,port);


            //start loop                
            mainForm.LogTextDashedLine();
            //======== Setup Cycle ======
            //int stepTime = 10000; // 10s
            System.Threading.Thread.Sleep(10);
            System.Threading.Timer timerSequence = new System.Threading.Timer(NRFrequencyLoop, null, 0, 800); //800ms
            bool firstStep = true; //28.3.2024 - check if first step
            bool isPassFail = false;
            bool lastPassFail = false;
            bool isThreshold = false;
            int cPass = 1;
            int cFail = 1;
            int errCount = 0;
            double sweepLevel = initLevel;
            bool isPass = true;
            double resultLevel = sweepLevel;
            double lastPassPowerLevel = sweepLevel;
            bool lastIsPass = true;

            while (isRunTM)
            {
                mainForm.LogTextDashedLine("--- Start PSens Threshold Investigation ---");
                mainForm.LogText($"Set VSG Power Level = {sweepLevel} dBm at frequency = {freq/1e6}MHz");

                if (flagStep)
                {
                    if (!firstStep)
                    {
                        //check background worker
                        if (mainForm.measurementBackgroundWorker.CancellationPending)
                        {
                            //TP = (minTP <= 100 && minTP >= 0) ? minTP : -1; //minTP out of range 100 ==> TP=0;
                            Log("Measurement Background worker has been stopped!", LogLevel.WARN);
                            break; //nhay khoi vong lap
                        }
                        System.Threading.Thread.Sleep(1);

                        //doc throughput
                        bbu.RXSENS_V2(out string throughput); //sua sau khi update OAM
                        System.Threading.Thread.Sleep(1);
                        TP = GetthroughputFromString(throughput, port);
                        string str = $"Throughput = {TP} at wanted signal Level = {sweepLevel}dBm / frequency = {freq/1e6}MHz";
                        
                        if (TP >=95 && sweepLevel <= initLevel)
                        {
                            Log($"{str} => PASS!  [Test Count = {cPass}]", LogLevel.SUCCESS);
                            isPass = true;
                            resultLevel = sweepLevel;
                            lastPassPowerLevel = sweepLevel;
                            lastIsPass = true;
                            sweepLevel-=step;
                        }
                        else if (TP < 95 && sweepLevel <= initLevel)
                        {
                            if (lastIsPass)
                            {
                                bool stillBelowThreshold = true;
                                for (int i = 0; i < 3; i++)
                                {
                                    //bbu.RXSENS_V2(out throughput);
                                    //value = GetthroughputFromString(throughput, port);
                                    TP = ReadMeasurement();
                                    Log($"Throughput = {TP}% at Power Level = {sweepLevel}dBm");
                                    if (TP >=95)
                                    {
                                        stillBelowThreshold = false;
                                    }
                                    break;
                                }
                                if (stillBelowThreshold)
                                {
                                    bool finalPass = false;
                                    for (int i = 0; i < 5; i++)
                                    {
                                        //bbu.RXSENS_V2(out throughput);
                                        //value = GetthroughputFromString(throughput, port);
                                        TP = ReadMeasurement();
                                        //0909 comment
                                        //Log($"Throughput = {value}% at Power Level = {swpPwr}dBm");
                                        //if (value >=95)
                                        {
                                            finalPass = true;
                                            break;
                                        }
                                    }
                                    if (finalPass)
                                    {
                                        resultLevel = lastPassPowerLevel;
                                        mainForm.LogText($"Reference Sensitivity Port{port} Threshold = {resultLevel}dBm", LogLevel.SUCCESS);
                                        //return;
                                    }
                                }
                            }
                            lastIsPass = false;
                            //swpPwr -= step; 0909 comment

                        }




                        //set VSG power
                        vsg.SetPower(sweepLevel.ToString());
                        mainForm.LogTextDashedLine("----");
                        mainForm.LogText($"Set VSG Power Level = {sweepLevel} dBm at frequency = {freq/1e6}MHz");


                    }
                    else  //first step
                    {
                        //EvaluationThroughput();

                        //doc throughput
                        bbu.RXSENS_V2(out string throughput); //sua sau khi update OAM
                        System.Threading.Thread.Sleep(1);                        
                        double tempTP = GetthroughputFromString(throughput, port);
                        string str = $"Throughput = {tempTP} at wanted signal Level = {sweepLevel}dBm / frequency = {freq/1e6}MHz";
                        if(tempTP >= 95)
                        {
                            Log($"{str} => PASS!  [Test Count = {cPass}]", LogLevel.SUCCESS);
                            isPassFail = true;
                            cPass = 1;
                            //set VSG power
                            sweepLevel-=step;
                        }
                        else
                        {
                            Log($"{str} => FAILED! [Test Count = {cFail}]", LogLevel.FAILED);
                            isPassFail = false;
                            cFail+=1;
                        }
                        //set VSG power
                        vsg.SetPower(sweepLevel.ToString());
                        mainForm.LogTextDashedLine("----");
                        mainForm.LogText($"Set VSG Power Level = {sweepLevel} dBm at frequency = {freq/1e6}MHz");
                        firstStep = false;
                    }
                    //xoa flag
                    flagStep = false;
                }

                //break while
                isRunTM = false;
            }
            return threshold;
        }

        public async Task FindThhreshold(BBU bbu,int port, double initPwr, double step, double frequency, int sweepTime) 
        {
            double swpPwr = initPwr;
            double resultLevel = 0;
            bool isPass = false;
            double lastPassPowerLevel = 0;
            bool lastIsPass = false;
            string throughput = "";
            while (swpPwr < 0)
            {
                //bbu.RXSENS_V2(out throughput);
                //value = GetthroughputFromString(throughput, port);
                double value = ReadMeasurement();
                Log($"Throughput = {value}% at Power Level = {swpPwr}dBm");
                if (value >=95 && swpPwr <= initPwr)
                {
                    isPass = true;
                    resultLevel = swpPwr;
                    lastPassPowerLevel = swpPwr;
                    lastIsPass = true;
                    swpPwr-=step;
                }
                else if(value < 95 && swpPwr <= initPwr)
                {
                    if(lastIsPass)
                    {
                        bool stillBelowThreshold = true;
                        for(int i = 0; i < 3; i++)
                        {
                            //bbu.RXSENS_V2(out throughput);
                            //value = GetthroughputFromString(throughput, port);
                            value = ReadMeasurement();
                            Log($"Throughput = {value}% at Power Level = {swpPwr}dBm");
                            if (value >=95)
                            {
                                stillBelowThreshold = false;
                            }
                            break;
                        }
                        await Task.Delay(sweepTime);
                        if (stillBelowThreshold)
                        {
                            bool finalPass = false;
                            for(int i = 0; i < 5; i++)
                            {
                                //bbu.RXSENS_V2(out throughput);
                                //value = GetthroughputFromString(throughput, port);
                                value = ReadMeasurement();
                                Log($"Throughput = {value}% at Power Level = {swpPwr}dBm");
                                if (value >=95)
                                {
                                    finalPass = true;
                                    break;
                                }
                                await Task.Delay(sweepTime);
                            }
                            if(finalPass)
                            {
                                resultLevel = lastPassPowerLevel;
                                mainForm.LogText($"Reference Sensitivity Port{port} Threshold = {resultLevel}dBm", LogLevel.SUCCESS);
                                return;
                            }
                        }
                    }
                    lastIsPass = false;
                    swpPwr -= step;
                    
                }
                await Task.Delay(sweepTime);
            }
            mainForm.LogText("No threshold found!", LogLevel.ERROR);
        }
       //test
       private double ReadMeasurement()
        {
            Random rand = new Random();
            return Math.Round(rand.NextDouble() *100,2);           
        }

        //+++++++++++++ moi ++++++++++++++++++
        // TODO: GetThroughput without RBOffset
        public string GetThroughput(BBU bbu, string mode, int setPort)
        {
            string throughput = "";
            try
            {
                if (mode == "SEN")
                {
                    bbu.NEW_RXSENS(out throughput);
                }
                else if (mode == "DR")
                {
                    bbu.NEW_RXDYN(out throughput);
                }

            }
            catch (Exception ex)
            {
                mainForm.LogText($"ERROR: Can't get throughput. {ex.Message}", LogLevel.ERROR);
                throw;
            }
            return throughput;
        }

        // TODO: GetThroughput with RBOffset
        public string GetThroughput(BBU bbu, string mode, string RBoffset, int setPort)
        {
            string throughput = "";
            try
            {
                if (mode == "SEN")
                {
                    bbu.NEW_RXSENS(RBoffset, out throughput);
                }
                else if (mode == "DR")
                {
                    bbu.NEW_RXDYN(RBoffset, out throughput);
                }
            }
            catch (Exception ex)
            {
                mainForm.LogText($"ERROR: Can't get throughput. {ex.Message}", LogLevel.ERROR);
                throw;
            }
            return throughput;
        }

        // TODO: Get throughput many times with RBOffset
        public void GetThroughputNtime(BBU bbu, string mode, string RBoffset, int setPort, int repeatNumber, out double TP)
        {
            TP = -1;
            double tmpTP, minTP = 100.0; // 100%            
            //try
            //{
            //    mainForm.LogText($"LOG: Get throughput in {repeatNumber} times");
            //    for (int iCount = 0; iCount < repeatNumber; iCount++)
            //    {
            //        mainForm.LogText($"Get throughput in {iCount + 1} times.");
            //        GetThroughput(bbu, mode, RBoffset, setPort, out tmpTP);
            //        // Find the lowest throughput in N times
            //        if (tmpTP < minTP)
            //        {
            //            minTP = tmpTP;
            //        }
            //    }
            //    mainForm.LogText($"LOG: Minimum throughput in {repeatNumber} times: {minTP}%");
            //    TP = minTP;
            //}
            //catch (Exception ex)
            //{
            //    mainForm.LogText($"ERROR: Can't get throughput. {ex.Message}");
            //    throw;
            //}
        }
        // TODO: Khao sat dac tinh do nhay SEN/DYN tuyen thu
        // Cong suat đặt bằng PowerSpecification = -95.6 dBm (SEN), -69.1 dBm (DYN)
        // Voi step = 0.1 dB, doc gia tri thong luong
        // Vong lặp chỉ dừng lại đến khi thông lượng đạt giá trị bằng 0%
        public void InvestigateReciver5GCharacteristic(VSG vsg1, BBU bbu, string mode, double step, string setAtt, int setPort, string setPower, string setFreq, out double TP)
        {
            TP = -1;
            bool flagStopProcess = false;
            double tmpPower = double.Parse(setPower);
            int gainRx = 5000;
            //try
            //{
            //    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
            //    // Phat tin hieu mong muon tai vsg theo gia tri dăt
            //    if (setPort == 1) //vi sao lai chi dung cho setport = 1 ?????
            //    {
            //        if (mode == "SEN")
            //        {
            //            vsg1.SetPsenWaveform(setPower, setFreq);
            //        }
            //        else if (mode == "DR")
            //        {
            //            vsg1.SetDRWaveform(setPower, setFreq);
            //        }
            //    }
            //    else
            //    {
            //        vsg1.SetPower(setPower);
            //    }
            //    do
            //    {
            //        mainForm.LogText($"Setting gain Rx to {gainRx} dB");
            //        while (!flagStopProcess)
            //        {
            //            GetThroughput(bbu, mode, setPort, out TP);
            //            mainForm.LogText($"INFO: Throughput in {mode} is: {TP}% at {tmpPower - double.Parse(setAtt)} dBm.");
            //            mainForm.LogText("====================================================");
            //            if (TP > 0.0)
            //            {
            //                // flagStopProcess = true;
            //                tmpPower -= step;
            //                mainForm.LogText($"INFO: Change power to {tmpPower - double.Parse(setAtt)} dBm with step {step} dB");
            //                vsg1.SetPower(tmpPower.ToString());
            //            }
            //            else
            //            {
            //                // Stop process and change other port
            //                mainForm.LogText($"INFOR: Investigating process is stopped at {tmpPower} dBm.");
            //                flagStopProcess = true;
            //            }
            //            //mainForm.csvRecord(mode, setPort.ToString(), setFreq, (tmpPower - double.Parse(setAtt)).ToString(), null, null, null, null, TP.ToString());

            //        }

            //        // Increase gainRx with step 1000 mdB (1 dB)
            //        gainRx += 3000;
            //    } while (gainRx <= 20000);
            //}
            //catch (Exception)
            //{
            //    throw;
            //}
        }
        //private void writeCSVThroughputValue(string mode, int port, string wsFreq, string wsPower, double TP)
        //{
        //    mainForm.csvRecord(mode, port.ToString(), wsFreq, wsPower, null, null, null, null, TP.ToString());
        //    if (TP < 95)
        //    {
        //        mainForm.LogText($"LOG: Throughput = {TP}% < 95% => FAILED!");
        //    }
        //    else
        //    {
        //        mainForm.LogText($"LOG: Throughput = {TP}% > 95% => PASSED!");
        //    }
        //    //mainForm.LogText("-----------------------------------------------------------");
        //}
        private void writeCSVThroughputValue(string mode, int port, string wsFreq, string wsPower, string throughput, out double TP)
        {
            //for debugging
            Console.WriteLine($"Throughput string = {throughput}");
            tmpArr = throughput.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            //16.2.2024 - sua lai phan index
            int index = 0;
            if(mainForm.RruType != "8T8R")
            {
                index = currPort.StreamIndex - 1;
            }
            else
            {
                index = (port - 1) % tmpArr.Length;
            }
            double.TryParse(tmpArr[(currPort.StreamIndex-1)% tmpArr.Length], out TP);
            //TP = double.Parse(tmpArr[index]);
            //Data collection
            List<string> data = new List<string> { DateTime.Now.ToString("ddMMyyyy"), DateTime.Now.ToString("HH:mm:ss"), mainForm.RruType, mode, port.ToString(), wsFreq, wsPower, TP.ToString() };
            if (TP < 95)
            {
                mainForm.LogText($"LOG: Throughput = {TP}% < 95% => FAILED!", LogLevel.FAILED);
            }
            else
            {
                mainForm.LogText($"LOG: Throughput = {TP}% > 95% => PASSED!", LogLevel.SUCCESS);
            }
            //write to CSV
            mainForm.ULCsvRecord(mode, csvHeader, data);
        }

        public bool StartL1TestMac(L1TestMacMode tm, BBU bbu, int port)
        {
            bool isStart;
            bool startL1;

            switch (tm)
            {
                case L1TestMacMode.RXSEN:
                    return true;
                case L1TestMacMode.RXSENS_V2:
                    startL1 = bbu.STR_RXSENS_V2(port);
                    if (!startL1)
                    {
                        bbu.STOP_L1TESTMAC();
                        //waiting for 30s to restart L1TestMac again
                        countdownTimerInSecond(30, "Waiting for L1TestMac restart again");
                        Log($"Waiting for {tm} restart again");
                        startL1 = bbu.STR_RXSENS_V2(port);
                    }

                    if (startL1)
                    {
                        mainForm.LogText("Setting Measurement Environment...");
                        //waiting for 25s to restart L1TestMac again
                        countdownTimerInSecond(20, $"Waiting for preseting {tm}");
                        while (!bbu.VALIDATEFILEOUT_RXSENS_V2()) 
                        {
                            if (mainForm.measurementBackgroundWorker.CancellationPending)
                            {
                                break;
                            }
                            System.Threading.Thread.Sleep(1);
                        }                   
                        mainForm.LogText("Start Measurement!");
                        isStart = true;               
                    }
                    else
                    {
                        Log($"Cannot start {tm}", LogLevel.ERROR);
                        isStart = false;
                    }
                    return isStart;
                case L1TestMacMode.RXSENS_V3:
                    startL1 = bbu.STR_RXSENS_V3(port);
                    if (!startL1)
                    {
                        bbu.STOP_L1TESTMAC_V3();
                        //waiting for 30s to restart L1TestMac again
                        countdownTimerInSecond(30, "Waiting for L1TestMac restart again");
                        Log($"Waiting for {tm} restart again");
                        startL1 = bbu.STR_RXSENS_V3(port);
                    }

                    if (startL1)
                    {
                        mainForm.LogText("Setting Measurement Environment...");
                        //waiting for 25s to restart L1TestMac again
                        countdownTimerInSecond(20, $"Waiting for preseting {tm}");
                        while (!bbu.VALIDATEFILEOUT_RXSENS_V3())
                        {
                            if (mainForm.measurementBackgroundWorker.CancellationPending)
                            {
                                break;
                            }
                            System.Threading.Thread.Sleep(1);
                        }
                        mainForm.LogText("Start Measurement!");
                        isStart = true;
                    }
                    else
                    {
                        Log($"Cannot start {tm}", LogLevel.ERROR);
                        isStart = false;
                    }
                    return isStart;
                default:
                    return false;
            }

            //01.4.2024 - neu start RxSen_V2 fail => chay STP_RXSEN roi cho khoang 30s roi chay lai 1 lan nua, neu khong duoc thi thoat
        }
        private double GetthroughputFromString(string tp, int port)
        {
            double tmpTP = -1;
            tmpArr = tp.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            //28.3.2024 - sua lai code xu ly neu tra ve chuoi null
            if (tmpArr!=null && tmpArr.Length > 0)
            {
                //Redhat - get throughput
                double.TryParse(tmpArr[(currPort.StreamIndex -1)%tmpArr.Length], out tmpTP);
            }
            return tmpTP;
        }
        private void countdownTimerInSecond(int iSec, string message)
        {
            TimeSpan remainingTime;
            DateTime delay = DateTime.Now.AddSeconds(iSec);
            while (DateTime.Now <= delay)
            {
                remainingTime = delay - DateTime.Now;
                Console.Write($"\r{message} in {remainingTime.ToString("ss")}s...");
                System.Threading.Thread.Sleep(10);
            }
        }

        private static void NRFrequencyLoop(object state)
        {
            flagStep = true;
        }

    }
}