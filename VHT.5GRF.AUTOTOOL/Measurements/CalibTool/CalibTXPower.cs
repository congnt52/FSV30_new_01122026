using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace _5GAutoTool
{
    class CalibTXPower
    {
        public Form5GAT mainForm;
        public CalibTXPower(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        public void Reset()
        {
            sameMode = "";
        }
        // Tool calib
        string mode = "NRTM_11", sameMode = "";
        string powerPreCalib = "0";
        double lowRange, highRange, lowPower, highPower, gainLimit, lowGainLimit;
        int dfe = 1;
        public void calibTX(VSA vsa, BBU bbu, RRU rru, string port, string NRTM, string setAtt, string setFreq, string gainDefault, string powerExpected, out string powerMeas, out string rruReadingPower, out string gainTX)
        {
            rruReadingPower = "";
            gainTX = ""; 
            powerMeas = "";
            bool flagCalib = true;
            double rsPower;
            if (double.Parse(powerExpected) >= 44 && double.Parse(powerExpected) <= 47)
            {
                lowRange = 37000;
                gainLimit = 2000;
                lowGainLimit = 40000;

            }
            else if (double.Parse(powerExpected) >= 35 && double.Parse(powerExpected) <= 37)
            {
                lowRange = 30000;
                gainLimit = 2000;
                lowGainLimit = 40000;
            }
            else if (double.Parse(powerExpected) >= 37 && double.Parse(powerExpected) <= 40)
            {
                lowRange = 30000;
                gainLimit = 2000;
                lowGainLimit = 40000;
            }
            else 
            {
                lowRange = 30000;
                gainLimit = 2000;
                lowGainLimit = 40000;
            }
            highRange = double.Parse(powerExpected) * 1000;
            if (sameMode != mode)
            {
                vsa.LoadMeasurementSetup(NRTM, setFreq);
                vsa.SetParameter(setFreq, setAtt);
                bbu.Generate_NRTM(NRTM);
                VSAPower(bbu, vsa, port, double.Parse(gainDefault), out lowPower);
                if (lowPower <= ((double.Parse(powerExpected)*1000) + gainLimit - double.Parse(gainDefault)) || lowPower >= highRange)
                {
                    powerMeas = (lowPower / 1000).ToString();
                }
                else if (lowPower >= (lowRange - 1000) && lowPower <= (lowRange + 1000))
                {
                    bbu.CAL_RRU_PWR(port, "low", lowPower.ToString());
                    double highGain = double.Parse(gainDefault) - (highRange - lowPower);
                    VSAPower(bbu, vsa, port, highGain, out highPower);
                    while (true)
                    {
                        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                        Thread.Sleep(1);
                        if (highPower >= (highRange - 2000) && highPower <= highRange)
                        {
                            break;
                        }
                        else
                        {
                            highGain = highGain - (highRange - highPower);
                            if (highGain <= gainLimit || highGain >= lowGainLimit)
                            {
                                flagCalib = false;
                                break;
                            }
                            VSAPower(bbu, vsa, port, highGain, out highPower);
                        }
                    }
                    if (flagCalib)
                    {
                        bbu.CAL_RRU_PWR(port, "high", highPower.ToString());
                        Calib(bbu, vsa, port, lowRange.ToString(), highRange.ToString(), out powerMeas);
                    }
                    else
                    {
                        powerMeas = (highPower / 1000).ToString();
                    }
                }
                else
                {
                    double newGain = double.Parse(gainDefault);
                    while (true)
                    {
                        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                        Thread.Sleep(1);
                        newGain = newGain - (30000 - lowPower);
                        if (newGain <= gainLimit || newGain >= lowGainLimit)
                        {
                            flagCalib = false;
                            break;
                        }
                        if (lowPower >= (lowRange - 1000) && lowPower <= (lowRange + 1000))
                        {
                            break;
                        }
                        VSAPower(bbu, vsa, port, newGain, out lowPower);
                    }
                    if (flagCalib)
                    {
                        bbu.CAL_RRU_PWR(port, "low", lowPower.ToString());
                        double highGain = double.Parse(gainDefault) - (highRange - lowPower);
                        VSAPower(bbu, vsa, port, highGain, out highPower);
                        while (true)
                        {
                            if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                            Thread.Sleep(1);
                            if (highPower >= (highRange - 2000) && highPower <= highRange)
                            {
                                break;
                            }
                            else
                            {
                                highGain = highGain - (highRange - highPower);
                                if (highGain <= gainLimit || highGain >= lowGainLimit )
                                {
                                    flagCalib = false;
                                    break;
                                }
                                VSAPower(bbu, vsa, port, highGain, out highPower);
                            }
                        }
                        if (flagCalib)
                        {
                            bbu.CAL_RRU_PWR(port, "high", highPower.ToString());
                            Calib(bbu, vsa, port, lowRange.ToString(), highRange.ToString(), out powerMeas);
                        }
                        else
                        {
                            powerMeas = (highPower / 1000).ToString();
                        }
                    }
                    else
                    {
                        powerMeas = (lowPower / 1000).ToString();
                    }
                }
                sameMode = mode;
            }
            else
            {
                vsa.SetParameter(setFreq, setAtt);
                VSAPower(bbu, vsa, port, double.Parse(gainDefault), out lowPower);
                if (lowPower <= ((double.Parse(powerExpected) * 1000) + gainLimit - double.Parse(gainDefault)) || lowPower >= highRange)
                {
                    powerMeas = (lowPower / 1000).ToString();
                }
                else if (lowPower >= (lowRange - 1000) && lowPower <= (lowRange + 1000))
                {
                    bbu.CAL_RRU_PWR(port, "low", lowPower.ToString());
                    double highGain = double.Parse(gainDefault) - (highRange - lowPower);
                    VSAPower(bbu, vsa, port, highGain, out highPower);
                    while (true)
                    {
                        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                        Thread.Sleep(1);
                        if (highPower >= (highRange - 2000) && highPower <= highRange)
                        {
                            break;
                        }
                        else
                        {
                            highGain = highGain - (highRange - highPower);
                            if (highGain <= gainLimit || highGain >= lowGainLimit)
                            {
                                flagCalib = false;
                                break;
                            }
                            VSAPower(bbu, vsa, port, highGain, out highPower);
                        }
                    }
                    if (flagCalib)
                    {
                        bbu.CAL_RRU_PWR(port, "high", highPower.ToString());
                        Calib(bbu, vsa, port, lowRange.ToString(), highRange.ToString(), out powerMeas);
                    }
                    else
                    {
                        powerMeas = (highPower / 1000).ToString();
                    }
                }
                else
                {
                    double newGain = double.Parse(gainDefault);
                    while (true)
                    {
                        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                        Thread.Sleep(1);
                        newGain = newGain - (30000 - lowPower);
                        if (newGain <= gainLimit || newGain >= lowGainLimit)
                        {
                            flagCalib = false;
                            break;
                        }
                        if (lowPower >= (lowRange - 1000) && lowPower <= (lowRange + 1000))
                        {
                            break;
                        }
                        VSAPower(bbu, vsa, port, newGain, out lowPower);
                    }
                    if (flagCalib)
                    {
                        bbu.CAL_RRU_PWR(port, "low", lowPower.ToString());
                        double highGain = double.Parse(gainDefault) - (highRange - lowPower);
                        VSAPower(bbu, vsa, port, highGain, out highPower);
                        while (true)
                        {
                            if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                            Thread.Sleep(1);
                            if (highPower >= (highRange - 2000) && highPower <= highRange)
                            {
                                break;
                            }
                            else
                            {
                                highGain = highGain - (highRange - highPower);
                                if (highGain <= gainLimit || highGain >= lowGainLimit)
                                {
                                    flagCalib = false;
                                    break;
                                }
                                VSAPower(bbu, vsa, port, highGain,out highPower);
                            }
                        }
                        if (flagCalib)
                        {
                            bbu.CAL_RRU_PWR(port, "high", highPower.ToString());
                            Calib(bbu, vsa,port, lowRange.ToString(), highRange.ToString(), out powerMeas);
                        }
                        else
                        {
                            powerMeas = (highPower / 1000).ToString();
                        }
                    }
                    else
                    {
                        powerMeas = (lowPower / 1000).ToString();
                    }
                }
            }
        }
        public void VSAPower(BBU bbu, VSA vsa, string port, double gain, out double power)
        {
            bbu.CHG_TX_GAIN(port, gain.ToString());
            string tmp;
            vsa.AutoScale();
            System.Threading.Thread.Sleep(3000);
            vsa.OutputPowerMeasurement(int.Parse(port), bbu, out tmp);
            double.TryParse(tmp, out power);
            power = Math.Round(power,1) * 1000;
            Console.WriteLine(power);
        }
        public void Calib(BBU bbu, VSA vsa, string port, string lowRange, string highRange, out string powerMeas)
        {
            powerMeas = "";
            bbu.CLB_XADC(port);
            bbu.CALIB_RRU(port, lowRange, highRange);
            vsa.AutoScale();
            vsa.OutputPowerMeasurement(int.Parse(port), bbu, out powerMeas);
        }
    }
}
