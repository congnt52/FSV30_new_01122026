using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class CalibRX
    {
        public Form5GAT mainForm;
        public CalibRX(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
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

        // TODO: CalibRx function to calibrate Rx gain
        public void Calibrx(BBU bbu, RFSwitch sw1, RFSwitch sw2, RFSwitch sw3, VSG vsg1, string freqSet, string power, out double rxDeviation, out bool flagrx)
        {
            double[] RXpower = new double[32];
            string respond = null;
            bool flagStart = false;
            bool flag = true;
            flagrx = true;
            rxDeviation = 0;
            double rxPowerMean = 0;
            double rxMinPower = 0;
            for (int i = 0; i < 32; i++)
            {
                bbu.CHG_RX_GAIN(i.ToString(), "0");
            }
            bbu.StartRXCalib(out flagStart);
            vsg1.SetNRTM11FDD("-30", freqSet);
            while (flag)
            {
                if (flagStart)
                {
                    for (int i = 0; i < 32; i++)
                    {
                        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                        System.Threading.Thread.Sleep(1);
                        if (i == 0) { bbu.Switch("1"); }
                        else if (i == 8) { bbu.Switch("3"); }
                        else if (i == 16) { bbu.Switch("4"); }
                        else if (i == 24) { bbu.Switch("2"); }
                        if (i < 16)
                        {
                            sw1.SetSwitch("A2", "N1", out respond);
                            // Su dung rfSwitch 2 do tu Tx1 - Tx16
                            sw2.SetSwitch("A1", "N" + (i + 1), out respond);
                        }
                        else
                        {
                            sw1.SetSwitch("A2", "N2", out respond);
                            // Su dung rfSwtich 3 do tu Tx17 - Tx32
                            sw3.SetSwitch("A1", "N" + (i - 15), out respond);
                        }
                        System.Threading.Thread.Sleep(3000);
                        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                        bbu.SampleRXCalib((i + 1), out rxPowerMean);
                    }
                    bbu.FinishRXCalib(out rxMinPower);
                    if (rxMinPower > (-50))
                    {
                        for (int i = 0; i < 32; i++)
                        {
                            if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                            System.Threading.Thread.Sleep(1);
                            if (i == 0) { bbu.Switch("1"); }
                            else if (i == 8) { bbu.Switch("3"); }
                            else if (i == 16) { bbu.Switch("4"); }
                            else if (i == 24) { bbu.Switch("2"); }
                            if (i < 16)
                            {
                                sw1.SetSwitch("A2", "N1", out respond);
                                // Su dung rfSwitch 2 do tu Tx1 - Tx16
                                sw2.SetSwitch("A1", "N" + (i + 1), out respond);
                            }
                            else
                            {
                                sw1.SetSwitch("A2", "N2", out respond);
                                // Su dung rfSwtich 3 do tu Tx17 - Tx32
                                sw3.SetSwitch("A1", "N" + (i - 15), out respond);
                            }
                            System.Threading.Thread.Sleep(2000);
                            if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                            bbu.SampleRXCalib((i + 1), out rxPowerMean);
                            mainForm.LogText("RSSI : Port" + (i + 1) + ": " + rxPowerMean + "dbfs");
                            RXpower[i] = rxPowerMean;
                        }
                        rxDeviation = Math.Round(Math.Abs(RXpower.Max() - RXpower.Min()), 2);
                        mainForm.LogText("Do lech RX Power: " + RXpower.Max() + " - " + RXpower.Min() + " = " + rxDeviation + "dB");
                        flag = false;
                        flagrx = true;
                    }
                    else
                    {
                        flag = false;
                        flagrx = false;
                    }
                }
                else
                {
                    flag = false;
                    flagrx = false;
                }
            }
        }
    }
}
