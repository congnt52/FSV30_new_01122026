using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class VSG
    {
        public N5182B N5182b;
        public CMW100 cmw100;
        string instrumentVSG = "0";
        public Form5GAT mainForm;
        public VSG(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
            N5182b = new N5182B(mainForm);
            cmw100 = new CMW100(mainForm);
        }
        // Lua chon loai may VSG (Bat buoc)
        /*
            - N5182B : Agilent Technologies N5182B 
        */
        public void Instrument(string instrument)
        {
            instrumentVSG = instrument;
        }
        public void Instr(out string instrument)
        {
            instrument = instrumentVSG;
        }
        public void Connection(string IP, string Cmd, out string Manufacturer, out string Model, out string Serial)
        {
            Manufacturer = "ERROR";
            Model = "ERROR";
            Serial = "ERROR";
            if (instrumentVSG == "N5182B")
            {
                N5182b.Connection(IP, Cmd, out Manufacturer, out Model, out Serial);
            }
            else if (instrumentVSG == "CMW100")
            {
                cmw100.Connection(IP, Cmd, out Manufacturer, out Model, out Serial);
            }
            else
            {

            }
        }
        public void Disconnect()
        {
            if (instrumentVSG == "N5182B")
            {
                N5182b.Disconnect();
            }
            else if (instrumentVSG == "CMW100")
            {
                cmw100.Disconnect();
            }
        }
        public void SendCmd(string Cmd, out string respond)
        {
            respond = "";
            if (instrumentVSG == "N5182B")
            {
                N5182b.SendCmd(Cmd, out respond);
            }
            else if (instrumentVSG == "CMW100")
            {
                cmw100.SendCmd(Cmd, out respond);
            }
        }
        public void SetFreq(string freqSet)
        {
            if (instrumentVSG == "N5182B")
            {
                N5182b.SetFreq(freqSet);
            }
            else if (instrumentVSG == "CMW100")
            {
                cmw100.SetFreq(freqSet);
            }
        }
        public void SetPower(string powerSet)
        {

            if (instrumentVSG == "N5182B")
            {
                N5182b.SetPower(powerSet);
            }
            else if (instrumentVSG == "CMW100")
            {
                cmw100.SetPower(powerSet);
            }
        }
        /// <summary>
        /// Setup bài đo Reference sensitivity
        /// </summary>
        /// <param name="powerSet"></param>
        /// <param name="freqSet"></param>
        public void SetPsenWaveform(string powerSet, string freqSet)
        {
            if (instrumentVSG == "N5182B")
            {
                N5182b.MODOnOff(0);
                N5182b.RFOnOff(0);
                System.Threading.Thread.Sleep(1000);
                //N5182b.SetFreq(freqSet);                
                N5182b.LoadGFR1A15(freqSet);
                N5182b.SetPower(powerSet);

                System.Threading.Thread.Sleep(1000);
                N5182b.MODOnOff(1);
                N5182b.RFOnOff(1);
            }
            else if (instrumentVSG == "CMW100")
            {
                cmw100.LoadGFR1A15(freqSet);
                cmw100.SetFreq(freqSet);
                cmw100.SetPower(powerSet);
                System.Threading.Thread.Sleep(500);
                cmw100.RFOnOff("ON");
            }
        }

        public void SetPsenWaveform(string powerSet, string freqSet, string RBOffset)
        {
            if (instrumentVSG == "N5182B")
            {
                N5182b.MODOnOff(0);
                N5182b.RFOnOff(0);
                System.Threading.Thread.Sleep(1000);
                //N5182b.SetFreq(freqSet);                
                N5182b.LoadGFR1A15(freqSet, RBOffset);
                N5182b.SetPower(powerSet);

                System.Threading.Thread.Sleep(1000);
                N5182b.MODOnOff(1);
                N5182b.RFOnOff(1);
            }
            else if (instrumentVSG == "CMW100")
            {
                cmw100.LoadGFR1A15(freqSet);
                cmw100.SetFreq(freqSet);
                cmw100.SetPower(powerSet);
                System.Threading.Thread.Sleep(500);
                cmw100.RFOnOff("ON");
            }
        }
        // TODO: Load test vector Dynamic Range
        public void SetDRWaveform(string powerSet, string freqSet)
        {
            if (instrumentVSG == "N5182B")
            {
                N5182b.MODOnOff(0);
                N5182b.RFOnOff(0);
                System.Threading.Thread.Sleep(500);
                N5182b.LoadGRFA25(freqSet);
                N5182b.SetPower(powerSet);
                System.Threading.Thread.Sleep(500);
                N5182b.MODOnOff(1);
                N5182b.RFOnOff(1);
            }
            else if (instrumentVSG == "CMW100")
            {
                mainForm.LogText($"CMW100 not supported");
            }
        }

        public void SetDRWaveform(string powerSet, string freqSet, string RBOffset)
        {
            if (instrumentVSG == "N5182B")
            {
                N5182b.MODOnOff(0);
                N5182b.RFOnOff(0);
                System.Threading.Thread.Sleep(500);
                N5182b.LoadGRFA25(freqSet, RBOffset);
                N5182b.SetPower(powerSet);
                System.Threading.Thread.Sleep(500);
                N5182b.MODOnOff(1);
                N5182b.RFOnOff(1);
            }
            else if (instrumentVSG == "CMW100")
            {
                mainForm.LogText($"CMW100 not supported");
            }
        }
        // Load test vector In-channel selectivity
        public void SetICSWaveform(string powerSet, string freqSet, string RBOffset)
        {
            N5182b.MODOnOff(0);
            N5182b.RFOnOff(0);
            System.Threading.Thread.Sleep(500);
            N5182b.SetICSInterferenceSignal(freqSet, RBOffset);
            N5182b.SetFreq(freqSet);
            N5182b.SetPower(powerSet);
            System.Threading.Thread.Sleep(500);
            N5182b.MODOnOff(1);
            N5182b.RFOnOff(1);
        }
        // Load test vector Adjacent Channel Selectivity
        public void SetACSWaveform(string powerSet, string freqSet)
        {
            N5182b.MODOnOff(0);
            N5182b.RFOnOff(0);
            System.Threading.Thread.Sleep(500);
            N5182b.SetACSInterferenceSignal(freqSet);
            N5182b.SetPower(powerSet);
            System.Threading.Thread.Sleep(500);
            N5182b.MODOnOff(1);
            N5182b.RFOnOff(1);
        }
        // Load test vector inband blocking
        public void SetIBBWaveform(string powerSet, string freqSet)
        {
            N5182b.MODOnOff(0);
            N5182b.RFOnOff(0);
            System.Threading.Thread.Sleep(500);
            N5182b.InbandBlockingSignal(freqSet);            
            N5182b.SetPower(powerSet);
            System.Threading.Thread.Sleep(500);
            N5182b.MODOnOff(1);
            N5182b.RFOnOff(1);
        }
        public void SetNBBWaveform(string powerSet, string freqSet, string RBOffset)
        {
            N5182b.MODOnOff(0);
            N5182b.RFOnOff(0);
            System.Threading.Thread.Sleep(500);
            N5182b.NarrowbandBlockingSignal(freqSet, RBOffset);
            N5182b.SetFreq(freqSet);
            N5182b.SetPower(powerSet);
            System.Threading.Thread.Sleep(500);
            N5182b.MODOnOff(1);
            N5182b.RFOnOff(1);
        }
        public void SetCWWaveform(string powerSet, string freqSet)
        {
            N5182b.MODOnOff(0);
            N5182b.RFOnOff(0);
            System.Threading.Thread.Sleep(500);
            //N5182b.CWSignal();
            N5182b.SetFreq(freqSet);
            N5182b.SetPower(powerSet);
            System.Threading.Thread.Sleep(500);
            N5182b.MODOnOff(0);
            N5182b.RFOnOff(1);
        }


        public void SetGeneralIMDWaveform(string powerSet, string freqSet)
        {
            N5182b.MODOnOff(0);
            N5182b.RFOnOff(0);
            System.Threading.Thread.Sleep(500);
            N5182b.GeneralIMDSignal();
            N5182b.SetFreq(freqSet);
            N5182b.SetPower(powerSet);
            System.Threading.Thread.Sleep(500);
            N5182b.MODOnOff(1);
            N5182b.RFOnOff(1);
        }

        public void SetNBUpperIMDWaveform(string powerSet, string freqSet)
        {
            //N5182b.MODOnOff(0);
            //N5182b.RFOnOff(0);
            //System.Threading.Thread.Sleep(500);
            //N5182b.NarrowBandUpperIMDSignal();
            //N5182b.SetFreq(freqSet);
            //N5182b.SetPower(powerSet);
            //System.Threading.Thread.Sleep(500);
            //N5182b.MODOnOff(1);
            //N5182b.RFOnOff(1);
        }

        public void SetNBLowerIMDWaveform(string powerSet, string freqSet)
        {
            //N5182b.MODOnOff(0);
            //N5182b.RFOnOff(0);
            //System.Threading.Thread.Sleep(500);
            //N5182b.NarrowBandLowerIMDSignal();
            //N5182b.SetFreq(freqSet);
            //N5182b.SetPower(powerSet);
            //System.Threading.Thread.Sleep(500);
            //N5182b.MODOnOff(1);
            //N5182b.RFOnOff(1);
        }
        // tin hieu TX IMD 10Mhz
        public void SetTXIMDWaveform(string powerSet, string freqSet)
        {
            //N5182b.MODOnOff(0);
            //N5182b.RFOnOff(0);
            //System.Threading.Thread.Sleep(500);
            //N5182b.TXIMDSignal();
            N5182b.SetFreq(freqSet);
            //N5182b.SetPower(powerSet);
            //System.Threading.Thread.Sleep(500);
            //N5182b.MODOnOff(1);
            //N5182b.RFOnOff(1);
        }

        public void SetNRTM11FDD(string powerSet, string freqSet)
        {


            if (instrumentVSG == "N5182B")
            {
                N5182b.MODOnOff(0);
                N5182b.RFOnOff(0);
                System.Threading.Thread.Sleep(500);
                N5182b.FR1_NRTM11_FDD(freqSet);
                //N5182b.SetFreq(freqSet);
                N5182b.SetPower(powerSet);
                System.Threading.Thread.Sleep(500);
                N5182b.MODOnOff(1);
                N5182b.RFOnOff(1);
            }
            else if (instrumentVSG == "CMW100")
            {
                cmw100.FR1_NRTM11_FDD();
                cmw100.SetFreq(freqSet);
                cmw100.SetPower(powerSet);
                System.Threading.Thread.Sleep(500);
                cmw100.RFOnOff("ON");
            }
        }

        public void OffSignal()
        {
            N5182b.MODOnOff(0);
            N5182b.RFOnOff(0);
        }

        public void OnSignal()
        {
            N5182b.MODOnOff(1);
            N5182b.RFOnOff(1);
        }
    }
}
