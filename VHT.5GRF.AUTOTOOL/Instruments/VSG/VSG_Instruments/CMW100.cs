using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace _5GAutoTool
{
    public class CMW100
    {
        Ivi.Visa.Interop.ResourceManager rm = new Ivi.Visa.Interop.ResourceManager();
        Ivi.Visa.Interop.FormattedIO488 cmw100 = new Ivi.Visa.Interop.FormattedIO488();
        public Form5GAT mainForm;
        public string Alias;
        public CMW100(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        object[] tmp;
        public void Connection(string IP, string Cmd, out string Manufacturer, out string Model, out string Serial)
        {
            Manufacturer = "ERROR";
            Model = "ERROR";
            Serial = "ERROR";
            try
            {
                cmw100.IO = (Ivi.Visa.Interop.IMessage)rm.Open("TCPIP::" + IP + "::INSTR", Ivi.Visa.Interop.AccessMode.NO_LOCK, 5, " ");
                cmw100.WriteString(Cmd, true);
                cmw100.IO.Timeout = 2000;
                tmp = (object[])cmw100.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                Manufacturer = tmp[0].ToString();
                Model = tmp[1].ToString();
                Serial = tmp[2].ToString();
                if (tmp[1].ToString() == "CMW")
                {
                    mainForm.LogText("CMW100: Connected IP: " + IP);
                }
                else
                {
                    mainForm.LogText("ERROR: CMW100 Connection fail");
                }
                Thread.Sleep(500);
                cmw100.WriteString("*RST;", true);
                cmw100.WriteString("*CLS;", true); // *CLS; *OPC?
            }
            catch (Exception e)
            {
                mainForm.LogText("ERROR: CMW100" + e.Message);
            }
        }
        public void Disconnect()
        {
            try
            {
                if (cmw100 != null)
                {
                    cmw100.IO.Close();
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }

        }
        public void SendCmd(string Cmd, out string respond)
        {
            respond = null;
            try
            {
                cmw100.WriteString(Cmd, true);
                object[] tmp;
                tmp = (object[])cmw100.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                for (int i = 0; i < tmp.GetLength(0); i++)
                {
                    respond += tmp[i].ToString();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("N5182B connect: fail");
            }
        }
        public void SetFreq(string freqSet)
        {
            try
            {
                cmw100.WriteString("SOUR:GPRF:GEN:RFS:FREQ " + freqSet, true);
                mainForm.LogText("CMW100 frequency: " + freqSet);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }
        public void SetPower(string setPower)
        {
            try
            {
                cmw100.WriteString("SOUR:GPRF:GEN:RFS:LEV " + setPower, true);
                mainForm.LogText("CMW100 power level: " + setPower);
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }
        public void LoadGFR1A15(string freq)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                cmw100.WriteString("MMEM:RCL 'C:/ProgramData/Rohde-Schwarz/CMW/Data/Save/FRC-A1-5-51rb_7d_" + freq.Substring(0, 4) + "MHz.dfl'");
                mainForm.LogText("CMW Recell File: FRC-A1-5-51rb_7d_" + freq.Substring(0, 4) + "MHz.dfl'");
            }
            catch
            {
                mainForm.LogText("ERROR: CMW100 can not load file");
            }
        }
        // Tín hiệu nhiêu AWGN signal
        public void SetAWGNSignal()
        {
            try
            {

            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }
        }
        // Tín hiệu nhiêu ICS DFT-s-OFDM NR signal, SCS 30 kHz,50 RB
        public void SetICSInterferenceSignal()
        {
            try
            {

            }
            catch (Exception e)
            {

            }
        }

        public void SetACSInterferenceSignal()
        {
            try
            {

            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }
        }
        // Inband Blocking signal OFDM 100RB - SCS 15Khz
        public void InbandBlockingSignal()
        {
            try
            {

            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }
        }


        public void NarrowbandLowerBlockingSignal()
        {
            try
            {

            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }
        }
        // NarrowBand Blocking Signal Upper edger OFDM 1RB 15kHz QPSK upper edge
        public void NarrowbandUpperBlockingSignal()
        {
            try
            {

            }
            catch (Exception)
            {

            }
        }
        // Phat song sin
        public void CWSignal()
        {
            try
            {

            }
            catch (Exception)
            {

            }
        }

        // phát tín hiệu General IMD
        public void GeneralIMDSignal()
        {
            try
            {

            }
            catch (Exception)
            {

            }

        }

        // phát tín hiệu Narrowband IMD upper edger
        public void NarrowBandUpperIMDSignal()
        {
            try
            {

            }
            catch (Exception)
            {

            }

        }

        // phát tín hiệu Narrowband IMD lower edger
        public void NarrowBandLowerIMDSignal()
        {
            try
            {

            }
            catch (Exception)
            {

            }
        }

        // phat tin hieu TX IMD NRTM1.1 BW 10Mhz 
        public void TXIMDSignal()
        {
            try
            {


            }
            catch (Exception)
            {

            }
        }

        public void FR1_NRTM11_FDD()
        {
            try
            {
                cmw100.WriteString("MMEM:RCL 'C:/ProgramData/Rohde-Schwarz/CMW/Data/Save/FRT_TM1.1_FDD.dfl'", true);
                Console.WriteLine("CMW Recell File: FRT_TM1.1_FDD.dfl");
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }


        }
        public void RFOnOff(string ON_OFF)
        {
            try
            {
                cmw100.WriteString("SOURce:GPRF:GEN:STAT " + ON_OFF + "; *OPC?", true);
                tmp = (object[])cmw100.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                mainForm.LogText("CMW100 RF State: " + ON_OFF + " " + tmp[0].ToString());

            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }

        public void MODOnOff(int ON_OFF)
        {

        }
    }
}