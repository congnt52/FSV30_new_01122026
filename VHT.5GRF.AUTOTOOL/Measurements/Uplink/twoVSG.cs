using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace _5GAutoTool
{
    class twoVSG
    {
        public Form5GAT mainForm;
        private static Timer timerSequence;
        private static bool flagStep = false;
        public twoVSG(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string mode = "", old_mode = "";
        public void Reset()
        {
            mode = "";
            old_mode = "";
        }
        //string[] tmpArr = new string[4]; // 16.2.2024 - bo
        string[] tmpArr = null; //16.2.2024 - them moi
        List<string> csvHeader = new List<string> { "DATE", "TIME", "TYPE", "SPEC", "PORT", "WS FREQ", "WS PWR LVL", "WS RBOFS", "IS FREQ", "IS PWR LVL", "IS RBOFS", "THROUGHPUT" };
        /// <summary>
        /// THỰC HIỆN CÁC BÀI ĐO CHƯỜNG 7 SỬ DỤNG 1 VSG TẠO TÍN HIỆU WANTED VÀ 1 VSG TẠO TÍN HIỆU NHIỄU
        /// Bao gồm các bài đo: ACS, ICS, NBB, INB, OOB
        /// </summary>   
        public void Measurement(VSG vsg1, VSG vsg2, BBU bbu, string mode, string WsRBOffset, string IsRBOffset, double step, string setAtt, int setPort, string wsPowerStr, string wsFreq, string isPowerStr, string isFreq, string isLowerFreqRange, string isUpperFreqRange, out double TP)
        {           
            TP = -1;
            string throughput = "ERROR";
            string isPower = "";

            //double _setAtt = double.Parse(setAtt);
            double _wsPower = double.Parse(wsPowerStr); 
            double _isPower = double.Parse(isPowerStr);
            double _wsATT = vsg1.Attenuators[setPort - 1];
            mainForm.LogText($"{vsg1.Name}: Expected Power Level={_wsPower}dBm, ATT_Port{setPort} Level={_wsATT}dB");
            string wsPower = (_wsPower + _wsATT).ToString("N3"); //công suất tai cong output cua VSG1 WS

            if (mode != "OOB2" & mode != "INB2")
            {
                double _isATT = vsg2.Attenuators[setPort - 1];
                mainForm.LogText($"{vsg2.Alias}: Expected Power Level={_isPower}dBm, ATT_Port{setPort} Level={_isATT}dB");
                isPower = (_isPower + _isATT).ToString("N3"); //công suất tai cong output cua VSG2 IS - 3 numerics
            }
            else 
            {
                isPower = isPowerStr;
            }
            
            //doc gia tri suy hao cua VSGs
            //vsg1.ReadATTfromCSVdir();
            //vsg2.ReadAttennuatorVSGfromCSV();

            
            
            bool L1TestMacStart = false;

            string isType = null;
            double _isFreqLimitLeft = mainForm.channelBWLower - mainForm.deltaFoobValue;
            double _isFreqLimitRight = mainForm.channelBWUpper + mainForm.deltaFoobValue;
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                //Generate wanted signal_Chung cho tất cả các bài
                //vsg1.SetPsenWaveform(wsPower, wsFreq);
                vsg1.SetPsenWaveform(wsPower, wsFreq, WsRBOffset);
                vsg1.OnOffSignal(1);
                //vsg2.OnOffSignal(1);
                //Generate inferrence signal
                switch (mode)
                {
                    case "ACS":
                        vsg2.SetACSWaveform(isPower, isFreq);
                        vsg2.TypeOfSignal = "DFT-s-OFDM_100RBs";
                        vsg1.setParameter(1, wsPower, wsFreq);
                        vsg2.setParameter(2, isPower, isFreq);
                        bbu.NEW_RXSENS(out throughput);
                        //26.2.2024 - sua code
                        writeCSVThroughputValue(mode, setPort, wsFreq, wsPowerStr, WsRBOffset, isFreq, isPowerStr, IsRBOffset, throughput, out TP);
                        break;
                    case "ICS":
                        vsg2.SetICSWaveform(isPower, isFreq, IsRBOffset);
                        vsg2.TypeOfSignal = "DFT-s-OFDM_50RBs";
                        vsg1.setParameter(1, wsPower, wsFreq); //smw200a 
                        vsg2.setParameter(2, isPower, isFreq); //smw200a
                        bbu.NEW_RXSENS(WsRBOffset, out throughput);
                        //26.2.2024 - sua code
                        writeCSVThroughputValue(mode, setPort, wsFreq, wsPowerStr, WsRBOffset, isFreq, isPowerStr, IsRBOffset, throughput, out TP);
                        break;
                    case "INB":
                        //vsg2.SetIBBWaveform(isPower, isFreq);
                        vsg2.TypeOfSignal = "DFT-s-OFDM_100RBs";
                        vsg2.SetIBBWaveform(isPower, isFreq, IsRBOffset);
                        vsg1.setParameter(1, wsPower, wsFreq); //smw200a
                        vsg2.setParameter(2, isPower, isFreq); //smw200a
                        bbu.NEW_RXSENS(out throughput);
                        //26.2.2024 - sua code
                        writeCSVThroughputValue(mode, setPort, wsFreq, wsPowerStr, WsRBOffset, isFreq, isPowerStr, IsRBOffset, throughput, out TP);
                        break;
                    case "INB2":
                        //measuring INB with TM run continuosly in xx (s)
                        vsg2.TypeOfSignal = "DFT-s-OFDM_100RBs";
                        vsg2.SetIBBWaveform(isPower, isFreq, IsRBOffset);
                        vsg1.setParameter(1, wsPower, wsFreq); //smw200a
                        vsg2.setParameter(2, isPower, isFreq); //smw200a
                        inbMeasurementInSequence(bbu, vsg2, mode, setPort, step, 10000, wsFreq, wsPowerStr, WsRBOffset, isFreq, isPowerStr, IsRBOffset, _isFreqLimitLeft.ToString(), isLowerFreqRange, isUpperFreqRange, _isFreqLimitRight.ToString(), out TP);
                        break;
                    case "NBB":
                        if(vsg2.Model!="SMW200A")
                        {
                            vsg2.SetNBBWaveform(isPower, isFreq, IsRBOffset);
                        }
                        else
                        {
                            if(double.Parse(wsFreq) < double.Parse(isFreq)) //Nhieu ben phai
                            {
                                vsg2.SetNBBUpperWaveform(isPower, isFreq, IsRBOffset);
                            }
                            else
                            {
                                vsg2.SetNBBLowerWaveform(isPower, isFreq, IsRBOffset); //nhieu ben trai
                            }
                        }
                        //vsg2.SetNBBWaveform(isPower, isFreq, IsRBOffset);
                        vsg1.setParameter(1, wsPower, wsFreq);
                        vsg2.setParameter(2, isPower, isFreq);
                        vsg2.TypeOfSignal = "DFT-s-OFDM_1RB";
                        bbu.NEW_RXSENS(out throughput);
                        //26.2.2024 - sua code
                        writeCSVThroughputValue(mode, setPort, wsFreq, wsPowerStr, WsRBOffset, isFreq, isPowerStr, IsRBOffset, throughput, out TP);
                        break;
                    //case "NBB" when double.Parse(isFreq) > double.Parse(wsFreq):
                    //    vsg2.SetNBBWaveform(isPower, isFreq, IsRBOffset);
                    //    vsg2.TypeOfSignal = "DFT-s-OFDM_1RB";
                    //    bbu.NEW_RXSENS(out throughput);
                    //    writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, isFreq, isPower, vsg2.TypeOfSignal, throughput, out TP);
                    //    break;
                    //case "NBB" when double.Parse(isFreq) < double.Parse(wsFreq):
                    //    vsg2.SetNBBWaveform(isPower, isFreq, IsRBOffset);
                    //    vsg2.TypeOfSignal = "DFT-s-OFDM_1RB";
                    //    bbu.NEW_RXSENS(out throughput);
                    //    writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, isFreq, isPower, vsg2.TypeOfSignal, throughput, out TP);
                    //    break;
                    case "OOB2":
                        #region OOB measurement with TM running in sequence
                        vsg2.TypeOfSignal = "CW";
                        double minTP = 1000; //out of range 0-100
                        double sFreqChange;
                        double freqIS = 0;
                        int testCount = 0;
                        //Load Ucorr SGS100A
                        string ucorrPath = @"/var/user/RxBlocking";
                        vsg2.LoadUserCorrDataSGS100A(ucorrPath);
                        //check IS start frequency and power on IS
                        double.TryParse(isLowerFreqRange, out double _isLowerFreq);
                        double.TryParse(isUpperFreqRange, out double _isUpperFreq);
                        if (_isLowerFreq > _isFreqLimitLeft & _isLowerFreq < _isFreqLimitRight)
                        {
                            if (_isUpperFreq <_isFreqLimitRight)
                            {
                                Console.WriteLine($"CW Setting Range is In-band of Testing Channel BW");
                                break;
                            }
                            else
                            {
                                sFreqChange = _isFreqLimitRight;
                            }
                        }
                        else
                        {
                            sFreqChange = _isLowerFreq;

                        }
                        vsg2.SetCWWaveform(isPower, sFreqChange.ToString());


                        bool oobMode = true; // mode OOB
                        if(oobMode)
                        {
                            //Start RXSens_V2
                            //bbu.STR_RXSENS_V2();
                            L1TestMacStart = bbu.STR_RXSENS_V2(setPort);

                            //start RxSen_V2 fail => Dung do
                            if (L1TestMacStart)
                            {
                                //Preset Time - Waiting 25s
                                DateTime delay;
                                TimeSpan remainingTime;


                                delay = DateTime.Now.AddSeconds(25); //waiting 25s

                                mainForm.LogText("Setting Measurement Environment...");
                                while (DateTime.Now <= delay)
                                {
                                    remainingTime = delay - DateTime.Now;
                                    Console.Write($"\rWaiting for preseting Testmac: {remainingTime.ToString("ss")}s..."); //for debugging                            
                                    System.Threading.Thread.Sleep(10); //de do phan giai 10ms
                                }

                                //Check if throughut Fileout is existing
                                Console.WriteLine("Start Synchronizating Time period with Testmac: " + DateTime.Now.ToString()); //for debugging
                                while (!bbu.VALIDATEFILEOUT_RXSENS_V2())
                                {
                                    if (mainForm.measurementBackgroundWorker.CancellationPending)
                                    {
                                        TP = (minTP <= 100) ? minTP : -1; //minTP out of range 100 ==> TP=0;
                                        bbu.STOP_L1TESTMAC();
                                        return;
                                    }
                                    System.Threading.Thread.Sleep(1);
                                }
                                Console.WriteLine("Synchronized Time Period completed: " + DateTime.Now.ToString()); //for debugging                        
                                mainForm.LogText("$Start Measurement!");

                                //start loop                
                                mainForm.LogText("------------------------------------------------------------");
                                //mainForm.LogText($"[{DateTime.Now.ToString("hh:mm:ss:fff")}] LOG: Frequency of CW signal: {sFreqChange / 1000000} MHz"); //08.01.2024 -tam bo
                                //======== Setup Cycle ======
                                int stepTime = 800; // (in ms) - 21.2.2024
                                System.Threading.Thread.Sleep(10);
                                timerSequence = new Timer(CWFrequencyLoop, null, 0, stepTime);
                                while (sFreqChange <= _isUpperFreq)
                                {
                                    if (flagStep)
                                    {
                                        //08.01.2024 - chuyen thong bao len dau vong lap
                                        mainForm.LogText($"[{DateTime.Now.ToString("hh:mm:ss:fff")}] LOG: Set frequency of CW signal to: {sFreqChange / 1e6} MHz");
                                        //tao chu ky 10s

                                        //delay = DateTime.Now.AddSeconds(0.05); // 08.01.2024 - test voi chu ky 100ms ???can trong vong lap nay khong???
                                        isFreq = sFreqChange.ToString();

                                        //check background worker
                                        if (mainForm.measurementBackgroundWorker.CancellationPending)
                                        {
                                            TP = (minTP <= 100) ? minTP : -1; //minTP out of range 100 ==> TP=0;
                                            bbu.STOP_L1TESTMAC();       //stop L1 Test Mac
                                            timerSequence.Dispose();
                                            return;
                                        }
                                        System.Threading.Thread.Sleep(1);

                                        //Đọc throughput về
                                        bbu.RXSENS_V2(out throughput);                                        
                                        System.Threading.Thread.Sleep(1);
                                        double tempTP = GetthroughputFromString(throughput, setPort);
                                        if((tempTP >= 95 && tempTP <=100) || testCount ==3)
                                        {
                                            writeCSVThroughputValue(mode, setPort, wsFreq, wsPowerStr, WsRBOffset, isFreq, isPowerStr, IsRBOffset, throughput, out TP);
                                            //luu lại giá trị TP nhỏ nhất
                                            if (minTP >= TP)
                                            {
                                                minTP = TP;
                                                freqIS = sFreqChange;
                                            }
                                            mainForm.LogText($"Min throughput = {minTP}% @ CW Freq. = {freqIS / 1e6} MHz");
                                            mainForm.LogText("------------------------------------------------------------");
                                            //09.01.2024 - plot chart
                                            mainForm.PopulateMeasurementChart($"Out-of-band Blocking: Port {setPort}", (sFreqChange / 1e6).ToString(), TP.ToString(), "95", "100");
                                            //==================
                                            //Change CW frequency for next step                            
                                            sFreqChange += step;
                                            //check if IS freq is outside of bandwidth
                                            if (sFreqChange > _isFreqLimitLeft & sFreqChange < _isFreqLimitRight)
                                            {
                                                if (_isUpperFreq < _isFreqLimitRight)
                                                {
                                                    break;
                                                }
                                                else
                                                {
                                                    sFreqChange = _isFreqLimitRight;
                                                }
                                            }
                                            //end loop when freq is up to UpperFreq
                                            if (sFreqChange > _isUpperFreq)
                                            {
                                                break;
                                            }

                                            //Phat nhieu                             
                                            isFreq = sFreqChange.ToString();
                                            //mainForm.LogText($"[{DateTime.Now.ToString("hh:mm:ss:fff")}] LOG: Set frequency of CW signal to: {sFreqChange / 1000000} MHz"); //08.10.2024 - chuyen len dau
                                            vsg2.SetCWWaveform(isPower, isFreq);
                                            //reset testCount ve 0
                                            testCount = 0;
                                        }
                                        else
                                        {
                                            Console.WriteLine($"TP = {tempTP}% => Test lai lan {testCount}");
                                            testCount += 1;
                                        }
                                        //xoa flag
                                        flagStep = false;                                        
                                    }
                                }
                                //Ket thuc chay vong lap
                                timerSequence.Dispose();  //Stop timer
                                bbu.STOP_L1TESTMAC();
                                vsg2.OnOffSignal(0);

                                //gan gia tri throughput nho nhat de in ra ngoai ListView
                                TP = minTP;
                                if (TP < 95) mainForm.LogText("LOG: Throughput < 95% => FAILED!");
                                else mainForm.LogText("LOG: Throughput > 95% => PASSED!");
                                mainForm.LogText("========================================");
                            }

                            else
                            {
                                bbu.STOP_L1TESTMAC();
                                mainForm.LogText("Stop measurement. Press STOP button to stop L1testmac first! ");
                            }
                        }

                        else  //khong chay theo phuong an phat lien tuc theo khung thoi gian
                        {
                            while (sFreqChange <= _isUpperFreq)
                            {
                                //Đọc throughput về
                                bbu.NEW_RXSENS(out throughput);
                                System.Threading.Thread.Sleep(1);
                                //26.2.2024 - sua code
                                writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, WsRBOffset, isFreq, isPower, IsRBOffset, throughput, out TP);

                                //luu lại giá trị TP nhỏ nhất
                                if (minTP >= TP)
                                {
                                    minTP = TP;
                                    freqIS = sFreqChange;
                                }
                                mainForm.LogText($"Min throughput = {minTP}% @ CW Freq. = {freqIS / 1000000} MHz");
                                mainForm.LogText("------------------------------------------------------------");
                                //Change CW frequency for next step                            
                                sFreqChange += step;
                                //check if IS freq is outside of bandwidth
                                if (sFreqChange > _isFreqLimitLeft & sFreqChange < _isFreqLimitRight)
                                {
                                    if (_isUpperFreq < _isFreqLimitRight)
                                    {
                                        break;
                                    }
                                    else
                                    {
                                        sFreqChange = _isFreqLimitRight;
                                    }
                                }
                                //end loop when freq is up to UpperFreq
                                if (sFreqChange > _isUpperFreq)
                                {
                                    break;
                                }

                                //Phat nhieu                             
                                isFreq = sFreqChange.ToString();
                                mainForm.LogText($"LOG: Set frequency of CW signal to: {sFreqChange / 1000000} MHz");
                                vsg2.SetCWWaveform(isPower, isFreq);
                                //xoa flag
                                flagStep = false;
                            }
                        }
                        #endregion
                        break;
                    // Add cases for other modes
                    default:
                        // Handle unsupported mode here.
                        break;
                }
                vsg2.OnOffSignal(0);
            }
            catch (Exception ex)
            {
                mainForm.LogText("ERROR: Can not find throughput! " + ex.Message);
            }

        }
        //bai do inband theo phuong an chay TM lien tuc - 01.03.2024
        private void inbMeasurementInSequence(BBU bbu,VSG vsg2, string mode, int setPort, double step, int timeSequence, string wsFreq, string wsPower, string WsRBOffset, string isFreq,string isPower, string IsRBOffset, string isLowerFreqFrom, string isLowerFreqTo, string isUpperFreqFrom, string isUpperFreqTo, out double TP)
        {
            TP = -1;
            double minTP = 1000; //out of range 0-100            
            double.TryParse(isLowerFreqFrom, out double isFreqFromL);
            double.TryParse(isLowerFreqTo, out double isFreqToL);
            double.TryParse(isUpperFreqFrom, out double isFreqFromR);
            double.TryParse(isUpperFreqTo, out double isFreqToR);
            string throughput;
            int testCount = 0;

            double freqIS = 0;
            //read att of IS:
            double sFreqChange= isFreqFromL;
            string path = $@"{mainForm.isCSVFilePathRX}/ISRX{setPort}.csv";
            double isATT = vsg2.ReadATTfromCSVFile(path, sFreqChange);
            mainForm.LogText($"{vsg2.Alias}: Set ATT_Port{setPort}={isATT} dB at f={sFreqChange / 1e6}MHz");
            mainForm.LogText($"{vsg2.Alias}: CSV Path:{vsg2.AttenuatorCSVpath}");
            //setup IS 
            //vsg2.TypeOfSignal = "DFT-s-OFDM_100RBs";
            //vsg2.SetIBBWaveform((double.Parse(isPower)+isATT).ToString("N3"), isFreq, IsRBOffset);

            bool runningMode = true; // mode 
            if (runningMode)
            {
                bool L1TestMacStart = bbu.STR_RXSENS_V3(setPort);  //sua thanh V3 sau khi update OAM

                //start RxSen_V2 fail => Dung do
                if (L1TestMacStart)
                {
                    //Preset Time - Waiting 25s
                    DateTime delay;
                    TimeSpan remainingTime;


                    delay = DateTime.Now.AddSeconds(25); //waiting 25s

                    mainForm.LogText("Setting Measurement Environment...");
                    while (DateTime.Now <= delay)
                    {
                        remainingTime = delay - DateTime.Now;
                        Console.Write($"\rWaiting for preseting Testmac: {remainingTime.ToString("ss")}s..."); //for debugging                            
                        System.Threading.Thread.Sleep(10); //de do phan giai 10ms
                    }

                    //Check if throughut Fileout is existing
                    Console.WriteLine("Start Synchronizating Time period with Testmac: " + DateTime.Now.ToString()); //for debugging
                    while (!bbu.VALIDATEFILEOUT_RXSENS_V3())  //sua thanh V3 sau khi update OAM
                    {
                        if (mainForm.measurementBackgroundWorker.CancellationPending)
                        {
                            TP = (minTP <= 100) ? minTP : -1; //minTP out of range 100 ==> TP=-1;
                            bbu.STOP_L1TESTMAC_V3(); //sua sau khi update OAM
                            return;
                        }
                        System.Threading.Thread.Sleep(1);
                    }
                    Console.WriteLine("Synchronized Time Period completed: " + DateTime.Now.ToString()); //for debugging                        
                    mainForm.LogText("$Start Measurement!");

                    //start loop                
                    mainForm.LogTextDashedLine();
                    //======== Setup Cycle ======
                    //int stepTime = 10000; // 10s
                    System.Threading.Thread.Sleep(10);
                    timerSequence = new Timer(NRFrequencyLoop, null, 0, timeSequence);
                    //sFreqChange = isFreqFrom;
                    while (sFreqChange <= isFreqToR)
                    {
                        if (flagStep)
                        {
                            //08.01.2024 - chuyen thong bao len dau vong lap
                            mainForm.LogText($"[{DateTime.Now.ToString("hh:mm:ss:fff")}] LOG: Set frequency of IS to: {sFreqChange / 1e6} MHz");
                            //tao chu ky 10s

                            //delay = DateTime.Now.AddSeconds(0.05); // 08.01.2024 - test voi chu ky 100ms ???can trong vong lap nay khong???
                            isFreq = sFreqChange.ToString();

                            //check background worker
                            if (mainForm.measurementBackgroundWorker.CancellationPending)
                            {
                                TP = (minTP <= 100) ? minTP : -1; //minTP out of range 100 ==> TP=0;
                                bbu.STOP_L1TESTMAC_V3();       //stop L1 Test Mac //sua sau khi update OAM
                                timerSequence.Dispose();
                                return;
                            }
                            System.Threading.Thread.Sleep(1);

                            //Đọc throughput về
                            bbu.RXSENS_V3(out throughput); //sua sau khi update OAM
                            System.Threading.Thread.Sleep(1);
                            double tempTP = GetthroughputFromString(throughput, setPort);
                            if((tempTP >= 95 && tempTP <= 100) || testCount==3)
                            {
                                writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, WsRBOffset, isFreq, isPower, IsRBOffset, throughput, out TP);
                                //luu lại giá trị TP nhỏ nhất
                                if (minTP >= TP)
                                {
                                    minTP = TP;
                                    freqIS = sFreqChange;
                                }
                                mainForm.LogText($"Min throughput = {minTP}% @ NR Interfering Freq. = {freqIS / 1e6} MHz");
                                mainForm.LogText("------------------------------------------------------------");
                                //09.01.2024 - plot chart
                                mainForm.PopulateMeasurementChart($"Inband-Blocking: Port {setPort}", (sFreqChange / 1e6).ToString(), TP.ToString(), "95", "100");
                                //==================
                                //Change CW frequency for next step                            
                                sFreqChange += step;
                                //kiem tra tan so nam trong dai tan sweep
                                if (sFreqChange > isFreqToL & sFreqChange < isFreqFromR)
                                {
                                    sFreqChange = isFreqFromR;
                                }
                                //end loop when freq is up to UpperFreq
                                if (sFreqChange > isFreqToR)
                                {
                                    break;
                                }
                                isATT = vsg2.ReadATTfromCSVFile(path, sFreqChange);
                                mainForm.LogText($"{vsg2.Alias}: Set ATT_Port{setPort}={isATT} dB at f={sFreqChange / 1e6}MHz");
                                //Phat nhieu                             
                                isFreq = sFreqChange.ToString();
                                //vsg2.SetIBBWaveform(isPower, isFreq, IsRBOffset);
                                //19.3.2024
                                if (vsg2.Model == "SMW200A")
                                {
                                    vsg2.setParameter(2, (double.Parse(isPower) + isATT).ToString("N3"), isFreq);
                                }
                                else
                                {
                                    vsg2.SetFreq(isFreq);
                                    vsg2.SetPower((double.Parse(isPower) + isATT).ToString("N3"));
                                }
                                //reset testCount ve 0
                                testCount = 0;
                            }
                            else
                            {
                                Console.WriteLine($"TP = {tempTP}% => Test lai lan {testCount}");
                                testCount += 1;
                            }
                            
                            //xoa flag
                            flagStep = false;
                        }
                    }
                    //Ket thuc chay vong lap
                    timerSequence.Dispose();  //Stop timer
                    bbu.STOP_L1TESTMAC_V3();

                    //gan gia tri throughput nho nhat de in ra ngoai ListView
                    TP = minTP;
                    if (TP < 95) mainForm.LogText("LOG: Throughput < 95% => FAILED!");
                    else mainForm.LogText("LOG: Throughput > 95% => PASSED!");
                    mainForm.LogText("========================================");
                }

                else
                {
                    bbu.STOP_L1TESTMAC_V3();
                    mainForm.LogText("Stop measurement. Press STOP button to stop L1testmac first! ");
                }
            }
        }


        //26.2.2024 - Viet lại hàm
        private void writeCSVThroughputValue(string mode, int port, string wsFreq, string wsPower, string wsRBOffset, string isFreq, string isPower, string isRBOffset, string throughput, out double TP)
        {
            //int index;
            //tmpArr = throughput.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            ////========== 16.2.2024 - sua lai doan code ======
            //index = (port - 1) % tmpArr.Length;
            //double.TryParse(tmpArr[index], out TP);
            TP = GetthroughputFromString(throughput,port);
            //Data collection
            List<string> data = new List<string> { DateTime.Now.ToString("ddMMyyyy"), DateTime.Now.ToString("HH:mm:ss"), mainForm.RruType, mode, port.ToString(), wsFreq, wsPower, wsRBOffset, isFreq, isPower, isRBOffset, TP.ToString() };

            if (TP < 95)
            {
                mainForm.LogText($"[{DateTime.Now.ToString("hh:mm:ss:fff")}] LOG: Throughput = {TP}% < 95% => FAILED!");
            }
            else
            {
                mainForm.LogText($"[{DateTime.Now.ToString("hh:mm:ss:fff")}] LOG: Throughput = {TP}% > 95% => PASSED!");
            }

            //Write to CSV
            mainForm.ULCsvRecord(mode, csvHeader, data);
            //mainForm.LogText("-----------------------------------------------------------");
        }
        private double GetthroughputFromString(string tp, int port)
        {
            double tmpTP = -1;
            tmpArr = tp.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int index = (port - 1) % tmpArr.Length;
            double.TryParse(tmpArr[index], out tmpTP);
            return tmpTP;
        }

        private static void CWFrequencyLoop(object state)
        {
            flagStep = true;
        }
        private static void NRFrequencyLoop(object state)
        {
            flagStep = true;
        }
    }
}