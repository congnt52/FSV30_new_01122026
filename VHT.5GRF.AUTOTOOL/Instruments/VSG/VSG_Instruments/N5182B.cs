using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class N5182B
    {
        public Form5GAT mainForm;
        public N5182B(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        Ivi.Visa.Interop.ResourceManager rm = new Ivi.Visa.Interop.ResourceManager();
        Ivi.Visa.Interop.FormattedIO488 N5182b = new Ivi.Visa.Interop.FormattedIO488();
        public void Connection(string IP, string Cmd, out string Manufacturer, out string Model, out string Serial)
        {
            Manufacturer = "ERROR";
            Model = "ERROR";
            Serial = "ERROR";
            try
            {
                N5182b.IO = (Ivi.Visa.Interop.IMessage)rm.Open("TCPIP::" + IP + "::INSTR", Ivi.Visa.Interop.AccessMode.NO_LOCK, 5, " ");
                N5182b.IO.Timeout = 3000;
                N5182b.WriteString(Cmd, true);
                System.Threading.Thread.Sleep(100);
                object[] tmp;
                tmp = (object[])N5182b.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                Manufacturer = tmp[0].ToString();
                Model = tmp[1].ToString();
                Serial = tmp[2].ToString();
                if (tmp[0].ToString() == "Agilent Technologies")
                {
                    mainForm.LogText("N5182B: Connected IP: " + IP);
                    N5182b.WriteString("*RST; *OPC?", true);
                    N5182b.WriteString("*CLS; *OPC?", true);
                    N5182b.WriteString("RAD:ARB:RSC 50");
                }
                else
                {
                    mainForm.LogText("ERROR: N5182B Connection fail");
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B Connection fail");
            }
        }
        public void Disconnect()
        {
            try
            {
                if (N5182b != null)
                {
                    N5182b.IO.Close();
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
                N5182b.WriteString(Cmd, true);
                object[] tmp;
                tmp = (object[])N5182b.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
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
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString("FREQ " + freqSet + "Hz", true);
                mainForm.LogText("N5182B frequency: " + freqSet);
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B setup frequency fail");
            }
        }
        public void SetPower(string setPower)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":POW " + setPower + "DBM", true);
                mainForm.LogText("N5182B setup power: " + setPower + "dBm");
            }
            catch (Exception)
            {
                mainForm.LogText("N5182B setup power: Fail");
            }
        }
        public void LoadGFR1A15(string freq)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "FRC-A1-5-51RB_7D_"+ (double.Parse(freq)/1000000000).ToString() + "GHZ.WFM" + "\"");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
                mainForm.LogText("N5182B: Load file: FRC-A1-5-51RB_7D_"+ (double.Parse(freq)/1000000000).ToString() + "GHZ.WFM" + "\"");
            }
            catch
            {
                mainForm.LogText("ERROR: N5182B can not load file");
            }
        }
        // Tín hiệu nhiêu AWGN signal
        public void SetAWGNSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "FRC-A2-5-51rb_DDDSU.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: FRC-A2-5-51rb_DDDSU.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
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
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "ICS_DFT-s-OFDM_50rb_30kHz_16QAM.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: ICS_DFT-s-OFDM_50rb_30kHz_16QAM.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }
        }

        public void SetACSInterferenceSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                //System.Threading.Thread.Sleep(1000);
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "ACS_DFT-s-OFDM_100rb_15kHz_QPSK.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: ACS_DFT-s-OFDM_100rb_15kHz_QPSK.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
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
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                //System.Threading.Thread.Sleep(1000);
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "INB_DFT-s-OFDM_100rb_15kHz_QPSK.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: INB_DFT-s-OFDM_100rb_15kHz_QPSK.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }
        }

        // NarrowBand Blocking Signal Lower edger OFDM 1RB 15kHz QPSK lower edge
        public void NarrowbandLowerBlockingSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                //System.Threading.Thread.Sleep(1000);
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "NAB_DFT-s-OFDM_1rb_15kHz_QPSK_lower_edge.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: NAB_DFT-s-OFDM_1rb_15kHz_QPSK_lower_edge.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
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
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "NAB_DFT-s-OFDM_1rb_15kHz_QPSK_upper_edge.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: NNAB_DFT-s-OFDM_1rb_15kHz_QPSK_upper_edge.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }
        }
        // Phat song sin
        public void CWSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "SINE_TEST_WFM" + "\"");
                mainForm.LogText("N5182B: Load file: SINE_TEST_WFM");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }
        }

        // phát tín hiệu General IMD
        public void GeneralIMDSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "IMD_Gen_DFT-s-OFDM_50rb_30kHz_QPSK.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: IMD_Gen_DFT-s-OFDM_50rb_30kHz_QPSK.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }

        }

        // phát tín hiệu Narrowband IMD upper edger
        public void NarrowBandUpperIMDSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "IMD_Nar_DFT-s-OFDM_1rb_30kHz_QPSK_upper_edge.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: IMD_Nar_DFT-s-OFDM_1rb_30kHz_QPSK_upper_edge.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }

        }

        // phát tín hiệu Narrowband IMD lower edger
        public void NarrowBandLowerIMDSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "IMD_Nar_DFT-s-OFDM_1rb_30kHz_QPSK_lower_edge.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: IMD_Nar_DFT -s-OFDM_1rb_30kHz_QPSK_lower_edge.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }
        }

        // phat tin hieu TX IMD NRTM1.1 BW 10Mhz 
        public void TXIMDSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "TX_IMD_10Mhz.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: TX_IMD_10Mhz.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");

            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }
        }

        public void FR1_NRTM11_FDD()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "FRT_TM1.1_FDD.wfm" + "\"");
                mainForm.LogText("N5182B: Load file: FRT_TM1.1_FDD.wfm");
                N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }

        }
        public void RFOnOff(int ON_OFF)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":OUTP " + ON_OFF);

            }
            catch (Exception)
            {
            }

        }

        public void MODOnOff(int ON_OFF)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":OUTP:MOD " + ON_OFF);

            }
            catch (Exception)
            {
            }
        }
    }
}
