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
            string wsPower = (_wsPower + _wsATT).ToString(); //công suất tai cong output cua VSG1 WS

            if (mode != "OOB2")
            {
                double _isATT = vsg2.Attenuators[setPort - 1];
                mainForm.LogText($"{vsg2.Name}: Expected Power Level={_isPower}dBm, ATT_Port{setPort} Level={_isATT}dB");
                isPower = (_isPower + _isATT).ToString(); //công suất tai cong output cua VSG2 IS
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

                //Generate inferrence signal
                switch (mode)
                {
                    case "ACS":
                        vsg2.SetACSWaveform(isPower, isFreq);
                        vsg2.TypeOfSignal = "DFT-s-OFDM_100RBs";
                        bbu.NEW_RXSENS(out throughput);
                        writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, isFreq, isPower, vsg2.TypeOfSignal, throughput, out TP);
                        break;
                    case "ICS":
                        vsg2.SetICSWaveform(isPower, isFreq, IsRBOffset);
                        vsg2.TypeOfSignal = "DFT-s-OFDM_50RBs";
                        bbu.NEW_RXSENS(out throughput);
                        writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, isFreq, isPower, vsg2.TypeOfSignal, throughput, out TP);
                        break;
                    case "INB":
                        //vsg2.SetIBBWaveform(isPower, isFreq);
                        vsg2.TypeOfSignal = "DFT-s-OFDM_100RBs";
                        vsg2.SetIBBWaveform(isPower, isFreq, IsRBOffset);
                        bbu.NEW_RXSENS(out throughput);
                        writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, isFreq, isPower, vsg2.TypeOfSignal, throughput, out TP);
                        break;
                    case "NBB" when double.Parse(isFreq) > double.Parse(wsFreq):
                        vsg2.SetNBBWaveform(isPower, isFreq, IsRBOffset);
                        vsg2.TypeOfSignal = "DFT-s-OFDM_1RB";
                        bbu.NEW_RXSENS(out throughput);
                        writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, isFreq, isPower, vsg2.TypeOfSignal, throughput, out TP);
                        break;
                    case "NBB" when double.Parse(isFreq) < double.Parse(wsFreq):
                        vsg2.SetNBBWaveform(isPower, isFreq, IsRBOffset);
                        vsg2.TypeOfSignal = "DFT-s-OFDM_1RB";
                        bbu.NEW_RXSENS(out throughput);
                        writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, isFreq, isPower, vsg2.TypeOfSignal, throughput, out TP);
                        break;
                    case "OOB2":
                        vsg2.TypeOfSignal = "CW";
                        double minTP = 1000; //out of range 0-100
                        double sFreqChange;
                        double freqIS = 0;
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


                                delay = DateTime.Now.AddSeconds(25); //waiting 23s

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
                                System.Threading.Thread.Sleep(10); //1s on dinh gia tri doc - Tung recommended
                                timerSequence = new Timer(CWFrequencyLoop, null, 0, 100); //set timer 10s - 08.01.2024 -test chu ky 100ms
                                while (sFreqChange <= _isUpperFreq)
                                {
                                    if (flagStep)
                                    {
                                        //08.01.2024 - chuyen thong bao len dau vong lap
                                        mainForm.LogText($"[{DateTime.Now.ToString("hh:mm:ss:fff")}] LOG: Set frequency of CW signal to: {sFreqChange / 1000000} MHz");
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
                                        //Console.WriteLine("Get throughput at: " + DateTime.Now.ToString()); //for debugging

                                        //ghi vao file CSV
                                        writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, isFreq, isPower.ToString(), isType, throughput, out TP);
                                        //luu lại giá trị TP nhỏ nhất
                                        if (minTP >= TP)
                                        {
                                            minTP = TP;
                                            freqIS = sFreqChange;
                                        }
                                        mainForm.LogText($"Min throughput = {minTP}% @ CW Freq. = {freqIS / 1000000} MHz");
                                        mainForm.LogText("------------------------------------------------------------");
                                        //09.01.2024 - plot chart
                                        mainForm.PopulateMeasurementChart("Out-of-band Blocking", sFreqChange.ToString(), TP.ToString(), "95", "100");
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
                                //ghi vao file CSV
                                writeCSVThroughputValue(mode, setPort, wsFreq, wsPower, isFreq, isPower.ToString(), isType, throughput, out TP);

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
                        break;
                    // Add cases for other modes
                    default:
                        // Handle unsupported mode here.
                        break;
                }

            }
            catch (Exception ex)
            {
                mainForm.LogText("ERROR: Can not find throughput! " + ex.Message);
            }

        }
        private void writeCSVThroughputValue(string mode, int port, string wsFreq, string wsPower, string isFreq, string isPower, string isType, string throughput, out double TP)
        {
            int index;
            tmpArr = throughput.Split(' ');

            //========== 16.2.2024 - sua lai doan code ======
            //if (mode != "OOB2")
            //{
            //    index = (port - 1) % 8;
            //}
            //else index = 0; //bai do OOB2 rieng
            index = (port - 1) % tmpArr.Length;
            //===== 16.2.2024 ===========

            double.TryParse(throughput.Split(' ')[index], out TP);
            mainForm.csvRecord(mode, port.ToString(), wsFreq, wsPower, isFreq, isPower, null, null, tmpArr[index]);
            if (TP < 95)
            {
                mainForm.LogText($"[{DateTime.Now.ToString("hh:mm:ss:fff")}] LOG: Throughput = {TP}% < 95% => FAILED!");
            }
            else
            {
                mainForm.LogText($"[{DateTime.Now.ToString("hh:mm:ss:fff")}] LOG: Throughput = {TP}% > 95% => PASSED!");
            }
            //mainForm.LogText("-----------------------------------------------------------");
        }

        private static void CWFrequencyLoop(object state)
        {
            flagStep = true;
        }


        //================= code cu =============================
        //public Form5GAT mainForm;
        //public twoVSG(Form5GAT mMainForm)
        //{
        //    mainForm = mMainForm;
        //}
        //string Mode = "";
        //public void Reset()
        //{
        //    Mode = "";
        //}
        //string[] tmpArr = new string[4];
        //public void Measurement(VSG vsg1, VSG vsg2, BBU bbu, string mode, string WsRBOffset, string IsRBOffset, double step, string setAtt, int setPort, string wsPower, string wsFreq, string isPower, string isFreq, out double TP)
        //{
        //    TP = 0;
        //    string throughput;
        //    try
        //    {
        //        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
        //        System.Threading.Thread.Sleep(1);
        //        if (setPort == 1)
        //        {
        //            // Generate wanted signal in vsg1
        //            vsg1.SetPsenWaveform(wsPower, wsFreq);
        //            // Generate interfering signal in vsg2
        //            if (mode == "ACS")
        //            {
        //                vsg2.SetACSWaveform(isPower, isFreq);
        //            }
        //            else if (mode == "ICS")
        //            {
        //                vsg2.SetICSWaveform(isPower, isFreq, IsRBOffset);
        //            }
        //            else if (mode == "INB")
        //            {
        //                vsg2.SetIBBWaveform(isPower, isFreq);
        //            }
        //            else if (mode == "NBB" && double.Parse(isFreq) > double.Parse(wsFreq))
        //            {
        //                vsg2.SetNBBWaveform(isPower, isFreq, IsRBOffset);
        //            }
        //            else if (mode == "NBB" && double.Parse(isFreq) < double.Parse(wsFreq))
        //            {
        //                vsg2.SetNBBWaveform(isPower, isFreq, IsRBOffset);
        //            }
        //            else if (mode == "OOBB")
        //            {
        //                vsg2.SetCWWaveform(isPower, isFreq);
        //            }
        //        }
        //        else
        //        {
        //            // Set power to vsg1
        //            vsg1.SetPower(wsPower);
        //            // Set power to vsg2
        //            vsg2.SetPower(isPower);
        //        }

        //        bbu.NEW_RXSENS(out throughput);
        //        tmpArr = throughput.Split(' ');
        //        if (setPort < 9)
        //        {
        //            TP = double.Parse(tmpArr[setPort - 1]);
        //        }
        //        else if (setPort >= 9 && setPort < 17)
        //        {
        //            TP = double.Parse(tmpArr[setPort - 9]);
        //        }
        //        else if (setPort >= 17 && setPort < 25)
        //        {
        //            TP = double.Parse(tmpArr[setPort - 17]);
        //        }
        //        else
        //        {
        //            TP = double.Parse(tmpArr[setPort - 25]);
        //        }
        //        string tmp1 = (double.Parse(wsPower) - double.Parse(setAtt)).ToString();
        //        string tmp2 = (double.Parse(isPower) - double.Parse(setAtt)).ToString();
        //        mainForm.LogText("LOG: Thoughtput = " + TP + "%" + " WS Power =" + tmp1 + " WS Power =" + tmp2);
        //        if (TP < 95) mainForm.LogText("LOG: Throughput < 95% => FAILED!");
        //        else mainForm.LogText("LOG: Throughput > 95% => PASSED!");
        //        mainForm.LogText("========================================");
        //        mainForm.csvRecord(mode, setPort.ToString(), wsFreq, tmp1, isFreq, tmp2, null, null, TP.ToString());
        //    }
        //    catch
        //    {
        //        mainForm.LogText("ERROR: Can not find throughput");
        //    }

        //}

    }
}