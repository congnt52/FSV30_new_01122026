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
        string[] tmpArr = new string[4];
        //TODO: Define Measurement function for SEN and DYN items
        // Parameters
        // vsg1 
        // bbu
        // mode: "SEN", "DYN"
        //

        public void Measurement(VSG vsg1, BBU bbu, string mode, int repeatNumber, string spec, double step, string setAtt, int setPort, string setPower, string setFreq, out double TP)
        {                      
            TP = 0;
            double tmpPower = double.Parse(setPower);
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                Thread.Sleep(1);

                // Phat tin hieu mong muon tai vsg
                if (setPort == 1)
                {
                    if (mode == "SEN")
                    {
                        vsg1.SetPsenWaveform(setPower, setFreq);
                    }
                    else if (mode == "DR")
                    {
                        vsg1.SetDRWaveform(setPower, setFreq);
                    }
                }
                else
                {
                    vsg1.SetPower(setPower);
                }

                mainForm.LogText($"DEBUG: Gia tri step = {step} dB.");
                if (step > 0.0) // Do throughput theo step
                {
                    GetThroughput(bbu, mode, setPort, out TP);
                    if ((TP >= 95.0) && (TP <= 100.0)) // TP > 95% thi giam cong suat
                    {
                        // Thuc hien giam cong suat WS cho den khi TP < 95%
                        do
                        {
                            tmpPower -= step;
                            vsg1.SetPower(tmpPower.ToString());
                            Thread.Sleep(2000);
                            GetThroughput(bbu, mode, setPort, out TP);
                            mainForm.LogText($"LOG: Throughput is {TP}% at {tmpPower + double.Parse(setAtt)} dBm.");
                            if (TP < 95) mainForm.LogText("LOG: Throughput < 95% => FAILED!");
                            else mainForm.LogText("LOG: Throughput > 95% => PASSED!");
                            mainForm.LogText("========================================");
                        }
                        while (TP >= 95.0);
                        mainForm.LogText($"LOG: Ket thuc qua trinh do REF SEN:");
                        tmpPower += step; // Tang cong suat WS tai diem truoc do
                        GetThroughputNtime(bbu, mode, setPort, repeatNumber, out TP);

                    }
                    else if ((TP >= 50.0) && (TP < 95.0))// 50 <= TP < 95% thi tang cong suat
                    {
                        // Thuc hien tang cong suat WS cho den khi TP < 95%
                        do
                        {
                            tmpPower += step;
                            vsg1.SetPower(tmpPower.ToString());
                            Thread.Sleep(2000);
                            GetThroughput(bbu, mode, setPort, out TP);
                        }
                        while (TP < 95.0);
                        mainForm.LogText($"LOG: Ket thuc qua trinh do REF SEN:");
                        tmpPower -= step; // Giam cong suat WS tai diem truoc do
                        GetThroughputNtime(bbu, mode, setPort, repeatNumber, out TP);
                    }
                }
                else // Do throughput tai 1 diem dat
                {
                    GetThroughput(bbu, mode, setPort, out TP);
                }
                string tmp1 = (tmpPower - double.Parse(setAtt)).ToString();
                mainForm.LogText("LOG: Thoughtput = " + TP + "%" + " Power =" + tmp1);
                if (TP < 95) mainForm.LogText("LOG: Throughput < 95% => FAILED!");
                else mainForm.LogText("LOG: Throughput > 95% => PASSED!");
                mainForm.LogText("========================================");
                mainForm.csvRecord(mode, setPort.ToString(), setFreq, tmp1, null, null, null, null, TP.ToString());
            }
            catch( Exception ex)
            {
                mainForm.LogText(ex.Message );
            }
        }

        // TODO: GetThroughput 
        public void GetThroughput(BBU bbu, string mode, int setPort, out double TP)
        {
            string throughput = "";
            TP = 0;
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                if (mode == "SEN")
                {
                    bbu.NEW_RXSENS(out throughput);
                }
                else if (mode == "DR")
                {
                    bbu.NEW_RXDYN(out throughput);
                }

                tmpArr = throughput.Split(' ');

                if (setPort < 9)
                {
                    TP = double.Parse(tmpArr[setPort - 1]);
                }
                else if (setPort >= 9 && setPort < 17)
                {
                    TP = double.Parse(tmpArr[setPort - 9]);
                }
                else if (setPort >= 17 && setPort < 25)
                {
                    TP = double.Parse(tmpArr[setPort - 17]);
                }
                else
                {
                    TP = double.Parse(tmpArr[setPort - 25]);
                }
            }
            catch (Exception ex)
            {
                mainForm.LogText($"ERROR: Can't get throughput. {ex.Message}");
                throw;
            }
        }

        // TODO: Get throughput many times
        public void GetThroughputNtime(BBU bbu, string mode, int setPort, int repeatNumber, out double TP)
        {
            TP = 0;
            double tmpTP, minTP = 100.0; // 100%
            int iCount = 0;
            try
            {
                mainForm.LogText($"LOG: Get throughput in {repeatNumber} times");
                for(;iCount < repeatNumber; iCount++)
                {
                    GetThroughput(bbu, mode, setPort, out tmpTP);
                    mainForm.LogText($"Throughput in {iCount + 1} times: {tmpTP}%");
                    // Find the lowest throughput in N times
                    if (minTP > tmpTP) 
                    { 
                        minTP = tmpTP;
                    }
                }
                mainForm.LogText($"LOG: Minimum throughput in {repeatNumber} times: {minTP}%");
                TP = minTP;
            }
            catch (Exception ex)
            {
                mainForm.LogText($"ERROR: Can't get throughput. {ex.Message}");
                throw;
            }
        }

        // TODO: Khao sat dac tinh do nhay SEN/DYN tuyen thu
        // Cong suat đặt bằng PowerSpecification = -95.6 dBm (SEN), -69.1 dBm (DYN)
        // Voi step = 0.1 dB, doc gia tri thong luong
        // Vong lặp chỉ dừng lại đến khi thông lượng đạt giá trị bằng 0%
        public void InvestigateReciver5GCharacteristic(VSG vsg1, BBU bbu, string mode, double step, string setAtt, int setPort, string setPower, string setFreq, out double TP)
        {
            TP = 0.0;
            bool flagStopProcess = false;
            double tmpPower = double.Parse(setPower);
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                // Phat tin hieu mong muon tai vsg theo gia tri dăt
                if (setPort == 1)
                {
                    if (mode == "SEN")
                    {
                        vsg1.SetPsenWaveform(setPower, setFreq);
                    }
                    else if (mode == "DR")
                    {
                        vsg1.SetDRWaveform(setPower, setFreq);
                    }
                }
                else
                {
                    vsg1.SetPower(setPower);
                }

                while (!flagStopProcess)
                {
                    GetThroughput(bbu, mode, setPort, out TP);
                    mainForm.LogText($"INFO: Throughput in {mode} is: {TP}% at {tmpPower - double.Parse(setAtt)} dBm.");
                    mainForm.LogText("====================================================");
                    if (TP > 0.0)
                    {
                        // flagStopProcess = true;
                        tmpPower -= step;
                        mainForm.LogText($"INFO: Change power to {tmpPower - double.Parse(setAtt)} dBm with step {step} dB");
                        vsg1.SetPower(tmpPower.ToString());
                    }   
                    else
                    {
                        // Stop process and change other port
                        mainForm.LogText($"INFOR: Investigating process is stopped at {tmpPower} dBm.");
                        flagStopProcess = true;                        
                    }
                    mainForm.csvRecord(mode, setPort.ToString(), setFreq, tmpPower.ToString(), null, null, null, null, TP.ToString());                    
                }
            }
            catch (Exception)
            {

                throw;
            }
        }
    }
}