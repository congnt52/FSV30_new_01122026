using _5GAutoTool.Measurements;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace _5GAutoTool
{
    class oneVSG
    {
        public Form5GAT mainForm;
        public oneVSG(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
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
                    tmpPowerThreshold =  FindThresholdLevel(vsg1, bbu, mode, repeatNumber, spec, step, setAtt, setPort, setPower, setFreq, out TP);
                }
                else // Do throughput tai 1 diem dat
                {
                    mainForm.LogText($"DEBUG: Nhay vao phep do 1 diem");
                    //Redhat - doc throughput
                    throughput = GetThroughput(bbu, mode, setPort); 
                    //throughput = GetThroughput(bbu, mode, currPort.StreamIndex); - 32T
                }
                //writeCSVThroughputValue(mode, setPort, setFreq, wantedSignalLevel.ToString(), TP);
                //mainForm.csvRecord(mode, setPort.ToString(), setFreq, wantedSignalLevel.ToString(), null, null, null, null, TP.ToString());
                writeCSVThroughputValue(mode, setPort, setFreq, wantedSignalLevel.ToString(), throughput, out TP);
            }
            catch( Exception ex)
            {
                mainForm.LogText($"ERROR: Can't get throughtput {ex.Message}");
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

        //26.2.2924 - Sửa lại phần hàm lấy throughput
        //======== cu =======
        //// TODO: GetThroughput without RBOffset
        //public void GetThroughput(BBU bbu, string mode, int setPort, out double TP)
        //{
        //    string throughput = "";
        //    TP = -1;
        //    try
        //    {
        //        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
        //        if (mode == "SEN")
        //        {                    
        //            bbu.NEW_RXSENS(out throughput);
        //        }
        //        else if (mode == "DR")
        //        {
        //            bbu.NEW_RXDYN(out throughput);
        //        }
        //        tmpArr = throughput.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        //        //16.2.2024 - sua lai phan index
        //        int index = (setPort-1) % tmpArr.Length;
        //        //TP= double.Parse(throughput.Split(' ')[index]);
        //        TP= double.Parse(tmpArr[index]);

        //        //if (TP < 95) mainForm.LogText($"LOG: Throughput {TP}% < 95% => FAILED!");
        //        //else mainForm.LogText($"LOG: Throughput {TP}% > 95% => PASSED!");
        //        //mainForm.LogText("========================================");                
        //    }
        //    catch (Exception ex)
        //    {
        //        mainForm.LogText($"ERROR: Can't get throughput. {ex.Message}");
        //        throw;
        //    }
        //}

        //// TODO: GetThroughput with RBOffset
        //public void GetThroughput(BBU bbu, string mode, string RBoffset, int setPort, out double TP)
        //{
        //    string throughput = "";
        //    TP = -1;
        //    try
        //    {
        //        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
        //        if (mode == "SEN")
        //        {
        //            bbu.NEW_RXSENS(RBoffset, out throughput);
        //        }
        //        else if (mode == "DR")
        //        {
        //            bbu.NEW_RXDYN(RBoffset, out throughput);
        //        }

        //        tmpArr = throughput.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        //        //16.2.2024 - sua lai phan index
        //        int index = (setPort-1) % (tmpArr.Length-1);
        //        TP= double.Parse(tmpArr[index]);

        //        //if (setPort < 9)
        //        //{
        //        //    TP = double.Parse(tmpArr[setPort - 1]);
        //        //}
        //        //else if (setPort >= 9 && setPort < 17)
        //        //{
        //        //    TP = double.Parse(tmpArr[setPort - 9]);
        //        //}
        //        //else if (setPort >= 17 && setPort < 25)
        //        //{
        //        //    TP = double.Parse(tmpArr[setPort - 17]);
        //        //}
        //        //else
        //        //{
        //        //    TP = double.Parse(tmpArr[setPort - 25]);
        //        //}
        //        //if (TP < 95) mainForm.LogText($"LOG: Throughput {TP}% < 95% => FAILED!");
        //        //else mainForm.LogText($"LOG: Throughput {TP}% > 95% => PASSED!");
        //        //mainForm.LogText("========================================");                
        //    }
        //    catch (Exception ex)
        //    {
        //        mainForm.LogText($"ERROR: Can't get throughput. {ex.Message}");
        //        throw;
        //    }
        //}
        //// TODO: Get throughput many times without RBOffset
        //public void GetThroughputNtime(BBU bbu, string mode, int setPort, int repeatNumber, out double TP)
        //{
        //    TP = -1;
        //    double tmpTP, minTP = 100.0; // 100%            
        //    try
        //    {
        //        mainForm.LogText($"LOG: Get throughput in {repeatNumber} times");
        //        for(int iCount = 0; iCount < repeatNumber; iCount++)
        //        {
        //            mainForm.LogText($"Get throughput in {iCount + 1} times.");
        //            GetThroughput(bbu, mode, setPort, out tmpTP);                    
        //            // Find the lowest throughput in N times
        //            if (tmpTP < minTP) 
        //            { 
        //                minTP = tmpTP;
        //            }
        //        }
        //        mainForm.LogText($"LOG: Minimum throughput in {repeatNumber} times: {minTP}%");
        //        TP = minTP;
        //    }
        //    catch (Exception ex)
        //    {
        //        mainForm.LogText($"ERROR: Can't get throughput. {ex.Message}");
        //        throw;
        //    }
        //}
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
                mainForm.LogText($"ERROR: Can't get throughput. {ex.Message}");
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
                mainForm.LogText($"ERROR: Can't get throughput. {ex.Message}");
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
            double.TryParse(tmpArr[index], out TP);
            //TP = double.Parse(tmpArr[index]);
            //Data collection
            List<string> data = new List<string> { DateTime.Now.ToString("ddMMyyyy"), DateTime.Now.ToString("HH:mm:ss"), mainForm.RruType, mode, port.ToString(), wsFreq, wsPower, TP.ToString() };
            if (TP < 95)
            {
                mainForm.LogText($"LOG: Throughput = {TP}% < 95% => FAILED!");
            }
            else
            {
                mainForm.LogText($"LOG: Throughput = {TP}% > 95% => PASSED!");
            }
            //write to CSV
            mainForm.ULCsvRecord(mode, csvHeader, data);
        }
    }
}