using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class _5GOnOffPower
    {
        public Form5GAT mainForm;
        public _5GOnOffPower(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "", sameMode = "";
        public void Reset()
        {
            sameMode = "";
        }
        double[] tmp = new double [14];
        public void OnOffPowerMeasurement(VSA vsa, BBU bbu, string NRTM, int port,string setAtt, string setFreq, out string OffPower, out string TransPeriod)
        {
            OffPower = "ERROR";
            TransPeriod = "ERROR";
            Mode = "ONOFFPower_100MHz_3D";
            try
            {
                if (Mode == sameMode)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(3000);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.OnOffMeasurement(Mode, NRTM, out OffPower, out TransPeriod, port);

                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    vsa.LoadMeasurementSetup("ONOFFPower_100Mhz_3D", setFreq);
                    bbu.Generate_NRTM(NRTM);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.OnOffMeasurement(Mode, NRTM, out OffPower, out TransPeriod, port);
                    sameMode = Mode;
                }
            }
            catch
            {
                Console.WriteLine("ON/OFF Power Measurement: FAIL");
            }
        }
    }
}
