using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class _5GSpur
    {
        public Form5GAT mainForm;
        public _5GSpur(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string Mode = "", sameMode = "";
        public void Reset()
        {
            sameMode = "";
        }
        double[] tmp = new double[5];
        public void SpurMeasurement(VSA vsa, BBU bbu, string NRTM, string setAtt, string setFreq, string setBW, out double[] spur)
        {
            spur = tmp;
            Mode = "Spur_" + setBW + "MHz_TDD";
            try
            {
                if (Mode == sameMode)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.SpurMeasurement(setAtt, setFreq, out spur);
                }
                else
                {
                    bbu.Generate_NRTM(NRTM);
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    vsa.LoadMeasurementSetup(Mode, setFreq);
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.SpurMeasurement(setAtt, setFreq,  out spur);
                    sameMode = Mode;
                }
            }
            catch
            {
                Console.WriteLine("SEM Measurement: FAIL");
            }
        }
    }
}
