using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Keysight.SignalStudio.N7631;

namespace _5GAutoTool
{
    public class N5182B
    {
        public Form5GAT mainForm;
        public string Alias;
        //public Keysight.SignalStudio.N7631.Api api;
        string currLoadPath = "";
        string currFreq = "";
        public N5182B(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        Ivi.Visa.Interop.ResourceManager rm = new Ivi.Visa.Interop.ResourceManager();
        Ivi.Visa.Interop.FormattedIO488 N5182b = new Ivi.Visa.Interop.FormattedIO488();

        LogAdapter log = LogAdapter.Instance;
        public void Log(string text, LogLevel logLevel = LogLevel.INFO)
        {
            log.Log(text, logLevel);
        }
        public void DashedLineLog(string title = "")
        {
            log.Log(title, LogLevel.DASH);
        }

        //// TODO: Define a new api() using for N7631C.
        private Keysight.SignalStudio.N7631.Api api;
        public void Connection(string IP, string Cmd, out string Manufacturer, out string Model, out string Serial)
        {
            api = new Api();
            Manufacturer = "ERROR";
            Model = "ERROR";
            Serial = "ERROR";
            string ConnectCmd = "TCPIP0::" + IP + "::INSTR";
            api = new Api();
            api.New();
            try
            {
                N5182b.IO = (Ivi.Visa.Interop.IMessage)rm.Open("TCPIP::" + IP + "::INSTR", Ivi.Visa.Interop.AccessMode.NO_LOCK, 5, " ");
                N5182b.WriteString(Cmd, true);
                System.Threading.Thread.Sleep(100);

                if (api.ConnectInstrument(ConnectCmd))
                {
                    Model = api.SignalGenerator.InstrumentModelNumber.ToString();
                    
                    Manufacturer = "Keysight";
                    //Serial = api.SignalGenerator;
                    mainForm.LogText("LOG: N5182B using N7631C API Connected!", LogLevel.SUCCESS);
                }
                else
                {
                    mainForm.LogText("ERROR: N7631C Connection fail", LogLevel.ERROR);
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B Connection fail", LogLevel.ERROR);
            }
        }
        public void Disconnect()
        {
            try
            {
                //api.Close();
                mainForm.LogText("LOG: N5182B preset N7631C API!");
                api.Preset();
                //N5182b.IO.Close();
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
                mainForm.LogText("N5182B connect: fail", LogLevel.ERROR);
            }
        }
        public void SetFreq(string freqSet)
        {
            try
            {
                //if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                //N5182b.WriteString("FREQ " + freqSet + "Hz", true);
                //mainForm.LogText("N5182B frequency: " + freqSet);
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                mainForm.LogText($"LOG: N5182B set frequency to {freqSet}");
                api.SignalGenerator.Frequency = double.Parse(freqSet);
                //api.Download();
                api.UpdateToInstrument();
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B setup frequency fail", LogLevel.ERROR);
            }
        }
        public void SetPower(string setPower)
        {
            try
            {
                //if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                //N5182b.WriteString(":POW " + setPower + "DBM", true);
                //mainForm.LogText("N5182B setup power: " + setPower + "dBm");
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                mainForm.LogText($"LOG: N5182B setup power {setPower} dBm");
                api.SignalGenerator.Amplitude = double.Parse(setPower);
                api.UpdateToInstrument();
            }
            catch (Exception)
            {
                mainForm.LogText("N5182B setup power: Fail", LogLevel.ERROR);
            }
        }

        // TODO: Load G-FRC-A1-5 reference signal at freqSet Hz
        //public void LoadGFR1A15(string freqSet)
        //{
        //    string positionCmd = "C:\\test3gpp\\waveforms\\G-FRC-A1-5.scp";
        //    try
        //    {
        //        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
        //        System.Threading.Thread.Sleep(100);
        //        api.OpenSetupFile(positionCmd);
        //        string err = api.ReadError();
        //        if (!String.IsNullOrEmpty(err))
        //        {
        //            mainForm.LogText($"ERROR: {Alias} load Fail! {err}");
        //        }
        //        else
        //        {
        //            mainForm.LogText($"{Alias}: Open file {currLoadPath}");
        //            api.SignalGenerator.Frequency = double.Parse(freqSet);
        //            api.Generate();
        //            api.Download();
        //            currLoadPath = positionCmd;
        //        }
        //    }
        //    catch
        //    {
        //        mainForm.LogText("ERROR: N5182B can not load file");
        //    }
        //}

        // TODO: Load G-FRC-A1-5 reference signal at freqSet Hz and RBOffset
        public void LoadGFR1A15(string freqSet, string NRULSCHRBOffset = "0")
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\G-FRC-A1-5.scp";
            if(positionCmd != currLoadPath || freqSet!=currFreq)
            {
                try
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(100);
                    mainForm.LogText("LOG: N5182B open file G-FRC-A1-5.scp");
                    api.OpenSetupFile(positionCmd);
                    string err = api.ReadError();
                    if (!String.IsNullOrEmpty(err))
                    {
                        mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                    }
                    else
                    {
                        mainForm.LogText($"LOG: N5182B load file FRC at frequency {freqSet} Hz");
                        api.SignalGenerator.Frequency = double.Parse(freqSet);
                        mainForm.LogText($"LOG: FRC at RBoffset {NRULSCHRBOffset}");
                        SetRBOffset(NRULSCHRBOffset);
                        api.Generate();
                        api.Download();
                        currLoadPath = positionCmd;
                        currFreq = freqSet;
                    }
                }
                catch
                {
                    mainForm.LogText($"{Alias}: Open file {currLoadPath}");
                }
            }
            else
            {
                mainForm.LogText($"{Alias}: N5182B open file {positionCmd}");
            }
            
        }
        // TODO: Tín hiệu nhiêu AWGN signal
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
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }
        }
        
        //public void LoadGRFA25(string freqSet)
        //{
        //    string positionCmd = "C:\\test3gpp\\waveforms\\G-FRC-A2-5.scp";
        //    try
        //    {
        //        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
        //        System.Threading.Thread.Sleep(100);
        //        mainForm.LogText("LOG: N5182B open file G-FRC-A2-5.scp");
        //        api.OpenSetupFile(positionCmd);
        //        string err = api.ReadError();
        //        if (!String.IsNullOrEmpty(err))
        //        {
        //            mainForm.LogText($"ERROR: {err}");
        //        }
        //        else
        //        {
        //            mainForm.LogText("LOG: N5182B load file G-FRC-A2-5.scp");
        //            EnableAWGNSignal(true, "11.0", "18360000", "98280000");
        //            api.SignalGenerator.Frequency = double.Parse(freqSet);
        //            api.Generate();
        //            api.Download();
        //        }
        //    }
        //    catch (Exception)
        //    {
        //        mainForm.LogText("ERROR: N5182B load file fail");
        //    }
        //}

        public void LoadGRFA25(string freqSet, string NRULSCHRBOffset = "0")
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\G-FRC-A2-5.scp";
            if(positionCmd!=currLoadPath || freqSet!=currFreq)
            {
                try
                {
                    if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                    System.Threading.Thread.Sleep(100);
                    api.OpenSetupFile(positionCmd);
                    string err = api.ReadError();
                    if (!String.IsNullOrEmpty(err))
                    {
                        mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                    }
                    else
                    {
                        mainForm.LogText($"{Alias}: N5182B load file G-FRC-A2-5.scp");
                        EnableAWGNSignal(true, "10.0", "18360000", "98280000");
                        mainForm.LogText($"{Alias}: N5182B set FRC at frequency {freqSet} Hz");
                        api.SignalGenerator.Frequency = double.Parse(freqSet);
                        mainForm.LogText($"{Alias}: FRC at RB Offset {NRULSCHRBOffset}");
                        SetRBOffset(NRULSCHRBOffset);
                        api.Generate();
                        api.Download();
                    }
                }
                catch (Exception)
                {
                    mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
                }
            }
            else
            {
                mainForm.LogText($"{Alias}: N5182B open file G-FRC-A2-5.scp");
            }
            
        }
        //TODO: Set RBOffset for 5G NR Signal
        public void SetRBOffset(string NRULSCHRBOffset)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText($"{Alias}: N5182B setup RB offset {NRULSCHRBOffset} for ULSCH channel");
                api.NR5GWaveformSettings.NRCarriers[0].Uplink.ULSCH[0].RBOffset = int.Parse(NRULSCHRBOffset);
            }
            catch (Exception)
            {

                throw;
            }
        }
        //TODO: Enable and set SNR for AWGND signale
        public void EnableAWGNSignal(bool AwgnEnable, string CarriertoNoiseRatio, string CarrierBandwidth, string NoiseBandwidth)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText($"{Alias}: N5180B enables AWGN signal.");
                api.NR5GWaveformSettings.AwgnEnabled = AwgnEnable;
                mainForm.LogText($"{Alias}: N5182B setups carrier to noise ratio {CarriertoNoiseRatio} dB.");
                api.NR5GWaveformSettings.CarrierToNoiseRatio = double.Parse(CarriertoNoiseRatio);
                mainForm.LogText($"{Alias}: N5182B setups carrier bandwidth {CarrierBandwidth} Hz.");
                api.NR5GWaveformSettings.CarrierBandwidth = double.Parse(CarrierBandwidth);
                mainForm.LogText($"{Alias}: N5182B setups noise bandwidth {NoiseBandwidth} Hz.");
                api.NR5GWaveformSettings.NoiseBandwidth = double.Parse(NoiseBandwidth);
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B setups AWGN fail", LogLevel.ERROR);
                throw;
            }
        }
        // TODO: Tín hiệu nhiêu ICS DFT-s-OFDM NR signal, SCS 30 kHz,50 RB
        //public void SetICSInterferenceSignal()
        //{
        //    string positionCmd = "C:\\test3gpp\\waveforms\\ICS_DFT-s-OFDM_50RB.scp";
        //    try
        //    {
        //        if (mainForm.measurementBackgroundWorker.CancellationPending) return;
        //        System.Threading.Thread.Sleep(100);
        //        mainForm.LogText("LOG: N5182B open file ICS_DFT-s-OFDM_50RB.scp");
        //        api.OpenSetupFile(positionCmd);
        //        string err = api.ReadError();
        //        if (!String.IsNullOrEmpty(err))
        //        {
        //            mainForm.LogText($"ERROR: {err}");
        //        }
        //        else
        //        {
        //            mainForm.LogText("LOG: N5182B load file ICS_DFT-s-OFDM_50RB.scp");
        //            api.Generate();
        //            api.Download();
        //        }
        //    }
        //    catch (Exception)
        //    {
        //        mainForm.LogText("ERROR: N5182B load file fail");
        //    }
        //}
        // TODO: Load ICS DFT-s-OFDM NR signal, SCS 30 kHz,50 RB at RB Offset
        public void SetICSInterferenceSignal(string freqSet, string RBOffset = "0")
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\ICS_DFT-s-OFDM_50RB.scp";

            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText("LOG: N5182B open file ICS_DFT-s-OFDM_50RB.scp");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                }
                else
                {
                    mainForm.LogText("LOG: N5182B load file ICS_DFT-s-OFDM_50RB.scp");
                    mainForm.LogText($"LOG: Intefering signal at frequency {freqSet} Hz");
                    api.SignalGenerator.Frequency = double.Parse(freqSet);
                    mainForm.LogText($"LOG: Intefering signal at RBoffset {RBOffset}");
                    SetRBOffset(RBOffset);
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }
        }

        // TODO: Load Intefering signal 5G NR in ACS at freqSet Hz
        public void SetACSInterferenceSignal(string freqSet)
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\ACS_DFT-s-OFDM_100RB.scp";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText("LOG: N5182B open file ACS_DFT-s-OFDM_100RB.scp");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}");
                }
                else
                {
                    mainForm.LogText("LOG: N5182B load file ACS_DFT-s-OFDM_100RB.scp");
                    mainForm.LogText($"LOG: Intefering signal at frequency {freqSet} Hz");
                    api.SignalGenerator.Frequency = double.Parse(freqSet);
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }
        }
        // TODO: Load Intefering signal In-band blocking OFDM 100RB - SCS 15Khz
        public void InbandBlockingSignal(string freqSet)
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\INB_DFT-s-OFDM_100RB.scp";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText("LOG: N5182B open file INB_DFT-s-OFDM_100RB.scp");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                }
                else
                {
                    mainForm.LogText("LOG: N5182B load file INB_DFT-s-OFDM_100RB.scp");
                    mainForm.LogText($"LOG: Intefering signal at frequency {freqSet} Hz");
                    api.SignalGenerator.Frequency = double.Parse(freqSet);
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }
        }
        public void InbandBlockingSignal(string freqSet, string RBOffset)
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\INB_DFT-s-OFDM_100RB.scp";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText("LOG: N5182B open file INB_DFT-s-OFDM_100RB.scp");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                }
                else
                {
                    mainForm.LogText("LOG: N5182B load file INB_DFT-s-OFDM_100RB.scp");
                    mainForm.LogText($"LOG: Intefering signal at frequency {freqSet} Hz");
                    api.SignalGenerator.Frequency = double.Parse(freqSet);
                    mainForm.LogText($"LOG: Set RB Offset at {RBOffset}");
                    SetRBOffset(RBOffset);
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }
        }

        // TODO: Load Narrow-band Blocking Signal 
        public void NarrowbandBlockingSignal(string freqSet, string RBOffset)
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\NAB_DFT-s-OFDM_1RB.scp";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText("LOG: N5182B open file NAB_DFT-s-OFDM_1RB.scp");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                }
                else
                {
                    mainForm.LogText("LOG: N5182B load file NAB_DFT-s-OFDM_1RB.scp");
                    mainForm.LogText($"LOG: Intefering signal at frequency {freqSet} Hz");
                    api.SignalGenerator.Frequency = double.Parse(freqSet);
                    mainForm.LogText($"LOG: Set RB Offset at {RBOffset}");                    
                    SetRBOffset(RBOffset);
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }
        }
        // NarrowBand Blocking Signal Upper edger OFDM 1RB 15kHz QPSK upper edge
        public void NarrowbandUpperBlockingSignal()
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\NAB_DFT-s-OFDM_1RB.scp";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText("LOG: N5182B open file NAB_DFT-s-OFDM_1RB.scp");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                }
                else
                {
                    mainForm.LogText("LOG: N5182B load file NAB_DFT-s-OFDM_1RB.scp");
                    mainForm.LogText("LOG: Set RB Offset at 0");
                    // Set RB Offset at 1
                    SetRBOffset("0");
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }
        }
        // TODO: Phat song sin
        public void CWSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                api.NR5GWaveformSettings.NRCarriers[0].CarrierType = CarrierType.CW;
                api.Generate();
                api.Download();
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }
        }

        // TODO: Phát tín hiệu General IMD
        public void GeneralIMDSignal()
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\IMD_GEN_DFT-s-OFDM_50RB.scp";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText("LOG: N5182B open file IMD_GEN_DFT-s-OFDM_50RB.scp");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                }
                else
                {
                    mainForm.LogText("LOG: N5182B load file IMD_GEN_DFT-s-OFDM_50RB.scp");
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail");
            }

        }

        // phát tín hiệu Narrowband IMD upper edger
        public void NarrowBandUpperIMDSignal(string RBOffset)
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\IMD_NAB_DFT-s-OFDM_1RB.scp";
            try
            {
                //if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                //N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "IMD_Nar_DFT-s-OFDM_1rb_30kHz_QPSK_upper_edge.wfm" + "\"");
                //mainForm.LogText("N5182B: Load file: IMD_Nar_DFT-s-OFDM_1rb_30kHz_QPSK_upper_edge.wfm");
                //N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText("LOG: N5182B open file IMD_NAB_DFT-s-OFDM_1RB.scp");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                }
                else
                {
                    mainForm.LogText("LOG: N5182B load file IMD_NAB_DFT-s-OFDM_1RB.scp");
                    SetRBOffset(RBOffset);
                    mainForm.LogText($"LOG: Set RB Offset at {RBOffset}");
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }

        }

        // phát tín hiệu Narrowband IMD lower edger
        public void NarrowBandLowerIMDSignal(string RBOffset)
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\IMD_NAB_DFT-s-OFDM_1RB.scp";
            try
            {
                //if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                //N5182b.WriteString(":RAD:ARB:WAV " + "\"" + "IMD_Nar_DFT-s-OFDM_1rb_30kHz_QPSK_lower_edge.wfm" + "\"");
                //mainForm.LogText("N5182B: Load file: IMD_Nar_DFT -s-OFDM_1rb_30kHz_QPSK_lower_edge.wfm");
                //N5182b.WriteString(":SOUR:RAD:ARB:STAT ON");
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                mainForm.LogText("LOG: N5182B open file IMD_NAB_DFT-s-OFDM_1RB.scp");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                }
                else
                {
                    mainForm.LogText("LOG: N5182B load file IMD_NAB_DFT-s-OFDM_1RB.scp");
                    SetRBOffset(RBOffset);
                    mainForm.LogText($"LOG: Set RB Offset at {RBOffset}");
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }
        }

        //TODO: Phat tin hieu TX IMD NRTM1.1 BW 10Mhz 
        public void TXIMDSignal()
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\NRTM11_10MHz_FDD.scp";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                mainForm.LogText($"LOG: N5182B set TX IMD NRTM1.1 10 MHz");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                }
                else
                {
                    mainForm.LogText("LOG: N5182B load file NRTM11_10MHz_FDD.scp");
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }
        }

        //TODO: Load NR_TM1.1 signal 100 MHz FDD
        public void FR1_NRTM11_FDD(string freqSet)
        {
            string positionCmd = "C:\\test3gpp\\waveforms\\NRTM11_FDD.scp";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                mainForm.LogText($"LOG: N5182B load NR_TM1.1 signal");
                api.OpenSetupFile(positionCmd);
                string err = api.ReadError();
                if (!String.IsNullOrEmpty(err))
                {
                    mainForm.LogText($"ERROR: {err}", LogLevel.ERROR);
                }
                else
                {
                    mainForm.LogText($"LOG: N5182B setups frequency {freqSet} Hz");
                    api.SignalGenerator.Frequency = double.Parse(freqSet);
                    mainForm.LogText("LOG: N5182B load file NRTM11_FDD.scp");
                    api.Generate();
                    api.Download();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: N5182B load file fail", LogLevel.ERROR);
            }

        }
        public void RFOnOff(int ON_OFF)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":OUTP " + ON_OFF);
                if (ON_OFF == 1)
                {
                    api.SignalGenerator.RFOutputEnabled = true;
                }
                else
                {
                    api.SignalGenerator.RFOutputEnabled = false;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }

        }

        public void MODOnOff(int ON_OFF)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                N5182b.WriteString(":OUTP " + ON_OFF);
                if (ON_OFF == 1)
                {
                    api.SignalGenerator.RFOutputEnabled = true;
                }
                else
                {
                    api.SignalGenerator.RFOutputEnabled = false;
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
