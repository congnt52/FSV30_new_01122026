using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _5GAutoTool
{
    class N9020A
    {
        public Form5GAT mainForm;
        public N9020A(Form5GAT mMainForm)
        {
            mainForm = mMainForm;
        }
        Ivi.Visa.Interop.ResourceManager rm = new Ivi.Visa.Interop.ResourceManager();
        Ivi.Visa.Interop.FormattedIO488 n9020a = new Ivi.Visa.Interop.FormattedIO488();
        //Form5GAT MainForm = new Form5GAT();
        /*...........................................Connection...................................................................................*/
        string rruinfo = "";
        public void RRUinfo(string rruSerial)
        {
            rruinfo = rruSerial;
        }
        string port = "";
        public void Port(string Port)
        {
            port = Port;
        }
        public void Connection(string IP, string Cmd, out string manufacturer, out string model, out string serial)
        {
            manufacturer = "ERROR";
            model = "ERROR";
            serial = "ERROR";
            try
            {
            //    Disconnect();
                n9020a.IO = (Ivi.Visa.Interop.IMessage)rm.Open("TCPIP::" + IP + "::INSTR", Ivi.Visa.Interop.AccessMode.NO_LOCK, 5, " ");
                n9020a.IO.Timeout = 2000;
                n9020a.WriteString(Cmd, true);
                object[] tmp;
                tmp = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                manufacturer = tmp[0].ToString();
                model = tmp[1].ToString();
                serial = tmp[2].ToString();
                if (tmp[0].ToString() == "Agilent Technologies")
                {
                    mainForm.LogText("N9020A: connected to " + IP);
                }
            }
            catch (Exception e)
            {
                mainForm.LogText("N9020A connect: fail");
            }
        }

        public void Disconnect()
        {
            try
            {
                if (n9020a != null)
                {
                    n9020a.IO.Close();
                }
            }
            catch (Exception)
            {

            }
        }

        public void SendCmd(string Cmd, out string respond)
        {
            respond = null;
            try
            {

                n9020a.WriteString(Cmd, true);
                object[] tmp;
                tmp = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                for (int i = 0; i < tmp.GetLength(0); i++)
                {
                    respond += tmp[i].ToString();
                }
            }
            catch (Exception)
            {
                mainForm.LogText("N9020A connect: fail");
            }
        }

        public void SetFreqCent(string freq)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                n9020a.WriteString("CCAR:REF " + freq + "Hz", true);
                mainForm.LogText("N9020A select center frequency: " + freq);
            }
            catch (Exception)
            {
                mainForm.LogText("N9020A select center frequency: FAIL");
            }
        }
        public void SetAtt(string att)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                n9020a.WriteString("CORR:BTS:GAIN -" + att + " dB", true);
                System.Threading.Thread.Sleep(200);
                n9020a.WriteString("DISP:CHP:WIND:TRAC:Y:RLEV 50 dBm", true);
                mainForm.LogText("N9020A ref lever Offset: " + att);
            }
            catch (Exception)
            {
                mainForm.LogText("N9020A sets an external gain:  FAIL");
            }
        }
        public void AutoScale()
        {
            n9020a.WriteString("POW:RANG:OPT IMM", true); // auto scale window
            System.Threading.Thread.Sleep(7000);
        }
        public void LoadACLRSetup(string BW, string TDDFDD)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1000);
                n9020a.WriteString(":MMEM:LOAD:STAT " + "\"" + "D:/Users/Instrument/Documents/NR5G/state/ACLR/ACLR_" + BW + "Mhz.state" + "\"", true);
                mainForm.LogText("N9020A  load ACLR measurement: ACLR_" + BW + "_" + TDDFDD);
            }
            catch (Exception)
            {
                mainForm.LogText("N9020A Load ACLR Setup: FAIL");
            }
        }
        public void ACLRPower(int port, string TM, out string power, out string aclrAdjLower, out string aclrAdjUpper, out string aclrAlt1Lower, out string aclrAlt1Upper)
        {
            string[] data = new string[] { "TXPOWER", "LOWER ABS ADJ", "UPPER ABS ADJ", "LOWER ADJ", "UPPER ADJ", "LOWER ABS ALT", "UPPER ABS ALT", "LOWER ALT", "UPPER ALT", "ACLR", "Worst Abs Power" };
            power = "ERROR";
            aclrAdjLower = "ERROR";
            aclrAdjUpper = "ERROR";
            aclrAlt1Lower = "ERROR";
            aclrAlt1Upper = "ERROR";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;        
                n9020a.WriteString("READ:ACP?", true);
                System.Threading.Thread.Sleep(2000);
                object[] aclr;
                aclr = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                power = aclr[1].ToString();
                aclrAdjLower = aclr[4].ToString();
                aclrAdjUpper = aclr[6].ToString();
                aclrAlt1Lower = aclr[8].ToString();
                aclrAlt1Upper = aclr[10].ToString();
                string aclrAdjabsLower = aclr[5].ToString();
                string aclrAdjabsUpper = aclr[7].ToString();
                string aclrAdtabsLower = aclr[9].ToString();
                string aclrAdtabsUpper = aclr[11].ToString();
                mainForm.LogText("N9020A: ACLR measurement" + "\n"
                                + "ADJ lower: " + aclrAdjLower + "\n"
                                + "ADJ upper: " + aclrAdjUpper + "\n"
                                + "ALT lower: " + aclrAlt1Lower + "\n"
                                + "ALT upper: " + aclrAlt1Upper + "\n");
                double tmp1 = Math.Max(double.Parse(aclrAdjLower), double.Parse(aclrAdjUpper));
                double tmp2 = Math.Max(double.Parse(aclrAlt1Lower), double.Parse(aclrAlt1Upper));
                double tmp3 = Math.Max(double.Parse(aclrAdjabsLower), double.Parse(aclrAdjabsUpper));
                double tmp4 = Math.Max(double.Parse(aclrAdtabsLower), double.Parse(aclrAdtabsUpper));
                string[] result = new string[] { Math.Max(tmp1, tmp2).ToString(), Math.Max(tmp3, tmp4).ToString() };
                object[] n9020a_aclr = new object[] { aclr[1], aclr[5], aclr[7], aclr[4], aclr[6], aclr[9], aclr[11], aclr[8], aclr[10] };
                mainForm.DLCsvRecord(data, n9020a_aclr, result, "ACLR", TM, n9020a_aclr.Length, result.Length, port);
                mainForm.LogText(aclrAdjLower + "\n" + aclrAdjUpper + "\n" + aclrAlt1Lower + "\n" + aclrAlt1Upper);
            }
            catch 
            {
                mainForm.LogText("N9020A ACLR Measurement: FAIL");
            }
        }

        public void LoadOBWSetup(string BW, string TDD_or_FDD)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(3000);
                n9020a.WriteString(":MMEM:LOAD:STAT " + "\"" + "D:/Users/Instrument/Documents/NR5G/state/OBW_" + BW + "Mhz.state" + "\"", true);
                mainForm.LogText("N9020A  load OBW measurement: OBW_" + BW + "Mhz");
            }
            catch 
            {
                mainForm.LogText("N9020A Load OBW Setup: FAIL");
            }
        }
        public void OBWMeas(int port, out string OBWMeas)
        {
            OBWMeas = "ERROR";
            string[] data = new string[] { "Occupied Bandwidth" };
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(2000);
                n9020a.WriteString("READ:OBW?", true);
                object[] obw;
                obw = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                OBWMeas = obw[0].ToString();
                object[] n9020b_obw = new object[] { obw[0] };
                mainForm.DLCsvRecord(data, n9020b_obw, null, "OBW", "TM1.1", n9020b_obw.Length, 0, port);
                mainForm.LogText(OBWMeas);
            }
            catch
            {
                mainForm.LogText("N9020A load OBW measurement: FAIL");
            }
        }

        public void LoadNRTMSetup(string NRTMxx)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1000);
                n9020a.WriteString(":MMEM:LOAD:STAT " + "\"" + "D:/Users/Instrument/Documents/NR5G/state/NRTM/" + NRTMxx + "_7D1S2U" + ".state" + "\"", true);
                mainForm.LogText("N9020A load NRTM measurement: " + NRTMxx);
            }
            catch 
            {
                mainForm.LogText("N9020A load NRTM measurement: FAIL");
            }
        }
        string[] evmN9020 = new string[13];
        public void EVMFreqErr(string NRTM, out string[] evm, out string freqErr)
        {
            evm = evmN9020;
            freqErr = "";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                n9020a.WriteString("READ:EVM?", true);
                System.Threading.Thread.Sleep(4000);
                object[] n9020A_EVM;
                n9020A_EVM = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                evmN9020[10] = n9020A_EVM[0].ToString();
                if (NRTM == "NRTM_20")
                {
                    evmN9020[2] = n9020A_EVM[1].ToString(); //64QAM
                }
                else if (NRTM == "NRTM_20a")
                {
                    evmN9020[3] = n9020A_EVM[1].ToString(); //256QAM
                }
                else if (NRTM == "NRTM_31")
                {
                    evmN9020[2] = n9020A_EVM[1].ToString(); //64QAM
                }
                else if (NRTM == "NRTM_31a")
                {
                    evmN9020[3] = n9020A_EVM[1].ToString(); //256QAM
                }
                else if (NRTM == "NRTM_32")
                {
                    evmN9020[1] = n9020A_EVM[1].ToString(); //16QAM
                }
                else if (NRTM == "NRTM_33")
                {
                    evmN9020[0] = n9020A_EVM[1].ToString(); //QPSK
                }
                freqErr = n9020A_EVM[3].ToString();
                mainForm.LogText("OFDM Power: " + evmN9020[10] + "\n" + "Freq " + freqErr + "\n" + "EVM: " + n9020A_EVM[1].ToString());
            }
            catch 
            {
                mainForm.LogText("N9020A EVM Measurement: FAIL");
            }
        }
        public void OFDMPower(out string power)
        {
            power = "ERROR";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                n9020a.WriteString("READ:EVM?", true);
                System.Threading.Thread.Sleep(5000);
                object[] n9020A_Power;
                n9020A_Power = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                power = n9020A_Power[22].ToString();
            }
            catch 
            {
                mainForm.LogText("N9020A EVM Measurement: FAIL");
            }
        }

        public void LoadTXPower()
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                n9020a.WriteString(":MMEM:LOAD:STAT " + "\"" + "D:/Users/Instrument/Documents/NR5G/state/OSTP_POWER.state" + "\"", true);
                mainForm.LogText("N9020A Chanel Power measurement: ");       
            }
            catch 
            {
                mainForm.LogText("N9020A load NRTM measurement: FAIL");
            }
        }

        internal void LoadTransONOFFSetup(string v1, string v2)
        {
            throw new NotImplementedException();
        }

        public void TXPower(int port, BBU bbu, out string power)
        {
            string[] data = new string[] { "OUTPUT POWER", "GAIN" };
            string gain = "";
            power = "ERROR";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                n9020a.WriteString("READ:EVM?", true);
                System.Threading.Thread.Sleep(5000);
                object[] n9020A_Power;
                n9020A_Power = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                power = n9020A_Power[22].ToString();
                string[] powerresult = new string[] { power, bbu.SHW_TX_GAIN(port.ToString(), out gain) };
                mainForm.DLCsvRecord(data, powerresult, null, "POWER", "NRTM1.1", powerresult.Length, 0, port);
                mainForm.LogText("OFDM Power: " + power);
            }
            catch
            {
                mainForm.LogText("N9020a OFDM Power measurement: fail");
            }
        }
        public void LoadSEMSetup(string BW, string TDDFDD)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                n9020a.WriteString(":MMEM:LOAD:STAT " + "\"" + "D:/Users/Instrument/Documents/NR5G/state/SEM/SEM_" + BW + "Mhz.state" + "\"", true);
                mainForm.LogText("N9020A load SEM measurement: SEM_" + BW + "_" + TDDFDD);
            }
            catch 
            {
                mainForm.LogText("N9020A Load SEM Setup: FAIL");

            }
        }
        public void SEMMeas(int port, out double absPwr1, out double absPwr2, out double absPwr3 , out double semLimit)
        {
            absPwr1 = 0;
            absPwr2 = 0;
            absPwr3 = 0;
            semLimit = 1;
            string[] data = new string[] { "Start Freq", "Stop Freq", "Integ BW", "Lower Power (dBm)", "delta Limit(dB)", "Freq (Hz)", "Upper Power (dBm)", "delta Limit(dB)", "Freq (Hz)", "Worst Power", "Worst delta", "Freq (Hz)" };
            if (mainForm.measurementBackgroundWorker.CancellationPending) return;
            System.Threading.Thread.Sleep(1);
            try
            {
                n9020a.WriteString("READ:SEM?", true);
                System.Threading.Thread.Sleep(10000);
                object[] n9020a_SEM;
                n9020a_SEM = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                string limit1 = n9020a_SEM[70].ToString();
                string limit2 = n9020a_SEM[71].ToString();
                string limit3 = n9020a_SEM[72].ToString();
                string limit4 = n9020a_SEM[73].ToString();
                string limit5 = n9020a_SEM[74].ToString();
                string limit6 = n9020a_SEM[75].ToString();
                string limit7 = n9020a_SEM[76].ToString();
                string limit8 = n9020a_SEM[77].ToString();
                // limitmax
                string absPower1 = n9020a_SEM[13].ToString();
                string absPower2 = n9020a_SEM[18].ToString();
                string absPower3 = n9020a_SEM[23].ToString();
                string absPower4 = n9020a_SEM[28].ToString();
                string absPower5 = n9020a_SEM[33].ToString();
                string absPower6 = n9020a_SEM[38].ToString();
                string absPower7 = n9020a_SEM[43].ToString();
                string absPower8 = n9020a_SEM[48].ToString();

                mainForm.LogText(absPower1 + "\n" + absPower2 + "\n" + absPower3 + "\n" + absPower4 + "\n" + absPower5 + "\n" + absPower6 + "\n" + absPower7 + "\n" + absPower8);
                double tmp1 = Math.Max(double.Parse(limit1), double.Parse(limit2));
                double tmp2 = Math.Max(double.Parse(limit3), double.Parse(limit4));
                double tmp3 = Math.Max(double.Parse(limit5), double.Parse(limit6));
                double tmp4 = Math.Max(double.Parse(limit7), double.Parse(limit8));
                double tmp5 = Math.Max(tmp1, tmp2);
                double tmp6 = Math.Max(tmp3, tmp4);
                semLimit = Math.Max(tmp5, tmp6);

                absPwr1 = Math.Round(Math.Max(double.Parse(absPower1), double.Parse(absPower2)),1);
                absPwr2 = Math.Round(Math.Max(double.Parse(absPower3), double.Parse(absPower4)),1);
                tmp1 = Math.Max(double.Parse(absPower5), double.Parse(absPower6));
                tmp2 = Math.Max(double.Parse(absPower7), double.Parse(absPower8));
                absPwr3 = Math.Round(Math.Max(tmp1, tmp2),1);

            }
            catch
            {
                mainForm.LogText("N9020A SEM measurement: FAIL");
            }
        }
        public void LoadIMDACLR(string offset)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1000);
                n9020a.WriteString(":MMEM:LOAD:STAT " + "\"" + "D:/Users/Instrument/Documents/NR5G/state/IMD/IMD_ACLR/IMD_ACLR_" + offset + "MHz.state" + "\"", true);
                mainForm.LogText("D:/Users/Instrument/Documents/NR5G/state/IMD/IMD_ACLR/IMD_ACLR_" + offset + "MHz.state");
            }
            catch
            {
                mainForm.LogText("N9020A Load ACLR Setup: FAIL");
            }
        }

        public void IMDACLR(string offset, out double aclr)
        { 
            aclr= 0;
            double tmp, tmp1;
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                n9020a.WriteString("READ:ACP?", true);
                object[] obj;
                obj = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                if(offset == "25" || offset == "-15" || offset == "-5")
                {
                    aclr = Math.Min(Math.Abs(double.Parse(obj[6].ToString())), Math.Abs(double.Parse(obj[8].ToString())));
                    mainForm.LogText(obj[6] + "\n" + obj[8]);
                }
                else if(offset == "-25" || offset == "15" || offset == "5")
                {
                    aclr = Math.Min(Math.Abs(double.Parse(obj[4].ToString())), Math.Abs(double.Parse(obj[10].ToString())));
                    mainForm.LogText(obj[4] + "\n" + obj[10]);
                }

          
            }
            catch (Exception)
            {
                mainForm.LogText("N9030a IMD ACLR Measurement: FAIL");
            }
        }

        public void LoadIMDSEM(string offset)
        {
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                n9020a.WriteString(":MMEM:LOAD:STAT " + "\"" + "D:/Users/Instrument/Documents/NR5G/state/IMD/IMD_SEM/IMD_SEM_OFF" + offset + "MHz.state" + "\"", true);
                mainForm.LogText("Load File: " + "D:/Users/Instrument/Documents/NR5G/state/IMD/IMD_SEM/IMD_SEM_OFF" + offset + "MHz.state");
            }
            catch
            {
                mainForm.LogText("N9020A Load Transmitter Spurious Emission Setup: FAIL");
            }
        }
        public void IMDSEM(string offset,out string semLimit)
        {
            semLimit = "ERROR";
            if (mainForm.measurementBackgroundWorker.CancellationPending) return;
            System.Threading.Thread.Sleep(1);
            try
            {
                string limit1;
                string limit2;
                string limit3;
                string limit4;
                string limit5;
                string limit6;
                string limit7;
                string limit8;
                System.Threading.Thread.Sleep(3000);
                n9020a.WriteString("READ:SEM?", true);
                System.Threading.Thread.Sleep(4000);
                object[] n9020a_SEM;
                n9020a_SEM = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                limit1 = n9020a_SEM[70].ToString();
                limit2 = n9020a_SEM[71].ToString();
                limit3 = n9020a_SEM[72].ToString();
                limit4 = n9020a_SEM[73].ToString();
                limit5 = n9020a_SEM[74].ToString();
                limit6 = n9020a_SEM[75].ToString();
                limit7 = n9020a_SEM[76].ToString();
                limit8 = n9020a_SEM[77].ToString();
                mainForm.LogText(limit1 + "\n" + limit2 + "\n" + limit3 + "\n" + limit4 + "\n" + limit5 + "\n" + limit6 + "\n" + limit7 + "\n" + limit8);
                string tmp1 = (Math.Max(double.Parse(limit1), double.Parse(limit2))).ToString();
                string tmp2 = (Math.Max(double.Parse(limit3), double.Parse(limit4))).ToString();
                string tmp3 = (Math.Max(double.Parse(limit5), double.Parse(limit6))).ToString();
                string tmp4 = (Math.Max(double.Parse(limit7), double.Parse(limit8))).ToString();
                string tmp5 = (Math.Max(double.Parse(tmp1), double.Parse(tmp2))).ToString();
                string tmp6 = (Math.Max(double.Parse(tmp3), double.Parse(tmp4))).ToString();
                semLimit = (Math.Max(double.Parse(tmp5), double.Parse(tmp6))).ToString();
            }
            catch
            {
                mainForm.LogText("N9020A SEM measurement: FAIL");
            }
        }
        public void LoadIMDTSE(string mode, string Freq)
        {
            string filename = "D:/Users/Instrument/Documents/NR5G/state/IMD/IMD_TSE/IMD_TSE_DC_COUPLE";
            try
            {
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                if(mode == "DC")
                {
                    filename = "D:/Users/Instrument/Documents/NR5G/state/IMD/IMD_TSE/IMD_TSE_DC_COUPLE";
                }
                else if (mode == "AC")
                {
                    if (2496000000 <= double.Parse(Freq) && double.Parse(Freq) <= 2690000000)
                    {
                        filename = "D:/Users/Instrument/Documents/NR5G/state/IMD/IMD_TSE/IMD_TSE_AC_COUPLE_n41_DL_1H";
                    }
                    else if (3300000000 <= double.Parse(Freq) && double.Parse(Freq) <= 3800000000)
                    {
                        filename = "D:/Users/Instrument/Documents/NR5G/state/IMD/IMD_TSE/IMD_TSE_AC_COUPLE_n78_DL_1H";
                    }
                }
                n9020a.WriteString(":MMEM:LOAD:STAT " + "\"" + filename + "\"", true);
                mainForm.LogText("N9020A load: " + filename);
            }
            catch
            {
                mainForm.LogText("N9020A Load Transmitter Spurious Emission Setup: FAIL");
            }
        }
        public void IMDTSEMMeas(string mode, out double amp1, out double amp2, out double amp3)
        {
            amp1 = 0;
            amp2 = 0;
            amp3 = 0;
            //amp4 = 0;
            try
            {
                double  tmp5;
                if (mainForm.measurementBackgroundWorker.CancellationPending) return;
                System.Threading.Thread.Sleep(1);
                n9020a.WriteString(":READ:SPUR?", true);
                System.Threading.Thread.Sleep(5000);
                object[] transmitterSpuriousEmission;
                transmitterSpuriousEmission = (object[])n9020a.ReadList(Ivi.Visa.Interop.IEEEASCIIType.ASCIIType_Any, ",");
                if(mode == "AC")
                {
                    amp1 = double.Parse(transmitterSpuriousEmission[4].ToString()); 
                    amp2 = double.Parse(transmitterSpuriousEmission[10].ToString()); 
                    amp3 = double.Parse(transmitterSpuriousEmission[16].ToString()); 
                    //amp4 = double.Parse(transmitterSpuriousEmission[22].ToString()); 
                    mainForm.LogText(transmitterSpuriousEmission[4].ToString() + "\n" + transmitterSpuriousEmission[10].ToString() + "\n" + transmitterSpuriousEmission[16].ToString());
                }
                else if (mode == "DC")
                {
                    amp1 = double.Parse(transmitterSpuriousEmission[4].ToString());
                    amp2 = double.Parse(transmitterSpuriousEmission[10].ToString());
                    mainForm.LogText(transmitterSpuriousEmission[4].ToString() + "\n" + transmitterSpuriousEmission[10].ToString());
                }
            }
            catch
            {
                mainForm.LogText("N9020A Spurious emission measurement: FAIL");
            }
        }
    }
}
