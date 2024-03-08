using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;

namespace _5GAutoTool
{
    class _5GIMDACLR
    {
        public Form5GAT mainForm;
        public _5GIMDACLR(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "", sameMode = "";
        public void Reset()
        {
            sameMode = "";
        }
        string[] tmp = new string[2];
        string vsgFreq;
        public void IMDACLRMeasurement(VSA vsa, VSG vsg1, BBU bbu, int port, string NRTM, string setAtt, string setFreq, string setBW, string offSet, string isPower, out double IMDACLR)
        {
            Mode = NRTM;
            IMDACLR = 0;
            try
            {
                if (double.Parse(offSet) > 0)
                {
                    vsgFreq = Convert.ToString((double.Parse(setFreq)) + (double.Parse(setBW)) * 500000 + (double.Parse(offSet)) * 1000000);
                }
                else
                {
                    vsgFreq = Convert.ToString((double.Parse(setFreq)) - (double.Parse(setBW)) * 500000 + (double.Parse(offSet)) * 1000000);
                }
                if (Mode == sameMode)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    Thread.Sleep(1);
                    vsg1.SetTXIMDWaveform(isPower, vsgFreq);
                    vsa.LoadIMDSetup(offSet, "ACLR", setFreq);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.IMDACLRMeasurement(offSet, out IMDACLR, NRTM, port);
                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    Thread.Sleep(1);
                    vsg1.SetTXIMDWaveform(isPower, vsgFreq);
                    vsa.LoadIMDSetup(offSet, "ACLR", setFreq);
                    vsa.SetParameter(setFreq, setAtt);
                    bbu.Generate_NRTM(NRTM);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.IMDACLRMeasurement(offSet, out IMDACLR, NRTM, port);
                    sameMode = Mode;
                }
            }
            catch
            {
                Console.WriteLine("ACLR Measurement: FAIL");
            }
        }

        public void IntraACLRMeasurement(VSA vsa, VSG vsg1, BBU bbu, string NRTM, string setAtt, int port, string setFreq, string setPower, 
            string setBW, string isPower, ref double intraACLR)
        {
            Mode = "ACLR_" + NRTM + "_" + setBW + "MHz_TDD";
            try
            {
                if (Mode == sameMode)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(3000);
                    vsg1.SetNRTM11FDD(isPower, setFreq);
                    vsa.LoadMeasurementSetup("ACLR_100Mhz_TDD", setFreq);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.ACLRPowerMeasurement(port, NRTM, ref intraACLR, "INTRAACLR");

                }
                else
                {

                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    vsg1.SetNRTM11FDD(isPower, setFreq);
                    vsa.LoadMeasurementSetup("ACLR", setFreq);
                    bbu.Generate_NRTM(NRTM);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.ACLRPowerMeasurement(port, NRTM, ref intraACLR, "INTRAACLR");
                    sameMode = Mode;
                }
            }
            catch
            {
                Console.WriteLine("ACLR Measurement: FAIL");
            }
        }
    }
}
