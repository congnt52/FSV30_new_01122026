using Keysight.SignalStudio.N7631;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace _5GAutoTool
{
    public class SMW200A
    {
        Ivi.Visa.Interop.ResourceManager rm = new Ivi.Visa.Interop.ResourceManager();
        Ivi.Visa.Interop.FormattedIO488 smw = new Ivi.Visa.Interop.FormattedIO488();
        public Form5GAT mainForm;
        public string Alias;
        public SMW200A(Form5GAT mMainForm)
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
                smw.IO = (Ivi.Visa.Interop.IMessage)rm.Open("TCPIP::" + IP + "::INSTR", Ivi.Visa.Interop.AccessMode.NO_LOCK, 5, " ");
                smw.WriteString(Cmd, true);
                smw.IO.Timeout = 2000;
                tmp = (object[])smw.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                Manufacturer = tmp[0].ToString();
                Model = tmp[1].ToString();
                Serial = tmp[2].ToString();
                if (tmp[1].ToString() == "SMW200A")
                {
                    mainForm.LogText("smw: Connected IP: " + IP);
                    Thread.Sleep(500);
                    smw.WriteString("*RST;", true);
                    smw.WriteString("*CLS;", true); // *CLS; *OPC?
                }
                else
                {
                    mainForm.LogText("ERROR: smw Connection fail");
                }

            }
            catch (Exception e)
            {
                mainForm.LogText("ERROR: smw" + e.Message);
            }
        }
        public void Disconnect()
        {
            try
            {
                if (smw != null)
                {
                    smw.IO.Close();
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
                smw.WriteString(Cmd, true);
                object[] tmp;
                tmp = (object[])smw.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                for (int i = 0; i < tmp.GetLength(0); i++)
                {
                    respond += tmp[i].ToString();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("SMW200A connect: fail");
            }
        }
        public void SetFreq(int sour, string freqSet)
        {
            try
            {
                smw.WriteString($":SOUR{sour}:FREQ:CW {freqSet}", true);
                System.Threading.Thread.Sleep(1000);
                //smw.WriteString($":SOUR{sour}:BB:NR5G:TCW:WS:RFFR {freqSet}", true);
                //System.Threading.Thread.Sleep(1000);
                mainForm.LogText($"SMW200A  Source{sour} frequency: {double.Parse(freqSet) / 1000000} MHz.");
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }
        public void SetPower(int sour, string setPower)
        {
            try
            {
                smw.WriteString($":SOUR{sour}:POW:LEV:IMM:AMPL {setPower}; *OPC?", true);
                System.Threading.Thread.Sleep(1000);

                double response = smw.ReadNumber();
                if (response == 1)
                {
                    mainForm.LogText($"SMW200A Souce{sour} power level: {setPower} dBm");
                }
                else
                {
                    mainForm.LogText($"SMW200A is busy");
                }                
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
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/FRC-A1-5-51rb_7d1s2u_oran.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/FRC-A1-5-51rb_7d1s2u_oran.savrcltxt'");
            }
            catch
            {
                mainForm.LogText("ERROR: smw can not load file");
            }
        }
        // Tín hiệu nhiêu AWGN signal
        public void LoadGFR1A25(string freq)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/FRC-A1-5-51rb_7d1s2u_oran.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/FRC-A1-5-51rb_7d1s2u_oran.savrcltxt'");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }
        // Tín hiệu nhiêu ICS DFT-s-OFDM NR signal, SCS 30 kHz,50 RB
        public void SetICSInterferenceSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/ICS_DFT-s-OFDM_50rb_30kHz_16QAM.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/ICS_DFT-s-OFDM_50rb_30kHz_16QAM.savrcltxt'");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }

        // Tín hiệu nhiêu ICS DFT-s-OFDM NR signal, SCS 30 kHz,50 RB
        public void SetICSInterferenceSignalLower(string rbOffset)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/ICS_DFT-s-OFDM_50rb_30kHz_16QAM_lower_edge.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/ICS_DFT-s-OFDM_50rb_30kHz_16QAM_lower_edge.savrcltxt'");
                //smw.WriteString($":SOUR2:BB:NR5G:SCH:CELL0:SUBF0:USER0:BWP0:ALL0:RBOF {rbOffset}; *OPC?", true);
                mainForm.LogText($"SMW200A Set RB Offset at: {rbOffset}");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }
        public void SetICSInterferenceSignalUpper(string rbOffset)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/ICS_DFT-s-OFDM_50rb_30kHz_16QAM_upper_edge.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/ICS_DFT-s-OFDM_50rb_30kHz_16QAM_upper_edge.savrcltxt'");
                //smw.WriteString($":SOUR2:BB:NR5G:SCH:CELL0:SUBF0:USER0:BWP0:ALL0:RBOF {rbOffset}; *OPC?", true);
                mainForm.LogText($"SMW200A Set RB Offset at: {rbOffset}");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }

        public void SetACSInterferenceSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/ACS_DFT-s-OFDM_100rb_15kHz_QPSK.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/ACS_DFT-s-OFDM_100rb_15kHz_QPSK.savrcltxt'");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }
        // Inband Blocking signal OFDM 100RB - SCS 15Khz
        public void InbandBlockingSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/INB_DFT-s-OFDM_100rb_15kHz_QPSK.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/INB_DFT-s-OFDM_100rb_15kHz_QPSK.savrcltxt'");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }

        public void NarrowbandLowerBlockingSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/NAB_DFT-s-OFDM_1rb_15kHz_QPSK_lower_edge.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/NAB_DFT-s-OFDM_1rb_15kHz_QPSK_lower_edge.savrcltxt'");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }


        public void NarrowbandLowerBlockingSignal(string rbOffset)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                string path = @"/var/user/test3gpp/NAB_DFT-s-OFDM_1rb_15kHz_QPSK_lower_edge.savrcltxt";
                smw.WriteString($":SYST:RCL '{path}'");
                mainForm.LogText($"SMW200A Recall File: {path}");
                //Set RB position
                //smw.WriteString(":SOUR2:BB:NR5G:UBWP:USER0:CELL0:UL:BWP0:FRC:STAT 0");
                smw.WriteString($":SOUR2:BB:NR5G:SCH:CELL0:SUBF0:USER0:BWP0:ALL0:RBOF {rbOffset}");
                mainForm.LogText($"SMW200A Set RB Offset at: {rbOffset}");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }
        // NarrowBand Blocking Signal Upper edger OFDM 1RB 15kHz QPSK upper edge
        public void NarrowbandUpperBlockingSignal(string rbOffset)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
               
                string path = @"/var/user/test3gpp/NAB_DFT-s-OFDM_1rb_15kHz_QPSK_upper_edge.savrcltxt";
                smw.WriteString($":SYST:RCL '{path}'");
                mainForm.LogText($"SMW200A Recall File: {path}");
                //Set RB position
                //smw.WriteString(":SOUR2:BB:NR5G:UBWP:USER0:CELL0:UL:BWP0:FRC:STAT 0");
                smw.WriteString($":SOUR2:BB:NR5G:SCH:CELL0:SUBF0:USER0:BWP0:ALL0:RBOF {rbOffset}");
                mainForm.LogText($"SMW200A Set RB Offset at: {rbOffset}");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }
        // Phat song sin
        public void CWSignal(string CwOffset)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString($":SOUR2:AWGN:FREQ:TARG {CwOffset} ");
                mainForm.LogText($"SMW200A setup CW signal at {CwOffset} ");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A set up CW signal fail");
            }
        }

        // phát tín hiệu General IMD
        public void GeneralIMDSignalLower()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                string path = @"/var/user/test3gpp/IMD_Gen_DFT-s-OFDM_50rb_30kHz_QPSK.savrcltxt";
                smw.WriteString($":SYST:RCL '{path}'");
                mainForm.LogText($"SMW200A Recell File: :SYST:RCL '{path}'");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }

        }
        public void GeneralIMDSignalUpper()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/IMD_Gen_DFT-s-OFDM_50rb_30kHz_QPSK.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/IMD_Gen_DFT-s-OFDM_50rb_30kHz_QPSK_upper_edge.savrcltxt'");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }

        }

        // phát tín hiệu Narrowband IMD upper edger
        public void NarrowBandUpperIMDSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/IMD_Nar_DFT-s-OFDM_1rb_30kHz_QPSK_upper_edge.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/IMD_Nar_DFT-s-OFDM_1rb_30kHz_QPSK_upper_edge.savrcltxt'");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }

        // phát tín hiệu Narrowband IMD lower edger
        public void NarrowBandLowerIMDSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                smw.WriteString(":SYST:RCL '/var/user/test3gpp/IMD_Nar_DFT-s-OFDM_1rb_30kHz_QPSK_lower_edge.savrcltxt'");
                mainForm.LogText("SMW200A Recell File: :SYST:RCL '/var/user/test3gpp/IMD_Nar_DFT-s-OFDM_1rb_30kHz_QPSK_lower_edge.savrcltxt'");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }

        // phat tin hieu TX IMD NRTM1.1 BW 10Mhz 
        public void TXIMDSignal()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(100);
                string path = @"/var/user/test3gpp/TXIMDSignal.savrcltxt";
                smw.WriteString($":SYST:RCL '{path}'");
                mainForm.LogText($"SMW200A Recell File: :SYST:RCL '{path}'");
            }
            catch (Exception)
            {
                mainForm.LogText("ERROR: SMW200A load file fail");
            }
        }

        public void FR1_NRTM11_FDD()
        {
            try
            {
                smw.WriteString("MMEM:RCL 'C:/ProgramData/Rohde-Schwarz/SMA200A/Data/Save/FRT_TM1.1_FDD.dfl'", true);
                Console.WriteLine("SMA200A Recell File: FRT_TM1.1_FDD.dfl");
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }
        public void RFOnOff(int sour, int ON_OFF)
        {
            try
            {
                smw.WriteString($"SOUR{sour}:BB:NR5G:STAT {ON_OFF}", true);
                System.Threading.Thread.Sleep(500);
                smw.WriteString($"OUTP{sour}:STAT {ON_OFF}", true);
                //mainForm.LogText($"SMW200A RF{sour} State: {ON_OFF}");

            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }
        public void IQOnOff(int sour, int ON_OFF)
        {
            try
            {
                smw.WriteString($":SOUR{sour}:BB:DM:STAT {ON_OFF}");
                smw.WriteString($"SOUR{sour}:IQ:STAT {ON_OFF}", true);
                //mainForm.LogText($"SMW200A IQ{sour} State: {ON_OFF}");

            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
        }
    }
}
