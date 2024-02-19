using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class _5GEVMFreqErr
    {
        public Form5GAT mainForm;
        public _5GEVMFreqErr(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        string[] EVM = new string[13];
        string oldNRTM = "";
        public void Reset()
        {
            oldNRTM = "";
        }
        public void EVMFreqErrMeasurement(VSA vsa, BBU bbu, string NRTM, string setAtt, int port, string setFreq, string setPower, string setBW, out string [] evm , out string freqErrMeas)
        {
            freqErrMeas = "ERROR";
            EVM[0] = "ERROR";
            EVM[1] = "ERROR";
            EVM[2] = "ERROR";
            EVM[3] = "ERROR";
            EVM[4] = "ERROR";
            EVM[5] = "ERROR";
            EVM[6] = "ERROR";
            EVM[7] = "ERROR";
            EVM[8] = "ERROR";
            EVM[9] = "ERROR";
            EVM[10] = "ERROR";
            EVM[11] = "ERROR";
            EVM[12] = "ERROR";
            evm = EVM;         
            try
            {
                if (NRTM == oldNRTM)
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(3000);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.EVMFreqErrMeasurement(port, NRTM, out evm , out freqErrMeas); //Setup VSA do EVM
                }
                else
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(1);
                    vsa.LoadMeasurementSetup(NRTM, setFreq);
                    bbu.Generate_NRTM(NRTM);
                    vsa.SetParameter(setFreq, setAtt);
                    vsa.AutoScale();
                    //===19.2.2024 change VSA to single mode ===
                    vsa.SingleSweepOnOff(0);
                    //++++++++++++++++++++++++++++++++++++++++++
                    vsa.EVMFreqErrMeasurement(port, NRTM, out evm, out freqErrMeas ); //Setup VSA do EVM                    
                    oldNRTM = NRTM;
                }               
            }
            catch
            {
                Console.WriteLine("EVM/ Frequency Error Measurement: FAIL");
            }
                                   
        }
    }
}
